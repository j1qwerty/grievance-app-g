using System.Globalization;
using System.Text.Json;

namespace Grievance.Api.Endpoints;

public static class NoticeManagementEndpoints
{
    public static void MapNoticeManagementEndpoints(this IEndpointRouteBuilder app)
    {
        var notices = app.MapGroup("/api/v1/notice-management").WithTags("Notices");
        notices.MapGet("/notices", List);
        notices.MapGet("/templates", ListActiveTemplates);
        notices.MapPost("/notices", Create);
        notices.MapGet("/notices/{id}", Detail);
        notices.MapPatch("/notices/{id}", Update);
        notices.MapPost("/notices/{id}/generate", Generate);
        notices.MapPost("/notices/{id}/issue", Issue);
        notices.MapPost("/notices/{id}/reminders", SendReminders);
        notices.MapPost("/notices/{id}/cancel", Cancel);
        notices.MapPost("/notices/{id}/recipients/{recipientId}/deliveries", LogDelivery);

        var documents = app.MapGroup("/api/v1/document-repository").WithTags("Document Repository");
        documents.MapGet("/documents", ListDocuments);
        documents.MapPost("/documents", UploadDocument);
        documents.MapGet("/documents/{id}", DocumentDetail);
        documents.MapPost("/documents/{id}/versions", AddVersion);
        documents.MapGet("/documents/{id}/download", DownloadDocument);
        documents.MapGet("/documents/{id}/versions/{version}/download", DownloadVersion);

        var templates = app.MapGroup("/api/v1/admin/notice-templates").WithTags("Notice Templates");
        templates.MapGet("", ListTemplates);
        templates.MapPost("", CreateTemplate);
        templates.MapPatch("/{id}", UpdateTemplate);
    }

    private static IResult List(HttpContext c, AuthService auth, NoticeManagementService service)
    {
        var actor = auth.RequireInternalAny(c, "NOTICE_VIEW_ASSIGNED", "NOTICE_VIEW_JURISDICTION", "NOTICE_VIEW_STATE");
        var query = c.Request.Query.ToDictionary(x => x.Key, x => x.Value.ToString(), StringComparer.Ordinal);
        return ApiResults.Ok(service.List(actor, query));
    }

    private static async Task<IResult> Create(HttpContext c, AuthService auth, NoticeManagementService service, AuditService audit, CancellationToken ct)
    {
        var actor = auth.RequireInternal(c, "NOTICE_CREATE");
        var b = await JsonBody.ReadAsync(c.Request, ct);
        var recipients = ReadRecipients(b.Root);
        var result = service.Create(actor, b.Enum("noticeType", "SUMMONS", "HEARING", "ADJOURNMENT", "COMPLIANCE", "REMINDER"),
            b.OptionalString("templateId", 100),
            b.OptionalString("legalCaseId", 100),
            b.OptionalString("grievanceId", 100),
            b.OptionalString("hearingId", 100),
            b.OptionalString("jurisdictionId", 100),
            b.OptionalString("subject", 500) ?? string.Empty,
            b.OptionalString("body", 20000) ?? string.Empty,
            recipients);
        audit.Write(c, "NOTICE_CREATED", "LEGAL_NOTICE", null);
        return ApiResults.Created(result, "Notice created successfully.");
    }

    private static IResult ListActiveTemplates(HttpContext c, AuthService auth, NoticeManagementService service)
    {
        var actor = auth.RequireInternalAny(c, "NOTICE_VIEW_ASSIGNED", "NOTICE_VIEW_JURISDICTION", "NOTICE_VIEW_STATE");
        return ApiResults.Ok(service.ListActiveTemplates(actor));
    }

    private static IResult Detail(string id, HttpContext c, AuthService auth, NoticeManagementService service)
    {
        var actor = auth.RequireInternalAny(c, "NOTICE_VIEW_ASSIGNED", "NOTICE_VIEW_JURISDICTION", "NOTICE_VIEW_STATE");
        return ApiResults.Ok(service.Detail(actor, id));
    }

