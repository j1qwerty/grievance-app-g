using System.Globalization;
using System.Text.Json;

namespace Grievance.Application.Services;

public sealed record CreateGrievanceInput(
    string OrganizationId, string? PublicUserId, string? SubmittedByInternalUserId, string RequesterName, string RequesterMobile,
    string? RequesterEmail, string? RequesterAddress, string JurisdictionId, string CategoryId, string PriorityId, string Title, string Description,
    string? IncidentDate = null, string? Location = null);

public sealed class CaseService(IDb db, INotificationService notifications)
{
    public Dictionary<string, object?> AssertInternalAccess(Actor actor, string idOrReference)
    {
        var row = db.One("SELECT * FROM grievances WHERE id=? OR reference_no=?", idOrReference, idOrReference)
                  ?? throw AppException.NotFound("Grievance not found.");
        if (actor.Has("CASE_VIEW_STATE")) return row;
        if (actor.Has("CASE_VIEW_JURISDICTION") && actor.JurisdictionId is not null && JurisdictionContains(actor.JurisdictionId, Convert.ToString(row["jurisdiction_id"], CultureInfo.InvariantCulture)!)) return row;
        if (actor.Has("CASE_TRANSFER_DECIDE") && db.One("SELECT 1 FROM grievance_transfer_requests WHERE grievance_id=? AND approver_id=? LIMIT 1", row["id"], actor.Sub) is not null) return row;
        if (actor.Has("CASE_VIEW_ASSIGNED") && string.Equals(Convert.ToString(row["current_assignee_id"], CultureInfo.InvariantCulture), actor.Sub, StringComparison.Ordinal)) return row;
        throw AppException.Forbidden("This grievance is outside your permitted scope.");
    }

    public Dictionary<string, object?> AssertPublicAccess(string publicUserId, string idOrReference)
        => db.One("SELECT * FROM grievances WHERE (id=? OR reference_no=?) AND public_user_id=?", idOrReference, idOrReference, publicUserId)
           ?? throw AppException.NotFound("Grievance not found.");

    public bool JurisdictionContains(string candidateId, string subjectId)
        => db.One(
            """
            WITH RECURSIVE ancestors(id,parent_id) AS (
              SELECT id,parent_id FROM jurisdiction_units WHERE id=?
              UNION ALL SELECT j.id,j.parent_id FROM jurisdiction_units j JOIN ancestors a ON a.parent_id=j.id
            ) SELECT 1 FROM ancestors WHERE id=? LIMIT 1
            """, subjectId, candidateId) is not null;

