namespace Grievance.Api.Common;

public static class ApiResults
{
    public static IResult Ok(object? data, string message = "Operation completed successfully.")
        => Results.Json(new { success = true, message, data });

    public static IResult Created(object? data, string message = "Resource created successfully.")
        => Results.Json(new { success = true, message, data }, statusCode: StatusCodes.Status201Created);

    public static IResult Paginated(IReadOnlyList<Dictionary<string, object?>> items, long total, int page, int pageSize)
        => Results.Json(new
        {
            success = true,
            message = "Records retrieved successfully.",
            data = new
            {
                items,
                pagination = new { page, pageSize, total, totalPages = Math.Max(1, (int)Math.Ceiling(total / (double)pageSize)) }
            }
        });

    public static IResult CursorPaginated(IReadOnlyList<Dictionary<string, object?>> items, string? nextCursor)
        => Results.Json(new { success = true, message = "Records retrieved successfully.", data = new { items, nextCursor } });
}
