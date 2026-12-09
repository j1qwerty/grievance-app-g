
namespace Grievance.Application.Services;

public sealed class EscalationService(IDb db, AppOptions options, CaseService cases, INotificationService notifications)
{
    public object RunAutomaticEscalation()
    {
        var nearBreachRows = db.All(
            """
            SELECT g.id,g.reference_no,g.current_assignee_id,g.sla_due_at
            FROM grievances g
            JOIN priorities p ON p.id=g.priority_id
            WHERE g.status NOT IN ('RESOLVED','CLOSED','REJECTED')
              AND g.sla_breached_at IS NULL
              AND julianday(g.sla_due_at)>=julianday('now')
              AND julianday(g.sla_due_at)<=julianday('now','+' || COALESCE(p.warning_hours,?) || ' hours')
              AND NOT EXISTS (SELECT 1 FROM grievance_history h WHERE h.grievance_id=g.id AND h.event_type='SLA_WARNING')
            LIMIT 500
            """, options.SlaWarningHours);
        var warned = 0;
        foreach (var warnRow in nearBreachRows)
        {
            var gid = Convert.ToString(warnRow["id"], CultureInfo.InvariantCulture)!;
            cases.AddHistory(gid, "SLA_WARNING", new Dictionary<string, object?>
            {
                ["internalMessage"] = "Grievance is approaching its SLA deadline.",
                ["isPublicVisible"] = false
            });
            if (warnRow["current_assignee_id"] is string assignee && !string.IsNullOrWhiteSpace(assignee))
                notifications.Enqueue(new NotificationInput(assignee, null, gid, "SLA_WARNING", "SLA deadline approaching", $"Grievance {warnRow["reference_no"]} is approaching its SLA deadline ({warnRow["sla_due_at"]})."));
            warned++;
        }

        var rows = db.All("SELECT * FROM grievances WHERE status NOT IN ('RESOLVED','CLOSED','REJECTED') AND julianday(sla_due_at)<julianday('now') ORDER BY julianday(sla_due_at) LIMIT 500");
        var breached = 0; var escalated = 0; var skipped = 0;
        foreach (var row in rows)
        {
            if (row["sla_breached_at"] is null)
            {
                db.Execute("UPDATE grievances SET sla_breached_at=CURRENT_TIMESTAMP WHERE id=?", row["id"]); breached++;
                cases.AddHistory(Convert.ToString(row["id"], CultureInfo.InvariantCulture)!, "SLA_BREACHED", new Dictionary<string, object?>
                {
                    ["internalMessage"] = "SLA deadline breached.",
                    ["publicMessage"] = "The expected resolution time has passed. The grievance remains under attention.",
                    ["isPublicVisible"] = true
                });
                if (row["public_user_id"] is not null)
                    notifications.Enqueue(new NotificationInput(null, Convert.ToString(row["public_user_id"], CultureInfo.InvariantCulture), Convert.ToString(row["id"], CultureInfo.InvariantCulture), "SLA_BREACHED", "Expected resolution time passed", $"The expected resolution time for grievance {row["reference_no"]} has passed. It remains under attention."));
            }
            var rule = db.One(
                """
                SELECT * FROM escalation_rules WHERE organization_id=? AND is_active=1 AND from_escalation_level=? AND to_escalation_level<=max_escalation_level
                  AND (jurisdiction_id IS NULL OR jurisdiction_id=?) AND (category_id IS NULL OR category_id=?) AND (priority_id IS NULL OR priority_id=?)
                  AND after_breach_minutes<=CAST((julianday('now')-julianday(?))*1440 AS INTEGER)
                ORDER BY ((jurisdiction_id IS NOT NULL)+(category_id IS NOT NULL)+(priority_id IS NOT NULL)) DESC,after_breach_minutes DESC LIMIT 1
                """, row["organization_id"], row["escalation_level"], row["jurisdiction_id"], row["category_id"], row["priority_id"], row["sla_due_at"]);
            if (rule is null) { skipped++; continue; }
            var duplicate = db.One("SELECT id FROM grievance_escalations WHERE grievance_id=? AND escalation_rule_id=? AND new_level=?", row["id"], rule["id"], rule["to_escalation_level"]);
            if (duplicate is not null && Convert.ToInt64(rule["repeat_allowed"] ?? 0, CultureInfo.InvariantCulture) == 0) { skipped++; continue; }
            var target = ResolveTarget(row, rule);
            if (target is null || Equals(target["id"], row["current_assignee_id"])) { skipped++; continue; }
            var escalationId = Ids.New("ESC");
            db.Transaction((connection, transaction) =>
            {
                db.Execute(connection, transaction, "INSERT INTO grievance_escalations (id,grievance_id,escalation_rule_id,escalation_type,previous_level,new_level,previous_assignee_id,new_assignee_id,reason,public_message,internal_message) VALUES (?,?,?,?,?,?,?,?,?,?,?)",
                    escalationId, row["id"], rule["id"], "AUTOMATIC", row["escalation_level"], rule["to_escalation_level"], row["current_assignee_id"], target["id"], "Automatic escalation after SLA breach.", rule["public_message"], $"Automatic escalation to {target["full_name"]} using rule {rule["id"]}.");
                db.Execute(connection, transaction, "UPDATE grievances SET status='ESCALATED',current_assignee_id=?,current_designation_id=?,escalation_level=?,updated_at=CURRENT_TIMESTAMP,version=version+1 WHERE id=?", target["id"], target["designation_id"], rule["to_escalation_level"], row["id"]);
                cases.AddHistory(connection, transaction, Convert.ToString(row["id"], CultureInfo.InvariantCulture)!, "CASE_ESCALATED_AUTO", new Dictionary<string, object?>
                {
                    ["previousStatus"] = row["status"],
                    ["newStatus"] = "ESCALATED",
                    ["previousAssigneeId"] = row["current_assignee_id"],
                    ["newAssigneeId"] = target["id"],
                    ["internalMessage"] = $"Automatic escalation after SLA breach using rule {rule["id"]}.",
                    ["publicMessage"] = rule["public_message"],
                    ["isPublicVisible"] = true,
                    ["metadata"] = new { escalationId, ruleId = rule["id"], level = rule["to_escalation_level"] }
                });
            });
            notifications.Enqueue(new NotificationInput(Convert.ToString(target["id"], CultureInfo.InvariantCulture), null, Convert.ToString(row["id"], CultureInfo.InvariantCulture), "CASE_ESCALATED", "Automatically escalated grievance", $"Grievance {row["reference_no"]} was automatically escalated to you."));
            if (row["public_user_id"] is not null) notifications.Enqueue(new NotificationInput(null, Convert.ToString(row["public_user_id"], CultureInfo.InvariantCulture), Convert.ToString(row["id"], CultureInfo.InvariantCulture), "CASE_ESCALATED", "Grievance escalated", $"Your grievance {row["reference_no"]} was automatically escalated for attention."));
            escalated++;
        }
        return new { @checked = rows.Count, warned, breached, escalated, skipped };
    }

