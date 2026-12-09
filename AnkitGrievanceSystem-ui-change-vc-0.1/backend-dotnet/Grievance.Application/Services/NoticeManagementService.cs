using System.Globalization;
using System.Text;
using System.Text.Json;

namespace Grievance.Application.Services;

public sealed record NoticeRecipientInput(string Type, string Name, string? Mobile, string? Email, string? Address);

public sealed class NoticeManagementService(IDb db, LegalCaseService legalCases, CaseService grievances, LegalDocumentService documents, INotificationService notifications)
{
    public object List(Actor actor, IReadOnlyDictionary<string, string> query)
    {
        var page = Math.Max(1, ParseInt(query, "page", 1));
        var pageSize = Math.Clamp(ParseInt(query, "pageSize", 25), 1, 100);
        var where = new List<string> { "n.organization_id=?" };
        var values = new List<object?> { actor.OrganizationId };
        var search = Get(query, "search");
        var status = Get(query, "status");
        var noticeType = Get(query, "noticeType");

        if (!string.IsNullOrWhiteSpace(search))
        {
            where.Add("(n.notice_number LIKE ? OR n.subject LIKE ? OR n.notice_type LIKE ? OR n.legal_case_id IN (SELECT id FROM legal_cases WHERE case_number LIKE ?))");
            var term = $"%{search}%";
            values.Add(term); values.Add(term); values.Add(term); values.Add(term);
        }
        if (!string.IsNullOrWhiteSpace(status)) { where.Add("n.status=?"); values.Add(status); }
        if (!string.IsNullOrWhiteSpace(noticeType)) { where.Add("n.notice_type=?"); values.Add(noticeType); }

        AppendAccessScope(actor, where, values);

        const string scopeJoins = " FROM legal_notices n LEFT JOIN legal_cases lc ON lc.id=n.legal_case_id LEFT JOIN grievances g ON g.id=n.grievance_id";
        var whereSql = string.Join(" AND ", where);
        var total = db.Long($"SELECT COUNT(*){scopeJoins} WHERE {whereSql}", values.ToArray());
        var rows = db.All(
            $"""
            SELECT n.id,
                   n.notice_number AS noticeNumber,
                   n.notice_type AS noticeType,
                   n.subject,
                   n.status,
                   n.jurisdiction_id AS jurisdictionId,
                   (SELECT name FROM jurisdiction_units WHERE id=n.jurisdiction_id) AS jurisdictionName,
                   n.generated_at AS generatedAt,
                   n.issued_at AS issuedAt,
                   n.created_at AS createdAt,
                   n.updated_at AS updatedAt,
                   (SELECT case_number FROM legal_cases WHERE id=n.legal_case_id) AS caseNumber,
                   (SELECT title FROM legal_cases WHERE id=n.legal_case_id) AS caseTitle,
                   (SELECT reference_no FROM grievances WHERE id=n.grievance_id) AS grievanceReference,
                   (SELECT title FROM case_hearings WHERE id=n.hearing_id) AS hearingTitle,
                   (SELECT scheduled_at FROM case_hearings WHERE id=n.hearing_id) AS hearingScheduledAt,
                   (SELECT COUNT(*) FROM notice_recipients r WHERE r.notice_id=n.id) AS recipientCount
            {scopeJoins}
            WHERE {whereSql}
            ORDER BY n.updated_at DESC
            LIMIT ? OFFSET ?
            """,
            values.Concat(new object?[] { pageSize, (page - 1) * pageSize }).ToArray());

        return new { items = rows, pagination = new { page, pageSize, total, totalPages = Math.Max(1, (int)Math.Ceiling(total / (double)pageSize)) } };
    }