    private static async Task<IResult> Update(string id, HttpContext c, AuthService auth, NoticeManagementService service, AuditService audit, CancellationToken ct)
    {
        var actor = auth.RequireInternal(c, "NOTICE_UPDATE");
        var b = await JsonBody.ReadAsync(c.Request, ct);
        var recipients = b.Root.TryGetProperty("recipients", out _) ? ReadRecipients(b.Root) : null;
        var result = service.Update(actor, id, b.OptionalString("subject", 500), b.OptionalString("body", 20000), recipients);
        audit.Write(c, "NOTICE_UPDATED", "LEGAL_NOTICE", id);
        return ApiResults.Ok(result, "Notice updated successfully.");
    }

    private static async Task<IResult> Generate(string id, HttpContext c, AuthService auth, NoticeManagementService service, AuditService audit, CancellationToken ct)
    {
        var actor = auth.RequireInternal(c, "NOTICE_GENERATE");
        var templateId = c.Request.Query["templateId"].FirstOrDefault();
        var result = await service.Generate(actor, id, templateId);
        audit.Write(c, "NOTICE_GENERATED", "LEGAL_NOTICE", id);
        return ApiResults.Ok(result, "Notice generated successfully.");
    }

    private static async Task<IResult> Issue(string id, HttpContext c, AuthService auth, NoticeManagementService service, AuditService audit, CancellationToken ct)
    {
        var actor = auth.RequireInternal(c, "NOTICE_ISSUE");
        var result = await service.IssueAsync(actor, id, ct);
        audit.Write(c, "NOTICE_ISSUED", "LEGAL_NOTICE", id);
        return ApiResults.Ok(result, "Notice issued and delivery activities prepared.");
    }

    private static async Task<IResult> SendReminders(string id, HttpContext c, AuthService auth, NoticeManagementService service, AuditService audit, CancellationToken ct)
    {
        var actor = auth.RequireInternalAny(c, "NOTICE_DELIVERY_MANAGE", "NOTICE_ISSUE");
        var result = await service.SendRemindersAsync(actor, id, ct);
        audit.Write(c, "NOTICE_REMINDER_SENT", "LEGAL_NOTICE", id);
        return ApiResults.Ok(result, "Notice reminders processed.");
    }

    private static async Task<IResult> Cancel(string id, HttpContext c, AuthService auth, NoticeManagementService service, AuditService audit, CancellationToken ct)
    {
        var actor = auth.RequireInternal(c, "NOTICE_CANCEL");
        var b = await JsonBody.ReadAsync(c.Request, ct);
        var reason = b.RequiredString("reason", 5, 2000);
        var result = service.Cancel(actor, id, reason);
        audit.Write(c, "NOTICE_CANCELLED", "LEGAL_NOTICE", id);
        return ApiResults.Ok(result, "Notice cancelled.");
    }

    private static async Task<IResult> LogDelivery(string id, string recipientId, HttpContext c, AuthService auth, NoticeManagementService service, AuditService audit, CancellationToken ct)
    {
        var actor = auth.RequireInternal(c, "NOTICE_DELIVERY_MANAGE");
        var b = await JsonBody.ReadAsync(c.Request, ct);
        var result = service.LogDelivery(actor, id, recipientId,
            b.Enum("channel", "MANUAL", "SMS", "EMAIL", "IN_APP"),
            b.Enum("method", "MANUAL", "SCRIPT"),
            b.Enum("status", "PREPARED", "SENT", "DELIVERED", "FAILED"),
            b.OptionalString("failureReason", 2000),
            b.OptionalString("externalRef", 250));
        audit.Write(c, "NOTICE_DELIVERY_LOGGED", "NOTICE_RECIPIENT", recipientId);
        return ApiResults.Ok(result, "Delivery activity recorded.");
    }

