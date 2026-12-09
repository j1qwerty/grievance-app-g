using System.Globalization;
using Grievance.Application.Notifications;
using Grievance.Domain.Security;

namespace Grievance.Application.Services;

public sealed record ComplianceObligationInput(
    string LegalCaseId,
    string SourceType,
    string? SourceReference,
    string Title,
    string Description,
    string DueDate,
    string Priority,
    string ObligatedPartyName,
    string? ObligatedPartyReference,
    string? ResponsibleAuthority);

public sealed record ComplianceAtrInput(string ComplianceResult, string ReportText, string? SupportingDocumentId);

public sealed class ComplianceManagementService(
    IDb db,
    LegalCaseService legalCases,
    CaseService grievances,
    INotificationService notifications)
{
    private static readonly (string Key, int DefaultValue, string Description, int Min, int Max)[] RuleDefinitions =
    [
        ("DUE_SOON_DAYS", 3, "Days ahead for due-soon reminders.", 0, 60),
        ("ESCALATE_AFTER_DAYS", 7, "Overdue days before automatic escalation.", 1, 365),
        ("CONTEMPT_CANDIDATE_DAYS", 30, "Overdue days before flagging a potential contempt candidate for authorized review.", 1, 365),
        ("REPEAT_DEFAULTER_THRESHOLD", 2, "Prior recorded defaults needed for a repeat-defaulter indicator.", 1, 100),
        ("REMINDERS_ENABLED", 1, "Enable scheduled reminders (1=yes, 0=no).", 0, 1),
        ("AUTO_ESCALATION_ENABLED", 1, "Enable automated escalation (1=yes, 0=no).", 0, 1)
    ];

    public object Dashboard(Actor actor)
    {
        var scope = GetScope(actor);
        var sql = scope.Sql;
        var values = scope.Values;
        var total = Count("SELECT COUNT(*) FROM compliance_obligations o WHERE " + sql, values);
        var active = Count("SELECT COUNT(*) FROM compliance_obligations o WHERE " + sql + " AND o.status IN ('OPEN','IN_PROGRESS','PARTIALLY_COMPLIED')", values);
        var overdue = Count("SELECT COUNT(*) FROM compliance_obligations o WHERE " + sql + " AND julianday(o.due_date)<julianday('now') AND o.status NOT IN ('COMPLIED','CLOSED','CANCELLED')", values);
        var dueSoon = Count("SELECT COUNT(*) FROM compliance_obligations o WHERE " + sql + " AND julianday(o.due_date)>=julianday('now') AND julianday(o.due_date)<=julianday('now','+' || COALESCE((SELECT int_value FROM compliance_rules r WHERE r.organization_id=o.organization_id AND r.rule_key='DUE_SOON_DAYS'),3) || ' days') AND o.status NOT IN ('COMPLIED','CLOSED','CANCELLED')", values);
        var escalated = Count("SELECT COUNT(*) FROM compliance_obligations o WHERE " + sql + " AND o.status='ESCALATED'", values);
        var repeatDefaulters = Count("SELECT COUNT(*) FROM compliance_obligations o WHERE " + sql + " AND o.is_repeat_defaulter=1 AND o.status NOT IN ('CLOSED','CANCELLED')", values);
        var critical = Count("SELECT COUNT(*) FROM compliance_obligations o WHERE " + sql + " AND (o.is_critical=1 OR o.priority='CRITICAL') AND o.status NOT IN ('COMPLIED','CLOSED','CANCELLED')", values);
        var contempt = Count("SELECT COUNT(*) FROM compliance_obligations o WHERE " + sql + " AND o.contempt_candidate=1 AND o.contempt_review_status IN ('FLAGGED','UNDER_REVIEW')", values);
        var risks = db.All(
            "SELECT o.id,o.compliance_number AS complianceNumber,o.title,o.status,o.priority,o.due_date AS dueDate,o.obligated_party_name AS obligatedPartyName,o.is_repeat_defaulter AS isRepeatDefaulter,o.is_critical AS isCritical,o.contempt_candidate AS contemptCandidate,lc.case_number AS caseNumber,j.name AS jurisdictionName FROM compliance_obligations o JOIN legal_cases lc ON lc.id=o.legal_case_id JOIN jurisdiction_units j ON j.id=o.jurisdiction_id WHERE " +
            sql + " AND o.status NOT IN ('COMPLIED','CLOSED','CANCELLED') ORDER BY CASE WHEN o.priority='CRITICAL' OR o.is_critical=1 THEN 0 WHEN o.priority='HIGH' THEN 1 ELSE 2 END,CASE WHEN julianday(o.due_date)<julianday('now') THEN 0 ELSE 1 END,julianday(o.due_date) LIMIT 12",
            values);
        var byStatus = db.All("SELECT o.status AS name,COUNT(*) AS value FROM compliance_obligations o WHERE " + sql + " GROUP BY o.status ORDER BY value DESC", values);
        var byPriority = db.All("SELECT o.priority AS name,COUNT(*) AS value FROM compliance_obligations o WHERE " + sql + " AND o.status NOT IN ('CLOSED','CANCELLED') GROUP BY o.priority ORDER BY value DESC", values);
        return new { summary = new { total, active, dueSoon, overdue, escalated, repeatDefaulters, critical, contemptCandidates = contempt }, risks, byStatus, byPriority };
    }

    public object ListObligations(Actor actor, IReadOnlyDictionary<string, string> query)
    {
        var scope = GetScope(actor);
        var where = new List<string> { scope.Sql };
        var values = new List<object?>(scope.Values);
        var status = Get(query, "status");
        var priority = Get(query, "priority");
        var search = Get(query, "search");
        if (!string.IsNullOrWhiteSpace(status)) { where.Add("o.status=?"); values.Add(status); }
        if (!string.IsNullOrWhiteSpace(priority)) { ValidatePriority(priority); where.Add("o.priority=?"); values.Add(priority); }
        if (bool.TryParse(Get(query, "overdue"), out var isOverdue) && isOverdue)
            where.Add("julianday(o.due_date)<julianday('now') AND o.status NOT IN ('COMPLIED','CLOSED','CANCELLED')");
        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = "%" + search.Trim() + "%";
            where.Add("(o.compliance_number LIKE ? OR o.title LIKE ? OR o.obligated_party_name LIKE ? OR lc.case_number LIKE ? OR o.source_reference LIKE ?)");
            values.AddRange([term, term, term, term, term]);
        }
        var page = Math.Max(1, Int(query, "page", 1));
        var pageSize = Math.Clamp(Int(query, "pageSize", 25), 1, 100);
        var clause = string.Join(" AND ", where);
        var total = Count("SELECT COUNT(*) FROM compliance_obligations o JOIN legal_cases lc ON lc.id=o.legal_case_id WHERE " + clause, values);
        var items = db.All(
            "SELECT o.id,o.compliance_number AS complianceNumber,o.legal_case_id AS legalCaseId,lc.case_number AS caseNumber,lc.title AS caseTitle,o.jurisdiction_id AS jurisdictionId,j.name AS jurisdictionName,o.source_type AS sourceType,o.source_reference AS sourceReference,o.title,o.description,o.responsible_authority AS responsibleAuthority,o.obligated_party_name AS obligatedPartyName,o.obligated_party_reference AS obligatedPartyReference,o.due_date AS dueDate,o.priority,o.status,o.escalation_level AS escalationLevel,o.repeat_defaulter_count AS repeatDefaulterCount,o.is_repeat_defaulter AS isRepeatDefaulter,o.is_critical AS isCritical,o.contempt_candidate AS contemptCandidate,o.contempt_review_status AS contemptReviewStatus,o.created_at AS createdAt,o.updated_at AS updatedAt FROM compliance_obligations o JOIN legal_cases lc ON lc.id=o.legal_case_id JOIN jurisdiction_units j ON j.id=o.jurisdiction_id WHERE " +
            clause + " ORDER BY CASE WHEN o.status IN ('CLOSED','CANCELLED','COMPLIED') THEN 1 ELSE 0 END,CASE WHEN o.priority='CRITICAL' OR o.is_critical=1 THEN 0 WHEN o.priority='HIGH' THEN 1 ELSE 2 END,julianday(o.due_date),o.updated_at DESC LIMIT ? OFFSET ?",
            values.Concat(new object?[] { pageSize, (page - 1) * pageSize }).ToArray());
        return new { items, pagination = new { page, pageSize, total, totalPages = Math.Max(1, (int)Math.Ceiling(total / (double)pageSize)) } };
    }

    public object Detail(Actor actor, string id)
    {
        _ = AssertObligationAccess(actor, id);
        return DetailWithoutScope(id);
    }

    public object Create(Actor actor, ComplianceObligationInput input)
    {
        Require(actor, "COMPLIANCE_CREATE");
        ValidateEnum(input.SourceType, ["COURT_ORDER", "COMMISSION_ORDER", "NOTICE", "DIRECTION", "OTHER"], "sourceType");
        ValidatePriority(input.Priority);
        ValidateText(input.Title, 3, 500, "title");
        ValidateText(input.Description, 5, 20000, "description");
        ValidateText(input.ObligatedPartyName, 2, 500, "obligatedPartyName");
        ValidateDateRequired(input.DueDate);
        var caseRow = legalCases.AssertAccess(actor, input.LegalCaseId);
        if (Text(caseRow, "organization_id") != actor.OrganizationId) throw AppException.NotFound("Legal case not found.");
        var jurisdictionId = Text(caseRow, "jurisdiction_id");
        if (!actor.Has("COMPLIANCE_VIEW_STATE") && (actor.JurisdictionId is null || !grievances.JurisdictionContains(actor.JurisdictionId, jurisdictionId)))
            throw AppException.Forbidden("The legal case is outside your compliance jurisdiction.");
        var id = Ids.New("CMP");
        var number = "CMP-" + DateTimeOffset.UtcNow.ToString("yyyyMMdd", CultureInfo.InvariantCulture) + "-" + id[^6..].ToUpperInvariant();
        var partyKey = NormalizePartyKey(input.ObligatedPartyReference ?? input.ObligatedPartyName);
        db.Transaction((connection, transaction) =>
        {
            db.Execute(connection, transaction,
                "INSERT INTO compliance_obligations (id,compliance_number,organization_id,jurisdiction_id,legal_case_id,source_type,source_reference,title,description,responsible_authority,obligated_party_name,obligated_party_reference,obligated_party_key,due_date,priority,status,is_critical,created_by_internal_user_id) VALUES (?,?,?,?,?,?,?,?,?,?,?,?,?,?,?,'OPEN',?,?)",
                id, number, actor.OrganizationId, jurisdictionId, Text(caseRow, "id"), input.SourceType, Optional(input.SourceReference), input.Title.Trim(), input.Description.Trim(), Optional(input.ResponsibleAuthority), input.ObligatedPartyName.Trim(), Optional(input.ObligatedPartyReference), partyKey, NormalizeDate(input.DueDate), input.Priority, input.Priority == "CRITICAL" ? 1 : 0, actor.Sub);
            AddEvent(connection, transaction, id, "OBLIGATION_CREATED", "Compliance obligation created.", actor.Sub);
        });
        return Detail(actor, id);
    }

    public object UpdateObligation(Actor actor, string id, string? title, string? description, string? dueDate, string? priority, string? responsibleAuthority)
    {
        Require(actor, "COMPLIANCE_MANAGE");
        _ = AssertObligationAccess(actor, id);
        if (title is not null) ValidateText(title, 3, 500, "title");
        if (description is not null) ValidateText(description, 5, 20000, "description");
        if (dueDate is not null) ValidateDateRequired(dueDate);
        if (priority is not null) ValidatePriority(priority);
        db.Execute("UPDATE compliance_obligations SET title=COALESCE(?,title),description=COALESCE(?,description),due_date=COALESCE(?,due_date),priority=COALESCE(?,priority),is_critical=CASE WHEN ?='CRITICAL' THEN 1 ELSE is_critical END,responsible_authority=COALESCE(?,responsible_authority),updated_at=CURRENT_TIMESTAMP WHERE id=?",
            Optional(title), Optional(description), dueDate is null ? null : NormalizeDate(dueDate), priority, priority, Optional(responsibleAuthority), id);
        AddEvent(id, "OBLIGATION_UPDATED", "Compliance obligation details updated.", actor.Sub);
        return Detail(actor, id);
    }

    public object ListAtrs(Actor actor, string id)
    {
        _ = AssertObligationAccess(actor, id);
        return ListAtrsForObligation(id);
    }

    public object SubmitAtr(Actor actor, string obligationId, ComplianceAtrInput input)
    {
        Require(actor, "COMPLIANCE_ATR_SUBMIT");
        var obligation = AssertObligationAccess(actor, obligationId);
        ValidateEnum(input.ComplianceResult, ["COMPLIED", "PARTIAL", "NOT_COMPLIED"], "complianceResult");
        ValidateText(input.ReportText, 10, 30000, "reportText");
        if (IsTerminal(Text(obligation, "status"))) throw AppException.Conflict("A completed or closed obligation cannot accept a new ATR.");
        var documentId = Optional(input.SupportingDocumentId);
        if (documentId is not null && db.One("SELECT id FROM legal_documents WHERE id=? AND legal_case_id=? AND organization_id=?", documentId, obligation["legal_case_id"], actor.OrganizationId) is null)
            throw AppException.NotFound("Supporting document not found for this legal case.");
        var id = Ids.New("ATR");
        var number = "ATR-" + DateTimeOffset.UtcNow.ToString("yyyyMMdd", CultureInfo.InvariantCulture) + "-" + id[^6..].ToUpperInvariant();
        db.Transaction((connection, transaction) =>
        {
            db.Execute(connection, transaction,
                "INSERT INTO compliance_action_taken_reports (id,obligation_id,report_number,report_text,compliance_result,status,supporting_document_id,submitted_by_internal_user_id) VALUES (?,?,?,?,?,'SUBMITTED',?,?)",
                id, obligationId, number, input.ReportText.Trim(), input.ComplianceResult, documentId, actor.Sub);
            AddEvent(connection, transaction, obligationId, "ATR_SUBMITTED", "Action Taken Report submitted: " + number + " (" + input.ComplianceResult + ").", actor.Sub);
            db.Execute(connection, transaction, "UPDATE compliance_obligations SET status=CASE WHEN status IN ('OPEN','IN_PROGRESS') THEN 'IN_PROGRESS' ELSE status END,updated_at=CURRENT_TIMESTAMP WHERE id=?", obligationId);
        });
        return DetailWithoutScope(obligationId);
    }

    public object ReviewAtr(Actor actor, string atrId, string status, string? reviewerNote)
    {
        Require(actor, "COMPLIANCE_ATR_REVIEW");
        ValidateEnum(status, ["ACCEPTED", "REJECTED", "NEEDS_MORE_INFO"], "status");
        var atr = db.One("SELECT * FROM compliance_action_taken_reports WHERE id=?", atrId) ?? throw AppException.NotFound("Action Taken Report not found.");
        var obligation = AssertObligationAccess(actor, Text(atr, "obligation_id"));
        var oldStatus = Text(atr, "status");
        var result = Text(atr, "compliance_result");
        if ((oldStatus is "ACCEPTED" or "REJECTED") && status != oldStatus)
            throw AppException.Conflict("A reviewed Action Taken Report cannot be reviewed again.");
        db.Transaction((connection, transaction) =>
        {
            db.Execute(connection, transaction, "UPDATE compliance_action_taken_reports SET status=?,reviewed_by_internal_user_id=?,reviewed_at=CURRENT_TIMESTAMP,reviewer_note=?,updated_at=CURRENT_TIMESTAMP WHERE id=?",
                status, actor.Sub, Optional(reviewerNote), atrId);
            var obligationId = Text(obligation, "id");
            if (status == "ACCEPTED" && result == "COMPLIED")
                db.Execute(connection, transaction, "UPDATE compliance_obligations SET status='COMPLIED',closed_at=CURRENT_TIMESTAMP,updated_at=CURRENT_TIMESTAMP WHERE id=?", obligationId);
            else if (status == "ACCEPTED" && result == "PARTIAL")
                db.Execute(connection, transaction, "UPDATE compliance_obligations SET status='PARTIALLY_COMPLIED',closed_at=NULL,updated_at=CURRENT_TIMESTAMP WHERE id=?", obligationId);
            else if (status is "REJECTED" or "NEEDS_MORE_INFO")
                db.Execute(connection, transaction, "UPDATE compliance_obligations SET status=CASE WHEN status IN ('COMPLIED','CLOSED','CANCELLED') THEN status WHEN julianday(due_date)<julianday('now') THEN 'OVERDUE' ELSE 'IN_PROGRESS' END,closed_at=NULL,updated_at=CURRENT_TIMESTAMP WHERE id=?", obligationId);
            AddEvent(connection, transaction, obligationId, "ATR_REVIEWED", "Action Taken Report " + Text(atr, "report_number") + " reviewed: " + status + ".", actor.Sub);
        });
        return DetailWithoutScope(Text(obligation, "id"));
    }

    public object Escalate(Actor actor, string id, string reason)
    {
        Require(actor, "COMPLIANCE_ESCALATE");
        ValidateText(reason, 3, 5000, "reason");
        var obligation = AssertObligationAccess(actor, id);
        if (IsTerminal(Text(obligation, "status"))) throw AppException.Conflict("A completed or closed obligation cannot be escalated.");
        db.Transaction((connection, transaction) =>
        {
            db.Execute(connection, transaction, "UPDATE compliance_obligations SET status='ESCALATED',escalation_level=escalation_level+1,priority=CASE WHEN priority='NORMAL' THEN 'HIGH' ELSE priority END,updated_at=CURRENT_TIMESTAMP WHERE id=?", id);
            AddEvent(connection, transaction, id, "OBLIGATION_ESCALATED", reason.Trim(), actor.Sub);
        });
        NotifyRecipients(id, "COMPLIANCE_ESCALATED", "Compliance obligation escalated", reason.Trim());
        return DetailWithoutScope(id);
    }

    public object ReviewContempt(Actor actor, string id, string status, string reason)
    {
        Require(actor, "COMPLIANCE_CONTEMPT_REVIEW");
        ValidateEnum(status, ["UNDER_REVIEW", "CONFIRMED", "DISMISSED"], "status");
        ValidateText(reason, 3, 5000, "reason");
        var obligation = AssertObligationAccess(actor, id);
        if (Convert.ToInt32(obligation["contempt_candidate"] ?? 0, CultureInfo.InvariantCulture) != 1)
            throw AppException.Conflict("This obligation has not been flagged as a contempt candidate.");
        var current = Text(obligation, "contempt_review_status");
        if (current is "CONFIRMED" or "DISMISSED") throw AppException.Conflict("The contempt review has already been finalized.");
        db.Execute("UPDATE compliance_obligations SET contempt_review_status=?,contempt_reason=?,updated_at=CURRENT_TIMESTAMP WHERE id=?", status, reason.Trim(), id);
        AddEvent(id, "CONTEMPT_REVIEW_" + status, "Authorized user recorded contempt review: " + status + ". " + reason.Trim(), actor.Sub);
        return DetailWithoutScope(id);
    }

    public object Close(Actor actor, string id, string note)
    {
        Require(actor, "COMPLIANCE_MANAGE");
        ValidateText(note, 3, 5000, "note");
        var obligation = AssertObligationAccess(actor, id);
        if (IsTerminal(Text(obligation, "status"))) throw AppException.Conflict("This obligation is already completed, closed or cancelled.");
        db.Execute("UPDATE compliance_obligations SET status='CLOSED',closed_at=CURRENT_TIMESTAMP,closure_note=?,updated_at=CURRENT_TIMESTAMP WHERE id=?", note.Trim(), id);
        AddEvent(id, "OBLIGATION_CLOSED", note.Trim(), actor.Sub);
        return DetailWithoutScope(id);
    }

    public object ReportSummary(Actor actor)
    {
        var scope = GetScope(actor);
        var jurisdiction = db.All(
            "SELECT j.id AS jurisdictionId,j.name AS jurisdictionName,COUNT(*) AS total,SUM(CASE WHEN o.status NOT IN ('COMPLIED','CLOSED','CANCELLED') AND julianday(o.due_date)<julianday('now') THEN 1 ELSE 0 END) AS overdue,SUM(CASE WHEN o.priority='CRITICAL' OR o.is_critical=1 THEN 1 ELSE 0 END) AS critical,SUM(CASE WHEN o.contempt_candidate=1 AND o.contempt_review_status IN ('FLAGGED','UNDER_REVIEW') THEN 1 ELSE 0 END) AS contemptCandidates FROM compliance_obligations o JOIN jurisdiction_units j ON j.id=o.jurisdiction_id WHERE " + scope.Sql + " GROUP BY j.id,j.name ORDER BY overdue DESC,total DESC",
            scope.Values);
        return new { generatedAt = DateTimeOffset.UtcNow, jurisdictionSummary = jurisdiction, dashboard = Dashboard(actor) };
    }

    public object GetRules(Actor actor)
    {
        RequireRuleAccess(actor);
        var items = RuleDefinitions.Select(rule =>
        {
            var row = db.One("SELECT int_value,updated_at FROM compliance_rules WHERE organization_id=? AND rule_key=?", actor.OrganizationId, rule.Key);
            return new { key = rule.Key, value = row is null ? rule.DefaultValue : Convert.ToInt32(row["int_value"], CultureInfo.InvariantCulture), description = rule.Description, min = rule.Min, max = rule.Max, updatedAt = row is null ? null : Convert.ToString(row["updated_at"], CultureInfo.InvariantCulture) };
        }).ToArray();
        return new { items };
    }

    public object UpdateRule(Actor actor, string key, int value)
    {
        Require(actor, "COMPLIANCE_RULE_MANAGE");
        var definition = RuleDefinitions.FirstOrDefault(x => x.Key == key);
        if (string.IsNullOrEmpty(definition.Key)) throw AppException.NotFound("Compliance rule not found.");
        if (value < definition.Min || value > definition.Max)
            throw AppException.Validation(new { value = new[] { "Value must be between " + definition.Min + " and " + definition.Max + "." } });
        db.Execute("INSERT INTO compliance_rules (id,organization_id,rule_key,int_value,updated_by_internal_user_id) VALUES (?,?,?,?,?) ON CONFLICT(organization_id,rule_key) DO UPDATE SET int_value=excluded.int_value,updated_by_internal_user_id=excluded.updated_by_internal_user_id,updated_at=CURRENT_TIMESTAMP",
            Ids.New("CRL"), actor.OrganizationId, key, value, actor.Sub);
        return GetRules(actor);
    }

    public object ProcessScheduledWork(string? organizationId = null)
    {
        var obligations = organizationId is null
            ? db.All("SELECT * FROM compliance_obligations WHERE status NOT IN ('COMPLIED','CLOSED','CANCELLED') ORDER BY due_date")
            : db.All("SELECT * FROM compliance_obligations WHERE organization_id=? AND status NOT IN ('COMPLIED','CLOSED','CANCELLED') ORDER BY due_date", organizationId);
        var processed = 0; var newlyOverdue = 0; var newlyEscalated = 0; var flaggedContempt = 0; var repeatDefaulters = 0; var remindersQueued = 0;
        var now = DateTimeOffset.UtcNow;
        foreach (var obligation in obligations)
        {
            var id = Text(obligation, "id");
            var orgId = Text(obligation, "organization_id");
            var dueDate = DateTimeOffset.TryParse(Text(obligation, "due_date"), CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind, out var due) ? due : (DateTimeOffset?)null;
            var daysOverdue = dueDate.HasValue && dueDate.Value < now ? (int)Math.Floor((now - dueDate.Value).TotalDays) : -1;
            var escalationDays = RuleValue(orgId, "ESCALATE_AFTER_DAYS");
            var contemptDays = RuleValue(orgId, "CONTEMPT_CANDIDATE_DAYS");
            var repeatThreshold = RuleValue(orgId, "REPEAT_DEFAULTER_THRESHOLD");
            var reminderEnabled = RuleValue(orgId, "REMINDERS_ENABLED") == 1;
            var autoEscalationEnabled = RuleValue(orgId, "AUTO_ESCALATION_ENABLED") == 1;
            var partyKey = Text(obligation, "obligated_party_key");
            var priorFailures = (int)db.Long(
                "SELECT COUNT(*) FROM compliance_obligations old WHERE old.organization_id=? AND old.obligated_party_key=? AND old.id<>? AND (old.status IN ('OVERDUE','ESCALATED') OR EXISTS (SELECT 1 FROM compliance_action_taken_reports a WHERE a.obligation_id=old.id AND a.status='REJECTED' AND a.compliance_result='NOT_COMPLIED'))",
                orgId, partyKey, id);
            var isRepeat = priorFailures >= repeatThreshold;
            var isCritical = Text(obligation, "priority") == "CRITICAL" || daysOverdue >= contemptDays;
            var wasOverdue = Text(obligation, "status") is "OVERDUE" or "ESCALATED";
            var wasEscalated = Text(obligation, "status") == "ESCALATED";
            var candidate = daysOverdue >= contemptDays || isRepeat;
            var currentContemptStatus = Text(obligation, "contempt_review_status");
            var canFlag = candidate && currentContemptStatus is not ("CONFIRMED" or "DISMISSED");
            var newStatus = Text(obligation, "status");
            if (daysOverdue >= 0 && !wasOverdue) newStatus = "OVERDUE";
            var doEscalate = daysOverdue >= escalationDays && autoEscalationEnabled && newStatus != "ESCALATED";
            if (doEscalate) newStatus = "ESCALATED";
            var priorRepeat = Convert.ToInt32(obligation["is_repeat_defaulter"] ?? 0, CultureInfo.InvariantCulture) == 1;
            var priorCandidate = Convert.ToInt32(obligation["contempt_candidate"] ?? 0, CultureInfo.InvariantCulture) == 1;
            var priorCritical = Convert.ToInt32(obligation["is_critical"] ?? 0, CultureInfo.InvariantCulture) == 1;
            var priorPriority = Text(obligation, "priority");
            var newPriority = isCritical ? "CRITICAL" : isRepeat && priorPriority == "NORMAL" ? "HIGH" : priorPriority;
            var newContemptStatus = canFlag && currentContemptStatus == "NOT_FLAGGED" ? "FLAGGED" : currentContemptStatus;
            var anyChange = newStatus != Text(obligation, "status") || isRepeat != priorRepeat || priorFailures != Convert.ToInt32(obligation["repeat_defaulter_count"] ?? 0, CultureInfo.InvariantCulture) || isCritical != priorCritical || (candidate && !priorCandidate) || newContemptStatus != currentContemptStatus || newPriority != priorPriority || doEscalate;
            if (anyChange)
            {
                db.Transaction((connection, transaction) =>
                {
                    db.Execute(connection, transaction,
                        "UPDATE compliance_obligations SET status=?,escalation_level=escalation_level+?,repeat_defaulter_count=?,is_repeat_defaulter=?,is_critical=?,priority=?,contempt_candidate=CASE WHEN ?=1 THEN 1 ELSE contempt_candidate END,contempt_review_status=?,updated_at=CURRENT_TIMESTAMP WHERE id=?",
                        newStatus, doEscalate ? 1 : 0, priorFailures, isRepeat ? 1 : 0, isCritical ? 1 : 0, newPriority, candidate ? 1 : 0, newContemptStatus, id);
                    if (daysOverdue >= 0 && !wasOverdue) AddEvent(connection, transaction, id, "OBLIGATION_OVERDUE", "The obligation is past its due date.", null);
                    if (doEscalate) AddEvent(connection, transaction, id, "OBLIGATION_AUTO_ESCALATED", "Automatically escalated after " + daysOverdue + " overdue day(s); authorized staff must determine the appropriate legal response.", null);
                    if (canFlag && currentContemptStatus == "NOT_FLAGGED") AddEvent(connection, transaction, id, "CONTEMPT_CANDIDATE_FLAGGED", "Potential contempt candidate flagged for authorized review; this is not a legal finding.", null);
                    if (isRepeat && !priorRepeat) AddEvent(connection, transaction, id, "REPEAT_DEFAULTER_FLAGGED", "Repeat-defaulter indicator applied based on prior recorded defaults.", null);
                });
            }
            if (daysOverdue >= 0 && !wasOverdue) newlyOverdue++;
            if (doEscalate) newlyEscalated++;
            if (canFlag && currentContemptStatus == "NOT_FLAGGED") flaggedContempt++;
            if (isRepeat && !priorRepeat) repeatDefaulters++;
            if (doEscalate) NotifyRecipients(id, "COMPLIANCE_AUTO_ESCALATED", "Compliance obligation escalated", "A compliance obligation has passed the configured escalation threshold and requires authorized review.");
            if (reminderEnabled && dueDate.HasValue)
            {
                var daysUntilDue = (int)Math.Ceiling((dueDate.Value - now).TotalDays);
                if (daysUntilDue >= 0 && daysUntilDue <= RuleValue(orgId, "DUE_SOON_DAYS"))
                    remindersQueued += QueueReminder(id, "DUE_SOON", now.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture), "Compliance due date approaching", "A compliance obligation is due within the configured reminder window.");
                else if (daysOverdue >= 0)
                    remindersQueued += QueueReminder(id, "OVERDUE", now.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture), "Compliance obligation overdue", "A compliance obligation is overdue and requires attention.");
            }
            processed++;
        }
        return new { processed, newlyOverdue, newlyEscalated, flaggedContempt, repeatDefaulters, remindersQueued, ranAt = now };
    }

    private object DetailWithoutScope(string obligationId)
    {
        var row = db.One("SELECT o.*,lc.case_number AS case_number,lc.title AS case_title,lc.grievance_id AS grievance_id,j.name AS jurisdiction_name FROM compliance_obligations o JOIN legal_cases lc ON lc.id=o.legal_case_id JOIN jurisdiction_units j ON j.id=o.jurisdiction_id WHERE o.id=?", obligationId)
            ?? throw AppException.NotFound("Compliance obligation not found.");
        // The tiebreaker on created_at is e.id rather than SQLite's implicit rowid. rowid does not exist
        // in SQL Server, and Ids.New is twelve random bytes with no time component, so id DESC is not
        // insertion order. created_at is written with sub-second precision, so two events on one
        // obligation share it only in the same tick, and the ordering stays deterministic either way.
        return new { obligation = MapObligation(row), actionTakenReports = ListAtrsForObligation(obligationId), events = db.All("SELECT e.id,e.event_type AS eventType,e.message,e.actor_internal_user_id AS actorId,u.full_name AS actorName,e.created_at AS createdAt FROM compliance_events e LEFT JOIN users u ON u.id=e.actor_internal_user_id WHERE e.obligation_id=? ORDER BY e.created_at DESC,e.id DESC LIMIT 200", obligationId), reminders = db.All("SELECT id,reminder_type AS reminderType,reminder_day AS reminderDay,recipient_count AS recipientCount,queued_at AS queuedAt FROM compliance_reminders WHERE obligation_id=? ORDER BY queued_at DESC LIMIT 100", obligationId) };
    }

    private object[] ListAtrsForObligation(string id)
        => db.All("SELECT a.id,a.report_number AS reportNumber,a.report_text AS reportText,a.compliance_result AS complianceResult,a.status,a.supporting_document_id AS supportingDocumentId,a.submitted_by_internal_user_id AS submittedBy,u.full_name AS submittedByName,a.submitted_at AS submittedAt,a.reviewed_by_internal_user_id AS reviewedBy,ru.full_name AS reviewedByName,a.reviewed_at AS reviewedAt,a.reviewer_note AS reviewerNote,a.created_at AS createdAt,a.updated_at AS updatedAt FROM compliance_action_taken_reports a JOIN users u ON u.id=a.submitted_by_internal_user_id LEFT JOIN users ru ON ru.id=a.reviewed_by_internal_user_id WHERE a.obligation_id=? ORDER BY a.submitted_at DESC", id).Cast<object>().ToArray();

    private Dictionary<string, object?> AssertObligationAccess(Actor actor, string id)
    {
        if (!actor.IsInternal) throw AppException.Forbidden();
        var row = db.One("SELECT o.*,lc.case_number AS case_number,lc.title AS case_title,lc.grievance_id AS grievance_id,j.name AS jurisdiction_name FROM compliance_obligations o JOIN legal_cases lc ON lc.id=o.legal_case_id JOIN jurisdiction_units j ON j.id=o.jurisdiction_id WHERE o.id=? AND o.organization_id=?", id, actor.OrganizationId)
            ?? throw AppException.NotFound("Compliance obligation not found.");
        if (actor.Has("COMPLIANCE_VIEW_STATE")) return row;
        var jurisdictionId = Text(row, "jurisdiction_id");
        if (actor.Has("COMPLIANCE_VIEW_JURISDICTION") && actor.JurisdictionId is not null && grievances.JurisdictionContains(actor.JurisdictionId, jurisdictionId))
            return row;
        if (actor.Has("COMPLIANCE_VIEW_ASSIGNED") && IsAssignedLegalAdviser(actor.Sub, Text(row, "legal_case_id")))
            return row;
        throw AppException.Forbidden("This compliance obligation is outside your permitted scope.");
    }

    private (string Sql, object?[] Values) GetScope(Actor actor)
    {
        if (!actor.IsInternal || string.IsNullOrWhiteSpace(actor.OrganizationId)) throw AppException.Forbidden();
        if (actor.Has("COMPLIANCE_VIEW_STATE")) return ("o.organization_id=?", [actor.OrganizationId]);
        if (actor.Has("COMPLIANCE_VIEW_JURISDICTION") && actor.JurisdictionId is not null)
            return ("o.organization_id=? AND o.jurisdiction_id IN (WITH RECURSIVE descendants(id) AS (SELECT id FROM jurisdiction_units WHERE id=? UNION ALL SELECT j.id FROM jurisdiction_units j JOIN descendants d ON j.parent_id=d.id) SELECT id FROM descendants)", [actor.OrganizationId, actor.JurisdictionId]);
        if (actor.Has("COMPLIANCE_VIEW_ASSIGNED"))
            return ("o.organization_id=? AND EXISTS (SELECT 1 FROM legal_case_adviser_assignments aa JOIN legal_advisers adv ON adv.id=aa.legal_adviser_id WHERE aa.legal_case_id=o.legal_case_id AND aa.status IN ('ACTIVE','COMPLETED','CLOSED') AND adv.user_id=? AND adv.is_active=1)", [actor.OrganizationId, actor.Sub]);
        throw AppException.Forbidden();
    }

    private bool IsAssignedLegalAdviser(string userId, string legalCaseId)
        => db.One("SELECT 1 FROM legal_case_adviser_assignments aa JOIN legal_advisers adv ON adv.id=aa.legal_adviser_id WHERE aa.legal_case_id=? AND aa.status IN ('ACTIVE','COMPLETED','CLOSED') AND adv.user_id=? AND adv.is_active=1 LIMIT 1", legalCaseId, userId) is not null;

    private Dictionary<string, object?> MapObligation(Dictionary<string, object?> row)
    {
        var result = new Dictionary<string, object?>(row, StringComparer.Ordinal);
        var aliases = new Dictionary<string, string>(StringComparer.Ordinal)
        {
            ["complianceNumber"]="compliance_number",["legalCaseId"]="legal_case_id",["caseNumber"]="case_number",["caseTitle"]="case_title",["jurisdictionId"]="jurisdiction_id",["jurisdictionName"]="jurisdiction_name",["sourceType"]="source_type",["sourceReference"]="source_reference",["responsibleAuthority"]="responsible_authority",["obligatedPartyName"]="obligated_party_name",["obligatedPartyReference"]="obligated_party_reference",["dueDate"]="due_date",["escalationLevel"]="escalation_level",["repeatDefaulterCount"]="repeat_defaulter_count",["isRepeatDefaulter"]="is_repeat_defaulter",["isCritical"]="is_critical",["contemptCandidate"]="contempt_candidate",["contemptReviewStatus"]="contempt_review_status",["contemptReason"]="contempt_reason",["closureNote"]="closure_note",["createdAt"]="created_at",["updatedAt"]="updated_at"
        };
        foreach (var pair in aliases) result[pair.Key] = row.GetValueOrDefault(pair.Value);
        return result;
    }

    private List<string> GetRecipients(string obligationId)
    {
        var row = db.One("SELECT o.created_by_internal_user_id,lc.current_assignee_id,lc.grievance_id FROM compliance_obligations o JOIN legal_cases lc ON lc.id=o.legal_case_id WHERE o.id=?", obligationId);
        if (row is null) return [];
        var recipients = new HashSet<string>(StringComparer.Ordinal);
        foreach (var value in new[] { row.GetValueOrDefault("created_by_internal_user_id"), row.GetValueOrDefault("current_assignee_id") })
        {
            var id = Convert.ToString(value, CultureInfo.InvariantCulture);
            if (!string.IsNullOrWhiteSpace(id)) recipients.Add(id);
        }
        foreach (var adviser in db.All("SELECT DISTINCT adv.user_id AS userId FROM compliance_obligations o JOIN legal_case_adviser_assignments aa ON aa.legal_case_id=o.legal_case_id JOIN legal_advisers adv ON adv.id=aa.legal_adviser_id WHERE o.id=? AND aa.status='ACTIVE' AND adv.is_active=1 AND adv.user_id IS NOT NULL", obligationId))
        {
            var userId = Convert.ToString(adviser.GetValueOrDefault("userId"), CultureInfo.InvariantCulture);
            if (!string.IsNullOrWhiteSpace(userId)) recipients.Add(userId);
        }
        return recipients.ToList();
    }

    private int QueueReminder(string obligationId, string type, string day, string title, string message)
    {
        var reminderId = Ids.New("CRM");
        if (db.Execute("INSERT OR IGNORE INTO compliance_reminders (id,obligation_id,reminder_type,reminder_day,recipient_count) VALUES (?,?,?,?,0)", reminderId, obligationId, type, day) == 0) return 0;
        var recipients = GetRecipients(obligationId);
        var grievanceId = Convert.ToString(db.Scalar("SELECT lc.grievance_id FROM compliance_obligations o JOIN legal_cases lc ON lc.id=o.legal_case_id WHERE o.id=?", obligationId), CultureInfo.InvariantCulture);
        foreach (var userId in recipients) notifications.Enqueue(new NotificationInput(userId, null, Optional(grievanceId), "COMPLIANCE_" + type, title, message));
        db.Execute("UPDATE compliance_reminders SET recipient_count=? WHERE id=?", recipients.Count, reminderId);
        return 1;
    }

    private void NotifyRecipients(string id, string eventCode, string title, string message)
    {
        var recipients = GetRecipients(id);
        var grievanceId = Convert.ToString(db.Scalar("SELECT lc.grievance_id FROM compliance_obligations o JOIN legal_cases lc ON lc.id=o.legal_case_id WHERE o.id=?", id), CultureInfo.InvariantCulture);
        foreach (var userId in recipients) notifications.Enqueue(new NotificationInput(userId, null, Optional(grievanceId), eventCode, title, message));
    }

    private int RuleValue(string organizationId, string key)
    {
        var rule = RuleDefinitions.First(x => x.Key == key);
        return Convert.ToInt32(db.Scalar("SELECT int_value FROM compliance_rules WHERE organization_id=? AND rule_key=?", organizationId, key) ?? rule.DefaultValue, CultureInfo.InvariantCulture);
    }

    private void AddEvent(string id, string type, string message, string? actorId)
        => db.Execute("INSERT INTO compliance_events (id,obligation_id,event_type,message,actor_internal_user_id) VALUES (?,?,?,?,?)", Ids.New("CME"), id, type, message, actorId);

    private void AddEvent(DbConnection connection, DbTransaction transaction, string id, string type, string message, string? actorId)
        => db.Execute(connection, transaction, "INSERT INTO compliance_events (id,obligation_id,event_type,message,actor_internal_user_id) VALUES (?,?,?,?,?)", Ids.New("CME"), id, type, message, actorId);

    private static void Require(Actor actor, string permission)
    {
        if (!actor.Has(permission)) throw AppException.Forbidden();
    }

    private void RequireRuleAccess(Actor actor)
    {
        if (!actor.Has("COMPLIANCE_RULE_MANAGE") && !actor.Has("COMPLIANCE_AUTOMATION_MANAGE") && !actor.Has("COMPLIANCE_VIEW_STATE"))
            throw AppException.Forbidden();
    }

    private long Count(string sql, IReadOnlyList<object?> values) => db.Long(sql, values.ToArray());

    private static string NormalizePartyKey(string value)
    {
        var normalized = new string(value.Trim().ToLowerInvariant().Where(char.IsLetterOrDigit).ToArray());
        if (normalized.Length < 3) throw AppException.Validation(new { obligatedPartyReference = new[] { "Obligated party name/reference must contain at least three letters or numbers." } });
        return normalized.Length > 300 ? normalized[..300] : normalized;
    }

    private static bool IsTerminal(string status) => status is "COMPLIED" or "CLOSED" or "CANCELLED";
    private static void ValidatePriority(string value) => ValidateEnum(value, ["NORMAL", "HIGH", "CRITICAL"], "priority");

    private static void ValidateEnum(string value, string[] allowed, string field)
    {
        if (!allowed.Contains(value, StringComparer.Ordinal))
            throw AppException.Validation(new Dictionary<string, string[]> { [field] = ["Expected one of: " + string.Join(", ", allowed) + "."] });
    }

    private static void ValidateText(string? value, int min, int max, string field)
    {
        if (string.IsNullOrWhiteSpace(value) || value.Trim().Length < min || value.Length > max)
            throw AppException.Validation(new Dictionary<string, string[]> { [field] = ["Required; length must be between " + min + " and " + max + " characters."] });
    }

    private static void ValidateDateRequired(string value)
    {
        if (!DateTimeOffset.TryParse(value, CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind, out _))
            throw AppException.Validation(new { dueDate = new[] { "Enter a valid due date/time." } });
    }

    private static string NormalizeDate(string value)
        => DateTimeOffset.Parse(value, CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind).ToUniversalTime().ToString("O", CultureInfo.InvariantCulture);

    private static string Text(IReadOnlyDictionary<string, object?> row, string key)
        => Convert.ToString(row.GetValueOrDefault(key), CultureInfo.InvariantCulture) ?? string.Empty;

    private static string? Optional(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();
    private static string? Get(IReadOnlyDictionary<string, string> query, string key) => query.TryGetValue(key, out var value) ? value : null;
    private static int Int(IReadOnlyDictionary<string, string> query, string key, int fallback)
        => int.TryParse(Get(query, key), NumberStyles.Integer, CultureInfo.InvariantCulture, out var value) ? value : fallback;
}