    public Dictionary<string, object?> AssertAccess(Actor actor, string noticeId)
    {
        var row = db.One(
            """
            SELECT n.*,lc.current_assignee_id AS case_assignee_id,g.current_assignee_id AS grievance_assignee_id
            FROM "legal_notices" n
            LEFT JOIN legal_cases lc ON lc.id=n.legal_case_id
            LEFT JOIN grievances g ON g.id=n.grievance_id
            WHERE n.id=? AND n.organization_id=?
            """, noticeId, actor.OrganizationId) ?? throw AppException.NotFound("Notice not found.");

        var allowed = actor.Has("NOTICE_VIEW_STATE")
            || actor.Has("NOTICE_VIEW_JURISDICTION") && actor.JurisdictionId is not null && grievances.JurisdictionContains(actor.JurisdictionId, Convert.ToString(row["jurisdiction_id"], CultureInfo.InvariantCulture)!)
            || actor.Has("NOTICE_VIEW_ASSIGNED") && (
                string.Equals(Convert.ToString(row["case_assignee_id"], CultureInfo.InvariantCulture), actor.Sub, StringComparison.Ordinal)
                || string.Equals(Convert.ToString(row["grievance_assignee_id"], CultureInfo.InvariantCulture), actor.Sub, StringComparison.Ordinal)
                || string.Equals(Convert.ToString(row["created_by_internal_user_id"], CultureInfo.InvariantCulture), actor.Sub, StringComparison.Ordinal));
        if (!allowed) throw AppException.Forbidden("This notice is outside your permitted scope.");
        return row;
    }

    public object Detail(Actor actor, string noticeId)
    {
        var row = AssertAccess(actor, noticeId);
        var recipients = db.All("SELECT id,recipient_type AS recipientType,name,mobile,email,address,status,issued_at AS issuedAt,delivered_at AS deliveredAt,failure_reason AS failureReason FROM notice_recipients WHERE notice_id=? ORDER BY id", noticeId);
        var deliveries = db.All(
            """
            SELECT d.id,r.name AS recipientName,r.mobile AS recipientMobile,d.channel,d.method,d.status,
                   d.sent_at AS sentAt,d.delivered_at AS deliveredAt,d.failure_reason AS failureReason,d.created_at AS createdAt
            FROM notice_deliveries d JOIN notice_recipients r ON r.id=d.notice_recipient_id
            WHERE r.notice_id=? ORDER BY d.created_at DESC
            """, noticeId);
        var template = row["template_id"] is null ? null : db.One("SELECT id,code,name,notice_type AS noticeType,version FROM notice_templates WHERE id=?", row["template_id"]);
        var generatedDocuments = db.All("SELECT id,document_number AS documentNumber,title,current_version AS currentVersion,current_version_id AS currentVersionId,created_at AS createdAt FROM legal_documents WHERE notice_id=? ORDER BY created_at DESC", noticeId);
        return new { notice = row, recipients, deliveries, template, generatedDocuments };
    }

    public object Create(
        Actor actor,
        string noticeType,
        string? templateId,
        string? legalCaseId,
        string? grievanceId,
        string? hearingId,
        string? jurisdictionId,
        string subject,
        string body,
        IReadOnlyList<NoticeRecipientInput> recipients)
    {
        ValidateType(noticeType);
        var resolved = ResolveAssociations(actor, legalCaseId, grievanceId, hearingId, jurisdictionId);
        if (templateId is not null)
            _ = db.One("SELECT id FROM notice_templates WHERE id=? AND organization_id=? AND is_active=1", templateId, actor.OrganizationId)
                ?? throw AppException.NotFound("Notice template not found or inactive.");
        var id = Ids.New("NTC");
        var now = DateTimeOffset.UtcNow.ToString("O", CultureInfo.InvariantCulture);
        db.Transaction((connection, transaction) =>
        {
            db.Execute(connection, transaction,
                """
                INSERT INTO legal_notices
                (id,notice_number,organization_id,jurisdiction_id,notice_type,template_id,legal_case_id,grievance_id,hearing_id,subject,body,status,created_by_internal_user_id,created_at,updated_at)
                VALUES (?,?,?,?,?,?,?,?,?,?,?,?,?,?,?)
                """,
                id, BuildNoticeNumber(noticeType), actor.OrganizationId, resolved.JurisdictionId, noticeType, templateId, legalCaseId, grievanceId, hearingId, subject, body, "DRAFT", actor.Sub, now, now);
            foreach (var recipient in recipients)
                InsertRecipient(connection, transaction, id, recipient);
        });
        return Detail(actor, id);
    }