    public object Create(CreateGrievanceInput input, bool includeInternal)
    {
        var priority = db.One("SELECT sla_hours,organization_id FROM priorities WHERE id=? AND is_active=1", input.PriorityId) ?? throw AppException.NotFound("Priority not found.");
        var category = db.One("SELECT id,organization_id FROM categories WHERE id=? AND is_active=1", input.CategoryId) ?? throw AppException.NotFound("Category not found.");
        var jurisdiction = db.One("SELECT id,organization_id FROM jurisdiction_units WHERE id=? AND is_active=1", input.JurisdictionId) ?? throw AppException.NotFound("Jurisdiction not found.");
        if (Convert.ToString(priority["organization_id"], CultureInfo.InvariantCulture) != input.OrganizationId || Convert.ToString(category["organization_id"], CultureInfo.InvariantCulture) != input.OrganizationId || Convert.ToString(jurisdiction["organization_id"], CultureInfo.InvariantCulture) != input.OrganizationId)
            throw AppException.NotFound("The selected routing values do not belong to the grievance organisation.");
        var route = ResolveRoute(input.OrganizationId, input.JurisdictionId, input.CategoryId, input.PriorityId);
        var id = Ids.New("GRV");
        var reference = $"UPGR-{DateTime.UtcNow.Year}-{DateTimeOffset.UtcNow.ToUnixTimeMilliseconds().ToString(CultureInfo.InvariantCulture)[^7..]}{Random.Shared.Next(0, 1000):D3}";
        var slaHours = route.SlaOverrideHours ?? Convert.ToInt32(priority["sla_hours"], CultureInfo.InvariantCulture);
        var due = DateTimeOffset.UtcNow.AddHours(slaHours).ToString("O", CultureInfo.InvariantCulture);
        var status = route.AssigneeId is null ? "OPEN" : "ASSIGNED";
        db.Transaction((connection, transaction) =>
        {
            db.Execute(connection, transaction,
                "INSERT INTO grievances (id,reference_no,organization_id,public_user_id,submitted_by_internal_user_id,requester_name,requester_mobile,requester_email,requester_address,jurisdiction_id,category_id,priority_id,title,description,incident_date,location,status,current_assignee_id,current_designation_id,sla_due_at,citizen_update_ack_at) VALUES (?,?,?,?,?,?,?,?,?,?,?,?,?,?,?,?,?,?,?,?,?)",
                id, reference, input.OrganizationId, input.PublicUserId, input.SubmittedByInternalUserId, input.RequesterName, input.RequesterMobile, input.RequesterEmail, input.RequesterAddress, input.JurisdictionId, input.CategoryId, input.PriorityId, input.Title, input.Description, input.IncidentDate, input.Location, status, route.AssigneeId, route.DesignationId, due, DateTimeOffset.UtcNow.ToString("O", CultureInfo.InvariantCulture));
            AddHistory(connection, transaction, id, "CASE_CREATED", new Dictionary<string, object?>
            {
                ["newStatus"] = "OPEN",
                ["newJurisdictionId"] = input.JurisdictionId,
                ["newCategoryId"] = input.CategoryId,
                ["internalMessage"] = "Grievance submitted.",
                ["publicMessage"] = "Complaint submitted successfully.",
                ["isPublicVisible"] = true,
                ["actorInternalUserId"] = input.SubmittedByInternalUserId,
                ["actorPublicUserId"] = input.PublicUserId,
                ["metadata"] = new { routingRuleId = route.RuleId }
            });
            if (route.AssigneeId is not null)
            {
                AddHistory(connection, transaction, id, "CASE_ASSIGNED", new Dictionary<string, object?>
                {
                    ["previousStatus"] = "OPEN",
                    ["newStatus"] = "ASSIGNED",
                    ["newAssigneeId"] = route.AssigneeId,
                    ["internalMessage"] = "Grievance assigned through routing rule.",
                    ["publicMessage"] = "Complaint assigned to the concerned office.",
                    ["isPublicVisible"] = true
                });
            }
        });
        if (route.AssigneeId is not null) notifications.Enqueue(new NotificationInput(route.AssigneeId, null, id, "CASE_ASSIGNED", "New grievance assigned", $"Grievance {reference} has been assigned to you."));
        if (input.PublicUserId is not null) notifications.Enqueue(new NotificationInput(null, input.PublicUserId, id, "CASE_SUBMITTED", "Grievance submitted", $"Your grievance {reference} has been submitted."));
        return GetDetail(id, includeInternal, input.SubmittedByInternalUserId);
    }

