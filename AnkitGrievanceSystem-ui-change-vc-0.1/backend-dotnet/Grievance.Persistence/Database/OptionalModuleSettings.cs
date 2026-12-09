using System.Text.Json;

namespace Grievance.Persistence.Database;

public static class OptionalModuleSettings
{
    /// <summary>
    /// Advocate / Legal Adviser Management. Optional, disabled by default.
    /// </summary>
    public const string LegalManagement = "modules.legalManagement";

    /// <summary>
    /// Compliance &amp; Contempt Management. Optional, disabled by default.
    /// </summary>
    public const string ComplianceManagement = "modules.complianceManagement";

    public static bool IsEnabled(IDb db, string key)
    {
        // Deployment intent wins when the environment variable is present, so a stack can be
        // turned on or off purely from .env without touching the database. When it is absent the
        // stored System Settings value applies, which is what the in-app admin toggle writes.
        var fromEnvironment = FromEnvironment(key);
        if (fromEnvironment is not null) return fromEnvironment.Value;

        var row = db.One("SELECT value_json FROM system_settings WHERE key=?", key);
        if (row is null) return false;

        try
        {
            using var value = JsonDocument.Parse(
                Convert.ToString(row["value_json"], CultureInfo.InvariantCulture) ?? "{}");

            return value.RootElement.ValueKind == JsonValueKind.Object
                && value.RootElement.TryGetProperty("enabled", out var enabled)
                && enabled.ValueKind == JsonValueKind.True;
        }
        catch (JsonException)
        {
            // A missing or malformed flag must fail closed.
            return false;
        }
    }

    /// <summary>
    /// Returns the environment override for a module key, or null when the variable is not set.
    /// Any explicit non-truthy value resolves to false, so a typo or an empty assignment disables
    /// the module rather than silently enabling it.
    /// </summary>
    private static bool? FromEnvironment(string key)
    {
        var variable = key switch
        {
            LegalManagement => "MODULE_LEGAL_MANAGEMENT",
            ComplianceManagement => "MODULE_COMPLIANCE_MANAGEMENT",
            _ => null
        };
        if (variable is null) return null;

        var raw = Environment.GetEnvironmentVariable(variable);
        if (string.IsNullOrWhiteSpace(raw)) return null;

        return raw.Trim().ToLowerInvariant() is "true" or "1" or "yes" or "on";
    }
}