    public object Update(
        Actor actor,
        string noticeId,
        string? subject,
        string? body,
        IReadOnlyList<NoticeRecipientInput>? recipients)
    {
        var row = AssertAccess(actor, noticeId);
        if (!actor.Has("NOTICE_UPDATE")) throw AppException.Forbidden();
        var status = Convert.ToString(row["status"], CultureInfo.InvariantCulture)!;
        if (status is "ISSUED" or "CANCELLED") throw AppException.Conflict("Issued or cancelled notices cannot be edited.");
        db.Transaction((connection, transaction) =>
        {
            db.Execute(connection, transaction,
                "UPDATE legal_notices SET subject=COALESCE(?,subject),body=COALESCE(?,body),status='DRAFT',updated_at=CURRENT_TIMESTAMP WHERE id=?",
                subject, body, noticeId);
            if (recipients is not null)
            {
                db.Execute(connection, transaction, "DELETE FROM notice_recipients WHERE notice_id=?", noticeId);
                foreach (var recipient in recipients) InsertRecipient(connection, transaction, noticeId, recipient);
            }
        });
        return Detail(actor, noticeId);
    }

    public async Task<object> Generate(Actor actor, string noticeId, string? templateId)
    {
        var row = AssertAccess(actor, noticeId);
        if (!actor.Has("NOTICE_GENERATE")) throw AppException.Forbidden();
        if (Convert.ToString(row["status"], CultureInfo.InvariantCulture) is "ISSUED" or "CANCELLED")
            throw AppException.Conflict("Issued or cancelled notices cannot be regenerated.");

        var chosenTemplateId = templateId ?? Convert.ToString(row["template_id"], CultureInfo.InvariantCulture);
        if (string.IsNullOrWhiteSpace(chosenTemplateId)) throw AppException.Validation(new { templateId = new[] { "A notice template is required for generation." } });
        var template = db.One("SELECT * FROM notice_templates WHERE id=? AND organization_id=? AND is_active=1", chosenTemplateId, actor.OrganizationId)
            ?? throw AppException.NotFound("Notice template not found or inactive.");

        var recipients = db.All("SELECT * FROM notice_recipients WHERE notice_id=?", noticeId);
        if (recipients.Count == 0) throw AppException.Validation(new { recipients = new[] { "At least one notice recipient is required." } });
        var context = BuildContext(row, recipients);
        var subject = Render(Convert.ToString(template["subject_template"], CultureInfo.InvariantCulture)!, context);
        var body = Render(Convert.ToString(template["body_template"], CultureInfo.InvariantCulture)!, context);
        db.Execute("UPDATE legal_notices SET template_id=?,subject=?,body=?,status='GENERATED',generated_at=CURRENT_TIMESTAMP,updated_at=CURRENT_TIMESTAMP WHERE id=?", chosenTemplateId, subject, body, noticeId);

        var fileName = Convert.ToString(row["notice_number"], CultureInfo.InvariantCulture) + ".txt";
        await documents.CreateGeneratedTextAsync(actor, subject, "NOTICE_GENERATED", "INTERNAL",
            new DocumentAssociationInput(
                row["grievance_id"] is null ? null : Convert.ToString(row["grievance_id"], CultureInfo.InvariantCulture),
                row["legal_case_id"] is null ? null : Convert.ToString(row["legal_case_id"], CultureInfo.InvariantCulture),
                row["hearing_id"] is null ? null : Convert.ToString(row["hearing_id"], CultureInfo.InvariantCulture),
                noticeId,
                Convert.ToString(row["jurisdiction_id"], CultureInfo.InvariantCulture)!),
            fileName,
            Encoding.UTF8.GetBytes(body));
        return Detail(actor, noticeId);
    }

