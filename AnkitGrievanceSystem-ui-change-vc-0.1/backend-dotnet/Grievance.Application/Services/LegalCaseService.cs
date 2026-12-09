using System.Globalization;
using System.Text.RegularExpressions;
using Grievance.Application.Meetings;

namespace Grievance.Application.Services;

public sealed class LegalCaseService(IDb db, CaseService grievanceCases, IWebexMeetingService webex, INotificationService notifications)
{
    public Dictionary<string, object?> AssertAccess(Actor actor, string idOrNumber)
    {
        var row = FindCase(idOrNumber) ?? throw AppException.NotFound("Legal case not found.");
        var organizationId = Convert.ToString(row["organization_id"], CultureInfo.InvariantCulture);
        if (actor.OrganizationId is not null && organizationId != actor.OrganizationId)
            throw AppException.Forbidden("This legal case belongs to another organisation.");

        if (actor.Has("CASEMGMT_VIEW_STATE")) return row;

        var jurisdictionId = Convert.ToString(row["jurisdiction_id"], CultureInfo.InvariantCulture)!;
        if (actor.Has("CASEMGMT_VIEW_JURISDICTION") && actor.JurisdictionId is not null &&
            grievanceCases.JurisdictionContains(actor.JurisdictionId, jurisdictionId))
            return row;

        if (actor.Has("CASEMGMT_VIEW_ASSIGNED") &&
            (string.Equals(Convert.ToString(row["current_assignee_id"], CultureInfo.InvariantCulture), actor.Sub, StringComparison.Ordinal) ||
             string.Equals(Convert.ToString(row["created_by_internal_user_id"], CultureInfo.InvariantCulture), actor.Sub, StringComparison.Ordinal)))
            return row;

        if (actor.Has("LEGAL_VIEW_ASSIGNED") && IsAssignedLegalAdviser(actor.Sub, Convert.ToString(row["id"], CultureInfo.InvariantCulture)!))
            return row;

        throw AppException.Forbidden("This legal case is outside your permitted scope.");
    }

    public object List(Actor actor, IReadOnlyDictionary<string, string> query)
    {
        var where = new List<string> { "lc.organization_id=?" };
        var values = new List<object?> { actor.OrganizationId };

        if (actor.Has("CASEMGMT_VIEW_STATE"))
        {
            where.Add("1=1");
        }
        else if (actor.Has("CASEMGMT_VIEW_JURISDICTION"))
        {
            where.Add("lc.jurisdiction_id IN (WITH RECURSIVE descendants(id) AS (SELECT id FROM jurisdiction_units WHERE id=? UNION ALL SELECT j.id FROM jurisdiction_units j JOIN descendants d ON d.id=j.parent_id) SELECT id FROM descendants)");
            values.Add(actor.JurisdictionId);
        }
        else if (actor.Has("LEGAL_VIEW_ASSIGNED"))
        {
            where.Add("EXISTS (SELECT 1 FROM legal_case_adviser_assignments a JOIN legal_advisers la ON la.id=a.legal_adviser_id WHERE a.legal_case_id=lc.id AND a.status IN ('ACTIVE','COMPLETED','CLOSED') AND la.user_id=? AND la.is_active=1)");
            values.Add(actor.Sub);
        }
        else
        {
            where.Add("(lc.current_assignee_id=? OR lc.created_by_internal_user_id=?)");
            values.Add(actor.Sub);
            values.Add(actor.Sub);
        }

        if (query.TryGetValue("status", out var status) && !string.IsNullOrWhiteSpace(status))
        {
            where.Add("lc.status=?");
            values.Add(status);
        }
        if (query.TryGetValue("caseType", out var caseType) && !string.IsNullOrWhiteSpace(caseType))
        {
            where.Add("lc.case_type=?");
            values.Add(caseType);
        }
        if (query.TryGetValue("search", out var search) && !string.IsNullOrWhiteSpace(search))
        {
            var s = $"%{search.Trim()}%";
            where.Add("(lc.case_number LIKE ? OR lc.title LIKE ? OR lc.court_name LIKE ? OR lc.petitioner LIKE ? OR lc.respondent LIKE ?)");
            values.AddRange([s, s, s, s, s]);
        }

        var page = int.TryParse(query.GetValueOrDefault("page"), NumberStyles.Integer, CultureInfo.InvariantCulture, out var p) ? Math.Max(1, p) : 1;
        var pageSize = int.TryParse(query.GetValueOrDefault("pageSize"), NumberStyles.Integer, CultureInfo.InvariantCulture, out var ps) ? Math.Clamp(ps, 1, 100) : 25;
        var offset = (page - 1) * pageSize;
        var clause = string.Join(" AND ", where);

        var total = db.Long($"SELECT COUNT(*) FROM legal_cases lc WHERE {clause}", values.ToArray());
        var dataValues = new List<object?>(values) { pageSize, offset };

        var items = db.All(
            $"""
            SELECT lc.id,lc.case_number AS caseNumber,lc.title,lc.case_type AS caseType,lc.court_name AS courtName,
                   lc.filing_date AS filingDate,lc.petitioner,lc.respondent,lc.status,lc.jurisdiction_id AS jurisdictionId,
                   j.name AS jurisdictionName,lc.current_assignee_id AS assigneeId,u.full_name AS assigneeName,
                   (SELECT COUNT(*) FROM case_hearings h WHERE h.legal_case_id=lc.id) AS hearingCount,
                   (SELECT h.scheduled_at FROM case_hearings h WHERE h.legal_case_id=lc.id AND h.status IN ('SCHEDULED','ADJOURNED') ORDER BY h.scheduled_at LIMIT 1) AS nextHearingAt,
                   lc.created_at AS createdAt,lc.updated_at AS updatedAt
            FROM legal_cases lc
            JOIN jurisdiction_units j ON j.id=lc.jurisdiction_id
            LEFT JOIN users u ON u.id=lc.current_assignee_id
            WHERE {clause}
            ORDER BY COALESCE((SELECT MIN(h.scheduled_at) FROM case_hearings h WHERE h.legal_case_id=lc.id AND h.status IN ('SCHEDULED','ADJOURNED')), '9999-12-31'), lc.created_at DESC
            LIMIT ? OFFSET ?
            """, dataValues.ToArray());