    public object GetDetail(string idOrReference, bool includeInternal, string? viewerInternalUserId = null)
    {
        var row = db.One(
            """
            SELECT g.*,j.name AS jurisdiction_name,c.name AS category_name,p.name AS priority_name,p.sla_hours,
                   u.full_name AS assignee_name,d.name AS designation_name
            FROM grievances g JOIN jurisdiction_units j ON j.id=g.jurisdiction_id JOIN categories c ON c.id=g.category_id JOIN priorities p ON p.id=g.priority_id
            LEFT JOIN users u ON u.id=g.current_assignee_id LEFT JOIN designations d ON d.id=g.current_designation_id
            WHERE g.id=? OR g.reference_no=?
            """, idOrReference, idOrReference) ?? throw AppException.NotFound("Grievance not found.");
        var id = Convert.ToString(row["id"], CultureInfo.InvariantCulture)!;
        var history = includeInternal
            ? db.All("SELECT h.*,pu.full_name AS public_actor_name,iu.full_name AS internal_actor_name FROM grievance_history h LEFT JOIN public_users pu ON pu.id=h.actor_public_user_id LEFT JOIN users iu ON iu.id=h.actor_internal_user_id WHERE h.grievance_id=? ORDER BY h.created_at", id)
            : db.All("SELECT id,event_type,public_message,new_status,created_at FROM grievance_history WHERE grievance_id=? AND is_public_visible=1 ORDER BY created_at", id);
        var remarks = includeInternal
            ? db.All("SELECT r.*,u.full_name AS internal_actor_name,pu.full_name AS public_actor_name FROM grievance_remarks r LEFT JOIN users u ON u.id=r.created_by_internal_user_id LEFT JOIN public_users pu ON pu.id=r.created_by_public_user_id WHERE r.grievance_id=? ORDER BY r.created_at", id)
            : db.All("SELECT id,remark_type,message,created_at FROM grievance_remarks WHERE grievance_id=? AND remark_type IN ('PUBLIC','INFORMATION_REQUEST','RESOLUTION','CLOSURE') ORDER BY created_at", id);
        var documents = db.All($"SELECT id,original_name AS originalName,mime_type AS mimeType,size_bytes AS sizeBytes,document_type AS documentType,visibility,scan_status AS scanStatus,created_at AS createdAt FROM documents WHERE grievance_id=? AND storage_status='APPROVED' {(includeInternal ? "" : "AND visibility='PUBLIC'")} ORDER BY created_at DESC", id);
        List<Dictionary<string, object?>> transfers = includeInternal
            ? db.All("SELECT * FROM grievance_transfers WHERE grievance_id=? ORDER BY transferred_at", id)
            : [];
        List<Dictionary<string, object?>> transferRequests = includeInternal ? db.All(
            """
            SELECT tr.*,requester.full_name AS requested_by_name,approver.full_name AS approver_name,
                   approver_designation.name AS approver_designation_name,decider.full_name AS decided_by_name,
                   assignee.full_name AS selected_assignee_name,j.name AS requested_to_jurisdiction_name,c.name AS requested_to_category_name,d.name AS requested_target_designation_name
            FROM grievance_transfer_requests tr JOIN users requester ON requester.id=tr.requested_by JOIN users approver ON approver.id=tr.approver_id
            JOIN designations approver_designation ON approver_designation.id=approver.designation_id
            LEFT JOIN users decider ON decider.id=tr.decided_by LEFT JOIN users assignee ON assignee.id=tr.selected_assignee_id
            JOIN jurisdiction_units j ON j.id=tr.requested_to_jurisdiction_id JOIN categories c ON c.id=tr.requested_to_category_id
            LEFT JOIN designations d ON d.id=tr.requested_target_designation_id WHERE tr.grievance_id=? ORDER BY tr.requested_at
            """, id) : [];
        List<Dictionary<string, object?>> escalations = includeInternal
            ? db.All("SELECT * FROM grievance_escalations WHERE grievance_id=? ORDER BY escalated_at", id)
            : [];
        if (!includeInternal)
        {
            var upcomingHearings = db.All(
                """
                SELECT h.id,lc.case_number AS caseNumber,h.title,h.scheduled_at AS scheduledAt,h.duration_minutes AS durationMinutes,
                       h.mode,h.venue,h.meeting_link AS meetingLink,h.status
                FROM case_hearings h
                JOIN legal_cases lc ON lc.id=h.legal_case_id
                WHERE lc.grievance_id=? AND h.status IN ('SCHEDULED','ADJOURNED')
                ORDER BY h.scheduled_at
                """, id);
            var finalOrders = db.All(
                """
                SELECT o.id,lc.case_number AS caseNumber,o.order_number AS orderNumber,o.order_type AS orderType,
                       o.order_date AS orderDate,o.title,o.summary
                FROM case_orders o
                JOIN legal_cases lc ON lc.id=o.legal_case_id
                WHERE lc.grievance_id=?
                ORDER BY o.order_date DESC,o.created_at DESC
                """, id);
            var assigneeId = Convert.ToString(row["current_assignee_id"], CultureInfo.InvariantCulture);
            var hideOffice = assigneeId is not null && IsProtectedUser(assigneeId);
            object? assignedOffice = hideOffice || row["designation_name"] is null
                ? new { jurisdictionName = row["jurisdiction_name"] }
                : new { jurisdictionName = row["jurisdiction_name"], designationName = row["designation_name"] };
            var publicRow = new Dictionary<string, object?>
            {
                ["id"] = row["id"],
                ["reference_no"] = row["reference_no"],
                ["referenceNo"] = row["reference_no"],
                ["title"] = row["title"],
                ["description"] = row["description"],
                ["incident_date"] = row["incident_date"],
                ["incidentDate"] = row["incident_date"],
                ["location"] = row["location"],
                ["status"] = row["status"],
                ["jurisdiction_name"] = row["jurisdiction_name"],
                ["category_name"] = row["category_name"],
                ["priority_name"] = row["priority_name"],
                ["assignedOffice"] = assignedOffice,
                ["sla_due_at"] = row["sla_due_at"],
                ["resolved_at"] = row["resolved_at"],
                ["closed_at"] = row["closed_at"],
                ["reopened_at"] = row["reopened_at"],
                ["citizenUpdateAckAt"] = row["citizen_update_ack_at"],
                ["created_at"] = row["created_at"],
                ["updated_at"] = row["updated_at"],
                ["history"] = history,
                ["remarks"] = remarks,
                ["documents"] = documents,
                ["upcomingHearings"] = upcomingHearings,
                ["finalOrders"] = finalOrders,
                ["transfers"] = transfers,
                ["escalations"] = escalations
            };
            return publicRow;
        }
        var result = new Dictionary<string, object?>(row, StringComparer.Ordinal);
        var ack = result.Remove("citizen_update_ack_at", out var ackValue) ? ackValue : null;
        result["citizenUpdateAckAt"] = ack;
        result["hasUnreadCitizenUpdate"] = ack is null;
        result["history"] = history; result["remarks"] = remarks; result["documents"] = documents; result["transfers"] = transfers;
        result["transferRequests"] = transferRequests; result["pendingTransferRequest"] = transferRequests.FirstOrDefault(x => Convert.ToString(x["status"], CultureInfo.InvariantCulture) == "PENDING"); result["escalations"] = escalations;
        if (viewerInternalUserId is not null && !IsProtectedUser(viewerInternalUserId) && result["current_assignee_id"] is string assignee && IsProtectedUser(assignee))
        {
            result["current_assignee_id"] = null; result["assignee_name"] = null;
        }
        return result;
    }