    public async Task<object> IssueAsync(Actor actor, string noticeId, CancellationToken cancellationToken = default)
    {
        var row = AssertAccess(actor, noticeId);
        if (!actor.Has("NOTICE_ISSUE")) throw AppException.Forbidden();
        if (Convert.ToString(row["status"], CultureInfo.InvariantCulture) is not ("GENERATED" or "DRAFT"))
            throw AppException.Conflict("Only a draft or generated notice can be issued.");
        var body = Convert.ToString(row["body"], CultureInfo.InvariantCulture) ?? string.Empty;
        if (string.IsNullOrWhiteSpace(body))
            throw AppException.Conflict("Generate the notice content before issuing it.");
        var subject = Convert.ToString(row["subject"], CultureInfo.InvariantCulture) ?? "Official Notice";
        var recipients = db.All("SELECT * FROM notice_recipients WHERE notice_id=?", noticeId);
        if (recipients.Count == 0) throw AppException.Validation(new { recipients = new[] { "At least one notice recipient is required." } });
        db.Transaction((connection, transaction) =>
        {
            db.Execute(connection, transaction, "UPDATE legal_notices SET status='ISSUED',issued_at=CURRENT_TIMESTAMP,updated_at=CURRENT_TIMESTAMP WHERE id=?", noticeId);
            foreach (var recipient in recipients)
            {
                db.Execute(connection, transaction, "UPDATE notice_recipients SET status='ISSUED',issued_at=CURRENT_TIMESTAMP WHERE id=?", recipient["id"]);
                db.Execute(connection, transaction,
                    "INSERT INTO notice_deliveries (id,notice_recipient_id,channel,method,status,created_by_internal_user_id) VALUES (?,?,?,?,?,?)",
                    Ids.New("NDS"), recipient["id"], "MANUAL", "MANUAL", "PREPARED", actor.Sub);
            }
        });

        await DispatchRecipientChannelsAsync(actor, row, recipients, subject, body, "NOTICE_ISSUED", cancellationToken);
        if (row["grievance_id"] is string grievanceId && !string.IsNullOrWhiteSpace(grievanceId))
        {
            var publicUserId = Convert.ToString(db.Scalar("SELECT public_user_id FROM grievances WHERE id=?", grievanceId), CultureInfo.InvariantCulture);
            if (!string.IsNullOrWhiteSpace(publicUserId))
                notifications.Enqueue(new NotificationInput(null, publicUserId, grievanceId, "NOTICE_ISSUED", subject, $"Notice {row["notice_number"]} has been issued."));
        }
        return Detail(actor, noticeId);
    }

    public async Task<object> SendRemindersAsync(Actor actor, string noticeId, CancellationToken cancellationToken = default)
    {
        var row = AssertAccess(actor, noticeId);
        if (!actor.Has("NOTICE_DELIVERY_MANAGE") && !actor.Has("NOTICE_ISSUE")) throw AppException.Forbidden();
        if (Convert.ToString(row["status"], CultureInfo.InvariantCulture) != "ISSUED")
            throw AppException.Conflict("Reminders can only be sent for issued notices.");

        var recipients = db.All("SELECT * FROM notice_recipients WHERE notice_id=? AND status NOT IN ('DELIVERED')", noticeId);
        if (recipients.Count == 0)
            return new { noticeId, reminded = 0, detail = Detail(actor, noticeId) };

        var subject = $"Reminder: {row["subject"]}";
        var body = $"Reminder regarding notice {row["notice_number"]}:\n\n{row["body"]}";
        await DispatchRecipientChannelsAsync(actor, row, recipients, subject, body, "NOTICE_REMINDER", cancellationToken);
        return new { noticeId, reminded = recipients.Count, detail = Detail(actor, noticeId) };
    }

    private async Task DispatchRecipientChannelsAsync(
        Actor actor,
        Dictionary<string, object?> noticeRow,
        List<Dictionary<string, object?>> recipients,
        string subject,
        string body,
        string eventCode,
        CancellationToken cancellationToken)
    {
        foreach (var recipient in recipients)
        {
            var recipientId = Convert.ToString(recipient["id"], CultureInfo.InvariantCulture)!;
            var email = Convert.ToString(recipient["email"], CultureInfo.InvariantCulture);
            var mobile = Convert.ToString(recipient["mobile"], CultureInfo.InvariantCulture);

            if (!string.IsNullOrWhiteSpace(email))
                await RecordAndDispatchAsync(actor, recipientId, "EMAIL", email, eventCode, subject, body, cancellationToken);
            if (!string.IsNullOrWhiteSpace(mobile))
                await RecordAndDispatchAsync(actor, recipientId, "SMS", mobile, eventCode, subject, body, cancellationToken);
        }
    }