        return new { items, pagination = new { page, pageSize, total, totalPages = Math.Max(1, (int)Math.Ceiling(total / (double)pageSize)) } };
    }

    public object CauseList(Actor actor, IReadOnlyDictionary<string, string> query)
    {
        var where = new List<string> { "lc.organization_id=?" };
        var values = new List<object?> { actor.OrganizationId };

        if (actor.Has("CASEMGMT_VIEW_STATE")) where.Add("1=1");
        else if (actor.Has("CASEMGMT_VIEW_JURISDICTION"))
        {
            where.Add("lc.jurisdiction_id IN (WITH RECURSIVE descendants(id) AS (SELECT id FROM jurisdiction_units WHERE id=? UNION ALL SELECT j.id FROM jurisdiction_units j JOIN descendants d ON d.id=j.parent_id) SELECT id FROM descendants)");
            values.Add(actor.JurisdictionId);
        }
        else if (actor.Has("LEGAL_VIEW_ASSIGNED"))
        {
            where.Add("EXISTS (SELECT 1 FROM legal_case_adviser_assignments a JOIN legal_advisers la ON la.id=a.legal_adviser_id WHERE a.legal_case_id=lc.id AND a.status IN ('ACTIVE','COMPLETED','CLOSED') AND la.user_id=? AND la.is_active=1)");
            values.Add(actor.Sub);
        }
        else
        {
            where.Add("(lc.current_assignee_id=? OR lc.created_by_internal_user_id=?)");
            values.Add(actor.Sub);
            values.Add(actor.Sub);
        }