    private static IResult ListDocuments(HttpContext c, AuthService auth, LegalDocumentService service)
    {
        var actor = auth.RequireInternalAny(c, "DOC_REPO_VIEW_ASSIGNED", "DOC_REPO_VIEW_JURISDICTION", "DOC_REPO_VIEW_STATE", "LEGAL_DOCUMENT_VIEW");
        var query = c.Request.Query.ToDictionary(x => x.Key, x => x.Value.ToString(), StringComparer.Ordinal);
        return ApiResults.Ok(service.List(actor, query));
    }

    private static async Task<IResult> UploadDocument(HttpContext c, AuthService auth, LegalDocumentService service, AuditService audit, CancellationToken ct)
    {
        var actor = auth.RequireInternal(c, "DOC_REPO_UPLOAD");
        if (!c.Request.HasFormContentType) throw AppException.Validation(new { file = new[] { "A file is required." } });
        var form = await c.Request.ReadFormAsync(ct);
        var file = form.Files.FirstOrDefault() ?? throw AppException.Validation(new { file = new[] { "A file is required." } });
        var jurisdictionId = form["jurisdictionId"].FirstOrDefault();
        var result = await service.UploadAsync(actor,
            form["title"].FirstOrDefault() ?? file.FileName,
            form["category"].FirstOrDefault() ?? "CASE_DOCUMENT",
            form["visibility"].FirstOrDefault() ?? "INTERNAL",
            form["description"].FirstOrDefault(),
            new DocumentAssociationInput(
                form["grievanceId"].FirstOrDefault(),
                form["legalCaseId"].FirstOrDefault(),
                form["hearingId"].FirstOrDefault(),
                form["noticeId"].FirstOrDefault(),
                jurisdictionId ?? actor.JurisdictionId ?? throw AppException.Validation(new { jurisdictionId = new[] { "Jurisdiction is required." } })),
            file.OpenReadStream(), file.FileName, file.ContentType, ct);
        audit.Write(c, "DOCUMENT_REPOSITORY_UPLOAD", "LEGAL_DOCUMENT", null);
        return ApiResults.Created(result, "Document uploaded, scanned, and stored successfully.");
    }

    private static IResult DocumentDetail(string id, HttpContext c, AuthService auth, LegalDocumentService service)
    {
        var actor = auth.RequireInternalAny(c, "DOC_REPO_VIEW_ASSIGNED", "DOC_REPO_VIEW_JURISDICTION", "DOC_REPO_VIEW_STATE");
        return ApiResults.Ok(service.Detail(actor, id));
    }

    private static async Task<IResult> AddVersion(string id, HttpContext c, AuthService auth, LegalDocumentService service, AuditService audit, CancellationToken ct)
    {
        var actor = auth.RequireInternal(c, "DOC_REPO_VERSION");
        if (!c.Request.HasFormContentType) throw AppException.Validation(new { file = new[] { "A file is required." } });
        var form = await c.Request.ReadFormAsync(ct);
        var file = form.Files.FirstOrDefault() ?? throw AppException.Validation(new { file = new[] { "A file is required." } });
        var result = await service.AddVersionAsync(actor, id, file.OpenReadStream(), file.FileName, file.ContentType, ct);
        audit.Write(c, "DOCUMENT_VERSION_ADDED", "LEGAL_DOCUMENT", id);
        return ApiResults.Ok(result, "Document version uploaded successfully.");
    }

    private static IResult DownloadDocument(string id, HttpContext c, AuthService auth, LegalDocumentService service, AuditService audit)
    {
        var actor = auth.RequireInternalAny(c, "DOC_REPO_DOWNLOAD", "LEGAL_DOCUMENT_VIEW");
        var (version, path) = service.Open(actor, id, null);
        audit.Write(c, "DOCUMENT_REPOSITORY_DOWNLOAD", "LEGAL_DOCUMENT", id);
        return Results.File(path, Convert.ToString(version["mime_type"], CultureInfo.InvariantCulture), Convert.ToString(version["original_name"], CultureInfo.InvariantCulture), enableRangeProcessing: true);
    }