    public void AddHistory(string grievanceId, string eventType, Dictionary<string, object?> data)
        => db.Transaction((connection, transaction) => AddHistory(connection, transaction, grievanceId, eventType, data));

    public void AddHistory(System.Data.Common.DbConnection connection, System.Data.Common.DbTransaction transaction, string grievanceId, string eventType, Dictionary<string, object?> data)
    {
        object? V(string key) => data.TryGetValue(key, out var value) ? value : null;
        db.Execute(connection, transaction,
            "INSERT INTO grievance_history (id,grievance_id,event_type,previous_status,new_status,previous_assignee_id,new_assignee_id,previous_jurisdiction_id,new_jurisdiction_id,previous_category_id,new_category_id,internal_message,public_message,is_public_visible,actor_internal_user_id,actor_public_user_id,metadata_json) VALUES (?,?,?,?,?,?,?,?,?,?,?,?,?,?,?,?,?)",
            Ids.New("HIST"), grievanceId, eventType, V("previousStatus"), V("newStatus"), V("previousAssigneeId"), V("newAssigneeId"), V("previousJurisdictionId"), V("newJurisdictionId"), V("previousCategoryId"), V("newCategoryId"), V("internalMessage"), V("publicMessage"), V("isPublicVisible") is true or 1 ? 1 : 0, V("actorInternalUserId"), V("actorPublicUserId"), V("metadata") is null ? null : JsonSerializer.Serialize(V("metadata")));
    }

    public bool IsProtectedUser(string userId)
        => db.One("SELECT 1 FROM user_roles ur JOIN roles r ON r.id=ur.role_id WHERE ur.user_id=? AND r.is_protected=1 LIMIT 1", userId) is not null;

    public (string? AssigneeId, string? DesignationId, int? SlaOverrideHours, string? RuleId) ResolveTransferRoute(
        string organizationId, string jurisdictionId, string categoryId, string priorityId)
        => ResolveRoute(organizationId, jurisdictionId, categoryId, priorityId);

