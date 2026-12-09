using System.Text.Json;

namespace Grievance.Api.Endpoints;

public static class LegalManagementEndpoints
{
    public static void MapLegalManagementEndpoints(this IEndpointRouteBuilder app)
    {
        var legal = app.MapGroup("/api/v1/legal-management").WithTags("Legal Management").AddEndpointFilter(new OptionalModuleEndpointFilter(OptionalModuleSettings.LegalManagement));

        legal.MapGet("/advisers", ListAdvisers);
        legal.MapPost("/advisers", CreateAdviser);
        legal.MapGet("/advisers/{id}", AdviserDetail);
        legal.MapPatch("/advisers/{id}", UpdateAdviser);
        legal.MapGet("/dashboard", Dashboard);

        legal.MapGet("/cases/{id}", CaseDetail);
        legal.MapGet("/cases/{id}/advisers", ListAssignments);
        legal.MapPost("/cases/{id}/advisers", Assign);
        legal.MapPost("/cases/{id}/opinions", CreateOpinion);
        legal.MapGet("/cases/{id}/opinions", ListOpinions);
        legal.MapPatch("/opinions/{id}", UpdateOpinion);
        legal.MapPost("/cases/{id}/actions", CreateAction);
        legal.MapGet("/cases/{id}/actions", ListActions);

        legal.MapPatch("/assignments/{id}", UpdateAssignment);
        legal.MapPost("/assignments/{id}/progress", AddProgress);
        legal.MapPatch("/actions/{id}", UpdateAction);
    }

    private static IResult ListAdvisers(HttpContext c, AuthService auth, LegalManagementService service)
    {
        var actor = RequireView(auth, c);
        var query = c.Request.Query.ToDictionary(x => x.Key, x => x.Value.ToString(), StringComparer.Ordinal);
        return ApiResults.Ok(service.ListAdvisers(actor, query));
    }

    private static async Task<IResult> CreateAdviser(HttpContext c, AuthService auth, LegalManagementService service, AuditService audit, CancellationToken ct)
    {
        var actor = auth.RequireInternal(c, "LEGAL_MASTER_MANAGE");
        var b = await JsonBody.ReadAsync(c.Request, ct);
        var result = service.CreateAdviser(actor, new LegalAdviserInput(
            b.Enum("adviserType", "ADVOCATE", "LEGAL_ADVISER"),
            b.RequiredString("name", 2, 250),
            b.OptionalString("enrollmentNumber", 150),
            b.OptionalString("barCouncil", 250),
            b.OptionalString("specialization", 500),
            b.OptionalString("mobile", 50),
            b.OptionalString("email", 250),
            b.OptionalString("address", 1000),
            b.RequiredString("jurisdictionId", 1, 50),
            b.OptionalString("userId", 100),
            b.OptionalString("notes", 5000)));
        audit.Write(c, "LEGAL_ADVISER_CREATED", "LEGAL_ADVISER", null);
        return ApiResults.Created(result, "Advocate or legal adviser created successfully.");
    }

    private static IResult AdviserDetail(string id, HttpContext c, AuthService auth, LegalManagementService service)
        => ApiResults.Ok(service.AdviserDetail(RequireView(auth, c), id));

    private static async Task<IResult> UpdateAdviser(string id, HttpContext c, AuthService auth, LegalManagementService service, AuditService audit, CancellationToken ct)
    {
        var actor = auth.RequireInternal(c, "LEGAL_MASTER_MANAGE");
        var b = await JsonBody.ReadAsync(c.Request, ct);
        var isActive = OptionalBool(b.Root, "isActive");
        var result = service.UpdateAdviser(actor, id, new LegalAdviserInput(
            b.Enum("adviserType", "ADVOCATE", "LEGAL_ADVISER"),
            b.RequiredString("name", 2, 250),
            b.OptionalString("enrollmentNumber", 150),
            b.OptionalString("barCouncil", 250),
            b.OptionalString("specialization", 500),
            b.OptionalString("mobile", 50),
            b.OptionalString("email", 250),
            b.OptionalString("address", 1000),
            b.RequiredString("jurisdictionId", 1, 50),
            b.OptionalString("userId", 100),
            b.OptionalString("notes", 5000)), isActive);
        audit.Write(c, "LEGAL_ADVISER_UPDATED", "LEGAL_ADVISER", id);
        return ApiResults.Ok(result, "Advocate or legal adviser updated successfully.");
    }

