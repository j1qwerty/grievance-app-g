using System.Data.Common;
using Grievance.Persistence.Database;

namespace Grievance.Api.Middleware;

public sealed class ExceptionMiddleware(RequestDelegate next, ILogger<ExceptionMiddleware> logger, AppOptions options)
{
    public async Task Invoke(HttpContext context)
    {
        try
        {
            await next(context);
        }
        catch (AppException exception)
        {
            await Write(context, exception.StatusCode, exception.Message, exception.Code, exception.Details);
        }
        catch (DbException exception) when (ProviderErrors.IsUniqueConstraintViolation(exception))
        {
            logger.LogWarning("Unique constraint violation ({Provider}). CorrelationId={CorrelationId}", exception.GetType().Name, context.TraceIdentifier);
            await Write(context, 409, "A record with the same unique value already exists.", "DUPLICATE_RECORD", Array.Empty<object>());
        }
        catch (DbException exception) when (ProviderErrors.IsConstraintViolation(exception))
        {
            logger.LogError(
                exception,
                "Unhandled constraint violation ({Provider}). CorrelationId={CorrelationId}",
                exception.GetType().Name,
                context.TraceIdentifier);
            await Write(
                context,
                500,
                options.IsProduction ? "An unexpected error occurred." : exception.Message,
                "INTERNAL_SERVER_ERROR",
                Array.Empty<object>());
        }
        catch (Exception exception)
        {
            logger.LogError(exception, "Unhandled request error. CorrelationId={CorrelationId}", context.TraceIdentifier);
            await Write(context, 500, options.IsProduction ? "An unexpected error occurred." : exception.Message, "INTERNAL_SERVER_ERROR", Array.Empty<object>());
        }
    }

    private static Task Write(HttpContext context, int status, string message, string code, object? errors)
    {
        context.Response.StatusCode = status;
        return context.Response.WriteAsJsonAsync(new
        {
            success = false,
            message,
            code,
            errors = errors ?? Array.Empty<object>(),
            correlationId = context.TraceIdentifier
        });
    }
}
