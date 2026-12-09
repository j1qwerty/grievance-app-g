using System.Globalization;

namespace Grievance.Application.Services;

public sealed record DocumentAssociationInput(
    string? GrievanceId,
    string? LegalCaseId,
    string? HearingId,
    string? NoticeId,
    string JurisdictionId);

public sealed class LegalDocumentService(IDb db, CaseService grievances, LegalCaseService legalCases, IManagedFileStorage storage)
{
    public object List(Actor actor, IReadOnlyDictionary<string, string> query)
    {
        var page = Math.Max(1, ParseInt(query, "page", 1));
        var pageSize = Math.Clamp(ParseInt(query, "pageSize", 25), 1, 100);
        var where = new List<string> { "organization_id=?" };
        var values = new List<object?> { actor.OrganizationId };
        AppendAccessScope(actor, where, values, "jurisdiction_id", "legal_case_id", "grievance_id");
        var search = Get(query, "search");
        var category = Get(query, "category");
        var visibility = Get(query, "visibility");
        var caseId = Get(query, "legalCaseId");
        var grievanceId = Get(query, "grievanceId");

        if (!string.IsNullOrWhiteSpace(search))
        {
            where.Add("(document_number LIKE ? OR title LIKE ? OR category LIKE ? OR current_version_id IN (SELECT id FROM legal_document_versions WHERE original_name LIKE ?))");
            var term = $"%{search}%";
            values.Add(term); values.Add(term); values.Add(term); values.Add(term);
        }
        if (!string.IsNullOrWhiteSpace(category)) { where.Add("category=?"); values.Add(category); }
        if (!string.IsNullOrWhiteSpace(visibility)) { where.Add("visibility=?"); values.Add(visibility); }
        if (!string.IsNullOrWhiteSpace(caseId)) { where.Add("legal_case_id=?"); values.Add(caseId); }
        if (!string.IsNullOrWhiteSpace(grievanceId)) { where.Add("grievance_id=?"); values.Add(grievanceId); }

        var whereSql = string.Join(" AND ", where);
        var total = db.Long($"SELECT COUNT(*) FROM legal_documents d WHERE {whereSql}", values.ToArray());
        var rows = db.All(
            $"""
            SELECT d.id,d.document_number AS documentNumber,d.title,d.category,d.visibility,d.status,
                   d.current_version AS currentVersion,d.created_at AS createdAt,d.updated_at AS updatedAt,
                   v.id AS versionId,v.original_name AS originalName,v.mime_type AS mimeType,v.size_bytes AS sizeBytes,
                   v.sha256,v.scan_status AS scanStatus,
                   d.grievance_id AS grievanceId,
                   (SELECT reference_no FROM grievances WHERE id=d.grievance_id) AS grievanceReference,
                   d.legal_case_id AS legalCaseId,
                   (SELECT case_number FROM legal_cases WHERE id=d.legal_case_id) AS caseNumber,
                   d.hearing_id AS hearingId,
                   (SELECT title FROM case_hearings WHERE id=d.hearing_id) AS hearingTitle,
                   d.notice_id AS noticeId,
                   (SELECT notice_number FROM legal_notices WHERE id=d.notice_id) AS noticeNumber,
                   (SELECT name FROM jurisdiction_units WHERE id=d.jurisdiction_id) AS jurisdictionName
            FROM legal_documents d
            JOIN legal_document_versions v ON v.id=d.current_version_id
            WHERE {whereSql}
            ORDER BY d.updated_at DESC
            LIMIT ? OFFSET ?
            """,
            values.Concat(new object?[] { pageSize, (page - 1) * pageSize }).ToArray());

        return new { items = rows, pagination = new { page, pageSize, total, totalPages = Math.Max(1, (int)Math.Ceiling(total / (double)pageSize)) } };
    }

