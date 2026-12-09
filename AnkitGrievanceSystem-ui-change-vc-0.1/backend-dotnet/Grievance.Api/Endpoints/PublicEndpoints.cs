using System.Globalization;

namespace Grievance.Api.Endpoints;

public static class PublicEndpoints
{
    public static void MapPublicEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/v1/public").WithTags("Public Grievances");
        group.MapPut("/profile", UpdateProfile);
        group.MapPost("/grievances", Create);
        group.MapGet("/grievances", List);
        group.MapGet("/grievances/{id}", Detail);
        group.MapGet("/grievances/{id}/timeline", Timeline);
        group.MapPost("/grievances/{id}/acknowledge", Acknowledge);
        group.MapPost("/grievances/{id}/reopen", Reopen);
        group.MapPost("/grievances/{id}/documents", Upload);
        group.MapPatch("/grievances/{id}", Update);
        group.MapGet("/grievances/{id}/documents/{documentId}/download", Download);
        group.MapGet("/track/{referenceNo}", Track);
    }

    private static async Task<IResult> UpdateProfile(HttpContext context, AuthService auth, IDb db, AuditService audit, CancellationToken cancellationToken)
    {
        var actor = auth.RequirePublic(context);
        var body = await JsonBody.ReadAsync(context.Request, cancellationToken);
        var fullName = body.RequiredString("fullName", 2, 150).Trim();
        var email = body.Email("email")?.Trim().ToLowerInvariant();
        var address = body.OptionalString("address", 500)?.Trim();
        var gender = AuthEndpoints.ValidateOptionalGender(body);
        var dateOfBirth = body.OptionalDate("dateOfBirth", allowFuture: false);
        var districtId = AuthEndpoints.ValidateOptionalDistrict(db, body.OptionalString("districtId", 64));

        var current = db.One("SELECT email,email_verified_at FROM public_users WHERE id=?", actor.Sub)
            ?? throw AppException.NotFound("Citizen profile not found.");
        var currentEmail = Convert.ToString(current["email"], CultureInfo.InvariantCulture)?.Trim().ToLowerInvariant();
        var emailChanged = !string.Equals(currentEmail, email, StringComparison.OrdinalIgnoreCase);

        db.Execute(
            """
            UPDATE public_users
            SET full_name=?,
                email=?,
                address=?,
                gender=?,
                date_of_birth=?,
                district_id=?,
                email_verified_at=CASE WHEN ?=1 THEN NULL ELSE email_verified_at END,
                updated_at=CURRENT_TIMESTAMP
            WHERE id=?
            """,
            fullName, string.IsNullOrWhiteSpace(email) ? null : email, address, gender, dateOfBirth, districtId, emailChanged ? 1 : 0, actor.Sub);
        audit.Write(context, "PUBLIC_PROFILE_UPDATE", "PUBLIC_USER", actor.Sub);
        var updated = db.One("SELECT p.id,p.full_name AS fullName,p.mobile,p.email,p.address,p.gender,p.date_of_birth AS dateOfBirth,p.district_id AS districtId,j.name AS districtName,p.email_verified_at AS emailVerifiedAt FROM public_users p LEFT JOIN jurisdiction_units j ON j.id=p.district_id WHERE p.id=?", actor.Sub);
        return ApiResults.Ok(updated, "Profile updated successfully.");
    }

    private static async Task<IResult> Create(HttpContext context, AuthService auth, IDb db, CaseService cases, AuditService audit, CancellationToken cancellationToken)
    {
        var actor = auth.RequirePublic(context); var body = await JsonBody.ReadAsync(context.Request, cancellationToken);
        var requesterName = body.RequiredString("requesterName", 2, 150); var mobile = body.Mobile("requesterMobile"); var email = body.Email("requesterEmail");
        var address = body.OptionalString("requesterAddress", 500); var jurisdictionId = body.RequiredString("jurisdictionId"); var categoryId = body.RequiredString("categoryId");
        var priorityId = body.RequiredString("priorityId"); var title = body.RequiredString("title", 5, 200); var description = body.RequiredString("description", 20, 5000);
        var incidentDate = body.OptionalDate("incidentDate", allowFuture: false);
        var location = body.OptionalString("location", 500)?.Trim();
        var user = db.One("SELECT * FROM public_users WHERE id=?", actor.Sub)!;
        if (mobile != Convert.ToString(user["mobile"], CultureInfo.InvariantCulture)) throw AppException.Conflict("The requester mobile number must match the verified mobile number.");
        var selected = db.One("SELECT j.organization_id AS organizationId FROM jurisdiction_units j JOIN categories c ON c.id=? AND c.organization_id=j.organization_id JOIN priorities p ON p.id=? AND p.organization_id=j.organization_id WHERE j.id=? AND j.is_active=1 AND c.is_active=1 AND p.is_active=1", categoryId, priorityId, jurisdictionId)
                     ?? throw AppException.Conflict("The selected jurisdiction, category, and priority are not a valid combination.");
        var result = (Dictionary<string, object?>)cases.Create(new CreateGrievanceInput(Convert.ToString(selected["organizationId"], CultureInfo.InvariantCulture)!, actor.Sub, null, requesterName, mobile, string.IsNullOrWhiteSpace(email) ? Convert.ToString(user["email"], CultureInfo.InvariantCulture) : email, address, jurisdictionId, categoryId, priorityId, title, description, incidentDate, location), false);
        audit.Write(context, "CASE_CREATE_PUBLIC", "GRIEVANCE", Convert.ToString(result["id"], CultureInfo.InvariantCulture), newValue: new { referenceNo = result["reference_no"] });
        return ApiResults.Created(result, "Grievance submitted successfully.");
    }

    private static IResult List(HttpContext context, AuthService auth, IDb db)
    {
        var actor = auth.RequirePublic(context); var (page, pageSize, offset) = RequestHelpers.Pagination(context.Request.Query); var search = context.Request.Query.Value("search")?.Trim();
        var parameters = new List<object?> { actor.Sub }; var where = "g.public_user_id=?";
        if (!string.IsNullOrWhiteSpace(search)) { where += " AND (g.reference_no LIKE ? OR g.title LIKE ?)"; parameters.Add($"%{search}%"); parameters.Add($"%{search}%"); }
        var total = db.Long($"SELECT COUNT(*) FROM grievances g WHERE {where}", parameters.ToArray());
        parameters.Add(pageSize); parameters.Add(offset);
        var items = db.All($"SELECT g.id,g.reference_no AS referenceNo,g.title,g.status,g.sla_due_at AS slaDueAt,g.created_at AS createdAt,j.name AS jurisdictionName,c.name AS categoryName,p.name AS priorityName FROM grievances g JOIN jurisdiction_units j ON j.id=g.jurisdiction_id JOIN categories c ON c.id=g.category_id JOIN priorities p ON p.id=g.priority_id WHERE {where} ORDER BY g.created_at DESC LIMIT ? OFFSET ?", parameters.ToArray());
        return ApiResults.Paginated(items, total, page, pageSize);
    }

    private static IResult Detail(string id, HttpContext context, AuthService auth, CaseService cases)
    { var actor = auth.RequirePublic(context); var row = cases.AssertPublicAccess(actor.Sub, id); return ApiResults.Ok(cases.GetDetail(Convert.ToString(row["id"], CultureInfo.InvariantCulture)!, false)); }

    private static IResult Timeline(string id, HttpContext context, AuthService auth, CaseService cases, IDb db)
    {
        var actor = auth.RequirePublic(context); var row = cases.AssertPublicAccess(actor.Sub, id);
        var timeline = db.All("SELECT id,event_type AS eventType,public_message AS message,new_status AS status,created_at AS createdAt FROM grievance_history WHERE grievance_id=? AND is_public_visible=1 ORDER BY created_at", row["id"]);
        return ApiResults.Ok(timeline);
    }

    private static IResult Acknowledge(string id, HttpContext context, AuthService auth, CaseService cases, IDb db, AuditService audit)
    {
        var actor = auth.RequirePublic(context);
        var row = cases.AssertPublicAccess(actor.Sub, id);
        var grievanceId = Convert.ToString(row["id"], CultureInfo.InvariantCulture)!;
        db.Transaction((connection, transaction) =>
        {
            db.Execute(connection, transaction, "UPDATE grievances SET citizen_update_ack_at=CURRENT_TIMESTAMP,updated_at=CURRENT_TIMESTAMP,version=version+1 WHERE id=?", grievanceId);
            cases.AddHistory(connection, transaction, grievanceId, "CASE_CITIZEN_ACKNOWLEDGED", new Dictionary<string, object?>
            {
                ["internalMessage"] = "Citizen acknowledged the latest case update.",
                ["publicMessage"] = "Update acknowledged by the citizen.",
                ["isPublicVisible"] = true,
                ["actorPublicUserId"] = actor.Sub
            });
        });
        audit.Write(context, "CASE_CITIZEN_ACKNOWLEDGE", "GRIEVANCE", grievanceId);
        return ApiResults.Ok(cases.GetDetail(grievanceId, false), "Update acknowledged successfully.");
    }

    private static async Task<IResult> Reopen(string id, HttpContext context, AuthService auth, CaseService cases, IDb db, INotificationService notifications, AuditService audit, CancellationToken cancellationToken)
    {
        var actor = auth.RequirePublic(context); var body = await JsonBody.ReadAsync(context.Request, cancellationToken); var reason = body.RequiredString("reason", 10, 1000);
        var row = cases.AssertPublicAccess(actor.Sub, id); var status = Convert.ToString(row["status"], CultureInfo.InvariantCulture)!;
        if (status is not ("RESOLVED" or "CLOSED" or "REJECTED")) throw AppException.Conflict("Only resolved, closed, or rejected grievances can be reopened.");
        var reopenDays = ReadReopenDays(db);
        var referenceTimestamp = Convert.ToString(row["closed_at"] ?? row["resolved_at"] ?? row["updated_at"], CultureInfo.InvariantCulture);
        if (DateTimeOffset.TryParse(referenceTimestamp, CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal, out var closedAt) &&
            (DateTimeOffset.UtcNow - closedAt).TotalDays > reopenDays)
            throw AppException.Conflict($"Grievances can only be reopened within {reopenDays} days of resolution or closure.");
        db.Transaction((connection, transaction) =>
        {
            db.Execute(connection, transaction, "UPDATE grievances SET status='REOPENED',reopened_at=CURRENT_TIMESTAMP,citizen_update_ack_at=NULL,updated_at=CURRENT_TIMESTAMP,version=version+1 WHERE id=?", row["id"]);
            db.Execute(connection, transaction, "INSERT INTO grievance_remarks (id,grievance_id,remark_type,message,created_by_public_user_id) VALUES (?,?,?,?,?)", Ids.New("REM"), row["id"], "PUBLIC", reason, actor.Sub);
            cases.AddHistory(connection, transaction, Convert.ToString(row["id"], CultureInfo.InvariantCulture)!, "CASE_REOPENED", new Dictionary<string, object?>
            {
                ["previousStatus"] = status,
                ["newStatus"] = "REOPENED",
                ["internalMessage"] = $"Citizen reopened grievance: {reason}",
                ["publicMessage"] = "Complaint reopened for further action.",
                ["isPublicVisible"] = true,
                ["actorPublicUserId"] = actor.Sub
            });
        });
        if (row["current_assignee_id"] is not null) notifications.Enqueue(new NotificationInput(Convert.ToString(row["current_assignee_id"], CultureInfo.InvariantCulture), null, Convert.ToString(row["id"], CultureInfo.InvariantCulture), "CASE_REOPENED", "Grievance reopened", $"Grievance {row["reference_no"]} was reopened by the citizen on {FormatNow()}. Filed on {Format(Convert.ToString(row["created_at"], CultureInfo.InvariantCulture)!)}."));
        audit.Write(context, "CASE_REOPEN", "GRIEVANCE", Convert.ToString(row["id"], CultureInfo.InvariantCulture));
        return ApiResults.Ok(cases.GetDetail(Convert.ToString(row["id"], CultureInfo.InvariantCulture)!, false), "Grievance reopened successfully.");
    }

    private static async Task<IResult> Upload(string id, HttpContext context, AuthService auth, CaseService cases, IDb db, FileService files, INotificationService notifications, AuditService audit, CancellationToken cancellationToken)
    {
        var actor = auth.RequirePublic(context); var row = cases.AssertPublicAccess(actor.Sub, id); var status = Convert.ToString(row["status"], CultureInfo.InvariantCulture);
        if (status is "RESOLVED" or "CLOSED" or "REJECTED") throw AppException.Conflict("This grievance can no longer be updated. Reopen it before adding documents.");
        if (!context.Request.HasFormContentType) throw AppException.Validation(new { file = new[] { "A file is required." } });
        var form = await context.Request.ReadFormAsync(cancellationToken); var file = form.Files.FirstOrDefault() ?? throw AppException.Validation(new { file = new[] { "A file is required." } });
        var document = await files.StoreAsync(Convert.ToString(row["id"], CultureInfo.InvariantCulture)!, file, "PUBLIC", form["documentType"].FirstOrDefault() ?? "SUPPORTING", null, actor.Sub, cancellationToken);
        db.Execute("UPDATE grievances SET citizen_update_ack_at=NULL,updated_at=CURRENT_TIMESTAMP,version=version+1 WHERE id=?", row["id"]);
        if (row["current_assignee_id"] is not null) notifications.Enqueue(new NotificationInput(Convert.ToString(row["current_assignee_id"], CultureInfo.InvariantCulture), null, Convert.ToString(row["id"], CultureInfo.InvariantCulture), "CASE_DOCUMENT_UPLOADED", "Citizen added a document", $"A new supporting document was added to grievance {row["reference_no"]} on {FormatNow()}. Filed on {Format(Convert.ToString(row["created_at"], CultureInfo.InvariantCulture)!)}."));
        var documentId = document.Id; audit.Write(context, "CASE_DOCUMENT_UPLOAD", "DOCUMENT", documentId);
        return ApiResults.Created(document, "Document uploaded and scanned successfully.");
    }

    private static async Task<IResult> Update(string id, HttpContext context, AuthService auth, CaseService cases, IDb db, INotificationService notifications, AuditService audit, CancellationToken cancellationToken)
    {
        var actor = auth.RequirePublic(context); var body = await JsonBody.ReadAsync(context.Request, cancellationToken); var title = body.RequiredString("title", 5, 200); var description = body.RequiredString("description", 20, 5000);
        var row = cases.AssertPublicAccess(actor.Sub, id); var status = Convert.ToString(row["status"], CultureInfo.InvariantCulture);
        if (status is "RESOLVED" or "CLOSED" or "REJECTED") throw AppException.Conflict("This grievance can no longer be edited. Use reopen if it was resolved or closed.");
        db.Transaction((connection, transaction) =>
        {
            db.Execute(connection, transaction, "UPDATE grievances SET title=?,description=?,citizen_update_ack_at=NULL,updated_at=CURRENT_TIMESTAMP,version=version+1 WHERE id=?", title, description, row["id"]);
            cases.AddHistory(connection, transaction, Convert.ToString(row["id"], CultureInfo.InvariantCulture)!, "CASE_UPDATED", new Dictionary<string, object?>
            {
                ["internalMessage"] = "Citizen updated grievance details.",
                ["publicMessage"] = "Grievance details updated by citizen.",
                ["isPublicVisible"] = true,
                ["actorPublicUserId"] = actor.Sub
            });
        });
        if (row["current_assignee_id"] is not null) notifications.Enqueue(new NotificationInput(Convert.ToString(row["current_assignee_id"], CultureInfo.InvariantCulture), null, Convert.ToString(row["id"], CultureInfo.InvariantCulture), "CASE_UPDATED", "Grievance details updated", $"Grievance {row["reference_no"]} details were updated by the citizen on {FormatNow()}. Filed on {Format(Convert.ToString(row["created_at"], CultureInfo.InvariantCulture)!)}."));
        audit.Write(context, "CASE_UPDATE_PUBLIC", "GRIEVANCE", Convert.ToString(row["id"], CultureInfo.InvariantCulture)); return ApiResults.Ok(cases.GetDetail(Convert.ToString(row["id"], CultureInfo.InvariantCulture)!, false), "Grievance details updated successfully.");
    }

    private static IResult Download(string id, string documentId, HttpContext context, AuthService auth, CaseService cases, FileService files, AuditService audit)
    {
        var actor = auth.RequirePublic(context); var grievance = cases.AssertPublicAccess(actor.Sub, id); var (document, path) = files.Open(documentId);
        if (!string.Equals(Convert.ToString(document["grievance_id"], CultureInfo.InvariantCulture), Convert.ToString(grievance["id"], CultureInfo.InvariantCulture), StringComparison.Ordinal) || Convert.ToString(document["visibility"], CultureInfo.InvariantCulture) != "PUBLIC") throw AppException.NotFound("Public document not found.");
        audit.Write(context, "PUBLIC_DOCUMENT_DOWNLOAD", "DOCUMENT", documentId);
        return Results.File(path, Convert.ToString(document["mime_type"], CultureInfo.InvariantCulture), Convert.ToString(document["original_name"], CultureInfo.InvariantCulture), enableRangeProcessing: true);
    }

    private static IResult Track(string referenceNo, HttpContext context, IDb db, CaseService cases)
    {
        var mobile = context.Request.Query.Value("mobile");
        if (mobile is null || mobile.Length != 10 || !mobile.All(char.IsDigit)) throw AppException.Validation(new { mobile = new[] { "Must contain exactly 10 digits." } });
        var row = db.One("SELECT id FROM grievances WHERE reference_no=? AND requester_mobile=?", referenceNo, mobile);
        return row is null ? Results.Json(new { success = false, message = "No grievance matched the supplied reference and mobile number.", errors = Array.Empty<object>() }, statusCode: 404) : ApiResults.Ok(cases.GetDetail(Convert.ToString(row["id"], CultureInfo.InvariantCulture)!, false));
    }

    private static string Format(string value) => DateTimeOffset.TryParse(value, CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind, out var date) ? date.ToLocalTime().ToString("d MMM yyyy, hh:mm tt", CultureInfo.GetCultureInfo("en-IN")) : value;
    private static string FormatNow() => DateTimeOffset.Now.ToString("d MMM yyyy, hh:mm tt", CultureInfo.GetCultureInfo("en-IN"));

    private static int ReadReopenDays(IDb db)
    {
        var setting = db.One("SELECT value_json FROM system_settings WHERE key='public.reopenDays'");
        if (setting is null) return 7;
        try
        {
            using var doc = System.Text.Json.JsonDocument.Parse(Convert.ToString(setting["value_json"], CultureInfo.InvariantCulture) ?? "{}");
            if (doc.RootElement.TryGetProperty("days", out var days) && days.TryGetInt32(out var value) && value >= 1)
                return value;
        }
        catch (System.Text.Json.JsonException) { }
        return 7;
    }
}
