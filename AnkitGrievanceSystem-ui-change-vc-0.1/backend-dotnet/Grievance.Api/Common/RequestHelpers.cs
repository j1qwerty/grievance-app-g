namespace Grievance.Api.Common;

public static class RequestHelpers
{
    public static (int Page, int PageSize, int Offset) Pagination(IQueryCollection query)
    {
        var page = int.TryParse(query["page"], NumberStyles.Integer, CultureInfo.InvariantCulture, out var p) ? Math.Max(1, p) : 1;
        var pageSize = int.TryParse(query["pageSize"], NumberStyles.Integer, CultureInfo.InvariantCulture, out var ps) ? Math.Clamp(ps, 1, 100) : 25;
        return (page, pageSize, (page - 1) * pageSize);
    }

    public static string? Value(this IQueryCollection query, string key)
        => query.TryGetValue(key, out var value) && !string.IsNullOrWhiteSpace(value) ? value.ToString() : null;
}