    private async Task RecordAndDispatchAsync(
        Actor actor,
        string recipientId,
        string channel,
        string destination,
        string eventCode,
        string subject,
        string body,
        CancellationToken cancellationToken)
    {
        var deliveryId = Ids.New("NDS");
        var status = "PREPARED";
        string? failureReason = null;
        try
        {
            var dispatched = await notifications.DispatchDirectAsync(channel, destination, eventCode, subject, body, deliveryId, cancellationToken);
            if (dispatched) status = "SENT";
        }
        catch (Exception ex)
        {
            status = "FAILED";
            failureReason = ex.Message.Length > 500 ? ex.Message[..500] : ex.Message;
        }

        db.Execute(
            "INSERT INTO notice_deliveries (id,notice_recipient_id,channel,method,status,sent_at,failure_reason,created_by_internal_user_id) VALUES (?,?,?,?,?,CASE WHEN ?='SENT' THEN CURRENT_TIMESTAMP ELSE NULL END,?,?)",
            deliveryId, recipientId, channel, "SCRIPT", status, status, failureReason, actor.Sub);
        if (status == "SENT")
            db.Execute("UPDATE notice_recipients SET status='SENT' WHERE id=? AND status IN ('PREPARED','ISSUED')", recipientId);
    }

    public object Cancel(Actor actor, string noticeId, string reason)
    {
        var row = AssertAccess(actor, noticeId);
        if (!actor.Has("NOTICE_CANCEL")) throw AppException.Forbidden();
        if (Convert.ToString(row["status"], CultureInfo.InvariantCulture) == "CANCELLED") return Detail(actor, noticeId);
        if (Convert.ToString(row["status"], CultureInfo.InvariantCulture) == "ISSUED") throw AppException.Conflict("Issued notices cannot be cancelled.");
        db.Execute("UPDATE legal_notices SET status='CANCELLED',cancelled_at=CURRENT_TIMESTAMP,cancellation_reason=?,updated_at=CURRENT_TIMESTAMP WHERE id=?", reason, noticeId);
        return Detail(actor, noticeId);
    }

    public object LogDelivery(Actor actor, string noticeId, string recipientId, string channel, string method, string status, string? failureReason, string? externalRef)
    {
        var row = AssertAccess(actor, noticeId);
        if (!actor.Has("NOTICE_DELIVERY_MANAGE")) throw AppException.Forbidden();
        var recipient = db.One("SELECT * FROM notice_recipients WHERE id=? AND notice_id=?", recipientId, noticeId)
            ?? throw AppException.NotFound("Notice recipient not found.");
        var deliveryId = Ids.New("NDS");
        db.Execute(
            """
            INSERT INTO notice_deliveries (id,notice_recipient_id,channel,method,status,sent_at,delivered_at,failure_reason,external_ref,created_by_internal_user_id)
            VALUES (?,?,?,?,?,?,?,?,?,?)
            """,
            deliveryId, recipientId, channel, method, status,
            status is "SENT" or "DELIVERED" ? DateTimeOffset.UtcNow.ToString("O", CultureInfo.InvariantCulture) : null,
            status == "DELIVERED" ? DateTimeOffset.UtcNow.ToString("O", CultureInfo.InvariantCulture) : null,
            failureReason, externalRef, actor.Sub);
        db.Execute(
            "UPDATE notice_recipients SET status=?,delivered_at=CASE WHEN ?='DELIVERED' THEN CURRENT_TIMESTAMP ELSE delivered_at END,failure_reason=? WHERE id=?",
            status, status, failureReason, recipientId);
        return Detail(actor, noticeId);
    }

    public object ListActiveTemplates(Actor actor)
    {
        if (!actor.Has("NOTICE_VIEW_ASSIGNED") && !actor.Has("NOTICE_VIEW_JURISDICTION") && !actor.Has("NOTICE_VIEW_STATE"))
            throw AppException.Forbidden();
        return db.All(
            "SELECT id,code,name,notice_type AS noticeType,subject_template AS subjectTemplate,body_template AS bodyTemplate,version,is_active AS isActive FROM notice_templates WHERE organization_id=? AND is_active=1 ORDER BY name",
            actor.OrganizationId);
    }

