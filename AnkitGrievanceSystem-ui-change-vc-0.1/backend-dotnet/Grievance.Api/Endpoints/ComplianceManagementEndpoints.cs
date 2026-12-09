using System.Text.Json;

namespace Grievance.Api.Endpoints;

public static class ComplianceManagementEndpoints
{
    public static void MapComplianceManagementEndpoints(this IEndpointRouteBuilder app)
    {
        var compliance = app.MapGroup("/api/v1/compliance").WithTags("Compliance & Contempt").AddEndpointFilter(new OptionalModuleEndpointFilter(OptionalModuleSettings.ComplianceManagement));
        compliance.MapGet("/dashboard", Dashboard);
        compliance.MapGet("/obligations", ListObligations);
        compliance.MapPost("/obligations", Create);
        compliance.MapGet("/obligations/{id}", Detail);
        compliance.MapPatch("/obligations/{id}", Update);
        compliance.MapPost("/obligations/{id}/atrs", SubmitAtr);
        compliance.MapGet("/obligations/{id}/atrs", ListAtrs);
        compliance.MapPatch("/atrs/{id}/review", ReviewAtr);
        compliance.MapPost("/obligations/{id}/escalate", Escalate);
        compliance.MapPost("/obligations/{id}/contempt-review", ReviewContempt);
        compliance.MapPost("/obligations/{id}/close", Close);
        compliance.MapGet("/reports/summary", ReportSummary);
        compliance.MapGet("/rules", GetRules);
        compliance.MapPut("/rules/{key}", UpdateRule);
        app.MapPost("/api/v1/admin/jobs/compliance-processing/run", RunScheduledWork).WithTags("Administration", "Compliance & Contempt").AddEndpointFilter(new OptionalModuleEndpointFilter(OptionalModuleSettings.ComplianceManagement));
    }

    private static IResult Dashboard(HttpContext c, AuthService auth, ComplianceManagementService service)
        => ApiResults.Ok(service.Dashboard(RequireView(auth, c)));

    private static IResult ListObligations(HttpContext c, AuthService auth, ComplianceManagementService service)
    {
        var actor = RequireView(auth, c);
        var query = c.Request.Query.ToDictionary(x => x.Key, x => x.Value.ToString(), StringComparer.Ordinal);
        return ApiResults.Ok(service.ListObligations(actor, query));
    }

    private static async Task<IResult> Create(HttpContext c, AuthService auth, ComplianceManagementService service, AuditService audit, CancellationToken ct)
    {
        var actor = auth.RequireInternal(c, "COMPLIANCE_CREATE");
        var b = await JsonBody.ReadAsync(c.Request, ct);
        var result = service.Create(actor, new ComplianceObligationInput(
            b.RequiredString("legalCaseId", 1, 100),
            b.Enum("sourceType", "COURT_ORDER", "COMMISSION_ORDER", "NOTICE", "DIRECTION", "OTHER"),
            b.OptionalString("sourceReference", 250),
            b.RequiredString("title", 3, 500),
            b.RequiredString("description", 5, 20000),
            b.RequiredString("dueDate", 1, 100),
            b.Enum("priority", "NORMAL", "HIGH", "CRITICAL"),
            b.RequiredString("obligatedPartyName", 2, 500),
            b.OptionalString("obligatedPartyReference", 250),
            b.OptionalString("responsibleAuthority", 500)));
        audit.Write(c, "COMPLIANCE_OBLIGATION_CREATED", "COMPLIANCE_OBLIGATION", null);
        return ApiResults.Created(result, "Compliance obligation created successfully.");
    }

    private static IResult Detail(string id, HttpContext c, AuthService auth, ComplianceManagementService service)
        => ApiResults.Ok(service.Detail(RequireView(auth, c), id));

    private static async Task<IResult> Update(string id, HttpContext c, AuthService auth, ComplianceManagementService service, AuditService audit, CancellationToken ct)
    {
        var actor = auth.RequireInternal(c, "COMPLIANCE_MANAGE");
        var b = await JsonBody.ReadAsync(c.Request, ct);
        var result = service.UpdateObligation(actor, id, b.OptionalString("title", 500), b.OptionalString("description", 20000), b.OptionalString("dueDate", 100), b.OptionalString("priority", 20), b.OptionalString("responsibleAuthority", 500));
        audit.Write(c, "COMPLIANCE_OBLIGATION_UPDATED", "COMPLIANCE_OBLIGATION", id);
        return ApiResults.Ok(result, "Compliance obligation updated.");
    }

    private static async Task<IResult> SubmitAtr(string id, HttpContext c, AuthService auth, ComplianceManagementService service, AuditService audit, CancellationToken ct)
    {
        var actor = auth.RequireInternal(c, "COMPLIANCE_ATR_SUBMIT");
        var b = await JsonBody.ReadAsync(c.Request, ct);
        var result = service.SubmitAtr(actor, id, new ComplianceAtrInput(
            b.Enum("complianceResult", "COMPLIED", "PARTIAL", "NOT_COMPLIED"),
            b.RequiredString("reportText", 10, 30000),
            b.OptionalString("supportingDocumentId", 100)));
        audit.Write(c, "COMPLIANCE_ATR_SUBMITTED", "COMPLIANCE_OBLIGATION", id);
        return ApiResults.Created(result, "Action Taken Report submitted successfully.");
    }

