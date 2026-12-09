using Microsoft.AspNetCore.Http;

namespace Grievance.Api.Endpoints;

public sealed class OptionalModuleEndpointFilter(string settingKey) : IEndpointFilter
{
    public async ValueTask<object?> InvokeAsync(
        EndpointFilterInvocationContext context,
        EndpointFilterDelegate next)
    {
        var db = context.HttpContext.RequestServices.GetRequiredService<IDb>();
        if (!OptionalModuleSettings.IsEnabled(db, settingKey))
            return Results.NotFound(new { message = "Optional module is disabled." });

        return await next(context);
    }
}
