using System.Globalization;

namespace Grievance.Domain.Common;

public static class InvariantConvert
{
    public static string? String(object? value) => value is null or DBNull ? null : Convert.ToString(value, CultureInfo.InvariantCulture);
    public static string RequiredString(object? value, string name = "database value")
        => String(value) ?? throw new InvalidOperationException($"The {name} is null.");
    public static int Int32(object? value, int fallback = 0)
        => value is null or DBNull ? fallback : Convert.ToInt32(value, CultureInfo.InvariantCulture);
    public static long Int64(object? value, long fallback = 0)
        => value is null or DBNull ? fallback : Convert.ToInt64(value, CultureInfo.InvariantCulture);
    public static double Double(object? value, double fallback = 0)
        => value is null or DBNull ? fallback : Convert.ToDouble(value, CultureInfo.InvariantCulture);
}