    private static IResult DownloadVersion(string id, int version, HttpContext c, AuthService auth, LegalDocumentService service, AuditService audit)
    {
        var actor = auth.RequireInternal(c, "DOC_REPO_DOWNLOAD");
        var (row, path) = service.Open(actor, id, version);
        audit.Write(c, "DOCUMENT_REPOSITORY_VERSION_DOWNLOAD", "LEGAL_DOCUMENT", id);
        return Results.File(path, Convert.ToString(row["mime_type"], CultureInfo.InvariantCulture), Convert.ToString(row["original_name"], CultureInfo.InvariantCulture), enableRangeProcessing: true);
    }

    private static List<NoticeRecipientInput> ReadRecipients(System.Text.Json.JsonElement root)
    {
        if (!root.TryGetProperty("recipients", out var value) || value.ValueKind != System.Text.Json.JsonValueKind.Array)
            return [];
        var list = new List<NoticeRecipientInput>();
        foreach (var item in value.EnumerateArray())
        {
            if (item.ValueKind != System.Text.Json.JsonValueKind.Object) continue;
            var type = item.TryGetProperty("type", out var typeValue) ? typeValue.GetString() ?? "" : "";
            var name = item.TryGetProperty("name", out var nameValue) ? nameValue.GetString() ?? "" : "";
            var mobile = item.TryGetProperty("mobile", out var mobileValue) ? mobileValue.GetString() : null;
            var email = item.TryGetProperty("email", out var emailValue) ? emailValue.GetString() : null;
            var address = item.TryGetProperty("address", out var addressValue) ? addressValue.GetString() : null;
            list.Add(new NoticeRecipientInput(type, name, mobile, email, address));
        }
        return list;
    }

    private static IResult ListTemplates(HttpContext c, AuthService auth, NoticeManagementService service)
        => ApiResults.Ok(service.ListTemplates(auth.RequireInternal(c, "NOTICE_TEMPLATE_MANAGE")));

    private static async Task<IResult> CreateTemplate(HttpContext c, AuthService auth, NoticeManagementService service, AuditService audit, CancellationToken ct)
    {
        var actor = auth.RequireInternal(c, "NOTICE_TEMPLATE_MANAGE");
        var b = await JsonBody.ReadAsync(c.Request, ct);
        var result = service.CreateTemplate(actor, b.RequiredString("code", 2, 80), b.RequiredString("name", 2, 200),
            b.Enum("noticeType", "SUMMONS", "HEARING", "ADJOURNMENT", "COMPLIANCE", "REMINDER"),
            b.RequiredString("subjectTemplate", 3, 500), b.RequiredString("bodyTemplate", 10, 30000));
        audit.Write(c, "NOTICE_TEMPLATE_CREATED", "NOTICE_TEMPLATE", null);
        return ApiResults.Created(result, "Notice template created successfully.");
    }

    private static async Task<IResult> UpdateTemplate(string id, HttpContext c, AuthService auth, NoticeManagementService service, AuditService audit, CancellationToken ct)
    {
        var actor = auth.RequireInternal(c, "NOTICE_TEMPLATE_MANAGE");
        var b = await JsonBody.ReadAsync(c.Request, ct);
        var isActive = b.Root.TryGetProperty("isActive", out var active) && active.ValueKind is JsonValueKind.True or JsonValueKind.False ? active.GetBoolean() : (bool?)null;
        var result = service.UpdateTemplate(actor, id, b.OptionalString("name", 200), b.OptionalString("subjectTemplate", 500), b.OptionalString("bodyTemplate", 30000), isActive);
        audit.Write(c, "NOTICE_TEMPLATE_UPDATED", "NOTICE_TEMPLATE", id);
        return ApiResults.Ok(result, "Notice template updated successfully.");
    }
}