    public Dictionary<string, object?> AssertAccess(Actor actor, string documentId, bool forWrite = false)
    {
        var row = db.One(
            """
            SELECT d.*,
                   lc.current_assignee_id AS case_assignee_id,
                   g.current_assignee_id AS grievance_assignee_id
            FROM legal_documents d
            LEFT JOIN legal_cases lc ON lc.id=d.legal_case_id
            LEFT JOIN grievances g ON g.id=d.grievance_id
            WHERE d.id=? AND d.organization_id=?
            """, documentId, actor.OrganizationId)
            ?? throw AppException.NotFound("Document not found.");

        var allowed = actor.Has("DOC_REPO_VIEW_STATE")
            || actor.Has("DOC_REPO_VIEW_JURISDICTION") && actor.JurisdictionId is not null &&
               grievances.JurisdictionContains(actor.JurisdictionId, Convert.ToString(row["jurisdiction_id"], CultureInfo.InvariantCulture)!)
            || actor.Has("DOC_REPO_VIEW_ASSIGNED") &&
               (string.Equals(Convert.ToString(row["case_assignee_id"], CultureInfo.InvariantCulture), actor.Sub, StringComparison.Ordinal)
                || string.Equals(Convert.ToString(row["grievance_assignee_id"], CultureInfo.InvariantCulture), actor.Sub, StringComparison.Ordinal)
                || string.Equals(Convert.ToString(row["created_by_internal_user_id"], CultureInfo.InvariantCulture), actor.Sub, StringComparison.Ordinal))
            || actor.Has("LEGAL_DOCUMENT_VIEW") && row["legal_case_id"] is not null &&
               IsAssignedLegalAdviser(actor.Sub, Convert.ToString(row["legal_case_id"], CultureInfo.InvariantCulture)!);
        if (!allowed) throw AppException.Forbidden("This document is outside your permitted scope.");

        if (forWrite && Convert.ToString(row["status"], CultureInfo.InvariantCulture) != "ACTIVE")
            throw AppException.Conflict("This document is no longer active.");
        return row;
    }

    public async Task<object> UploadAsync(
        Actor actor,
        string title,
        string category,
        string visibility,
        string? description,
        DocumentAssociationInput association,
        Stream input,
        string originalName,
        string contentType,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(association.LegalCaseId) && string.IsNullOrWhiteSpace(association.GrievanceId) && string.IsNullOrWhiteSpace(association.NoticeId) && string.IsNullOrWhiteSpace(association.HearingId))
            throw AppException.Validation(new { association = new[] { "At least one grievance, case, hearing, or notice association is required." } });
        var bytes = await ReadLimitedAsync(input, 50 * 1024 * 1024, cancellationToken);
        var stored = await storage.StoreAsync(originalName, contentType, bytes, cancellationToken);
        var documentId = Ids.New("LDD");
        var versionId = Ids.New("LDV");
        var documentNumber = BuildDocumentNumber();
        var now = DateTimeOffset.UtcNow.ToString("O", CultureInfo.InvariantCulture);
        var jurisdictionId = ResolveAssociation(actor, association);

        db.Transaction((connection, transaction) =>
        {
            db.Execute(connection, transaction,
                """
                INSERT INTO legal_documents
                (id,document_number,organization_id,jurisdiction_id,title,description,category,visibility,status,current_version,current_version_id,
                 grievance_id,legal_case_id,hearing_id,notice_id,created_by_internal_user_id,created_at,updated_at)
                VALUES (?,?,?,?,?,?,?,?,?,?,?,?,?,?,?,?,?,?)
                """,
                documentId, documentNumber, actor.OrganizationId, jurisdictionId, title, description, category, visibility, "ACTIVE", 1, versionId,
                association.GrievanceId, association.LegalCaseId, association.HearingId, association.NoticeId, actor.Sub, now, now);
            db.Execute(connection, transaction,
                """
                INSERT INTO legal_document_versions
                (id,document_id,version_number,stored_name,original_name,mime_type,size_bytes,sha256,scan_status,storage_status,
                 uploaded_by_internal_user_id,created_at)
                VALUES (?,?,?,?,?,?,?,?,?,?,?,?)
                """,
                versionId, documentId, 1, stored.StoredName, originalName, contentType, stored.SizeBytes, stored.Sha256, stored.ScanStatus, stored.StorageStatus, actor.Sub, now);
        });