    public object ListTemplates(Actor actor)
    {
        RequireTemplateManagement(actor);
        return db.All("SELECT id,code,name,notice_type AS noticeType,subject_template AS subjectTemplate,body_template AS bodyTemplate,version,is_active AS isActive,created_at AS createdAt,updated_at AS updatedAt FROM notice_templates WHERE organization_id=? ORDER BY name", actor.OrganizationId);
    }

    public object CreateTemplate(Actor actor, string code, string name, string noticeType, string subjectTemplate, string bodyTemplate)
    {
        RequireTemplateManagement(actor);
        ValidateType(noticeType);
        if (code.Length > 80) throw AppException.Validation(new { code = new[] { "Code is too long." } });
        var id = Ids.New("NTT");
        db.Execute(
            "INSERT INTO notice_templates (id,organization_id,code,name,notice_type,subject_template,body_template,version,is_active,created_by_internal_user_id) VALUES (?,?,?,?,?,?,?,?,1,?)",
            id, actor.OrganizationId, code.Trim(), name.Trim(), noticeType, subjectTemplate, bodyTemplate, 1, actor.Sub);
        return db.One("SELECT * FROM notice_templates WHERE id=?", id)!;
    }

    public object UpdateTemplate(Actor actor, string id, string? name, string? subjectTemplate, string? bodyTemplate, bool? isActive)
    {
        RequireTemplateManagement(actor);
        var row = db.One("SELECT * FROM notice_templates WHERE id=? AND organization_id=?", id, actor.OrganizationId) ?? throw AppException.NotFound("Notice template not found.");
        db.Execute(
            "UPDATE notice_templates SET name=COALESCE(?,name),subject_template=COALESCE(?,subject_template),body_template=COALESCE(?,body_template),is_active=COALESCE(?,is_active),version=version+1,updated_at=CURRENT_TIMESTAMP WHERE id=?",
            name, subjectTemplate, bodyTemplate, isActive.HasValue ? (isActive.Value ? 1 : 0) : null, id);
        return db.One("SELECT * FROM notice_templates WHERE id=?", id)!;
    }

    private (string JurisdictionId, string? CaseId, string? GrievanceId, string? HearingId) ResolveAssociations(Actor actor, string? caseId, string? grievanceId, string? hearingId, string? jurisdictionId)
    {
        if (hearingId is not null)
        {
            var hearing = db.One("SELECT id,legal_case_id FROM case_hearings WHERE id=?", hearingId)
                ?? throw AppException.NotFound("Hearing not found.");
            var hearingCaseId = Convert.ToString(hearing["legal_case_id"], CultureInfo.InvariantCulture)!;
            if (caseId is not null && !string.Equals(caseId, hearingCaseId, StringComparison.Ordinal))
                throw AppException.Conflict("The hearing does not belong to the selected case.");
            caseId = hearingCaseId;
        }

        Dictionary<string, object?>? caseRow = null;
        Dictionary<string, object?>? grievanceRow = null;
        if (caseId is not null)
            caseRow = legalCases.AssertAccess(actor, caseId);

        if (grievanceId is not null)
            grievanceRow = grievances.AssertInternalAccess(actor, grievanceId);

        if (caseRow is not null)
        {
            var caseGrievanceId = Convert.ToString(caseRow["grievance_id"], CultureInfo.InvariantCulture);
            if (grievanceId is not null && !string.Equals(caseGrievanceId, grievanceId, StringComparison.Ordinal))
                throw AppException.Conflict("The case and grievance associations do not match.");
            var caseJurisdiction = Convert.ToString(caseRow["jurisdiction_id"], CultureInfo.InvariantCulture)!;
            if (grievanceRow is not null && !string.Equals(caseJurisdiction, Convert.ToString(grievanceRow["jurisdiction_id"], CultureInfo.InvariantCulture), StringComparison.Ordinal))
                throw AppException.Conflict("The case and grievance belong to different jurisdictions.");
            return (caseJurisdiction, caseId, grievanceId, hearingId);
        }

        if (grievanceRow is not null)
            return (Convert.ToString(grievanceRow["jurisdiction_id"], CultureInfo.InvariantCulture)!, null, grievanceId, hearingId);

        if (jurisdictionId is null)
            throw AppException.Validation(new { jurisdictionId = new[] { "Jurisdiction is required when no case or grievance is linked." } });
        if (!actor.Has("NOTICE_CREATE")) throw AppException.Forbidden();
        var jurisdiction = db.One("SELECT id,organization_id FROM jurisdiction_units WHERE id=? AND is_active=1", jurisdictionId)
            ?? throw AppException.NotFound("Jurisdiction not found.");
        if (!string.Equals(Convert.ToString(jurisdiction["organization_id"], CultureInfo.InvariantCulture), actor.OrganizationId, StringComparison.Ordinal))
            throw AppException.NotFound("Jurisdiction not found.");
        if (!actor.Has("NOTICE_VIEW_STATE") &&
            !(actor.Has("NOTICE_VIEW_JURISDICTION") && actor.JurisdictionId is not null && grievances.JurisdictionContains(actor.JurisdictionId, jurisdictionId)))
            throw AppException.Forbidden("You cannot create a standalone notice outside your permitted jurisdiction.");
        return (jurisdictionId, null, null, hearingId);
    }

