using System.Globalization;

namespace Grievance.Application.Services;

public sealed record LegalAdviserInput(
    string AdviserType,
    string Name,
    string? EnrollmentNumber,
    string? BarCouncil,
    string? Specialization,
    string? Mobile,
    string? Email,
    string? Address,
    string JurisdictionId,
    string? UserId,
    string? Notes);

public sealed record LegalOpinionInput(
    string LegalCaseId,
    string? LegalAdviserId,
    string Subject,
    string OpinionText,
    string? Recommendation,
    string Status);

public sealed record LegalActionInput(
    string LegalCaseId,
    string? LegalAdviserId,
    string? HearingId,
    string ActionType,
    string Title,
    string Description,
    string? DueDate,
    string Status,
    int ProgressPercentage);

public sealed class LegalManagementService(IDb db, LegalCaseService legalCases, CaseService grievances)
{
    public object ListAdvisers(Actor actor, IReadOnlyDictionary<string, string> query)
    {
        RequireAny(actor, "LEGAL_MASTER_VIEW", "LEGAL_MASTER_MANAGE", "LEGAL_VIEW_ASSIGNED", "LEGAL_VIEW_JURISDICTION", "LEGAL_VIEW_STATE");
        var page = Math.Max(1, Int(query, "page", 1));
        var pageSize = Math.Clamp(Int(query, "pageSize", 25), 1, 100);
        var where = new List<string> { "a.organization_id=?" };
        var values = new List<object?> { actor.OrganizationId };
        ApplyAdviserScope(actor, where, values);
        var caseScope = CaseScope(actor, "lc");

        var adviserType = Get(query, "adviserType");
        var active = Get(query, "active");
        var search = Get(query, "search");
        if (!string.IsNullOrWhiteSpace(adviserType)) { where.Add("a.adviser_type=?"); values.Add(adviserType); }
        if (!string.IsNullOrWhiteSpace(active) && bool.TryParse(active, out var isActive)) { where.Add("a.is_active=?"); values.Add(isActive ? 1 : 0); }
        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = "%" + search.Trim() + "%";
            where.Add("(a.name LIKE ? OR a.enrollment_number LIKE ? OR a.bar_council LIKE ? OR a.specialization LIKE ? OR a.mobile LIKE ?)");
            values.AddRange([term, term, term, term, term]);
        }

        var clause = string.Join(" AND ", where);
        var total = db.Long("SELECT COUNT(*) FROM legal_advisers a WHERE " + clause, values.ToArray());
        var activeAssignmentCount = "(SELECT COUNT(*) FROM legal_case_adviser_assignments x JOIN legal_cases lc ON lc.id=x.legal_case_id WHERE x.legal_adviser_id=a.id AND x.status='ACTIVE' AND " + caseScope.Sql + ") AS activeAssignmentCount";
        var assignmentCount = "(SELECT COUNT(*) FROM legal_case_adviser_assignments x JOIN legal_cases lc ON lc.id=x.legal_case_id WHERE x.legal_adviser_id=a.id AND x.status IN ('ACTIVE','COMPLETED','CLOSED') AND " + caseScope.Sql + ") AS assignmentCount";
        var rowsSql = $"""
            SELECT a.id,a.adviser_type AS adviserType,a.name,a.enrollment_number AS enrollmentNumber,
                   a.bar_council AS barCouncil,a.specialization,a.mobile,a.email,a.address,
                   a.jurisdiction_id AS jurisdictionId,
                   (SELECT name FROM jurisdiction_units WHERE id=a.jurisdiction_id) AS jurisdictionName,
                   a.user_id AS userId,u.full_name AS userName,u.username,
                   a.is_active AS isActive,a.notes,a.created_at AS createdAt,a.updated_at AS updatedAt,
                   {activeAssignmentCount},
                   {assignmentCount}
            FROM legal_advisers a
            LEFT JOIN users u ON u.id=a.user_id
            """;
        rowsSql += " WHERE " + clause + " ORDER BY a.is_active DESC,a.name LIMIT ? OFFSET ?";
        var rows = db.All(rowsSql, caseScope.Values.Concat(caseScope.Values).Concat(values).Concat(new object?[] { pageSize, (page - 1) * pageSize }).ToArray());

