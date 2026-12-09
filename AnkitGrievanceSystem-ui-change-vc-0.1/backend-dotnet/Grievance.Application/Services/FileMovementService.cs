using System.Globalization;

namespace Grievance.Application.Services;

public sealed record FileMovementDetailResult(Dictionary<string, object?> Movement, List<Dictionary<string, object?>> Trail);

public sealed class FileMovementService(
    IDb db,
    CaseService grievances,
    LegalCaseService legalCases,
    INotificationService notifications)
{
    public object List(Actor actor, IReadOnlyDictionary<string, string> query)
    {
        var where = new List<string> { "1=1" };
        var values = new List<object?>();
        ApplyScope(actor, where, values);

        if (query.TryGetValue("grievanceId", out var grievanceId) && !string.IsNullOrWhiteSpace(grievanceId))
        {
            where.Add("fm.grievance_id=?");
            values.Add(grievanceId.Trim());
        }
        if (query.TryGetValue("legalCaseId", out var legalCaseId) && !string.IsNullOrWhiteSpace(legalCaseId))
        {
            where.Add("fm.legal_case_id=?");
            values.Add(legalCaseId.Trim());
        }
        if (query.TryGetValue("status", out var status) && !string.IsNullOrWhiteSpace(status))
        {
            where.Add("fm.status=?");
            values.Add(status.Trim().ToUpperInvariant());
        }
        if (query.TryGetValue("holderUserId", out var holderId) && !string.IsNullOrWhiteSpace(holderId))
        {
            where.Add("fm.current_holder_user_id=?");
            values.Add(holderId.Trim());
        }
        if (query.TryGetValue("search", out var search) && !string.IsNullOrWhiteSpace(search))
        {
            var term = $"%{search.Trim()}%";
            where.Add("(fm.file_reference LIKE ? OR fm.from_section LIKE ? OR fm.to_section LIKE ? OR fm.purpose LIKE ?)");
            values.AddRange([term, term, term, term]);
        }

        var page = int.TryParse(query.GetValueOrDefault("page"), NumberStyles.Integer, CultureInfo.InvariantCulture, out var p) ? Math.Max(1, p) : 1;
        var pageSize = int.TryParse(query.GetValueOrDefault("pageSize"), NumberStyles.Integer, CultureInfo.InvariantCulture, out var ps) ? Math.Clamp(ps, 1, 100) : 25;
        var offset = (page - 1) * pageSize;
        var clause = string.Join(" AND ", where);

        var total = db.Long($"SELECT COUNT(*) FROM case_file_movements fm WHERE {clause}", values.ToArray());
        var items = db.All(
            $"""
            SELECT fm.id,fm.file_reference AS fileReference,fm.grievance_id AS grievanceId,
                   (SELECT reference_no FROM grievances WHERE id=fm.grievance_id) AS grievanceReference,
                   fm.legal_case_id AS legalCaseId,
                   (SELECT case_number FROM legal_cases WHERE id=fm.legal_case_id) AS caseNumber,
                   fm.from_section AS fromSection,fm.to_section AS toSection,
                   fm.from_jurisdiction_id AS fromJurisdictionId,
                   (SELECT name FROM jurisdiction_units WHERE id=fm.from_jurisdiction_id) AS fromJurisdictionName,
                   fm.to_jurisdiction_id AS toJurisdictionId,
                   (SELECT name FROM jurisdiction_units WHERE id=fm.to_jurisdiction_id) AS toJurisdictionName,
                   fm.from_user_id AS fromUserId,(SELECT full_name FROM users WHERE id=fm.from_user_id) AS fromUserName,
                   fm.to_user_id AS toUserId,(SELECT full_name FROM users WHERE id=fm.to_user_id) AS toUserName,
                   fm.current_holder_user_id AS currentHolderUserId,
                   (SELECT full_name FROM users WHERE id=fm.current_holder_user_id) AS currentHolderName,
                   fm.status,fm.purpose,fm.remarks,fm.dispatched_at AS dispatchedAt,fm.received_at AS receivedAt,
                   fm.created_at AS createdAt,fm.updated_at AS updatedAt
            FROM case_file_movements fm
            WHERE {clause}
            ORDER BY fm.created_at DESC
            LIMIT ? OFFSET ?
            """, values.Concat(new object?[] { pageSize, offset }).ToArray());

        return new { items, pagination = new { page, pageSize, total, totalPages = Math.Max(1, (int)Math.Ceiling(total / (double)pageSize)) } };
    }

    public FileMovementDetailResult Detail(Actor actor, string id)
    {
        var row = AssertAccess(actor, id);
        var fileRef = Convert.ToString(row["file_reference"], CultureInfo.InvariantCulture)!;
        var trail = db.All(
            """
            SELECT fm.id,fm.file_reference AS fileReference,fm.from_section AS fromSection,fm.to_section AS toSection,
                   fm.status,fm.purpose,fm.remarks,fm.dispatched_at AS dispatchedAt,fm.received_at AS receivedAt,
                   (SELECT full_name FROM users WHERE id=fm.dispatched_by_internal_user_id) AS dispatchedByName,
                   (SELECT full_name FROM users WHERE id=fm.received_by_internal_user_id) AS receivedByName,
                   (SELECT full_name FROM users WHERE id=fm.current_holder_user_id) AS currentHolderName
            FROM case_file_movements fm
            WHERE fm.file_reference=? AND fm.organization_id=?
            ORDER BY fm.created_at DESC
            """, fileRef, row["organization_id"]);

        return new FileMovementDetailResult(
            new Dictionary<string, object?>(row, StringComparer.Ordinal),
            trail);
    }

    public FileMovementDetailResult Dispatch(
        Actor actor,
        string? fileReference,
        string? grievanceId,
        string? legalCaseId,
        string? fromSection,
        string toSection,
        string? toJurisdictionId,
        string? toUserId,
        string purpose,
        string? remarks)
    {
        if (string.IsNullOrWhiteSpace(grievanceId) && string.IsNullOrWhiteSpace(legalCaseId))
            throw AppException.Validation(new { grievanceId = new[] { "Link at least a grievance or a legal case to track physical file movement." } });

        string orgId;
        string? fromJurisdictionId = actor.JurisdictionId;
        string defaultRef;

        if (!string.IsNullOrWhiteSpace(grievanceId))
        {
            var g = grievances.AssertInternalAccess(actor, grievanceId);
            grievanceId = Convert.ToString(g["id"], CultureInfo.InvariantCulture)!;
            orgId = Convert.ToString(g["organization_id"], CultureInfo.InvariantCulture)!;
            fromJurisdictionId ??= Convert.ToString(g["jurisdiction_id"], CultureInfo.InvariantCulture);
            defaultRef = "FILE-" + Convert.ToString(g["reference_no"], CultureInfo.InvariantCulture);
        }
        else
        {
            var lc = legalCases.AssertAccess(actor, legalCaseId!);
            legalCaseId = Convert.ToString(lc["id"], CultureInfo.InvariantCulture)!;
            orgId = Convert.ToString(lc["organization_id"], CultureInfo.InvariantCulture)!;
            fromJurisdictionId ??= Convert.ToString(lc["jurisdiction_id"], CultureInfo.InvariantCulture);
            defaultRef = "FILE-" + Convert.ToString(lc["case_number"], CultureInfo.InvariantCulture);
        }

        if (!string.IsNullOrWhiteSpace(legalCaseId) && !string.IsNullOrWhiteSpace(grievanceId))
            _ = legalCases.AssertAccess(actor, legalCaseId);

        if (!string.IsNullOrWhiteSpace(toJurisdictionId))
        {
            var jur = db.One("SELECT id,organization_id,is_active FROM jurisdiction_units WHERE id=?", toJurisdictionId.Trim())
                ?? throw AppException.NotFound("Target jurisdiction not found.");
            if (Convert.ToInt32(jur["is_active"], CultureInfo.InvariantCulture) != 1 ||
                Convert.ToString(jur["organization_id"], CultureInfo.InvariantCulture) != orgId)
                throw AppException.Conflict("Target jurisdiction must be active in the same organisation.");
        }

        if (!string.IsNullOrWhiteSpace(toUserId))
        {
            var target = db.One("SELECT id,organization_id,is_active FROM users WHERE id=?", toUserId.Trim())
                ?? throw AppException.NotFound("Target officer not found.");
            if (Convert.ToInt32(target["is_active"], CultureInfo.InvariantCulture) != 1 ||
                Convert.ToString(target["organization_id"], CultureInfo.InvariantCulture) != orgId)
                throw AppException.Conflict("Target officer must be active in the same organisation.");
            if (!actor.IsProtected && grievances.IsProtectedUser(toUserId.Trim()))
                throw AppException.NotFound("Target officer not found.");
        }

        var id = Ids.New("FMV");
        var resolvedRef = string.IsNullOrWhiteSpace(fileReference) ? defaultRef : fileReference.Trim();

        db.Transaction((connection, transaction) =>
        {
            db.Execute(connection, transaction,
                """
                INSERT INTO case_file_movements
                (id,file_reference,grievance_id,legal_case_id,organization_id,from_jurisdiction_id,to_jurisdiction_id,from_section,to_section,from_user_id,to_user_id,current_holder_user_id,status,purpose,remarks,dispatched_by_internal_user_id)
                VALUES (?,?,?,?,?,?,?,?,?,?,?,?,'DISPATCHED',?,?,?)
                """,
                id, resolvedRef, grievanceId, legalCaseId, orgId, fromJurisdictionId, toJurisdictionId?.Trim(),
                string.IsNullOrWhiteSpace(fromSection) ? "Origin Section" : fromSection.Trim(), toSection.Trim(),
                actor.Sub, toUserId?.Trim(), actor.Sub, purpose.Trim(), remarks?.Trim(), actor.Sub);

            if (!string.IsNullOrWhiteSpace(grievanceId))
            {
                grievances.AddHistory(connection, transaction, grievanceId, "FILE_MOVEMENT_DISPATCHED", new Dictionary<string, object?>
                {
                    ["internalMessage"] = $"Physical file {resolvedRef} dispatched to {toSection.Trim()} ({purpose.Trim()}).",
                    ["isPublicVisible"] = false,
                    ["actorInternalUserId"] = actor.Sub,
                    ["metadata"] = new { movementId = id, fileReference = resolvedRef, toSection = toSection.Trim() }
                });
            }
            if (!string.IsNullOrWhiteSpace(legalCaseId))
            {
                db.Execute(connection, transaction,
                    "INSERT INTO case_activity (id,legal_case_id,event_type,message,actor_internal_user_id) VALUES (?,?,?,?,?)",
                    Ids.New("CACT"), legalCaseId, "FILE_MOVEMENT_DISPATCHED", $"Physical file {resolvedRef} dispatched to {toSection.Trim()}.", actor.Sub);
            }
        });

        if (!string.IsNullOrWhiteSpace(toUserId) && !string.Equals(toUserId.Trim(), actor.Sub, StringComparison.Ordinal))
            notifications.Enqueue(new NotificationInput(toUserId.Trim(), null, grievanceId, "FILE_DISPATCHED", "Physical file dispatched to you", $"File {resolvedRef} has been dispatched to {toSection.Trim()}."));

        return Detail(actor, id);
    }

    public object Receive(Actor actor, string id, string? remarks)
    {
        var row = AssertAccess(actor, id);
        var status = Convert.ToString(row["status"], CultureInfo.InvariantCulture)!;
        if (status is not ("DISPATCHED" or "IN_TRANSIT"))
            throw AppException.Conflict("Only a dispatched or in-transit file movement can be marked received.");

        var toUser = Convert.ToString(row["to_user_id"], CultureInfo.InvariantCulture);
        if (!string.IsNullOrWhiteSpace(toUser) && !string.Equals(toUser, actor.Sub, StringComparison.Ordinal) &&
            !actor.Has("CASE_VIEW_STATE") && !actor.Has("CASE_VIEW_JURISDICTION"))
            throw AppException.Forbidden("Only the designated receiving officer or a supervisor can acknowledge receipt.");

        db.Transaction((connection, transaction) =>
        {
            db.Execute(connection, transaction,
                "UPDATE case_file_movements SET status='RECEIVED',current_holder_user_id=?,received_by_internal_user_id=?,received_at=CURRENT_TIMESTAMP,remarks=COALESCE(?,remarks),updated_at=CURRENT_TIMESTAMP WHERE id=?",
                actor.Sub, actor.Sub, string.IsNullOrWhiteSpace(remarks) ? null : remarks.Trim(), id);

            if (row["grievance_id"] is string grievanceId && !string.IsNullOrWhiteSpace(grievanceId))
            {
                grievances.AddHistory(connection, transaction, grievanceId, "FILE_MOVEMENT_RECEIVED", new Dictionary<string, object?>
                {
                    ["internalMessage"] = $"Physical file {row["file_reference"]} received at {row["to_section"]}.",
                    ["isPublicVisible"] = false,
                    ["actorInternalUserId"] = actor.Sub,
                    ["metadata"] = new { movementId = id }
                });
            }
            if (row["legal_case_id"] is string legalCaseId && !string.IsNullOrWhiteSpace(legalCaseId))
            {
                db.Execute(connection, transaction,
                    "INSERT INTO case_activity (id,legal_case_id,event_type,message,actor_internal_user_id) VALUES (?,?,?,?,?)",
                    Ids.New("CACT"), legalCaseId, "FILE_MOVEMENT_RECEIVED", $"Physical file {row["file_reference"]} received.", actor.Sub);
            }
        });
        return Detail(actor, id);
    }

    public object Return(Actor actor, string id, string remarks)
    {
        var row = AssertAccess(actor, id);
        var status = Convert.ToString(row["status"], CultureInfo.InvariantCulture)!;
        if (status is "RETURNED" or "CLOSED")
            throw AppException.Conflict("This file movement has already been returned or closed.");

        var fromUser = Convert.ToString(row["from_user_id"], CultureInfo.InvariantCulture);
        db.Transaction((connection, transaction) =>
        {
            db.Execute(connection, transaction,
                "UPDATE case_file_movements SET status='RETURNED',current_holder_user_id=COALESCE(from_user_id,current_holder_user_id),remarks=?,updated_at=CURRENT_TIMESTAMP WHERE id=?",
                remarks.Trim(), id);
            if (row["grievance_id"] is string grievanceId && !string.IsNullOrWhiteSpace(grievanceId))
            {
                grievances.AddHistory(connection, transaction, grievanceId, "FILE_MOVEMENT_RETURNED", new Dictionary<string, object?>
                {
                    ["internalMessage"] = $"Physical file {row["file_reference"]} returned: {remarks.Trim()}",
                    ["isPublicVisible"] = false,
                    ["actorInternalUserId"] = actor.Sub,
                    ["metadata"] = new { movementId = id }
                });
            }
        });
        if (!string.IsNullOrWhiteSpace(fromUser) && !string.Equals(fromUser, actor.Sub, StringComparison.Ordinal))
            notifications.Enqueue(new NotificationInput(fromUser, null, row["grievance_id"] as string, "FILE_RETURNED", "Physical file returned", $"File {row["file_reference"]} has been returned."));

        return Detail(actor, id);
    }

    private Dictionary<string, object?> AssertAccess(Actor actor, string id)
    {
        var row = db.One("SELECT * FROM case_file_movements WHERE id=?", id) ?? throw AppException.NotFound("File movement record not found.");
        if (!actor.IsProtected && Convert.ToString(row["organization_id"], CultureInfo.InvariantCulture) != actor.OrganizationId)
            throw AppException.Forbidden("File movement belongs to another organisation.");

        if (actor.Has("CASE_VIEW_STATE") || actor.Has("CASEMGMT_VIEW_STATE") || actor.Has("DOC_REPO_VIEW_STATE"))
            return row;

        if (actor.JurisdictionId is not null && (actor.Has("CASE_VIEW_JURISDICTION") || actor.Has("CASEMGMT_VIEW_JURISDICTION") || actor.Has("DOC_REPO_VIEW_JURISDICTION")))
        {
            var fromJur = Convert.ToString(row["from_jurisdiction_id"], CultureInfo.InvariantCulture);
            var toJur = Convert.ToString(row["to_jurisdiction_id"], CultureInfo.InvariantCulture);
            if ((fromJur is not null && grievances.JurisdictionContains(actor.JurisdictionId, fromJur)) ||
                (toJur is not null && grievances.JurisdictionContains(actor.JurisdictionId, toJur)))
                return row;
        }

        if (string.Equals(Convert.ToString(row["from_user_id"], CultureInfo.InvariantCulture), actor.Sub, StringComparison.Ordinal) ||
            string.Equals(Convert.ToString(row["to_user_id"], CultureInfo.InvariantCulture), actor.Sub, StringComparison.Ordinal) ||
            string.Equals(Convert.ToString(row["current_holder_user_id"], CultureInfo.InvariantCulture), actor.Sub, StringComparison.Ordinal))
            return row;

        throw AppException.Forbidden("This file movement record is outside your permitted scope.");
    }

    private static void ApplyScope(Actor actor, List<string> where, List<object?> values)
    {
        if (!actor.IsProtected)
        {
            where.Add("fm.organization_id=?");
            values.Add(actor.OrganizationId);
        }
        if (actor.Has("CASE_VIEW_STATE") || actor.Has("CASEMGMT_VIEW_STATE") || actor.Has("DOC_REPO_VIEW_STATE"))
            return;

        if (actor.JurisdictionId is not null && (actor.Has("CASE_VIEW_JURISDICTION") || actor.Has("CASEMGMT_VIEW_JURISDICTION") || actor.Has("DOC_REPO_VIEW_JURISDICTION")))
        {
            where.Add("(fm.from_jurisdiction_id IN (WITH RECURSIVE from_descendants(id) AS (SELECT id FROM jurisdiction_units WHERE id=? UNION ALL SELECT j.id FROM jurisdiction_units j JOIN from_descendants d ON d.id=j.parent_id) SELECT id FROM from_descendants) OR fm.to_jurisdiction_id IN (WITH RECURSIVE to_descendants(id) AS (SELECT id FROM jurisdiction_units WHERE id=? UNION ALL SELECT j.id FROM jurisdiction_units j JOIN to_descendants d ON d.id=j.parent_id) SELECT id FROM to_descendants) OR fm.from_user_id=? OR fm.to_user_id=? OR fm.current_holder_user_id=?)");
            values.Add(actor.JurisdictionId);
            values.Add(actor.JurisdictionId);
            values.Add(actor.Sub);
            values.Add(actor.Sub);
            values.Add(actor.Sub);
            return;
        }

        where.Add("(fm.from_user_id=? OR fm.to_user_id=? OR fm.current_holder_user_id=?)");
        values.Add(actor.Sub);
        values.Add(actor.Sub);
        values.Add(actor.Sub);
    }
}
