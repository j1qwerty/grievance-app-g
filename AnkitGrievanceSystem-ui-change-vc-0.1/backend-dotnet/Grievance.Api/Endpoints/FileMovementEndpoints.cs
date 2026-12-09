using System.Globalization;

namespace Grievance.Api.Endpoints;

public static class FileMovementEndpoints
{
    public static void MapFileMovementEndpoints(this IEndpointRouteBuilder app)
    {
        var g = app.MapGroup("/api/v1/file-movements").WithTags("File Movement");
        g.MapGet("/", List);
        g.MapPost("/dispatch", Dispatch);
        g.MapGet("/{id}", Detail);
        g.MapPost("/{id}/receive", Receive);
        g.MapPost("/{id}/return", Return);
    }

    private static IResult List(HttpContext context, AuthService auth, FileMovementService service)
    {
        var actor = auth.RequireInternal(context, "FILE_MOVEMENT_VIEW");
        var query = context.Request.Query.ToDictionary(x => x.Key, x => x.Value.ToString(), StringComparer.Ordinal);
        return ApiResults.Ok(service.List(actor, query));
    }

    private static IResult Detail(string id, HttpContext context, AuthService auth, FileMovementService service)
    {
        var actor = auth.RequireInternal(context, "FILE_MOVEMENT_VIEW");
        return ApiResults.Ok(service.Detail(actor, id));
    }

    private static async Task<IResult> Dispatch(HttpContext context, AuthService auth, FileMovementService service, AuditService audit, CancellationToken cancellationToken)
    {
        var actor = auth.RequireInternal(context, "FILE_MOVEMENT_MANAGE");
        var body = await JsonBody.ReadAsync(context.Request, cancellationToken);
        var result = service.Dispatch(
            actor,
            body.OptionalString("fileReference", 100),
            body.OptionalString("grievanceId", 100),
            body.OptionalString("legalCaseId", 100),
            body.OptionalString("fromSection", 150),
            body.RequiredString("toSection", 2, 150),
            body.OptionalString("toJurisdictionId", 100),
            body.OptionalString("toUserId", 100),
            body.RequiredString("purpose", 5, 500),
            body.OptionalString("remarks", 2000));
        audit.Write(context, "FILE_MOVEMENT_DISPATCHED", "FILE_MOVEMENT", result.Movement.GetValueOrDefault("id")?.ToString());
        return ApiResults.Created(result, "Physical file dispatched successfully.");
    }

    private static async Task<IResult> Receive(string id, HttpContext context, AuthService auth, FileMovementService service, AuditService audit, CancellationToken cancellationToken)
    {
        var actor = auth.RequireInternal(context, "FILE_MOVEMENT_MANAGE");
        var body = await JsonBody.ReadAsync(context.Request, cancellationToken);
        var result = service.Receive(actor, id, body.OptionalString("remarks", 2000));
        audit.Write(context, "FILE_MOVEMENT_RECEIVED", "FILE_MOVEMENT", id);
        return ApiResults.Ok(result, "Physical file receipt recorded.");
    }

    private static async Task<IResult> Return(string id, HttpContext context, AuthService auth, FileMovementService service, AuditService audit, CancellationToken cancellationToken)
    {
        var actor = auth.RequireInternal(context, "FILE_MOVEMENT_MANAGE");
        var body = await JsonBody.ReadAsync(context.Request, cancellationToken);
        var result = service.Return(actor, id, body.RequiredString("remarks", 5, 2000));
        audit.Write(context, "FILE_MOVEMENT_RETURNED", "FILE_MOVEMENT", id);
        return ApiResults.Ok(result, "Physical file returned.");
    }
}