        return Detail(actor, documentId);
    }

    public async Task<object> AddVersionAsync(
        Actor actor,
        string documentId,
        Stream input,
        string originalName,
        string contentType,
        CancellationToken cancellationToken)
    {
        var document = AssertAccess(actor, documentId, true);
        var bytes = await ReadLimitedAsync(input, 50 * 1024 * 1024, cancellationToken);
        var stored = await storage.StoreAsync(originalName, contentType, bytes, cancellationToken);
        var nextVersion = Convert.ToInt32(document["current_version"], CultureInfo.InvariantCulture) + 1;
        var versionId = Ids.New("LDV");
        var now = DateTimeOffset.UtcNow.ToString("O", CultureInfo.InvariantCulture);
        db.Transaction((connection, transaction) =>
        {
            db.Execute(connection, transaction,
                "INSERT INTO legal_document_versions (id,document_id,version_number,stored_name,original_name,mime_type,size_bytes,sha256,scan_status,storage_status,uploaded_by_internal_user_id,created_at) VALUES (?,?,?,?,?,?,?,?,?,?,?,?)",
                versionId, documentId, nextVersion, stored.StoredName, originalName, contentType, stored.SizeBytes, stored.Sha256, stored.ScanStatus, stored.StorageStatus, actor.Sub, now);
            db.Execute(connection, transaction,
                "UPDATE legal_documents SET current_version=?,current_version_id=?,updated_at=CURRENT_TIMESTAMP WHERE id=?",
                nextVersion, versionId, documentId);
        });
        return Detail(actor, documentId);
    }

    public object Detail(Actor actor, string documentId)
    {
        var row = AssertAccess(actor, documentId);
        var versions = db.All(
            "SELECT id,version_number AS versionNumber,original_name AS originalName,mime_type AS mimeType,size_bytes AS sizeBytes,sha256,scan_status AS scanStatus,storage_status AS storageStatus,uploaded_by_internal_user_id AS uploadedBy,created_at AS createdAt FROM legal_document_versions WHERE document_id=? ORDER BY version_number DESC",
            documentId);
        return new { document = row, versions };
    }

    public (Dictionary<string, object?> Version, string Path) Open(Actor actor, string documentId, int? version)
    {
        var row = AssertAccess(actor, documentId);
        Dictionary<string, object?> versionRow;
        if (version.HasValue)
            versionRow = db.One("SELECT * FROM legal_document_versions WHERE document_id=? AND version_number=?", documentId, version.Value)
                ?? throw AppException.NotFound("Document version not found.");
        else
            versionRow = db.One("SELECT * FROM legal_document_versions WHERE id=?", row["current_version_id"])
                ?? throw AppException.NotFound("Document version not found.");
        if (!string.Equals(Convert.ToString(versionRow["scan_status"], CultureInfo.InvariantCulture), "CLEAN", StringComparison.Ordinal)
            || !string.Equals(Convert.ToString(versionRow["storage_status"], CultureInfo.InvariantCulture), "APPROVED", StringComparison.Ordinal))
            throw new AppException(404, "Document version is not approved for download.", "DOCUMENT_VERSION_NOT_AVAILABLE");
        var path = storage.OpenApproved(
            Convert.ToString(versionRow["stored_name"], CultureInfo.InvariantCulture)!,
            Convert.ToString(versionRow["sha256"], CultureInfo.InvariantCulture));
        return (versionRow, path);
    }

    public async Task<object> CreateGeneratedTextAsync(
        Actor actor,
        string title,
        string category,
        string visibility,
        DocumentAssociationInput association,
        string fileName,
        byte[] content)
    {
        var jurisdictionId = ResolveAssociation(actor, association);
        var stored = await storage.StoreAsync(fileName, "text/plain", content, CancellationToken.None);
        var documentId = Ids.New("LDD");
        var versionId = Ids.New("LDV");
        var now = DateTimeOffset.UtcNow.ToString("O", CultureInfo.InvariantCulture);
        db.Transaction((connection, transaction) =>
        {
            db.Execute(connection, transaction,
                "INSERT INTO legal_documents (id,document_number,organization_id,jurisdiction_id,title,category,visibility,status,current_version,current_version_id,grievance_id,legal_case_id,hearing_id,notice_id,created_by_internal_user_id,created_at,updated_at) VALUES (?,?,?,?,?,?,?,?,?,?,?,?,?,?,?,?,?)",
                documentId, BuildDocumentNumber(), actor.OrganizationId, jurisdictionId, title, category, visibility, "ACTIVE", 1, versionId, association.GrievanceId, association.LegalCaseId, association.HearingId, association.NoticeId, actor.Sub, now, now);
            db.Execute(connection, transaction,
                "INSERT INTO legal_document_versions (id,document_id,version_number,stored_name,original_name,mime_type,size_bytes,sha256,scan_status,storage_status,uploaded_by_internal_user_id,created_at) VALUES (?,?,?,?,?,?,?,?,?,?,?,?)",
                versionId, documentId, 1, stored.StoredName, fileName, "text/plain", stored.SizeBytes, stored.Sha256, stored.ScanStatus, stored.StorageStatus, actor.Sub, now);
        });
        return Detail(actor, documentId);
    }

    private static async Task<byte[]> ReadLimitedAsync(Stream input, int maxBytes, CancellationToken ct)
    {
        using var memory = new MemoryStream();
        var buffer = new byte[81920];
        var total = 0L;
        while (true)
        {
            var read = await input.ReadAsync(buffer, ct);
            if (read == 0) break;
            total += read;
            if (total > maxBytes) throw new AppException(413, "File exceeds the repository upload limit of 50 MB.", "FILE_TOO_LARGE");
            memory.Write(buffer, 0, read);
        }
        return memory.ToArray();
    }

    private string ResolveAssociation(Actor actor, DocumentAssociationInput association)
    {
        var resolved = association.JurisdictionId;

        if (association.LegalCaseId is not null)
        {
            var legalCase = legalCases.AssertAccess(actor, association.LegalCaseId);
            resolved = Convert.ToString(legalCase["jurisdiction_id"], CultureInfo.InvariantCulture)!;
            if (association.GrievanceId is not null &&
                !string.Equals(Convert.ToString(legalCase["grievance_id"], CultureInfo.InvariantCulture), association.GrievanceId, StringComparison.Ordinal))
                throw AppException.Conflict("The case and grievance associations do not match.");
        }

        if (association.GrievanceId is not null)
        {
            var grievance = grievances.AssertInternalAccess(actor, association.GrievanceId);
            var grievanceJurisdiction = Convert.ToString(grievance["jurisdiction_id"], CultureInfo.InvariantCulture)!;
            if (association.LegalCaseId is null) resolved = grievanceJurisdiction;
            else if (!string.Equals(resolved, grievanceJurisdiction, StringComparison.Ordinal))
                throw AppException.Conflict("The document associations belong to different jurisdictions.");
        }

        if (association.HearingId is not null)
        {
            var hearing = db.One("SELECT id,legal_case_id FROM case_hearings WHERE id=?", association.HearingId)
                ?? throw AppException.NotFound("Hearing not found.");
            var hearingCaseId = Convert.ToString(hearing["legal_case_id"], CultureInfo.InvariantCulture)!;
            if (association.LegalCaseId is not null && !string.Equals(association.LegalCaseId, hearingCaseId, StringComparison.Ordinal))
                throw AppException.Conflict("The hearing does not belong to the selected case.");
            var legalCase = legalCases.AssertAccess(actor, hearingCaseId);
            var hearingJurisdiction = Convert.ToString(legalCase["jurisdiction_id"], CultureInfo.InvariantCulture)!;
            if (association.LegalCaseId is null && association.GrievanceId is null) resolved = hearingJurisdiction;
            else if (!string.Equals(resolved, hearingJurisdiction, StringComparison.Ordinal))
                throw AppException.Conflict("The document associations belong to different jurisdictions.");
        }

        if (association.NoticeId is not null)
        {
            var notice = db.One("SELECT * FROM legal_notices WHERE id=? AND organization_id=?", association.NoticeId, actor.OrganizationId)
                ?? throw AppException.NotFound("Notice not found.");
            var caseId = notice["legal_case_id"] is null ? null : Convert.ToString(notice["legal_case_id"], CultureInfo.InvariantCulture);
            var grievanceId = notice["grievance_id"] is null ? null : Convert.ToString(notice["grievance_id"], CultureInfo.InvariantCulture);
            if (caseId is not null && association.LegalCaseId is null) legalCases.AssertAccess(actor, caseId);
            if (grievanceId is not null && association.GrievanceId is null) grievances.AssertInternalAccess(actor, grievanceId);
            var noticeJurisdiction = Convert.ToString(notice["jurisdiction_id"], CultureInfo.InvariantCulture)!;
            if (association.LegalCaseId is null && association.GrievanceId is null && association.HearingId is null) resolved = noticeJurisdiction;
            else if (!string.Equals(resolved, noticeJurisdiction, StringComparison.Ordinal))
                throw AppException.Conflict("The document associations belong to different jurisdictions.");
        }

        var hasLinkedObject = association.LegalCaseId is not null || association.GrievanceId is not null || association.HearingId is not null || association.NoticeId is not null;
        if (!hasLinkedObject && !actor.Has("DOC_REPO_VIEW_STATE") &&
            !(actor.Has("DOC_REPO_VIEW_JURISDICTION") && actor.JurisdictionId is not null && grievances.JurisdictionContains(actor.JurisdictionId, resolved)))
            throw AppException.Forbidden("You cannot create a repository document outside your permitted jurisdiction.");

        var jurisdiction = db.One("SELECT id,organization_id FROM jurisdiction_units WHERE id=? AND is_active=1", resolved)
            ?? throw AppException.NotFound("Jurisdiction not found.");
        if (!string.Equals(Convert.ToString(jurisdiction["organization_id"], CultureInfo.InvariantCulture), actor.OrganizationId, StringComparison.Ordinal))
            throw AppException.NotFound("Jurisdiction not found.");
        return resolved;
    }

    private void AppendAccessScope(Actor actor, List<string> where, List<object?> values, string jurisdictionColumn, string caseColumn, string grievanceColumn)
    {
        if (actor.Has("DOC_REPO_VIEW_STATE")) return;
        // Assigned scope and jurisdiction scope are alternatives, not cumulative: AssertAccess
        // grants on either one, so the list must OR them. Combining them with AND hid every
        // record inside a manager's own jurisdiction that was not also assigned to them.
        var scopes = new List<string>();
        if (actor.Has("DOC_REPO_VIEW_ASSIGNED"))
        {
            scopes.Add($"({caseColumn} IN (SELECT id FROM legal_cases WHERE current_assignee_id=?) OR {grievanceColumn} IN (SELECT id FROM grievances WHERE current_assignee_id=?) OR d.created_by_internal_user_id=?)");
            values.Add(actor.Sub); values.Add(actor.Sub); values.Add(actor.Sub);
        }
        if (actor.Has("LEGAL_DOCUMENT_VIEW"))
        {
            scopes.Add($"{caseColumn} IN (SELECT a.legal_case_id FROM legal_case_adviser_assignments a JOIN legal_advisers la ON la.id=a.legal_adviser_id WHERE a.status IN ('ACTIVE','COMPLETED','CLOSED') AND la.user_id=? AND la.is_active=1)");
            values.Add(actor.Sub);
        }
        if (actor.Has("DOC_REPO_VIEW_JURISDICTION") && actor.JurisdictionId is not null)
        {
            var jurisdictions = GetDescendants(actor.JurisdictionId);
            if (jurisdictions.Count > 0)
            {
                scopes.Add($"{jurisdictionColumn} IN ({string.Join(",", Enumerable.Repeat("?", jurisdictions.Count))})");
                values.AddRange(jurisdictions.Cast<object?>());
            }
        }
        if (scopes.Count > 0) where.Add("(" + string.Join(" OR ", scopes) + ")");
        else where.Add("1=0");
    }

    private bool IsAssignedLegalAdviser(string userId, string caseId)
        => db.Scalar(
            "SELECT 1 FROM legal_case_adviser_assignments a JOIN legal_advisers la ON la.id=a.legal_adviser_id WHERE a.legal_case_id=? AND a.status IN ('ACTIVE','COMPLETED','CLOSED') AND la.user_id=? AND la.is_active=1 LIMIT 1",
            caseId, userId) is not null;

    private List<string> GetDescendants(string root)
        => db.All(
            """
            WITH RECURSIVE tree(id) AS (
              SELECT id FROM jurisdiction_units WHERE id=?
              UNION ALL SELECT j.id FROM jurisdiction_units j JOIN tree t ON j.parent_id=t.id
            ) SELECT id FROM tree
            """, root).Select(x => Convert.ToString(x["id"], CultureInfo.InvariantCulture)!).ToList();

    private static int ParseInt(IReadOnlyDictionary<string, string> query, string key, int fallback)
        => int.TryParse(Get(query, key), NumberStyles.Integer, CultureInfo.InvariantCulture, out var value) ? value : fallback;

    private static string? Get(IReadOnlyDictionary<string, string> query, string key)
        => query.TryGetValue(key, out var value) ? value : null;

    private static string BuildDocumentNumber() => $"DOC-{DateTime.UtcNow:yyyy}-{Guid.NewGuid().ToString("N")[..8].ToUpperInvariant()}";
}