    private static IResult Dashboard(HttpContext c, AuthService auth, LegalManagementService service)
        => ApiResults.Ok(service.Dashboard(RequireView(auth, c)));

    private static IResult CaseDetail(string id, HttpContext c, AuthService auth, LegalManagementService service)
        => ApiResults.Ok(service.CaseDetail(RequireView(auth, c), id));

    private static IResult ListAssignments(string id, HttpContext c, AuthService auth, LegalManagementService service)
        => ApiResults.Ok(service.ListAssignments(RequireView(auth, c), id));

    private static async Task<IResult> Assign(string id, HttpContext c, AuthService auth, LegalManagementService service, AuditService audit, CancellationToken ct)
    {
        var actor = auth.RequireInternal(c, "LEGAL_ASSIGN");
        var b = await JsonBody.ReadAsync(c.Request, ct);
        var result = service.Assign(actor, id, b.RequiredString("legalAdviserId", 1, 100), b.OptionalString("notes", 5000));
        audit.Write(c, "LEGAL_ADVISER_ASSIGNED", "LEGAL_CASE", id);
        return ApiResults.Ok(result, "Legal adviser assigned successfully.");
    }

    private static async Task<IResult> UpdateAssignment(string id, HttpContext c, AuthService auth, LegalManagementService service, AuditService audit, CancellationToken ct)
    {
        var actor = RequireView(auth, c);
        var b = await JsonBody.ReadAsync(c.Request, ct);
        var status = b.OptionalString("status", 20);
        var progress = OptionalInt(b.Root, "progressPercentage");
        var result = service.UpdateAssignment(actor, id, status, progress, b.OptionalString("closureNote", 5000), b.OptionalString("notes", 5000));
        audit.Write(c, "LEGAL_ASSIGNMENT_UPDATED", "LEGAL_ASSIGNMENT", id);
        return ApiResults.Ok(result, "Legal assignment updated successfully.");
    }

    private static async Task<IResult> AddProgress(string id, HttpContext c, AuthService auth, LegalManagementService service, AuditService audit, CancellationToken ct)
    {
        var actor = auth.RequireInternal(c, "LEGAL_PROGRESS_UPDATE");
        var b = await JsonBody.ReadAsync(c.Request, ct);
        var progress = RequiredInt(b.Root, "progressPercentage");
        var result = service.AddProgress(actor, id, progress, b.RequiredString("note", 2, 10000));
        audit.Write(c, "LEGAL_PROGRESS_UPDATED", "LEGAL_ASSIGNMENT", id);
        return ApiResults.Ok(result, "Legal progress update recorded.");
    }

    private static async Task<IResult> CreateOpinion(string id, HttpContext c, AuthService auth, LegalManagementService service, AuditService audit, CancellationToken ct)
    {
        var actor = auth.RequireInternal(c, "LEGAL_OPINION_SUBMIT");
        var b = await JsonBody.ReadAsync(c.Request, ct);
        var result = service.CreateOpinion(actor, new LegalOpinionInput(
            id,
            b.OptionalString("legalAdviserId", 100),
            b.RequiredString("subject", 2, 500),
            b.RequiredString("opinionText", 10, 30000),
            b.OptionalString("recommendation", 10000),
            b.Enum("status", "DRAFT", "SUBMITTED", "CLOSED")));
        audit.Write(c, "LEGAL_OPINION_CREATED", "LEGAL_OPINION", null);
        return ApiResults.Created(result, "Legal opinion recorded successfully.");
    }

    private static IResult ListOpinions(string id, HttpContext c, AuthService auth, LegalManagementService service)
        => ApiResults.Ok(service.ListOpinions(RequireView(auth, c), id));