    private (string? AssigneeId, string? DesignationId, int? SlaOverrideHours, string? RuleId) ResolveRoute(string organizationId, string jurisdictionId, string categoryId, string priorityId)
    {
        var rule = db.One(
            """
            WITH RECURSIVE jurisdiction_path(id,depth) AS (
              SELECT id,0 FROM jurisdiction_units WHERE id=? UNION ALL SELECT j.parent_id,jp.depth+1 FROM jurisdiction_units j JOIN jurisdiction_path jp ON j.id=jp.id WHERE j.parent_id IS NOT NULL
            ), category_path(id,depth) AS (
              SELECT id,0 FROM categories WHERE id=? UNION ALL SELECT c.parent_id,cp.depth+1 FROM categories c JOIN category_path cp ON c.id=cp.id WHERE c.parent_id IS NOT NULL
            )
            SELECT rr.*,COALESCE(jp.depth,999) AS jurisdiction_depth,COALESCE(cp.depth,999) AS category_depth FROM routing_rules rr
            LEFT JOIN jurisdiction_path jp ON jp.id=rr.jurisdiction_id LEFT JOIN category_path cp ON cp.id=rr.category_id
            WHERE rr.organization_id=? AND rr.is_active=1 AND (rr.jurisdiction_id IS NULL OR jp.id IS NOT NULL)
              AND (rr.category_id IS NULL OR cp.id IS NOT NULL) AND (rr.priority_id IS NULL OR rr.priority_id=?)
            ORDER BY ((rr.jurisdiction_id IS NOT NULL)+(rr.category_id IS NOT NULL)+(rr.priority_id IS NOT NULL)) DESC,
                     jurisdiction_depth ASC,category_depth ASC,rr.weight DESC LIMIT 1
            """, jurisdictionId, categoryId, organizationId, priorityId);
        if (rule is null) return (null, null, null, null);
        var assignee = InvariantConvert.String(rule["target_user_id"]);
        if (assignee is not null && IsProtectedUser(assignee)) assignee = null;
        if (assignee is null && rule["target_role_id"] is not null)
            assignee = InvariantConvert.String(db.Scalar(
                """
                WITH RECURSIVE scope(id,parent_id,depth) AS (SELECT id,parent_id,0 FROM jurisdiction_units WHERE id=? UNION ALL SELECT j.id,j.parent_id,s.depth+1 FROM jurisdiction_units j JOIN scope s ON j.id=s.parent_id)
                SELECT u.id FROM users u JOIN user_roles ur ON ur.user_id=u.id JOIN scope s ON s.id=u.jurisdiction_id
                LEFT JOIN grievances g ON g.current_assignee_id=u.id AND g.status NOT IN ('CLOSED','REJECTED')
                WHERE ur.role_id=? AND u.organization_id=? AND u.is_active=1 AND NOT EXISTS (SELECT 1 FROM user_roles x JOIN roles r ON r.id=x.role_id WHERE x.user_id=u.id AND r.is_protected=1)
                GROUP BY u.id ORDER BY MIN(s.depth),COUNT(g.id),u.full_name LIMIT 1
                """, jurisdictionId, rule["target_role_id"], organizationId));
        if (assignee is null && rule["target_designation_id"] is not null)
            assignee = InvariantConvert.String(db.Scalar(
                """
                WITH RECURSIVE scope(id,parent_id,depth) AS (SELECT id,parent_id,0 FROM jurisdiction_units WHERE id=? UNION ALL SELECT j.id,j.parent_id,s.depth+1 FROM jurisdiction_units j JOIN scope s ON j.id=s.parent_id)
                SELECT u.id FROM users u JOIN scope s ON s.id=u.jurisdiction_id LEFT JOIN grievances g ON g.current_assignee_id=u.id AND g.status NOT IN ('CLOSED','REJECTED')
                WHERE u.designation_id=? AND u.organization_id=? AND u.is_active=1 AND NOT EXISTS (SELECT 1 FROM user_roles x JOIN roles r ON r.id=x.role_id WHERE x.user_id=u.id AND r.is_protected=1)
                GROUP BY u.id ORDER BY MIN(s.depth),COUNT(g.id),u.full_name LIMIT 1
                """, jurisdictionId, rule["target_designation_id"], organizationId));
        return (assignee, InvariantConvert.String(rule["target_designation_id"]), rule["sla_override_hours"] is null ? null : Convert.ToInt32(rule["sla_override_hours"], CultureInfo.InvariantCulture), InvariantConvert.String(rule["id"]));
    }
}
