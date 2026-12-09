namespace Grievance.Api.Middleware;

public sealed class CacheInvalidationMiddleware(RequestDelegate next)
{
    private static readonly HashSet<string> MutatingMethods = new(StringComparer.OrdinalIgnoreCase) { "POST", "PUT", "PATCH", "DELETE" };

    public async Task InvokeAsync(HttpContext context, ICacheService cache)
    {
        await next(context);
        if (context.Response.StatusCode >= 400 || !MutatingMethods.Contains(context.Request.Method)) return;

        if (context.Request.Path.StartsWithSegments("/api/v1/admin"))
            await cache.RemoveAsync("lookups:public:v1", CancellationToken.None);
    }
}