    private static async Task<IResult> UpdateOpinion(string id, HttpContext c, AuthService auth, LegalManagementService service, AuditService audit, CancellationToken ct)
    {
        var actor = RequireView(auth, c);
        var b = await JsonBody.ReadAsync(c.Request, ct);
        var result = service.UpdateOpinion(actor, id, b.OptionalString("subject", 500), b.OptionalString("opinionText", 30000),
            b.OptionalString("recommendation", 10000), b.OptionalString("status", 20));
        audit.Write(c, "LEGAL_OPINION_UPDATED", "LEGAL_OPINION", id);
        return ApiResults.Ok(result, "Legal opinion updated successfully.");
    }

    private static async Task<IResult> CreateAction(string id, HttpContext c, AuthService auth, LegalManagementService service, AuditService audit, CancellationToken ct)
    {
        var actor = auth.RequireInternal(c, "LEGAL_ACTION_MANAGE");
        var b = await JsonBody.ReadAsync(c.Request, ct);
        var result = service.CreateAction(actor, new LegalActionInput(
            id,
            b.OptionalString("legalAdviserId", 100),
            b.OptionalString("hearingId", 100),
            b.RequiredString("actionType", 2, 100),
            b.RequiredString("title", 2, 500),
            b.RequiredString("description", 2, 30000),
            b.OptionalString("dueDate", 100),
            b.Enum("status", "OPEN", "IN_PROGRESS", "COMPLETED", "CANCELLED"),
            OptionalInt(b.Root, "progressPercentage") ?? 0));
        audit.Write(c, "LEGAL_ACTION_CREATED", "LEGAL_ACTION", null);
        return ApiResults.Created(result, "Legal action recorded successfully.");
    }

    private static IResult ListActions(string id, HttpContext c, AuthService auth, LegalManagementService service)
    {
        var actor = RequireView(auth, c);
        var status = c.Request.Query["status"].FirstOrDefault();
        return ApiResults.Ok(service.ListActions(actor, id, status));
    }

    private static async Task<IResult> UpdateAction(string id, HttpContext c, AuthService auth, LegalManagementService service, AuditService audit, CancellationToken ct)
    {
        var actor = RequireView(auth, c);
        var b = await JsonBody.ReadAsync(c.Request, ct);
        var result = service.UpdateAction(actor, id, b.OptionalString("title", 500), b.OptionalString("description", 30000),
            b.OptionalString("dueDate", 100), b.OptionalString("status", 30), OptionalInt(b.Root, "progressPercentage"));
        audit.Write(c, "LEGAL_ACTION_UPDATED", "LEGAL_ACTION", id);
        return ApiResults.Ok(result, "Legal action updated successfully.");
    }

    private static Actor RequireView(AuthService auth, HttpContext c)
        => auth.RequireInternalAny(c, "LEGAL_VIEW_ASSIGNED", "LEGAL_VIEW_JURISDICTION", "LEGAL_VIEW_STATE", "LEGAL_MASTER_VIEW", "LEGAL_MASTER_MANAGE");

    private static int? OptionalInt(JsonElement root, string name)
    {
        if (!root.TryGetProperty(name, out var value) || value.ValueKind == JsonValueKind.Null) return null;
        if (value.ValueKind != JsonValueKind.Number || !value.TryGetInt32(out var result))
            throw AppException.Validation(new Dictionary<string, string[]> { [name] = ["Expected an integer."] });
        return result;
    }

    private static int RequiredInt(JsonElement root, string name)
        => OptionalInt(root, name) ?? throw AppException.Validation(new Dictionary<string, string[]> { [name] = ["This field is required."] });

    private static bool? OptionalBool(JsonElement root, string name)
    {
        if (!root.TryGetProperty(name, out var value) || value.ValueKind == JsonValueKind.Null) return null;
        if (value.ValueKind is JsonValueKind.True or JsonValueKind.False) return value.GetBoolean();
        throw AppException.Validation(new Dictionary<string, string[]> { [name] = ["Expected a boolean."] });
    }
}
