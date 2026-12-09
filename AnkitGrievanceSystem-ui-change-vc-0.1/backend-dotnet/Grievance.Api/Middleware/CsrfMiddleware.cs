
namespace Grievance.Api.Middleware;

public sealed class CsrfMiddleware(RequestDelegate next)
{
    private static readonly HashSet<string> SafeMethods = ["GET", "HEAD", "OPTIONS"];
    private static readonly HashSet<string> SessionPaths =
    [
        "/api/v1/auth/login",
        "/api/v1/auth/forgot-password",
        "/api/v1/auth/reset-password",
        "/api/v1/public/auth/request-otp",
        "/api/v1/public/auth/verify-otp",
        "/api/v1/webhooks/notifications/delivery"
    ];

    public async Task Invoke(HttpContext context)
    {
        var request = context.Request;
        if (!SafeMethods.Contains(request.Method) && !SessionPaths.Contains(request.Path.Value ?? string.Empty) &&
            !request.Headers.Authorization.ToString().StartsWith("Bearer ", StringComparison.OrdinalIgnoreCase) &&
            (request.Cookies.ContainsKey("access_token") || request.Cookies.ContainsKey("refresh_token")))
        {
            var cookie = request.Cookies["csrf_token"];
            var header = request.Headers["X-CSRF-Token"].FirstOrDefault();
            if (string.IsNullOrEmpty(cookie) || string.IsNullOrEmpty(header) || !Crypto.FixedTimeEquals(cookie, header))
                throw AppException.Forbidden("CSRF validation failed. Refresh the page and try again.");
        }
        await next(context);
    }
}