        if (query.TryGetValue("dateFrom", out var dateFrom) && !string.IsNullOrWhiteSpace(dateFrom))
        {
            if (!DateOnly.TryParseExact(dateFrom.Trim(), "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out _))
                throw AppException.Validation(new { dateFrom = new[] { "Use YYYY-MM-DD date format." } });
            where.Add("date(h.scheduled_at)>=date(?)");
            values.Add(dateFrom.Trim());
        }
        if (query.TryGetValue("dateTo", out var dateTo) && !string.IsNullOrWhiteSpace(dateTo))
        {
            if (!DateOnly.TryParseExact(dateTo.Trim(), "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out _))
                throw AppException.Validation(new { dateTo = new[] { "Use YYYY-MM-DD date format." } });
            where.Add("date(h.scheduled_at)<=date(?)");
            values.Add(dateTo.Trim());
        }
        if (query.TryGetValue("status", out var status) && !string.IsNullOrWhiteSpace(status))
        {
            where.Add("h.status=?");
            values.Add(status.Trim());
        }
        if (query.TryGetValue("mode", out var mode) && !string.IsNullOrWhiteSpace(mode))
        {
            where.Add("h.mode=?");
            values.Add(mode.Trim());
        }
        if (query.TryGetValue("courtName", out var courtName) && !string.IsNullOrWhiteSpace(courtName))
        {
            where.Add("lc.court_name LIKE ?");
            values.Add($"%{courtName.Trim()}%");
        }
        if (query.TryGetValue("jurisdictionId", out var jurId) && !string.IsNullOrWhiteSpace(jurId))
        {
            where.Add("lc.jurisdiction_id=?");
            values.Add(jurId.Trim());
        }
        if (query.TryGetValue("assigneeId", out var assigneeId) && !string.IsNullOrWhiteSpace(assigneeId))
        {
            where.Add("lc.current_assignee_id=?");
            values.Add(assigneeId.Trim());
        }
        if (query.TryGetValue("search", out var search) && !string.IsNullOrWhiteSpace(search))
        {
            var term = $"%{search.Trim()}%";
            where.Add("(lc.case_number LIKE ? OR lc.title LIKE ? OR h.title LIKE ? OR lc.court_name LIKE ? OR lc.petitioner LIKE ? OR lc.respondent LIKE ?)");
            values.AddRange([term, term, term, term, term, term]);
        }

        var page = int.TryParse(query.GetValueOrDefault("page"), NumberStyles.Integer, CultureInfo.InvariantCulture, out var p) ? Math.Max(1, p) : 1;
        var pageSize = int.TryParse(query.GetValueOrDefault("pageSize"), NumberStyles.Integer, CultureInfo.InvariantCulture, out var ps) ? Math.Clamp(ps, 1, 100) : 25;
        var offset = (page - 1) * pageSize;
        var clause = string.Join(" AND ", where);

        var total = db.Long($"SELECT COUNT(*) FROM case_hearings h JOIN legal_cases lc ON lc.id=h.legal_case_id WHERE {clause}", values.ToArray());
        var items = db.All(
            $"""
            SELECT h.id,h.legal_case_id AS legalCaseId,lc.case_number AS caseNumber,lc.title AS caseTitle,
                   lc.court_name AS courtName,lc.petitioner,lc.respondent,j.name AS jurisdictionName,
                   u.full_name AS assigneeName,h.title,h.agenda,h.scheduled_at AS scheduledAt,
                   h.duration_minutes AS durationMinutes,h.mode,h.venue,h.meeting_provider AS meetingProvider,
                   h.meeting_link AS meetingLink,h.status
            FROM case_hearings h
            JOIN legal_cases lc ON lc.id=h.legal_case_id
            JOIN jurisdiction_units j ON j.id=lc.jurisdiction_id
            LEFT JOIN users u ON u.id=lc.current_assignee_id
            WHERE {clause}
            ORDER BY h.scheduled_at ASC
            LIMIT ? OFFSET ?
            """, values.Concat(new object?[] { pageSize, offset }).ToArray());
        return new { items, pagination = new { page, pageSize, total, totalPages = Math.Max(1, (int)Math.Ceiling(total / (double)pageSize)) } };
    }

    public async Task<object> ProcessHearingRemindersAsync(CancellationToken cancellationToken = default)
    {
        var upcoming = db.All(
            """
            SELECT h.id,h.legal_case_id,h.title,h.scheduled_at,h.mode,h.venue,h.meeting_link,
                   lc.case_number,lc.current_assignee_id,lc.grievance_id,lc.contact_mobile,
                   g.public_user_id,g.requester_email
            FROM case_hearings h
            JOIN legal_cases lc ON lc.id=h.legal_case_id
            LEFT JOIN grievances g ON g.id=lc.grievance_id
            WHERE h.status IN ('SCHEDULED','ADJOURNED')
              AND julianday(h.scheduled_at)>=julianday('now')
              AND julianday(h.scheduled_at)<=julianday('now','+24 hours')
              AND NOT EXISTS (
                SELECT 1 FROM case_activity a
                WHERE a.legal_case_id=h.legal_case_id
                  AND a.event_type='HEARING_REMINDER_SENT'
                  AND a.message LIKE '%' || h.id || '%'
              )
            LIMIT 200
            """);
        var reminded = 0;
        foreach (var row in upcoming)
        {
            var hearingId = Convert.ToString(row["id"], CultureInfo.InvariantCulture)!;
            var caseId = Convert.ToString(row["legal_case_id"], CultureInfo.InvariantCulture)!;
            var caseNumber = Convert.ToString(row["case_number"], CultureInfo.InvariantCulture) ?? caseId;
            var title = Convert.ToString(row["title"], CultureInfo.InvariantCulture) ?? "Hearing";
            var scheduledAt = Convert.ToString(row["scheduled_at"], CultureInfo.InvariantCulture) ?? string.Empty;
            var msg = $"Reminder: Hearing '{title}' for case {caseNumber} is scheduled at {scheduledAt}.";

            if (row["current_assignee_id"] is string assignee && !string.IsNullOrWhiteSpace(assignee))
                notifications.Enqueue(new NotificationInput(assignee, null, row["grievance_id"] as string, "HEARING_REMINDER", "Upcoming hearing reminder", msg));
            if (row["public_user_id"] is string publicUser && !string.IsNullOrWhiteSpace(publicUser))
                notifications.Enqueue(new NotificationInput(null, publicUser, row["grievance_id"] as string, "HEARING_REMINDER", "Upcoming hearing reminder", msg));
            if (row["contact_mobile"] is string mobile && !string.IsNullOrWhiteSpace(mobile))
            {
                try { await notifications.DispatchDirectAsync("SMS", mobile, "HEARING_REMINDER", "Upcoming hearing reminder", msg, hearingId, cancellationToken); } catch { }
            }
            if (row["requester_email"] is string email && !string.IsNullOrWhiteSpace(email))
            {
                try { await notifications.DispatchDirectAsync("EMAIL", email, "HEARING_REMINDER", "Upcoming hearing reminder", msg, hearingId, cancellationToken); } catch { }
            }

            db.Execute(
                "INSERT INTO case_activity (id,legal_case_id,event_type,message,actor_internal_user_id) VALUES (?,?,?,?,NULL)",
                Ids.New("CACT"), caseId, "HEARING_REMINDER_SENT", $"Automated hearing reminder sent for {hearingId}.");
            reminded++;
        }
        return new { @checked = upcoming.Count, reminded };
    }

    public object Detail(Dictionary<string, object?> row, bool includeWebex)
    {
        var id = Convert.ToString(row["id"], CultureInfo.InvariantCulture)!;
        var result = new Dictionary<string, object?>(row, StringComparer.Ordinal);

        result["hearings"] = db.All(
            """
            SELECT h.id,h.legal_case_id AS legalCaseId,h.title,h.agenda,h.scheduled_at AS scheduledAt,h.duration_minutes AS durationMinutes,
                   h.mode,h.venue,h.meeting_provider AS meetingProvider,h.meeting_id AS meetingId,h.meeting_number AS meetingNumber,
                   h.meeting_link AS meetingLink,h.meeting_password AS meetingPassword,h.status,h.adjourned_to AS adjournedTo,
                   h.proceedings_summary AS proceedingsSummary,h.completed_at AS completedAt,h.created_at AS createdAt,h.updated_at AS updatedAt
            FROM case_hearings h WHERE h.legal_case_id=? ORDER BY h.scheduled_at
            """, id);

        result["proceedings"] = db.All(
            """
            SELECT p.id,p.legal_case_id AS legalCaseId,p.hearing_id AS hearingId,p.note,
                   u.full_name AS createdByName,p.created_at AS createdAt
            FROM case_proceedings p JOIN users u ON u.id=p.created_by_internal_user_id
            WHERE p.legal_case_id=? ORDER BY p.created_at DESC
            """, id);

        result["orders"] = db.All(
            """
            SELECT o.id,o.legal_case_id AS legalCaseId,o.hearing_id AS hearingId,o.order_number AS orderNumber,
                   o.order_type AS orderType,o.order_date AS orderDate,o.title,o.summary,
                   u.full_name AS createdByName,o.created_at AS createdAt
            FROM case_orders o JOIN users u ON u.id=o.created_by_internal_user_id
            WHERE o.legal_case_id=? ORDER BY o.order_date DESC,o.created_at DESC
            """, id);

        result["activities"] = db.All(
            """
            SELECT a.id,a.event_type AS eventType,a.message,u.full_name AS actorName,a.created_at AS createdAt
            FROM case_activity a LEFT JOIN users u ON u.id=a.actor_internal_user_id
            WHERE a.legal_case_id=? ORDER BY a.created_at
            """, id);

        result["hearingMessageLogs"] = db.All(
            """
            SELECT m.id,m.hearing_id AS hearingId,m.channel,m.method,m.recipient_mobile AS recipientMobile,m.message,m.status,
                   m.created_by_internal_user_id AS createdBy,m.sent_at AS sentAt,m.created_at AS createdAt
            FROM case_hearing_message_logs m
            WHERE m.hearing_id IN (SELECT id FROM case_hearings WHERE legal_case_id=?)
            ORDER BY m.created_at DESC
            """, id);

        if (includeWebex) result["webexConfigured"] = webex.IsConfigured;
        return result;
    }

    public object Create(Actor actor, string title, string caseType, string? courtName, string? filingDate, string? petitioner,
        string? respondent, string? contactMobile, string description, string jurisdictionId, string? grievanceId)
    {
        if (!actor.Has("CASEMGMT_CREATE")) throw AppException.Forbidden();
        EnsureScope(actor, jurisdictionId);

        if (grievanceId is not null)
        {
            var grievance = grievanceCases.AssertInternalAccess(actor, grievanceId);
            if (Convert.ToString(grievance["organization_id"], CultureInfo.InvariantCulture) != actor.OrganizationId)
                throw AppException.Forbidden("The linked grievance belongs to another organisation.");
            if (!grievanceCases.JurisdictionContains(jurisdictionId, Convert.ToString(grievance["jurisdiction_id"], CultureInfo.InvariantCulture)!))
                throw AppException.Conflict("The legal case jurisdiction must include the linked grievance jurisdiction.");
        }

        var id = Ids.New("CASE");
        var number = $"UPCASE-{DateTime.UtcNow.Year}-{DateTimeOffset.UtcNow.ToUnixTimeMilliseconds().ToString(CultureInfo.InvariantCulture)[^8..]}";
        var mobile = string.IsNullOrWhiteSpace(contactMobile) ? null : NormalizeMobile(contactMobile);

        db.Transaction((connection, transaction) =>
        {
            db.Execute(connection, transaction,
                """
                INSERT INTO legal_cases
                (id,case_number,organization_id,grievance_id,jurisdiction_id,title,case_type,court_name,filing_date,petitioner,respondent,contact_mobile,description,status,current_assignee_id,created_by_internal_user_id)
                VALUES (?,?,?,?,?,?,?,?,?,?,?,?,?,'OPEN',?,?)
                """,
                id, number, actor.OrganizationId, grievanceId, jurisdictionId, title.Trim(), caseType.Trim(),
                string.IsNullOrWhiteSpace(courtName) ? null : courtName.Trim(), string.IsNullOrWhiteSpace(filingDate) ? null : filingDate,
                petitioner?.Trim(), respondent?.Trim(), mobile, description.Trim(), actor.Sub, actor.Sub);

            db.Execute(connection, transaction,
                "INSERT INTO case_activity (id,legal_case_id,event_type,message,actor_internal_user_id) VALUES (?,?,?,?,?)",
                Ids.New("CACT"), id, "CASE_CREATED", "Legal case created.", actor.Sub);
        });

        return Detail(FindCase(id)!, true);
    }

    public object Update(Actor actor, string idOrNumber, string? title, string? caseType, string? courtName, string? filingDate,
        string? petitioner, string? respondent, string? contactMobile, string? description, string? status, string? jurisdictionId)
    {
        if (!actor.Has("CASEMGMT_UPDATE")) throw AppException.Forbidden();
        var row = AssertAccess(actor, idOrNumber);
        var id = Convert.ToString(row["id"], CultureInfo.InvariantCulture)!;
        var currentStatus = Convert.ToString(row["status"], CultureInfo.InvariantCulture)!;

        if (currentStatus is "CLOSED" or "DISPOSED")
            throw AppException.Conflict("A disposed or closed legal case cannot be edited.");

        var nextJurisdiction = jurisdictionId ?? Convert.ToString(row["jurisdiction_id"], CultureInfo.InvariantCulture)!;
        EnsureScope(actor, nextJurisdiction);
        if (status is not null) AssertStatusTransition(currentStatus, status);

        if (filingDate is not null && !DateTimeOffset.TryParse(filingDate, CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind, out _))
            throw AppException.Validation(new { filingDate = new[] { "Enter a valid date." } });

        var mobile = contactMobile is null ? Convert.ToString(row["contact_mobile"], CultureInfo.InvariantCulture) :
            (string.IsNullOrWhiteSpace(contactMobile) ? null : NormalizeMobile(contactMobile));

        db.Execute(
            """
            UPDATE legal_cases SET title=?,case_type=?,court_name=?,filing_date=?,petitioner=?,respondent=?,contact_mobile=?,
                description=?,status=?,jurisdiction_id=?,
                closed_at=CASE WHEN ? IN ('CLOSED','DISPOSED') THEN COALESCE(closed_at,CURRENT_TIMESTAMP) ELSE closed_at END,
                updated_at=CURRENT_TIMESTAMP WHERE id=?
            """,
            string.IsNullOrWhiteSpace(title) ? row["title"] : title.Trim(),
            string.IsNullOrWhiteSpace(caseType) ? row["case_type"] : caseType.Trim(),
            string.IsNullOrWhiteSpace(courtName) ? row["court_name"] : courtName.Trim(),
            filingDate ?? row["filing_date"], petitioner ?? row["petitioner"], respondent ?? row["respondent"], mobile,
            string.IsNullOrWhiteSpace(description) ? row["description"] : description.Trim(),
            status ?? currentStatus, nextJurisdiction, status ?? currentStatus, id);

        db.Execute("INSERT INTO case_activity (id,legal_case_id,event_type,message,actor_internal_user_id) VALUES (?,?,?,?,?)",
            Ids.New("CACT"), id, "CASE_UPDATED",
            status is null ? "Legal case details updated." : $"Case status changed from {currentStatus} to {status}.", actor.Sub);

        return Detail(FindCase(id)!, true);
    }

    public async Task<object> CreateHearingAsync(Actor actor, string caseIdOrNumber, string title, string? agenda, string scheduledAt,
        int durationMinutes, string mode, string? venue, string provider, string? meetingLink, CancellationToken cancellationToken)
    {
        if (!actor.Has("HEARING_CREATE")) throw AppException.Forbidden();
        var row = AssertAccess(actor, caseIdOrNumber);
        var caseId = Convert.ToString(row["id"], CultureInfo.InvariantCulture)!;
        var start = ParseFutureDate(scheduledAt);
        if (durationMinutes is < 15 or > 480)
            throw AppException.Validation(new { durationMinutes = new[] { "Duration must be between 15 and 480 minutes." } });
        var end = start.AddMinutes(durationMinutes);

        ValidateMeeting(mode, provider, meetingLink);
        WebexMeetingResult? meeting = null;
        if (mode == "ONLINE" && provider == "WEBEX")
        {
            if (!webex.IsConfigured) throw AppException.Conflict("Webex integration is not configured. Use a manual meeting link instead.");
            meeting = await webex.CreateAsync(
                $"{Convert.ToString(row["case_number"], CultureInfo.InvariantCulture)} - {title.Trim()}",
                agenda ?? title,
                start, end, cancellationToken);
        }

        var id = Ids.New("HRG");
        var link = meeting?.MeetingLink ?? (provider == "MANUAL" ? meetingLink : null);

        db.Transaction((connection, transaction) =>
        {
            db.Execute(connection, transaction,
                """
                INSERT INTO case_hearings
                (id,legal_case_id,title,agenda,scheduled_at,duration_minutes,mode,venue,meeting_provider,meeting_id,meeting_number,meeting_link,meeting_password,status,created_by_internal_user_id,updated_by_internal_user_id)
                VALUES (?,?,?,?,?,?,?,?,?,?,?,?,?,'SCHEDULED',?,?)
                """,
                id, caseId, title.Trim(), agenda?.Trim(), start.ToString("O", CultureInfo.InvariantCulture), durationMinutes, mode,
                mode == "PHYSICAL" ? venue?.Trim() : null, mode == "ONLINE" ? provider : "NONE",
                meeting?.MeetingId, meeting?.MeetingNumber, link, meeting?.Password, actor.Sub, actor.Sub);

            db.Execute(connection, transaction,
                "INSERT INTO case_activity (id,legal_case_id,event_type,message,actor_internal_user_id) VALUES (?,?,?,?,?)",
                Ids.New("CACT"), caseId, "HEARING_SCHEDULED", $"Hearing scheduled for {start:yyyy-MM-dd HH:mm}.", actor.Sub);
        });

        return Detail(FindCase(caseId)!, true);
    }

    public async Task<object> UpdateHearingAsync(Actor actor, string caseIdOrNumber, string hearingId, string? title, string? agenda,
        string? scheduledAt, int? durationMinutes, string? mode, string? venue, string? provider, string? meetingLink,
        string? status, string? adjournedTo, string? proceedingsSummary, CancellationToken cancellationToken)
    {
        if (!actor.Has("HEARING_UPDATE") && status != "COMPLETED") throw AppException.Forbidden();
        if (status == "COMPLETED" && !actor.Has("HEARING_COMPLETE")) throw AppException.Forbidden();

        var caseRow = AssertAccess(actor, caseIdOrNumber);
        var hearing = db.One("SELECT * FROM case_hearings WHERE id=? AND legal_case_id=?", hearingId, caseRow["id"])
            ?? throw AppException.NotFound("Hearing not found.");

        var currentStatus = Convert.ToString(hearing["status"], CultureInfo.InvariantCulture)!;
        if (currentStatus is "COMPLETED" or "CANCELLED")
            throw AppException.Conflict("Completed or cancelled hearings cannot be edited.");

        var nextScheduled = scheduledAt is null
            ? DateTimeOffset.Parse(Convert.ToString(hearing["scheduled_at"], CultureInfo.InvariantCulture)!, CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind)
            : ParseFutureDate(scheduledAt);
        var nextDuration = durationMinutes ?? Convert.ToInt32(hearing["duration_minutes"], CultureInfo.InvariantCulture);
        if (nextDuration is < 15 or > 480) throw AppException.Validation(new { durationMinutes = new[] { "Duration must be between 15 and 480 minutes." } });

        var nextMode = mode ?? Convert.ToString(hearing["mode"], CultureInfo.InvariantCulture)!;
        var nextProvider = nextMode == "PHYSICAL" ? "NONE" : (provider ?? Convert.ToString(hearing["meeting_provider"], CultureInfo.InvariantCulture)!);
        var existingLink = Convert.ToString(hearing["meeting_link"], CultureInfo.InvariantCulture);
        var nextLink = meetingLink ?? existingLink;
        ValidateMeeting(nextMode, nextProvider, nextLink);

        var nextEnd = nextScheduled.AddMinutes(nextDuration);
        var meetingId = Convert.ToString(hearing["meeting_id"], CultureInfo.InvariantCulture);
        string? meetingNumber = Convert.ToString(hearing["meeting_number"], CultureInfo.InvariantCulture);
        string? meetingPassword = Convert.ToString(hearing["meeting_password"], CultureInfo.InvariantCulture);

        if (nextMode == "ONLINE" && !actor.Has("HEARING_MEETING_MANAGE"))
            throw AppException.Forbidden("Meeting-link management permission is required for online hearings.");

        if (nextMode == "ONLINE" && nextProvider == "WEBEX")
        {
            if (!webex.IsConfigured) throw AppException.Conflict("Webex integration is not configured. Use a manual meeting link instead.");
            if (string.IsNullOrWhiteSpace(meetingId))
            {
                var created = await webex.CreateAsync(
                    $"{Convert.ToString(caseRow["case_number"], CultureInfo.InvariantCulture)} - {(title ?? Convert.ToString(hearing["title"], CultureInfo.InvariantCulture))}",
                    agenda ?? Convert.ToString(hearing["agenda"], CultureInfo.InvariantCulture) ?? string.Empty,
                    nextScheduled, nextEnd, cancellationToken);
                meetingId = created.MeetingId;
                meetingNumber = created.MeetingNumber;
                nextLink = created.MeetingLink;
                meetingPassword = created.Password;
            }
            else
            {
                await webex.UpdateAsync(
                    meetingId,
                    $"{Convert.ToString(caseRow["case_number"], CultureInfo.InvariantCulture)} - {(title ?? Convert.ToString(hearing["title"], CultureInfo.InvariantCulture))}",
                    agenda ?? Convert.ToString(hearing["agenda"], CultureInfo.InvariantCulture) ?? string.Empty,
                    nextScheduled, nextEnd, cancellationToken);
            }
        }

        if (nextProvider == "MANUAL") meetingId = null;
        if (nextProvider == "NONE") { meetingId = null; meetingNumber = null; nextLink = null; meetingPassword = null; }

        if (status is not null) AssertHearingStatusTransition(currentStatus, status);
        DateTimeOffset? effectiveAdjournedTo = null;
        if (status == "ADJOURNED" && string.IsNullOrWhiteSpace(adjournedTo))
            throw AppException.Validation(new { adjournedTo = new[] { "An adjourned hearing must have a new date and time." } });
        if (adjournedTo is not null)
        {
            if (!DateTimeOffset.TryParse(adjournedTo, CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind, out var parsedAdjournedTo))
                throw AppException.Validation(new { adjournedTo = new[] { "Enter a valid date and time." } });
            if (status == "ADJOURNED" && parsedAdjournedTo <= DateTimeOffset.UtcNow)
                throw AppException.Conflict("The adjourned hearing must be scheduled in the future.");
            effectiveAdjournedTo = parsedAdjournedTo;
        }

        var finalStatus = status ?? currentStatus;
        var finalScheduled = finalStatus == "ADJOURNED" && effectiveAdjournedTo.HasValue
            ? effectiveAdjournedTo.Value
            : nextScheduled;
        db.Execute(
            """
            UPDATE case_hearings SET title=?,agenda=?,scheduled_at=?,duration_minutes=?,mode=?,venue=?,meeting_provider=?,
                meeting_id=?,meeting_number=?,meeting_link=?,meeting_password=?,status=?,adjourned_to=?,proceedings_summary=?,
                updated_by_internal_user_id=?,completed_at=CASE WHEN ?='COMPLETED' THEN COALESCE(completed_at,CURRENT_TIMESTAMP) ELSE completed_at END,
                updated_at=CURRENT_TIMESTAMP WHERE id=?
            """,
            string.IsNullOrWhiteSpace(title) ? hearing["title"] : title.Trim(),
            agenda ?? hearing["agenda"], finalScheduled.ToString("O", CultureInfo.InvariantCulture), nextDuration, nextMode,
            nextMode == "PHYSICAL" ? (venue ?? hearing["venue"]) : null, nextMode == "ONLINE" ? nextProvider : "NONE",
            meetingId, meetingNumber, nextLink, meetingPassword, finalStatus, adjournedTo ?? hearing["adjourned_to"],
            proceedingsSummary ?? hearing["proceedings_summary"], actor.Sub, finalStatus, hearingId);

        var eventType = finalStatus == "ADJOURNED" ? "HEARING_ADJOURNED" : finalStatus == "COMPLETED" ? "HEARING_COMPLETED" : "HEARING_UPDATED";
        var message = finalStatus == "ADJOURNED" ? $"Hearing adjourned to {adjournedTo}." : finalStatus == "COMPLETED" ? "Hearing completed." : "Hearing details updated.";
        db.Execute("INSERT INTO case_activity (id,legal_case_id,event_type,message,actor_internal_user_id) VALUES (?,?,?,?,?)",
            Ids.New("CACT"), caseRow["id"], eventType, message, actor.Sub);

        return Detail(FindCase(Convert.ToString(caseRow["id"], CultureInfo.InvariantCulture)!)!, true);
    }

    public object AddProceeding(Actor actor, string caseIdOrNumber, string hearingId, string note)
    {
        if (!actor.Has("PROCEEDING_ADD")) throw AppException.Forbidden();
        var row = AssertAccess(actor, caseIdOrNumber);
        _ = db.One("SELECT id FROM case_hearings WHERE id=? AND legal_case_id=?", hearingId, row["id"])
            ?? throw AppException.NotFound("Hearing not found.");
        if (string.IsNullOrWhiteSpace(note)) throw AppException.Validation(new { note = new[] { "Proceeding note is required." } });

        db.Execute("INSERT INTO case_proceedings (id,legal_case_id,hearing_id,note,created_by_internal_user_id) VALUES (?,?,?,?,?)",
            Ids.New("PROC"), row["id"], hearingId, note.Trim(), actor.Sub);
        db.Execute("UPDATE case_hearings SET proceedings_summary=?,updated_at=CURRENT_TIMESTAMP WHERE id=?", note.Trim(), hearingId);
        db.Execute("INSERT INTO case_activity (id,legal_case_id,event_type,message,actor_internal_user_id) VALUES (?,?,?,?,?)",
            Ids.New("CACT"), row["id"], "PROCEEDING_ADDED", "Hearing proceeding added.", actor.Sub);

        return Detail(FindCase(Convert.ToString(row["id"], CultureInfo.InvariantCulture)!)!, true);
    }

    public object AddOrder(Actor actor, string caseIdOrNumber, string? hearingId, string? orderNumber, string orderType, string orderDate, string title, string summary)
    {
        if (!actor.Has("ORDER_MANAGE")) throw AppException.Forbidden();
        var row = AssertAccess(actor, caseIdOrNumber);
        if (hearingId is not null)
            _ = db.One("SELECT id FROM case_hearings WHERE id=? AND legal_case_id=?", hearingId, row["id"]) ?? throw AppException.NotFound("Hearing not found.");
        if (!DateTimeOffset.TryParse(orderDate, CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind, out _))
            throw AppException.Validation(new { orderDate = new[] { "Enter a valid order date." } });
        if (string.IsNullOrWhiteSpace(orderType) || string.IsNullOrWhiteSpace(title) || string.IsNullOrWhiteSpace(summary))
            throw AppException.Validation(new { order = new[] { "Order type, title and summary are required." } });

        db.Execute(
            "INSERT INTO case_orders (id,legal_case_id,hearing_id,order_number,order_type,order_date,title,summary,created_by_internal_user_id) VALUES (?,?,?,?,?,?,?,?,?)",
            Ids.New("ORD"), row["id"], hearingId, orderNumber?.Trim(), orderType.Trim(), orderDate, title.Trim(), summary.Trim(), actor.Sub);
        db.Execute("INSERT INTO case_activity (id,legal_case_id,event_type,message,actor_internal_user_id) VALUES (?,?,?,?,?)",
            Ids.New("CACT"), row["id"], "ORDER_RECORDED", $"Order recorded: {title.Trim()}.", actor.Sub);

        return Detail(FindCase(Convert.ToString(row["id"], CultureInfo.InvariantCulture)!)!, true);
    }

    public object BuildWhatsApp(Actor actor, string caseIdOrNumber, string hearingId, string? recipientMobile)
    {
        if (!actor.Has("HEARING_INVITE")) throw AppException.Forbidden();
        var row = AssertAccess(actor, caseIdOrNumber);
        var hearing = db.One("SELECT * FROM case_hearings WHERE id=? AND legal_case_id=?", hearingId, row["id"])
            ?? throw AppException.NotFound("Hearing not found.");

        var mobile = recipientMobile ?? Convert.ToString(row["contact_mobile"], CultureInfo.InvariantCulture);
        if (string.IsNullOrWhiteSpace(mobile) && row["grievance_id"] is not null)
            mobile = Convert.ToString(db.Scalar("SELECT requester_mobile FROM grievances WHERE id=?", row["grievance_id"]), CultureInfo.InvariantCulture);
        mobile = NormalizeMobile(mobile);

        var scheduled = DateTimeOffset.Parse(Convert.ToString(hearing["scheduled_at"], CultureInfo.InvariantCulture)!, CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind);
        var meetingOrVenue = Convert.ToString(hearing["mode"], CultureInfo.InvariantCulture) == "ONLINE"
            ? $"Meeting link: {Convert.ToString(hearing["meeting_link"], CultureInfo.InvariantCulture) ?? "Not available"}"
            : $"Venue: {Convert.ToString(hearing["venue"], CultureInfo.InvariantCulture) ?? "Not specified"}";

        var message = $"""
Case hearing invitation

Case: {row["case_number"]}
Subject: {hearing["title"]}
Date: {scheduled:dd MMM yyyy}
Time: {scheduled:hh:mm tt} IST
Mode: {hearing["mode"]}
{meetingOrVenue}

Please keep this message for reference.
""";

        var digits = mobile.StartsWith("91", StringComparison.Ordinal) ? mobile : $"91{mobile}";
        return new { recipientMobile = mobile, message, whatsappUrl = $"https://wa.me/{digits}?text={Uri.EscapeDataString(message)}" };
    }

    public object LogWhatsApp(Actor actor, string caseIdOrNumber, string hearingId, string recipientMobile, string message, string method, string status)
    {
        if (!actor.Has("HEARING_INVITE")) throw AppException.Forbidden();
        var row = AssertAccess(actor, caseIdOrNumber);
        _ = db.One("SELECT id FROM case_hearings WHERE id=? AND legal_case_id=?", hearingId, row["id"])
            ?? throw AppException.NotFound("Hearing not found.");
        if (method is not ("MANUAL" or "SCRIPT")) throw AppException.Validation(new { method = new[] { "Expected MANUAL or SCRIPT." } });
        if (status is not ("PREPARED" or "SENT" or "FAILED")) throw AppException.Validation(new { status = new[] { "Expected PREPARED, SENT or FAILED." } });

        var mobile = NormalizeMobile(recipientMobile);
        db.Execute(
            "INSERT INTO case_hearing_message_logs (id,hearing_id,method,recipient_mobile,message,status,created_by_internal_user_id,sent_at) VALUES (?,?,?,?,?,?,?,CASE WHEN ?='SENT' THEN CURRENT_TIMESTAMP ELSE NULL END)",
            Ids.New("WMSG"), hearingId, method, mobile, message.Trim(), status, actor.Sub, status);
        return Detail(FindCase(Convert.ToString(row["id"], CultureInfo.InvariantCulture)!)!, true);
    }

    private bool IsAssignedLegalAdviser(string userId, string caseId)
        => db.Scalar(
            "SELECT 1 FROM legal_case_adviser_assignments a JOIN legal_advisers la ON la.id=a.legal_adviser_id WHERE a.legal_case_id=? AND a.status IN ('ACTIVE','COMPLETED','CLOSED') AND la.user_id=? AND la.is_active=1 LIMIT 1",
            caseId, userId) is not null;

    private Dictionary<string, object?>? FindCase(string idOrNumber)
        => db.One(
            """
            SELECT lc.*,j.name AS jurisdiction_name,u.full_name AS assignee_name
            FROM legal_cases lc
            JOIN jurisdiction_units j ON j.id=lc.jurisdiction_id
            LEFT JOIN users u ON u.id=lc.current_assignee_id
            WHERE lc.id=? OR lc.case_number=?
            """, idOrNumber, idOrNumber);

    private void EnsureScope(Actor actor, string jurisdictionId)
    {
        var scope = db.One("SELECT organization_id,is_active FROM jurisdiction_units WHERE id=?", jurisdictionId)
            ?? throw AppException.NotFound("Jurisdiction not found.");

        if (Convert.ToInt32(scope["is_active"], CultureInfo.InvariantCulture) != 1 ||
            Convert.ToString(scope["organization_id"], CultureInfo.InvariantCulture) != actor.OrganizationId)
            throw AppException.Conflict("Selected jurisdiction is not active in your organisation.");

        if (actor.JurisdictionId is not null && !actor.Has("CASEMGMT_VIEW_STATE") &&
            !grievanceCases.JurisdictionContains(actor.JurisdictionId, jurisdictionId))
            throw AppException.Forbidden("The jurisdiction is outside your permitted scope.");
    }

    private static DateTimeOffset ParseFutureDate(string value)
    {
        if (!DateTimeOffset.TryParse(value, CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind, out var date))
            throw AppException.Validation(new { scheduledAt = new[] { "Enter a valid date and time." } });
        if (date <= DateTimeOffset.UtcNow)
            throw AppException.Conflict("The scheduled hearing must be in the future.");
        return date;
    }

    private static void ValidateMeeting(string mode, string provider, string? meetingLink)
    {
        if (mode is not ("PHYSICAL" or "ONLINE")) throw AppException.Validation(new { mode = new[] { "Expected PHYSICAL or ONLINE." } });
        if (mode == "PHYSICAL" && provider != "NONE") throw AppException.Validation(new { provider = new[] { "Physical hearings must not use a meeting provider." } });
        if (mode == "ONLINE" && provider is not ("WEBEX" or "MANUAL")) throw AppException.Validation(new { provider = new[] { "Expected WEBEX or MANUAL." } });
        if (mode == "ONLINE" && provider == "MANUAL" && !ValidHttpUrl(meetingLink))
            throw AppException.Validation(new { meetingLink = new[] { "Enter a valid http or https meeting link." } });
    }

    private static bool ValidHttpUrl(string? value)
        => Uri.TryCreate(value, UriKind.Absolute, out var uri) && uri.Scheme is "http" or "https";

    private static string NormalizeMobile(string? value)
    {
        var digits = Regex.Replace(value ?? string.Empty, "\\D", "");
        if (digits.StartsWith("91", StringComparison.Ordinal) && digits.Length == 12) digits = digits[2..];
        if (digits.Length != 10) throw AppException.Validation(new { recipientMobile = new[] { "Enter a valid 10-digit Indian mobile number." } });
        return digits;
    }

    private static void AssertStatusTransition(string current, string next)
    {
        if (next is not ("OPEN" or "ACTIVE" or "DISPOSED" or "CLOSED"))
            throw AppException.Validation(new { status = new[] { "Invalid legal case status." } });

        var valid = (current, next) switch
        {
            ("OPEN", "ACTIVE") or ("OPEN", "CLOSED") => true,
            ("ACTIVE", "DISPOSED") or ("ACTIVE", "CLOSED") => true,
            _ => current == next
        };
        if (!valid) throw AppException.Conflict($"Cannot change legal case status from {current} to {next}.");
    }

    private static void AssertHearingStatusTransition(string current, string next)
    {
        if (next is not ("SCHEDULED" or "ADJOURNED" or "COMPLETED" or "CANCELLED"))
            throw AppException.Validation(new { status = new[] { "Invalid hearing status." } });

        var valid = (current, next) switch
        {
            ("SCHEDULED", "ADJOURNED") or ("SCHEDULED", "COMPLETED") or ("SCHEDULED", "CANCELLED") => true,
            ("ADJOURNED", "SCHEDULED") or ("ADJOURNED", "COMPLETED") or ("ADJOURNED", "CANCELLED") => true,
            _ => current == next
        };
        if (!valid) throw AppException.Conflict($"Cannot change hearing status from {current} to {next}.");
    }
}