    private static IResult ListAtrs(string id, HttpContext c, AuthService auth, ComplianceManagementService service)
        => ApiResults.Ok(service.ListAtrs(RequireView(auth, c), id));

    private static async Task<IResult> ReviewAtr(string id, HttpContext c, AuthService auth, ComplianceManagementService service, AuditService audit, CancellationToken ct)
    {
        var actor = auth.RequireInternal(c, "COMPLIANCE_ATR_REVIEW");
        var b = await JsonBody.ReadAsync(c.Request, ct);
        var result = service.ReviewAtr(actor, id, b.Enum("status", "ACCEPTED", "REJECTED", "NEEDS_MORE_INFO"), b.OptionalString("reviewerNote", 5000));
        audit.Write(c, "COMPLIANCE_ATR_REVIEWED", "COMPLIANCE_ATR", id);
        return ApiResults.Ok(result, "Action Taken Report review recorded.");
    }

    private static async Task<IResult> Escalate(string id, HttpContext c, AuthService auth, ComplianceManagementService service, AuditService audit, CancellationToken ct)
    {
        var actor = auth.RequireInternal(c, "COMPLIANCE_ESCALATE");
        var b = await JsonBody.ReadAsync(c.Request, ct);
        var result = service.Escalate(actor, id, b.RequiredString("reason", 3, 5000));
        audit.Write(c, "COMPLIANCE_OBLIGATION_ESCALATED", "COMPLIANCE_OBLIGATION", id);
        return ApiResults.Ok(result, "Compliance obligation escalated.");
    }

    private static async Task<IResult> ReviewContempt(string id, HttpContext c, AuthService auth, ComplianceManagementService service, AuditService audit, CancellationToken ct)
    {
        var actor = auth.RequireInternal(c, "COMPLIANCE_CONTEMPT_REVIEW");
        var b = await JsonBody.ReadAsync(c.Request, ct);
        var result = service.ReviewContempt(actor, id, b.Enum("status", "UNDER_REVIEW", "CONFIRMED", "DISMISSED"), b.RequiredString("reason", 3, 5000));
        audit.Write(c, "COMPLIANCE_CONTEMPT_REVIEWED", "COMPLIANCE_OBLIGATION", id);
        return ApiResults.Ok(result, "Contempt review decision recorded.");
    }

    private static async Task<IResult> Close(string id, HttpContext c, AuthService auth, ComplianceManagementService service, AuditService audit, CancellationToken ct)
    {
        var actor = auth.RequireInternal(c, "COMPLIANCE_MANAGE");
        var b = await JsonBody.ReadAsync(c.Request, ct);
        var result = service.Close(actor, id, b.RequiredString("note", 3, 5000));
        audit.Write(c, "COMPLIANCE_OBLIGATION_CLOSED", "COMPLIANCE_OBLIGATION", id);
        return ApiResults.Ok(result, "Compliance obligation closed.");
    }

    private static IResult ReportSummary(HttpContext c, AuthService auth, ComplianceManagementService service)
        => ApiResults.Ok(service.ReportSummary(RequireView(auth, c)));

    private static IResult GetRules(HttpContext c, AuthService auth, ComplianceManagementService service)
        => ApiResults.Ok(service.GetRules(auth.RequireInternalAny(c, "COMPLIANCE_RULE_MANAGE", "COMPLIANCE_AUTOMATION_MANAGE", "COMPLIANCE_VIEW_STATE")));

    private static async Task<IResult> UpdateRule(string key, HttpContext c, AuthService auth, ComplianceManagementService service, AuditService audit, CancellationToken ct)
    {
        var actor = auth.RequireInternal(c, "COMPLIANCE_RULE_MANAGE");
        var b = await JsonBody.ReadAsync(c.Request, ct);
        if (!b.Root.TryGetProperty("value", out var item) || item.ValueKind != JsonValueKind.Number || !item.TryGetInt32(out var value))
            throw AppException.Validation(new Dictionary<string, string[]> { ["value"] = ["Expected an integer."] });
        var result = service.UpdateRule(actor, key, value);
        audit.Write(c, "COMPLIANCE_RULE_UPDATED", "COMPLIANCE_RULE", key);
        return ApiResults.Ok(result, "Compliance rule updated.");
    }

    private static IResult RunScheduledWork(HttpContext c, AuthService auth, ComplianceManagementService service, AuditService audit)
    {
        var actor = auth.RequireInternal(c, "COMPLIANCE_AUTOMATION_MANAGE");
        var result = service.ProcessScheduledWork(actor.OrganizationId);
        audit.Write(c, "COMPLIANCE_PROCESSING_RUN", "COMPLIANCE_PROCESSING", null);
        return ApiResults.Ok(result, "Compliance processing completed.");
    }

    private static Actor RequireView(AuthService auth, HttpContext c)
        => auth.RequireInternalAny(c, "COMPLIANCE_VIEW_ASSIGNED", "COMPLIANCE_VIEW_JURISDICTION", "COMPLIANCE_VIEW_STATE");
}