    private Dictionary<string, string> BuildContext(Dictionary<string, object?> row, List<Dictionary<string, object?>> recipients)
    {
        var recipient = recipients[0];
        var hearing = row["hearing_id"] is null ? null : db.One("SELECT title,scheduled_at,venue,agenda FROM case_hearings WHERE id=?", row["hearing_id"]);
        var legalCase = row["legal_case_id"] is null ? null : db.One("SELECT case_number,title,court_name,petitioner,respondent FROM legal_cases WHERE id=?", row["legal_case_id"]);
        var grievance = row["grievance_id"] is null ? null : db.One("SELECT reference_no,title,requester_name,requester_mobile FROM grievances WHERE id=?", row["grievance_id"]);
        return new Dictionary<string, string>(StringComparer.Ordinal)
        {
            ["notice.number"] = Convert.ToString(row["notice_number"], CultureInfo.InvariantCulture) ?? "",
            ["notice.type"] = Convert.ToString(row["notice_type"], CultureInfo.InvariantCulture) ?? "",
            ["date"] = DateTimeOffset.UtcNow.ToString("dd MMM yyyy", CultureInfo.InvariantCulture),
            ["recipient.name"] = Convert.ToString(recipient["name"], CultureInfo.InvariantCulture) ?? "Sir/Madam",
            ["recipient.mobile"] = Convert.ToString(recipient["mobile"], CultureInfo.InvariantCulture) ?? "",
            ["case.number"] = legalCase is null ? "" : Convert.ToString(legalCase["case_number"], CultureInfo.InvariantCulture) ?? "",
            ["case.title"] = legalCase is null ? "" : Convert.ToString(legalCase["title"], CultureInfo.InvariantCulture) ?? "",
            ["case.court"] = legalCase is null ? "" : Convert.ToString(legalCase["court_name"], CultureInfo.InvariantCulture) ?? "",
            ["case.petitioner"] = legalCase is null ? "" : Convert.ToString(legalCase["petitioner"], CultureInfo.InvariantCulture) ?? "",
            ["case.respondent"] = legalCase is null ? "" : Convert.ToString(legalCase["respondent"], CultureInfo.InvariantCulture) ?? "",
            ["grievance.referenceNo"] = grievance is null ? "" : Convert.ToString(grievance["reference_no"], CultureInfo.InvariantCulture) ?? "",
            ["grievance.title"] = grievance is null ? "" : Convert.ToString(grievance["title"], CultureInfo.InvariantCulture) ?? "",
            ["grievance.requesterName"] = grievance is null ? "" : Convert.ToString(grievance["requester_name"], CultureInfo.InvariantCulture) ?? "",
            ["hearing.title"] = hearing is null ? "" : Convert.ToString(hearing["title"], CultureInfo.InvariantCulture) ?? "",
            ["hearing.dateTime"] = hearing is null ? "" : Convert.ToString(hearing["scheduled_at"], CultureInfo.InvariantCulture) ?? "",
            ["hearing.venue"] = hearing is null ? "" : Convert.ToString(hearing["venue"], CultureInfo.InvariantCulture) ?? "",
            ["hearing.agenda"] = hearing is null ? "" : Convert.ToString(hearing["agenda"], CultureInfo.InvariantCulture) ?? ""
        };
    }

