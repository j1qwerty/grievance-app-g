using System.Text.Json;
using System.Text.RegularExpressions;

namespace Grievance.Api.Common;

public sealed class JsonBody(JsonElement root)
{
    public JsonElement Root { get; } = root;

    public static async Task<JsonBody> ReadAsync(HttpRequest request, CancellationToken cancellationToken = default)
    {
        try
        {
            using var document = await JsonDocument.ParseAsync(request.Body, cancellationToken: cancellationToken);
            return new JsonBody(document.RootElement.Clone());
        }
        catch (JsonException exception)
        {
            throw AppException.Validation(new { body = new[] { exception.Message } });
        }
    }

    public string RequiredString(string name, int min = 1, int max = int.MaxValue)
    {
        if (!Root.TryGetProperty(name, out var value) || value.ValueKind != JsonValueKind.String)
            throw AppException.Validation(new Dictionary<string, string[]> { [name] = ["Required"] });
        var text = value.GetString() ?? string.Empty;
        if (text.Length < min || text.Length > max)
            throw AppException.Validation(new Dictionary<string, string[]> { [name] = [$"Must contain between {min} and {max} characters."] });
        return text;
    }

    public string? OptionalString(string name, int max = int.MaxValue)
    {
        if (!Root.TryGetProperty(name, out var value) || value.ValueKind is JsonValueKind.Null or JsonValueKind.Undefined) return null;
        if (value.ValueKind != JsonValueKind.String)
            throw AppException.Validation(new Dictionary<string, string[]> { [name] = ["Must be a string."] });
        var text = value.GetString();
        if (text is { Length: > 0 } && text.Length > max)
            throw AppException.Validation(new Dictionary<string, string[]> { [name] = [$"Must contain at most {max} characters."] });
        return text;
    }

    public bool OptionalBool(string name, bool fallback = false)
        => Root.TryGetProperty(name, out var value) && value.ValueKind is JsonValueKind.True or JsonValueKind.False ? value.GetBoolean() : fallback;

    public int OptionalInt(string name, int fallback = 0)
        => Root.TryGetProperty(name, out var value) && value.TryGetInt32(out var number) ? number : fallback;

    public int RequiredInt(string name, int min = int.MinValue, int max = int.MaxValue)
    {
        if (!Root.TryGetProperty(name, out var value) || !value.TryGetInt32(out var number))
            throw AppException.Validation(new Dictionary<string, string[]> { [name] = ["Required integer"] });
        if (number < min || number > max)
            throw AppException.Validation(new Dictionary<string, string[]> { [name] = [$"Must be between {min} and {max}."] });
        return number;
    }

    public bool RequiredBool(string name)
    {
        if (!Root.TryGetProperty(name, out var value) || value.ValueKind is not (JsonValueKind.True or JsonValueKind.False))
            throw AppException.Validation(new Dictionary<string, string[]> { [name] = ["Required boolean"] });
        return value.GetBoolean();
    }

    public string[] OptionalStringArray(string name)
    {
        if (!Root.TryGetProperty(name, out var value) || value.ValueKind != JsonValueKind.Array) return [];
        return value.EnumerateArray().Where(x => x.ValueKind == JsonValueKind.String).Select(x => x.GetString()!).ToArray();
    }

    public JsonElement? OptionalElement(string name)
        => Root.TryGetProperty(name, out var value) ? value : null;

    public string Enum(string name, params string[] allowed)
    {
        var value = RequiredString(name);
        if (!allowed.Contains(value, StringComparer.Ordinal))
            throw AppException.Validation(new Dictionary<string, string[]> { [name] = [$"Expected one of: {string.Join(", ", allowed)}"] });
        return value;
    }

    public string Mobile(string name)
    {
        var value = RequiredString(name);
        if (!Regex.IsMatch(value, "^\\d{10}$"))
            throw AppException.Validation(new Dictionary<string, string[]> { [name] = ["Must contain exactly 10 digits."] });
        return value;
    }

    public string? Email(string name, bool optional = true)
    {
        var value = OptionalString(name, 320);
        if (string.IsNullOrEmpty(value) && optional) return value;
        if (value is null || !Regex.IsMatch(value, "^[^@\\s]+@[^@\\s]+\\.[^@\\s]+$"))
            throw AppException.Validation(new Dictionary<string, string[]> { [name] = ["Enter a valid email address, for example name@example.com."] });
        return value;
    }

    public string? OptionalDate(string name, bool allowFuture = true)
    {
        var value = OptionalString(name, 40);
        if (string.IsNullOrWhiteSpace(value)) return null;
        if (!DateTimeOffset.TryParse(value, System.Globalization.CultureInfo.InvariantCulture, System.Globalization.DateTimeStyles.AssumeUniversal, out var parsed))
            throw AppException.Validation(new Dictionary<string, string[]> { [name] = ["Enter a valid date in YYYY-MM-DD or ISO-8601 format."] });
        if (!allowFuture && parsed.UtcDateTime.Date > DateTime.UtcNow.Date)
            throw AppException.Validation(new Dictionary<string, string[]> { [name] = ["Date cannot be in the future."] });
        return DateOnly.TryParseExact(value.Trim(), "yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture, System.Globalization.DateTimeStyles.None, out var dateOnly)
            ? dateOnly.ToString("yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture)
            : parsed.ToString("O", System.Globalization.CultureInfo.InvariantCulture);
    }
}
