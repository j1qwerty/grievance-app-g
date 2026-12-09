namespace Grievance.Domain.Common;

public sealed class AppException(int statusCode, string message, string code = "APP_ERROR", object? details = null) : Exception(message)
{
    public int StatusCode { get; } = statusCode;
    public string Code { get; } = code;
    public object? Details { get; } = details;

    public static AppException NotFound(string message = "Resource not found.") => new(404, message, "NOT_FOUND");
    public static AppException Forbidden(string message = "You do not have permission to perform this action.") => new(403, message, "FORBIDDEN");
    public static AppException Unauthorized(string message = "Authentication is required.") => new(401, message, "UNAUTHORIZED");
    public static AppException Conflict(string message) => new(409, message, "CONFLICT");
    public static AppException Validation(object details) => new(400, "Validation failed.", "VALIDATION_ERROR", details);
}