    private static string Render(string template, IReadOnlyDictionary<string, string> context)
    {
        foreach (var item in context)
            template = template.Replace("{{" + item.Key + "}}", item.Value, StringComparison.Ordinal);
        return template;
    }

    private void InsertRecipient(System.Data.Common.DbConnection connection, System.Data.Common.DbTransaction transaction, string noticeId, NoticeRecipientInput recipient)
    {
        if (string.IsNullOrWhiteSpace(recipient.Type) || string.IsNullOrWhiteSpace(recipient.Name))
            throw AppException.Validation(new { recipient = new[] { "Recipient type and name are required." } });
        db.Execute(connection, transaction,
            "INSERT INTO notice_recipients (id,notice_id,recipient_type,name,mobile,email,address,status) VALUES (?,?,?,?,?,?,?,?)",
            Ids.New("NTR"), noticeId, recipient.Type, recipient.Name.Trim(), recipient.Mobile, recipient.Email, recipient.Address, "PREPARED");
    }

    private void AppendAccessScope(Actor actor, List<string> where, List<object?> values)
    {
        if (actor.Has("NOTICE_VIEW_STATE")) return;
        // Assigned scope and jurisdiction scope are alternatives, not cumulative: AssertAccess
        // grants on either one, so the list must OR them. Combining them with AND hid every
        // notice in a manager's own jurisdiction that was not also assigned to them.
        var scopes = new List<string>();
        if (actor.Has("NOTICE_VIEW_ASSIGNED"))
        {
            scopes.Add("(n.created_by_internal_user_id=? OR lc.current_assignee_id=? OR g.current_assignee_id=?)");
            values.Add(actor.Sub); values.Add(actor.Sub); values.Add(actor.Sub);
        }
        if (actor.Has("NOTICE_VIEW_JURISDICTION") && actor.JurisdictionId is not null)
        {
            var jurisdictions = GetDescendants(actor.JurisdictionId);
            if (jurisdictions.Count > 0)
            {
                scopes.Add($"n.jurisdiction_id IN ({string.Join(",", Enumerable.Repeat("?", jurisdictions.Count))})");
                values.AddRange(jurisdictions.Cast<object?>());
            }
        }
        if (scopes.Count > 0) where.Add("(" + string.Join(" OR ", scopes) + ")");
        else where.Add("1=0");
    }

    private List<string> GetDescendants(string root)
        => db.All(
            """
            WITH RECURSIVE tree(id) AS (
              SELECT id FROM jurisdiction_units WHERE id=?
              UNION ALL SELECT j.id FROM jurisdiction_units j JOIN tree t ON j.parent_id=t.id
            ) SELECT id FROM tree
            """, root).Select(x => Convert.ToString(x["id"], CultureInfo.InvariantCulture)!).ToList();

    private static void RequireTemplateManagement(Actor actor)
    {
        if (!actor.Has("NOTICE_TEMPLATE_MANAGE")) throw AppException.Forbidden();
    }

    private static void ValidateType(string type)
    {
        if (!new[] { "SUMMONS", "HEARING", "ADJOURNMENT", "COMPLIANCE", "REMINDER" }.Contains(type, StringComparer.Ordinal))
            throw AppException.Validation(new { noticeType = new[] { "Expected SUMMONS, HEARING, ADJOURNMENT, COMPLIANCE, or REMINDER." } });
    }

    private static int ParseInt(IReadOnlyDictionary<string, string> query, string key, int fallback)
        => int.TryParse(Get(query, key), NumberStyles.Integer, CultureInfo.InvariantCulture, out var value) ? value : fallback;

    private static string? Get(IReadOnlyDictionary<string, string> query, string key)
        => query.TryGetValue(key, out var value) ? value : null;

    private static string BuildNoticeNumber(string type)
        => $"NTC-{DateTime.UtcNow:yyyy}-{type[..3]}-{Guid.NewGuid().ToString("N")[..8].ToUpperInvariant()}";
}