    private Dictionary<string, object?>? ResolveTarget(Dictionary<string, object?> row, Dictionary<string, object?> rule)
    {
        var type = Convert.ToString(rule["target_type"], CultureInfo.InvariantCulture);
        const string protectedFilter = "AND NOT EXISTS (SELECT 1 FROM user_roles ur JOIN roles r ON r.id=ur.role_id WHERE ur.user_id=u.id AND r.is_protected=1)";
        if (type == "USER" && rule["target_user_id"] is not null) return db.One($"SELECT u.* FROM users u WHERE u.id=? AND u.is_active=1 {protectedFilter}", rule["target_user_id"]);
        if (type == "MANAGER" && row["current_assignee_id"] is not null)
            return db.One("SELECT m.* FROM users u JOIN users m ON m.id=u.manager_id WHERE u.id=? AND m.is_active=1 AND NOT EXISTS (SELECT 1 FROM user_roles ur JOIN roles r ON r.id=ur.role_id WHERE ur.user_id=m.id AND r.is_protected=1)", row["current_assignee_id"]);
        if (type == "DESIGNATION" && rule["target_designation_id"] is not null)
            return db.One($"WITH RECURSIVE scope(id,parent_id,depth) AS (SELECT id,parent_id,0 FROM jurisdiction_units WHERE id=? UNION ALL SELECT j.id,j.parent_id,s.depth+1 FROM jurisdiction_units j JOIN scope s ON j.id=s.parent_id) SELECT u.* FROM users u JOIN scope s ON s.id=u.jurisdiction_id WHERE u.designation_id=? AND u.organization_id=? AND u.is_active=1 {protectedFilter} ORDER BY s.depth,u.full_name LIMIT 1", row["jurisdiction_id"], rule["target_designation_id"], row["organization_id"]);
        if (type == "ROLE" && rule["target_role_id"] is not null)
            return db.One($"WITH RECURSIVE scope(id,parent_id,depth) AS (SELECT id,parent_id,0 FROM jurisdiction_units WHERE id=? UNION ALL SELECT j.id,j.parent_id,s.depth+1 FROM jurisdiction_units j JOIN scope s ON j.id=s.parent_id) SELECT u.* FROM users u JOIN user_roles x ON x.user_id=u.id JOIN scope s ON s.id=u.jurisdiction_id WHERE x.role_id=? AND u.organization_id=? AND u.is_active=1 {protectedFilter} ORDER BY s.depth,u.full_name LIMIT 1", row["jurisdiction_id"], rule["target_role_id"], row["organization_id"]);
        return null;
    }
}