        return new { items = rows, pagination = new { page, pageSize, total, totalPages = Math.Max(1, (int)Math.Ceiling(total / (double)pageSize)) } };
    }

    public object AdviserDetail(Actor actor, string adviserId)
    {
        var adviser = AssertAdviserAccess(actor, adviserId);
        var caseScope = CaseScope(actor, "lc");
        var assignmentsSql = """
            SELECT a.id,a.legal_case_id AS legalCaseId,lc.case_number AS caseNumber,lc.title AS caseTitle,
                   a.status,a.assigned_at AS assignedAt,a.ended_at AS endedAt,
                   a.current_progress_percentage AS currentProgressPercentage,a.closure_note AS closureNote,a.notes
            FROM legal_case_adviser_assignments a
            JOIN legal_cases lc ON lc.id=a.legal_case_id
            WHERE a.legal_adviser_id=?
            """.TrimEnd() + " AND " + caseScope.Sql + " ORDER BY a.updated_at DESC";
        var assignments = db.All(assignmentsSql, new object?[] { adviserId }.Concat(caseScope.Values).ToArray());
        var opinionsSql = """
            SELECT o.id,o.legal_case_id AS legalCaseId,lc.case_number AS caseNumber,o.subject,o.status,
                   o.submitted_at AS submittedAt,o.closed_at AS closedAt,o.created_at AS createdAt,o.updated_at AS updatedAt
            FROM legal_opinions o JOIN legal_cases lc ON lc.id=o.legal_case_id
            WHERE o.legal_adviser_id=?
            """.TrimEnd() + " AND " + caseScope.Sql + " ORDER BY o.updated_at DESC";
        var opinions = db.All(opinionsSql, new object?[] { adviserId }.Concat(caseScope.Values).ToArray());
        var actionsSql = """
            SELECT a.id,a.legal_case_id AS legalCaseId,lc.case_number AS caseNumber,a.action_type AS actionType,a.title,
                   a.due_date AS dueDate,a.status,a.progress_percentage AS progressPercentage,a.completed_at AS completedAt
            FROM legal_actions a JOIN legal_cases lc ON lc.id=a.legal_case_id
            WHERE a.legal_adviser_id=?
            """.TrimEnd() + " AND " + caseScope.Sql + " ORDER BY a.updated_at DESC";
        var actions = db.All(actionsSql, new object?[] { adviserId }.Concat(caseScope.Values).ToArray());
        return new { adviser, assignments, opinions, actions };
    }

    public object CreateAdviser(Actor actor, LegalAdviserInput input)
    {
        Require(actor, "LEGAL_MASTER_MANAGE");
        ValidateAdviserType(input.AdviserType);
        ValidateName(input.Name);
        var jurisdiction = ValidateJurisdiction(actor, input.JurisdictionId);
        if (!actor.Has("LEGAL_VIEW_STATE") && (actor.JurisdictionId is null || !grievances.JurisdictionContains(actor.JurisdictionId, jurisdiction)))
            throw AppException.Forbidden("The adviser jurisdiction is outside your permitted scope.");
        if (input.UserId is not null) ValidateLinkedUser(actor, input.UserId);

        var id = Ids.New("LAD");
        db.Execute(
            """
            INSERT INTO legal_advisers
            (id,organization_id,jurisdiction_id,adviser_type,name,enrollment_number,bar_council,specialization,mobile,email,address,user_id,is_active,notes,created_by_internal_user_id)
            VALUES (?,?,?,?,?,?,?,?,?,?,?,?,1,?,?)
            """,
            id, actor.OrganizationId, jurisdiction, input.AdviserType, input.Name.Trim(), Optional(input.EnrollmentNumber),
            Optional(input.BarCouncil), Optional(input.Specialization), Optional(input.Mobile), Optional(input.Email),
            Optional(input.Address), input.UserId, Optional(input.Notes), actor.Sub);
        return AdviserDetail(actor, id);
    }

    public object UpdateAdviser(Actor actor, string adviserId, LegalAdviserInput input, bool? isActive)
    {
        Require(actor, "LEGAL_MASTER_MANAGE");
        _ = AssertAdviserAccess(actor, adviserId);
        ValidateAdviserType(input.AdviserType);
        ValidateName(input.Name);
        var jurisdiction = ValidateJurisdiction(actor, input.JurisdictionId);
        if (!actor.Has("LEGAL_VIEW_STATE") && (actor.JurisdictionId is null || !grievances.JurisdictionContains(actor.JurisdictionId, jurisdiction)))
            throw AppException.Forbidden("The adviser jurisdiction is outside your permitted scope.");
        if (input.UserId is not null) ValidateLinkedUser(actor, input.UserId);

        db.Execute(
            """
            UPDATE legal_advisers
            SET jurisdiction_id=?,adviser_type=?,name=?,enrollment_number=?,bar_council=?,specialization=?,
                mobile=?,email=?,address=?,user_id=?,is_active=COALESCE(?,is_active),notes=?,updated_at=CURRENT_TIMESTAMP
            WHERE id=?
            """,
            jurisdiction, input.AdviserType, input.Name.Trim(), Optional(input.EnrollmentNumber), Optional(input.BarCouncil),
            Optional(input.Specialization), Optional(input.Mobile), Optional(input.Email), Optional(input.Address), input.UserId,
            isActive.HasValue ? (isActive.Value ? 1 : 0) : null, Optional(input.Notes), adviserId);
        return AdviserDetail(actor, adviserId);
    }

    public object Dashboard(Actor actor)
    {
        RequireAny(actor, "LEGAL_VIEW_ASSIGNED", "LEGAL_VIEW_JURISDICTION", "LEGAL_VIEW_STATE");
        var scope = CaseScope(actor, "lc");
        var total = db.Long("SELECT COUNT(*) FROM legal_cases lc WHERE " + scope.Sql, scope.Values.ToArray());
        var active = db.Long("SELECT COUNT(*) FROM legal_cases lc WHERE " + scope.Sql + " AND lc.status IN ('OPEN','ACTIVE')", scope.Values.ToArray());
        var pendingActions = db.Long("SELECT COUNT(*) FROM legal_actions a JOIN legal_cases lc ON lc.id=a.legal_case_id WHERE " + scope.Sql + " AND a.status IN ('OPEN','IN_PROGRESS')", scope.Values.ToArray());
        var submittedOpinions = db.Long("SELECT COUNT(*) FROM legal_opinions o JOIN legal_cases lc ON lc.id=o.legal_case_id WHERE " + scope.Sql + " AND o.status='SUBMITTED'", scope.Values.ToArray());
        var complianceActions = db.Long("SELECT COUNT(*) FROM legal_actions a JOIN legal_cases lc ON lc.id=a.legal_case_id WHERE " + scope.Sql + " AND UPPER(a.action_type)='COMPLIANCE' AND a.status IN ('OPEN','IN_PROGRESS')", scope.Values.ToArray());

        var hearings = db.All(
            "SELECT h.id,h.legal_case_id AS legalCaseId,lc.case_number AS caseNumber,lc.title AS caseTitle,h.title,h.scheduled_at AS scheduledAt,h.mode,h.venue,h.meeting_provider AS meetingProvider FROM case_hearings h JOIN legal_cases lc ON lc.id=h.legal_case_id WHERE " +
            scope.Sql + " AND h.status IN ('SCHEDULED','ADJOURNED') AND h.scheduled_at>=CURRENT_TIMESTAMP ORDER BY h.scheduled_at LIMIT 10",
            scope.Values.ToArray());

        var actions = db.All(
            "SELECT a.id,a.legal_case_id AS legalCaseId,lc.case_number AS caseNumber,a.action_type AS actionType,a.title,a.due_date AS dueDate,a.status,a.progress_percentage AS progressPercentage,la.name AS adviserName FROM legal_actions a JOIN legal_cases lc ON lc.id=a.legal_case_id JOIN legal_advisers la ON la.id=a.legal_adviser_id WHERE " +
            scope.Sql + " AND a.status IN ('OPEN','IN_PROGRESS') ORDER BY CASE WHEN a.due_date IS NULL THEN 1 ELSE 0 END,a.due_date LIMIT 25",
            scope.Values.ToArray());

        var cases = db.All(
            "SELECT lc.id,lc.case_number AS caseNumber,lc.title,lc.status,lc.jurisdiction_id AS jurisdictionId,(SELECT name FROM jurisdiction_units WHERE id=lc.jurisdiction_id) AS jurisdictionName,(SELECT MIN(h.scheduled_at) FROM case_hearings h WHERE h.legal_case_id=lc.id AND h.status IN ('SCHEDULED','ADJOURNED')) AS nextHearingAt FROM legal_cases lc WHERE " +
            scope.Sql + " ORDER BY nextHearingAt,lc.updated_at DESC LIMIT 50",
            scope.Values.ToArray());

        return new
        {
            summary = new { totalCases = total, activeCases = active, pendingActions, submittedOpinions, complianceActions },
            cases,
            upcomingHearings = hearings,
            pendingActionsList = actions,
            complianceVisibility = new { source = "legal actions tagged COMPLIANCE", pending = complianceActions }
        };
    }

    public object CaseDetail(Actor actor, string caseIdOrNumber)
    {
        var row = legalCases.AssertAccess(actor, caseIdOrNumber);
        var result = (Dictionary<string, object?>)legalCases.Detail(row, actor.Has("HEARING_VIEW"));
        var caseId = Convert.ToString(row["id"], CultureInfo.InvariantCulture)!;
        result["legalAdvisers"] = db.All(
            """
            SELECT a.id,a.legal_adviser_id AS legalAdviserId,la.adviser_type AS adviserType,la.name,
                   la.enrollment_number AS enrollmentNumber,la.specialization,a.status,a.assigned_at AS assignedAt,
                   a.ended_at AS endedAt,a.current_progress_percentage AS currentProgressPercentage,a.closure_note AS closureNote,a.notes
            FROM legal_case_adviser_assignments a JOIN legal_advisers la ON la.id=a.legal_adviser_id
            WHERE a.legal_case_id=? ORDER BY a.updated_at DESC
            """, caseId);
        result["legalOpinions"] = db.All(
            """
            SELECT o.id,o.legal_case_id AS legalCaseId,o.legal_adviser_id AS legalAdviserId,la.name AS adviserName,
                   o.subject,o.opinion_text AS opinionText,o.recommendation,o.status,o.submitted_at AS submittedAt,
                   o.closed_at AS closedAt,o.created_at AS createdAt,o.updated_at AS updatedAt
            FROM legal_opinions o JOIN legal_advisers la ON la.id=o.legal_adviser_id
            WHERE o.legal_case_id=? ORDER BY o.updated_at DESC
            """, caseId);
        result["legalActions"] = db.All(
            """
            SELECT a.id,a.legal_case_id AS legalCaseId,a.legal_adviser_id AS legalAdviserId,la.name AS adviserName,
                   a.hearing_id AS hearingId,a.action_type AS actionType,a.title,a.description,a.due_date AS dueDate,
                   a.status,a.progress_percentage AS progressPercentage,a.completed_at AS completedAt,a.created_at AS createdAt,a.updated_at AS updatedAt
            FROM legal_actions a JOIN legal_advisers la ON la.id=a.legal_adviser_id
            WHERE a.legal_case_id=? ORDER BY a.updated_at DESC
            """, caseId);
        result["legalProgress"] = db.All(
            """
            SELECT p.id,p.assignment_id AS assignmentId,p.progress_percentage AS progressPercentage,p.note,
                   p.created_by_internal_user_id AS createdBy,p.created_at AS createdAt
            FROM legal_adviser_progress_updates p JOIN legal_case_adviser_assignments a ON a.id=p.assignment_id
            WHERE a.legal_case_id=? ORDER BY p.created_at DESC LIMIT 100
            """, caseId);
        var compliance = db.Long("SELECT COUNT(*) FROM legal_actions WHERE legal_case_id=? AND UPPER(action_type)='COMPLIANCE' AND status IN ('OPEN','IN_PROGRESS')", caseId);
        result["complianceVisibility"] = new { source = "legal actions tagged COMPLIANCE", pending = compliance };
        return result;
    }

    public object ListAssignments(Actor actor, string caseIdOrNumber)
    {
        var row = legalCases.AssertAccess(actor, caseIdOrNumber);
        return db.All(
            """
            SELECT a.id,a.legal_case_id AS legalCaseId,a.legal_adviser_id AS legalAdviserId,la.adviser_type AS adviserType,
                   la.name,la.enrollment_number AS enrollmentNumber,la.specialization,la.user_id AS userId,a.status,
                   a.assigned_at AS assignedAt,a.ended_at AS endedAt,a.current_progress_percentage AS currentProgressPercentage,
                   a.closure_note AS closureNote,a.notes,a.updated_at AS updatedAt
            FROM legal_case_adviser_assignments a JOIN legal_advisers la ON la.id=a.legal_adviser_id
            WHERE a.legal_case_id=? ORDER BY a.updated_at DESC
            """, row["id"]);
    }

    public object Assign(Actor actor, string caseIdOrNumber, string adviserId, string? notes)
    {
        Require(actor, "LEGAL_ASSIGN");
        var row = legalCases.AssertAccess(actor, caseIdOrNumber);
        var caseJurisdiction = Convert.ToString(row["jurisdiction_id"], CultureInfo.InvariantCulture)!;
        var adviser = db.One("SELECT * FROM legal_advisers WHERE id=? AND organization_id=?", adviserId, actor.OrganizationId)
            ?? throw AppException.NotFound("Legal adviser not found.");
        if (Convert.ToInt32(adviser["is_active"], CultureInfo.InvariantCulture) != 1) throw AppException.Conflict("An inactive advocate or legal adviser cannot be assigned.");
        var adviserJurisdiction = Convert.ToString(adviser["jurisdiction_id"], CultureInfo.InvariantCulture)!;
        if (!actor.Has("LEGAL_VIEW_STATE") && (actor.JurisdictionId is null || !grievances.JurisdictionContains(actor.JurisdictionId, adviserJurisdiction)))
            throw AppException.Forbidden("The adviser is outside your permitted jurisdiction.");
        if (!grievances.JurisdictionContains(adviserJurisdiction, caseJurisdiction) && !grievances.JurisdictionContains(caseJurisdiction, adviserJurisdiction))
            throw AppException.Conflict("The adviser jurisdiction does not cover the legal case jurisdiction.");
        if (db.One("SELECT id FROM legal_case_adviser_assignments WHERE legal_case_id=? AND legal_adviser_id=? AND status='ACTIVE'", row["id"], adviserId) is not null)
            throw AppException.Conflict("This adviser is already actively assigned to the case.");

        db.Execute(
            "INSERT INTO legal_case_adviser_assignments (id,legal_case_id,legal_adviser_id,status,assigned_by_internal_user_id,current_progress_percentage,notes) VALUES (?,?,?,'ACTIVE',?,0,?)",
            Ids.New("LCA"), row["id"], adviserId, actor.Sub, Optional(notes));
        db.Execute("INSERT INTO case_activity (id,legal_case_id,event_type,message,actor_internal_user_id) VALUES (?,?,?,?,?)",
            Ids.New("CACT"), row["id"], "LEGAL_ADVISER_ASSIGNED", "Legal adviser assigned: " + Convert.ToString(adviser["name"], CultureInfo.InvariantCulture), actor.Sub);
        return CaseDetail(actor, Convert.ToString(row["id"], CultureInfo.InvariantCulture)!);
    }

    public object UpdateAssignment(Actor actor, string assignmentId, string? status, int? progressPercentage, string? closureNote, string? notes)
    {
        var row = AssertAssignmentAccess(actor, assignmentId);
        var adviserId = Convert.ToString(row["legal_adviser_id"], CultureInfo.InvariantCulture)!;
        var own = IsOwnAdviser(actor, adviserId);
        if (!own && !actor.Has("LEGAL_ASSIGN") && !actor.Has("LEGAL_CLOSURE_MANAGE")) throw AppException.Forbidden();
        if (status is not null && !new[] { "ACTIVE", "COMPLETED", "CLOSED", "CANCELLED" }.Contains(status, StringComparer.Ordinal))
            throw AppException.Validation(new { status = new[] { "Expected ACTIVE, COMPLETED, CLOSED, or CANCELLED." } });
        if (status is "COMPLETED" or "CLOSED" or "CANCELLED") Require(actor, "LEGAL_CLOSURE_MANAGE");
        if (progressPercentage is < 0 or > 100) throw AppException.Validation(new { progressPercentage = new[] { "Progress must be between 0 and 100." } });
        var current = Convert.ToString(row["status"], CultureInfo.InvariantCulture)!;
        if (current is "CLOSED" or "CANCELLED" && status is not null && status != current)
            throw AppException.Conflict("A closed or cancelled legal assignment cannot be reopened.");

        db.Execute(
            """
            UPDATE legal_case_adviser_assignments
            SET status=COALESCE(?,status),current_progress_percentage=COALESCE(?,current_progress_percentage),
                closure_note=COALESCE(?,closure_note),notes=COALESCE(?,notes),
                ended_at=CASE WHEN ? IN ('COMPLETED','CLOSED','CANCELLED') THEN COALESCE(ended_at,CURRENT_TIMESTAMP) ELSE ended_at END,
                updated_at=CURRENT_TIMESTAMP
            WHERE id=?
            """,
            status, progressPercentage, Optional(closureNote), Optional(notes), status, assignmentId);
        return CaseDetail(actor, Convert.ToString(row["legal_case_id"], CultureInfo.InvariantCulture)!);
    }

    public object AddProgress(Actor actor, string assignmentId, int progressPercentage, string note)
    {
        var row = AssertAssignmentAccess(actor, assignmentId);
        Require(actor, "LEGAL_PROGRESS_UPDATE");
        if (progressPercentage is < 0 or > 100) throw AppException.Validation(new { progressPercentage = new[] { "Progress must be between 0 and 100." } });
        if (string.IsNullOrWhiteSpace(note) || note.Length > 10000) throw AppException.Validation(new { note = new[] { "A progress note is required and must be at most 10,000 characters." } });
        var adviserId = Convert.ToString(row["legal_adviser_id"], CultureInfo.InvariantCulture)!;
        if (!IsOwnAdviser(actor, adviserId) && !actor.Has("LEGAL_ASSIGN") && !actor.Has("LEGAL_VIEW_STATE") && !actor.Has("LEGAL_VIEW_JURISDICTION"))
            throw AppException.Forbidden();

        db.Transaction((connection, transaction) =>
        {
            db.Execute(connection, transaction, "INSERT INTO legal_adviser_progress_updates (id,assignment_id,progress_percentage,note,created_by_internal_user_id) VALUES (?,?,?,?,?)",
                Ids.New("LPR"), assignmentId, progressPercentage, note.Trim(), actor.Sub);
            db.Execute(connection, transaction, "UPDATE legal_case_adviser_assignments SET current_progress_percentage=?,updated_at=CURRENT_TIMESTAMP WHERE id=?", progressPercentage, assignmentId);
            db.Execute(connection, transaction, "INSERT INTO case_activity (id,legal_case_id,event_type,message,actor_internal_user_id) VALUES (?,?,?,?,?)",
                Ids.New("CACT"), row["legal_case_id"], "LEGAL_PROGRESS_UPDATED", "Legal adviser progress updated to " + progressPercentage + "%.", actor.Sub);
        });
        return CaseDetail(actor, Convert.ToString(row["legal_case_id"], CultureInfo.InvariantCulture)!);
    }

    public object ListOpinions(Actor actor, string caseIdOrNumber)
    {
        var row = legalCases.AssertAccess(actor, caseIdOrNumber);
        return db.All(
            """
            SELECT o.id,o.legal_case_id AS legalCaseId,o.legal_adviser_id AS legalAdviserId,la.name AS adviserName,
                   o.subject,o.opinion_text AS opinionText,o.recommendation,o.status,o.submitted_at AS submittedAt,
                   o.closed_at AS closedAt,o.created_at AS createdAt,o.updated_at AS updatedAt
            FROM legal_opinions o JOIN legal_advisers la ON la.id=o.legal_adviser_id
            WHERE o.legal_case_id=? ORDER BY o.updated_at DESC
            """, row["id"]);
    }

    public object CreateOpinion(Actor actor, LegalOpinionInput input)
    {
        Require(actor, "LEGAL_OPINION_SUBMIT");
        var row = legalCases.AssertAccess(actor, input.LegalCaseId);
        var caseId = Convert.ToString(row["id"], CultureInfo.InvariantCulture)!;
        var adviserId = ResolveActorAdviser(actor, input.LegalAdviserId, caseId);
        ValidateOpinionStatus(input.Status);
        if (input.Status == "CLOSED") Require(actor, "LEGAL_CLOSURE_MANAGE");
        if (string.IsNullOrWhiteSpace(input.Subject) || input.Subject.Length > 500) throw AppException.Validation(new { subject = new[] { "Subject is required and must be at most 500 characters." } });
        if (string.IsNullOrWhiteSpace(input.OpinionText) || input.OpinionText.Length > 30000) throw AppException.Validation(new { opinionText = new[] { "Opinion text is required and must be at most 30,000 characters." } });

        db.Execute(
            "INSERT INTO legal_opinions (id,legal_case_id,legal_adviser_id,subject,opinion_text,recommendation,status,submitted_at,created_by_internal_user_id) VALUES (?,?,?,?,?,?,?,CASE WHEN ?='SUBMITTED' THEN CURRENT_TIMESTAMP ELSE NULL END,?)",
            Ids.New("LOP"), caseId, adviserId, input.Subject.Trim(), input.OpinionText.Trim(), Optional(input.Recommendation), input.Status, input.Status, actor.Sub);
        return CaseDetail(actor, caseId);
    }

    public object UpdateOpinion(Actor actor, string opinionId, string? subject, string? opinionText, string? recommendation, string? status)
    {
        var row = db.One(
            "SELECT o.*,la.user_id AS adviserUserId FROM legal_opinions o JOIN legal_advisers la ON la.id=o.legal_adviser_id WHERE o.id=?",
            opinionId) ?? throw AppException.NotFound("Legal opinion not found.");
        var caseId = Convert.ToString(row["legal_case_id"], CultureInfo.InvariantCulture)!;
        legalCases.AssertAccess(actor, caseId);
        var isOwn = string.Equals(Convert.ToString(row["adviserUserId"], CultureInfo.InvariantCulture), actor.Sub, StringComparison.Ordinal);
        if (!isOwn && !actor.Has("LEGAL_ASSIGN") && !actor.Has("LEGAL_CLOSURE_MANAGE")) throw AppException.Forbidden();
        if (status is not null) ValidateOpinionStatus(status);
        if (string.IsNullOrWhiteSpace(subject) == false && subject.Length > 500) throw AppException.Validation(new { subject = new[] { "Subject must be at most 500 characters." } });
        if (string.IsNullOrWhiteSpace(opinionText) == false && opinionText.Length > 30000) throw AppException.Validation(new { opinionText = new[] { "Opinion text must be at most 30,000 characters." } });
        var current = Convert.ToString(row["status"], CultureInfo.InvariantCulture)!;
        if (current == "CLOSED" && status is not null && status != "CLOSED") throw AppException.Conflict("A closed legal opinion cannot be reopened.");
        if (status == "CLOSED") Require(actor, "LEGAL_CLOSURE_MANAGE");

        db.Execute(
            """
            UPDATE legal_opinions
            SET subject=COALESCE(?,subject),opinion_text=COALESCE(?,opinion_text),recommendation=COALESCE(?,recommendation),
                status=COALESCE(?,status),
                submitted_at=CASE WHEN ?='SUBMITTED' THEN COALESCE(submitted_at,CURRENT_TIMESTAMP) ELSE submitted_at END,
                closed_at=CASE WHEN ?='CLOSED' THEN COALESCE(closed_at,CURRENT_TIMESTAMP) ELSE closed_at END,
                updated_at=CURRENT_TIMESTAMP
            WHERE id=?
            """,
            Optional(subject), Optional(opinionText), Optional(recommendation), status, status, status, opinionId);
        return CaseDetail(actor, caseId);
    }

    public object ListActions(Actor actor, string caseIdOrNumber, string? status)
    {
        var row = legalCases.AssertAccess(actor, caseIdOrNumber);
        var sql = """
            SELECT a.id,a.legal_case_id AS legalCaseId,a.legal_adviser_id AS legalAdviserId,la.name AS adviserName,
                   a.hearing_id AS hearingId,a.action_type AS actionType,a.title,a.description,a.due_date AS dueDate,
                   a.status,a.progress_percentage AS progressPercentage,a.completed_at AS completedAt,
                   a.created_by_internal_user_id AS createdBy,a.created_at AS createdAt,a.updated_at AS updatedAt
            FROM legal_actions a
            JOIN legal_advisers la ON la.id=a.legal_adviser_id
            WHERE a.legal_case_id=?
            """;
        if (!string.IsNullOrWhiteSpace(status))
            sql += " AND a.status=?";
        sql += " ORDER BY CASE a.status WHEN 'OPEN' THEN 0 WHEN 'IN_PROGRESS' THEN 1 ELSE 2 END,a.due_date,a.updated_at DESC";
        return string.IsNullOrWhiteSpace(status)
            ? db.All(sql, row["id"])
            : db.All(sql, row["id"], status);
    }

    public object CreateAction(Actor actor, LegalActionInput input)
    {
        Require(actor, "LEGAL_ACTION_MANAGE");
        var row = legalCases.AssertAccess(actor, input.LegalCaseId);
        var caseId = Convert.ToString(row["id"], CultureInfo.InvariantCulture)!;
        var adviserId = ResolveActorAdviser(actor, input.LegalAdviserId, caseId);
        ValidateActionStatus(input.Status);
        if (input.Status == "CANCELLED") Require(actor, "LEGAL_CLOSURE_MANAGE");
        if (input.ProgressPercentage is < 0 or > 100) throw AppException.Validation(new { progressPercentage = new[] { "Progress must be between 0 and 100." } });
        ValidateDate(input.DueDate);
        if (string.IsNullOrWhiteSpace(input.ActionType) || input.ActionType.Length > 100) throw AppException.Validation(new { actionType = new[] { "Action type is required and must be at most 100 characters." } });
        if (string.IsNullOrWhiteSpace(input.Title) || input.Title.Length > 500) throw AppException.Validation(new { title = new[] { "Action title is required and must be at most 500 characters." } });
        if (string.IsNullOrWhiteSpace(input.Description) || input.Description.Length > 30000) throw AppException.Validation(new { description = new[] { "Action description is required and must be at most 30,000 characters." } });
        if (input.HearingId is not null)
        {
            var hearing = db.One("SELECT id,legal_case_id FROM case_hearings WHERE id=?", input.HearingId)
                ?? throw AppException.NotFound("Hearing not found.");
            if (Convert.ToString(hearing["legal_case_id"], CultureInfo.InvariantCulture) != caseId)
                throw AppException.Conflict("The hearing does not belong to the legal case.");
        }

        db.Execute(
            "INSERT INTO legal_actions (id,legal_case_id,legal_adviser_id,hearing_id,action_type,title,description,due_date,status,progress_percentage,completed_at,created_by_internal_user_id) VALUES (?,?,?,?,?,?,?,?,?, ?,CASE WHEN ?='COMPLETED' THEN CURRENT_TIMESTAMP ELSE NULL END,?)",
            Ids.New("LAC"), caseId, adviserId, input.HearingId, input.ActionType.Trim(), input.Title.Trim(), input.Description.Trim(), input.DueDate,
            input.Status, input.ProgressPercentage, input.Status, actor.Sub);
        return CaseDetail(actor, caseId);
    }

    public object UpdateAction(Actor actor, string actionId, string? title, string? description, string? dueDate, string? status, int? progressPercentage)
    {
        var row = db.One("SELECT a.*,la.user_id AS adviser_user_id FROM legal_actions a JOIN legal_advisers la ON la.id=a.legal_adviser_id WHERE a.id=?", actionId)
            ?? throw AppException.NotFound("Legal action not found.");
        var caseId = Convert.ToString(row["legal_case_id"], CultureInfo.InvariantCulture)!;
        legalCases.AssertAccess(actor, caseId);
        var own = string.Equals(Convert.ToString(row["adviser_user_id"], CultureInfo.InvariantCulture), actor.Sub, StringComparison.Ordinal);
        if (!own && !actor.Has("LEGAL_ASSIGN") && !actor.Has("LEGAL_CLOSURE_MANAGE")) throw AppException.Forbidden();
        if (status is not null) ValidateActionStatus(status);
        if (progressPercentage is < 0 or > 100) throw AppException.Validation(new { progressPercentage = new[] { "Progress must be between 0 and 100." } });
        ValidateDate(dueDate);
        if (status == "CANCELLED") Require(actor, "LEGAL_CLOSURE_MANAGE");
        if (status == "COMPLETED") Require(actor, "LEGAL_ACTION_MANAGE");
        db.Execute(
            """
            UPDATE legal_actions
            SET title=COALESCE(?,title),description=COALESCE(?,description),due_date=COALESCE(?,due_date),
                status=COALESCE(?,status),progress_percentage=COALESCE(?,progress_percentage),
                completed_at=CASE WHEN ?='COMPLETED' THEN COALESCE(completed_at,CURRENT_TIMESTAMP) ELSE completed_at END,
                updated_at=CURRENT_TIMESTAMP
            WHERE id=?
            """,
            Optional(title), Optional(description), Optional(dueDate), status, progressPercentage, status, actionId);
        return CaseDetail(actor, caseId);
    }

    private Dictionary<string, object?> AssertAdviserAccess(Actor actor, string adviserId)
    {
        var adviser = db.One("SELECT * FROM legal_advisers WHERE id=? AND organization_id=?", adviserId, actor.OrganizationId)
            ?? throw AppException.NotFound("Legal adviser not found.");
        if (actor.Has("LEGAL_VIEW_STATE")) return adviser;
        if ((actor.Has("LEGAL_VIEW_JURISDICTION") || actor.Has("LEGAL_MASTER_VIEW") || actor.Has("LEGAL_MASTER_MANAGE")) && actor.JurisdictionId is not null &&
            grievances.JurisdictionContains(actor.JurisdictionId, Convert.ToString(adviser["jurisdiction_id"], CultureInfo.InvariantCulture)!))
            return adviser;
        if (actor.Has("LEGAL_VIEW_ASSIGNED") && string.Equals(Convert.ToString(adviser["user_id"], CultureInfo.InvariantCulture), actor.Sub, StringComparison.Ordinal))
            return adviser;
        throw AppException.Forbidden("This advocate or legal adviser is outside your permitted scope.");
    }

    private Dictionary<string, object?> AssertAssignmentAccess(Actor actor, string assignmentId)
    {
        var row = db.One(
            "SELECT a.*,la.user_id AS adviser_user_id FROM legal_case_adviser_assignments a JOIN legal_advisers la ON la.id=a.legal_adviser_id JOIN legal_cases lc ON lc.id=a.legal_case_id WHERE a.id=? AND lc.organization_id=?",
            assignmentId, actor.OrganizationId) ?? throw AppException.NotFound("Legal case assignment not found.");
        legalCases.AssertAccess(actor, Convert.ToString(row["legal_case_id"], CultureInfo.InvariantCulture)!);
        return row;
    }

    private string ResolveActorAdviser(Actor actor, string? requestedAdviserId, string caseId)
    {
        if (requestedAdviserId is not null)
        {
            var adviser = AssertAdviserAccess(actor, requestedAdviserId);
            if (!IsAssignedAdviser(requestedAdviserId, caseId)) throw AppException.Conflict("The selected advocate or legal adviser is not assigned to this case.");
            if (actor.Has("LEGAL_VIEW_ASSIGNED") && !actor.Has("LEGAL_ASSIGN") &&
                Convert.ToString(adviser["user_id"], CultureInfo.InvariantCulture) != actor.Sub)
                throw AppException.Forbidden("You may only submit legal work for your own assignment.");
            return requestedAdviserId;
        }
        var adviserId = db.Scalar(
            "SELECT la.id FROM legal_advisers la JOIN legal_case_adviser_assignments a ON a.legal_adviser_id=la.id WHERE la.organization_id=? AND la.user_id=? AND la.is_active=1 AND a.legal_case_id=? AND a.status='ACTIVE' LIMIT 1",
            actor.OrganizationId, actor.Sub, caseId);
        if (adviserId is null) throw AppException.Forbidden("You do not have an active legal adviser assignment on this case.");
        return Convert.ToString(adviserId, CultureInfo.InvariantCulture)!;
    }

    private bool IsAssignedAdviser(string adviserId, string caseId)
        => db.Scalar("SELECT 1 FROM legal_case_adviser_assignments WHERE legal_adviser_id=? AND legal_case_id=? AND status IN ('ACTIVE','COMPLETED','CLOSED') LIMIT 1", adviserId, caseId) is not null;

    private bool IsOwnAdviser(Actor actor, string adviserId)
        => Convert.ToString(db.Scalar("SELECT user_id FROM legal_advisers WHERE id=?", adviserId), CultureInfo.InvariantCulture) == actor.Sub;

    private void ApplyAdviserScope(Actor actor, List<string> where, List<object?> values)
    {
        if (actor.Has("LEGAL_VIEW_STATE")) return;

        // Assigned scope and jurisdiction/master scope are alternatives, not cumulative, matching the
        // order of checks in AssertAccess. Returning early on LEGAL_VIEW_ASSIGNED hid every other scope
        // for DISTRICT_MANAGER, which is granted that permission along with LEGAL_MASTER_VIEW, so a
        // district manager saw only advisers whose user_id was their own and therefore saw an empty
        // master list. Advisers hold only LEGAL_VIEW_ASSIGNED, so they still see just their own record.
        var scopes = new List<string>();
        if (actor.Has("LEGAL_VIEW_ASSIGNED"))
        {
            scopes.Add("a.user_id=?");
            values.Add(actor.Sub);
        }
        if ((actor.Has("LEGAL_VIEW_JURISDICTION") || actor.Has("LEGAL_MASTER_VIEW") || actor.Has("LEGAL_MASTER_MANAGE")) && actor.JurisdictionId is not null)
        {
            var descendants = Descendants(actor.JurisdictionId);
            if (descendants.Count > 0)
            {
                scopes.Add("a.jurisdiction_id IN (" + string.Join(",", Enumerable.Repeat("?", descendants.Count)) + ")");
                values.AddRange(descendants.Cast<object?>());
            }
        }
        if (scopes.Count > 0) where.Add("(" + string.Join(" OR ", scopes) + ")");
        else where.Add("1=0");
    }

    private (string Sql, List<object?> Values) CaseScope(Actor actor, string alias)
    {
        if (actor.Has("LEGAL_VIEW_STATE")) return (alias + ".organization_id=?", [actor.OrganizationId]);
        if ((actor.Has("LEGAL_VIEW_JURISDICTION") || actor.Has("LEGAL_MASTER_VIEW") || actor.Has("LEGAL_MASTER_MANAGE")) && actor.JurisdictionId is not null)
        {
            var descendants = Descendants(actor.JurisdictionId);
            return descendants.Count == 0
                ? ("1=0", [])
                : (alias + ".organization_id=? AND " + alias + ".jurisdiction_id IN (" + string.Join(",", Enumerable.Repeat("?", descendants.Count)) + ")",
                   [actor.OrganizationId, .. descendants.Cast<object?>()]);
        }
        return (
            alias + ".organization_id=? AND EXISTS (SELECT 1 FROM legal_case_adviser_assignments a JOIN legal_advisers la ON la.id=a.legal_adviser_id WHERE a.legal_case_id=" + alias + ".id AND a.status IN ('ACTIVE','COMPLETED','CLOSED') AND la.user_id=? AND la.is_active=1)",
            [actor.OrganizationId, actor.Sub]);
    }

    private List<string> Descendants(string root)
        => db.All(
            """
            WITH RECURSIVE tree(id) AS (
              SELECT id FROM jurisdiction_units WHERE id=?
              UNION ALL SELECT j.id FROM jurisdiction_units j JOIN tree t ON j.parent_id=t.id
            ) SELECT id FROM tree
            """, root).Select(x => Convert.ToString(x["id"], CultureInfo.InvariantCulture)!).ToList();

    private string ValidateJurisdiction(Actor actor, string jurisdictionId)
    {
        var jurisdiction = db.One("SELECT id,organization_id,is_active FROM jurisdiction_units WHERE id=?", jurisdictionId)
            ?? throw AppException.NotFound("Jurisdiction not found.");
        if (Convert.ToString(jurisdiction["organization_id"], CultureInfo.InvariantCulture) != actor.OrganizationId ||
            Convert.ToInt32(jurisdiction["is_active"], CultureInfo.InvariantCulture) != 1)
            throw AppException.NotFound("Jurisdiction not found.");
        return jurisdictionId;
    }

    private void ValidateLinkedUser(Actor actor, string userId)
    {
        var user = db.One("SELECT u.organization_id,u.is_active,EXISTS (SELECT 1 FROM user_roles ur JOIN roles r ON r.id=ur.role_id WHERE ur.user_id=u.id AND r.is_protected=1) AS isProtected FROM users u WHERE u.id=?", userId)
            ?? throw AppException.NotFound("Linked user not found.");
        if (Convert.ToString(user["organization_id"], CultureInfo.InvariantCulture) != actor.OrganizationId) throw AppException.NotFound("Linked user not found.");
        if (Convert.ToInt32(user["is_active"], CultureInfo.InvariantCulture) != 1) throw AppException.Conflict("The linked user is inactive.");
        if (Convert.ToInt32(user["isProtected"], CultureInfo.InvariantCulture) == 1) throw AppException.Forbidden("A protected identity cannot be linked as a legal adviser.");
    }

    private static void ValidateAdviserType(string type)
    {
        if (!new[] { "ADVOCATE", "LEGAL_ADVISER" }.Contains(type, StringComparer.Ordinal))
            throw AppException.Validation(new { adviserType = new[] { "Expected ADVOCATE or LEGAL_ADVISER." } });
    }

    private static void ValidateOpinionStatus(string status)
    {
        if (!new[] { "DRAFT", "SUBMITTED", "CLOSED" }.Contains(status, StringComparer.Ordinal))
            throw AppException.Validation(new { status = new[] { "Expected DRAFT, SUBMITTED, or CLOSED." } });
    }

    private static void ValidateActionStatus(string status)
    {
        if (!new[] { "OPEN", "IN_PROGRESS", "COMPLETED", "CANCELLED" }.Contains(status, StringComparer.Ordinal))
            throw AppException.Validation(new { status = new[] { "Expected OPEN, IN_PROGRESS, COMPLETED, or CANCELLED." } });
    }

    private static void ValidateDate(string? value)
    {
        if (!string.IsNullOrWhiteSpace(value) && !DateTimeOffset.TryParse(value, CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind, out _))
            throw AppException.Validation(new { dueDate = new[] { "Enter a valid date/time." } });
    }

    private static void ValidateName(string value)
    {
        if (string.IsNullOrWhiteSpace(value) || value.Length > 250)
            throw AppException.Validation(new { name = new[] { "Name is required and must be at most 250 characters." } });
    }

    private static string? Optional(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();
    private static string? Get(IReadOnlyDictionary<string, string> query, string key) => query.TryGetValue(key, out var value) ? value : null;
    private static int Int(IReadOnlyDictionary<string, string> query, string key, int fallback)
        => int.TryParse(Get(query, key), NumberStyles.Integer, CultureInfo.InvariantCulture, out var value) ? value : fallback;
    private static void Require(Actor actor, string permission) { if (!actor.Has(permission)) throw AppException.Forbidden(); }
    private static void RequireAny(Actor actor, params string[] permissions) { if (!permissions.Any(actor.Has)) throw AppException.Forbidden(); }
}
