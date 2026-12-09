using System.Globalization;
using System.Net;

namespace Grievance.Domain.Configuration;

public sealed class AppOptions
{
    public string NodeEnv { get; init; } = "development";
    public string Host { get; init; } = "0.0.0.0";
    public int Port { get; init; } = 4000;
    public string DatabasePath { get; init; } = "./data/grievance.sqlite";
    /// <summary>
    /// Database engine requested for this process: <c>sqlite</c> or <c>sqlserver</c>. Defaults to
    /// SQL Server when a connection string is supplied and to SQLite otherwise, so local development
    /// needs no configuration while a deployed environment can point at SQL Server.
    /// </summary>
    public string DatabaseProvider { get; init; } = "sqlite";
    /// <summary>
    /// True when <c>DB_PROVIDER</c> was set explicitly rather than inferred. An explicit request is
    /// a decision by an operator and is never silently replaced by a fallback.
    /// </summary>
    public bool DatabaseProviderExplicit { get; init; }
    /// <summary>
    /// Forces SQLite for this process and suppresses the SQL Server probe entirely. Set with
    /// <c>DB_FORCE_SQLITE=true</c> or the <c>--sqlite</c> command-line switch. This is the escape
    /// hatch for running against a local file on a machine that also holds a SQL Server
    /// configuration, and the switch the deployment scripts use to pin the SQLite stack.
    /// </summary>
    public bool ForceSqlite { get; init; }
    /// <summary>ADO.NET connection string used when <see cref="DatabaseProvider"/> is <c>sqlserver</c>.</summary>
    public string? DatabaseConnectionString { get; init; }
    public string StoragePath { get; init; } = "./storage";
    public string JwtAccessSecret { get; init; } = "development-access-secret-change-me-123456789";
    public string JwtRefreshSecret { get; init; } = "development-refresh-secret-change-me-12345678";
    public int AccessTokenMinutes { get; init; } = 1440;
    public int RefreshTokenDays { get; init; } = 7;
    public bool CookieSecure { get; init; }
    public string? CookieDomain { get; init; }
    public string[] CorsOrigins { get; init; } = ["http://localhost:5173", "http://localhost:5175", "http://localhost:5176"];
    public bool TrustProxy { get; init; }
    public IPAddress[] TrustedProxies { get; init; } = [IPAddress.Loopback, IPAddress.IPv6Loopback];
    public string LogLevel { get; init; } = "info";
    public string AutoEscalationCron { get; init; } = "*/5 * * * *";
    public int SlaWarningHours { get; init; } = 6;
    public bool DevReturnOtp { get; init; } = true;
    public string DevFileScanner { get; init; } = "allow";
    public string ClamAvHost { get; init; } = "127.0.0.1";
    public int ClamAvPort { get; init; } = 3310;
    public double MaxUploadMb { get; init; } = 10;
    public string? EmailWebhookUrl { get; init; }
    public string? EmailWebhookToken { get; init; }
    public string? SmsWebhookUrl { get; init; }
    public string? SmsWebhookToken { get; init; }
    public int NotificationMaxAttempts { get; init; } = 5;
    public int NotificationTimeoutMs { get; init; } = 10000;
    public bool CacheEnabled { get; init; } = true;
    public string RedisConnection { get; init; } = "localhost:6379,abortConnect=false";
    public string RedisInstanceName { get; init; } = "grievance:";
    public int CacheDefaultSeconds { get; init; } = 300;
    public bool WebexEnabled { get; init; }
    public string? WebexAccessToken { get; init; }
    public string? WebexHostEmail { get; init; }
    public string? WebexSiteUrl { get; init; }
    public string WebexTimezone { get; init; } = "Asia/Kolkata";

    public bool IsProduction => string.Equals(NodeEnv, "production", StringComparison.OrdinalIgnoreCase);
    public bool IsDevelopment => string.Equals(NodeEnv, "development", StringComparison.OrdinalIgnoreCase);
    public string AbsoluteDatabasePath => Path.GetFullPath(DatabasePath, Directory.GetCurrentDirectory());
    public string AbsoluteStoragePath => Path.GetFullPath(StoragePath, Directory.GetCurrentDirectory());

    public static AppOptions FromEnvironment()
    {
        static string Get(string key, string fallback) => Environment.GetEnvironmentVariable(key) is { Length: > 0 } value ? value : fallback;
        static string? Optional(string key) => Environment.GetEnvironmentVariable(key) is { Length: > 0 } value ? value : null;
        static bool Bool(string key, bool fallback) => bool.TryParse(Environment.GetEnvironmentVariable(key), out var value) ? value : fallback;
        static int Int(string key, int fallback, int min = int.MinValue, int max = int.MaxValue)
            => int.TryParse(Environment.GetEnvironmentVariable(key), NumberStyles.Integer, CultureInfo.InvariantCulture, out var value) ? Math.Clamp(value, min, max) : fallback;
        static double Double(string key, double fallback)
            => double.TryParse(Environment.GetEnvironmentVariable(key), NumberStyles.Float, CultureInfo.InvariantCulture, out var value) ? value : fallback;

        static bool IsPlaceholderSecret(string value) =>
            value.Contains("change-this", StringComparison.OrdinalIgnoreCase)
            || value.StartsWith("development-", StringComparison.OrdinalIgnoreCase);

        static IPAddress[] ParseTrustedProxies(string configured)
        {
            var entries = configured.Split(',', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries);
            if (entries.Length == 0)
                throw new InvalidOperationException("TRUSTED_PROXIES must contain one or more trusted proxy IP addresses.");

            var proxies = new List<IPAddress>();
            foreach (var entry in entries)
            {
                if (!IPAddress.TryParse(entry, out var address))
                    throw new InvalidOperationException($"TRUSTED_PROXIES contains an invalid IP address: '{entry}'. Use comma-separated IP addresses, not hostnames.");
                if (!proxies.Contains(address)) proxies.Add(address);
            }

            return proxies.ToArray();
        }

        var nodeEnv = Get("NODE_ENV", "development").ToLowerInvariant();
        if (nodeEnv is not ("development" or "test" or "production"))
            throw new InvalidOperationException("NODE_ENV must be development, test, or production.");

        var accessSecret = Get("JWT_ACCESS_SECRET", "development-access-secret-change-me-123456789");
        var refreshSecret = Get("JWT_REFRESH_SECRET", "development-refresh-secret-change-me-12345678");
        if (accessSecret.Length < 32 || refreshSecret.Length < 32)
            throw new InvalidOperationException("JWT_ACCESS_SECRET and JWT_REFRESH_SECRET must each contain at least 32 characters.");

        var corsOrigins = Get("CORS_ORIGINS", "http://localhost:5173,http://localhost:5175,http://localhost:5176")
            .Split(',', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries);
        if (nodeEnv == "production")
        {
            if (IsPlaceholderSecret(accessSecret) || IsPlaceholderSecret(refreshSecret))
                throw new InvalidOperationException("Production requires explicitly configured JWT_ACCESS_SECRET and JWT_REFRESH_SECRET values; replace the example/development secrets.");
            if (string.Equals(accessSecret, refreshSecret, StringComparison.Ordinal))
                throw new InvalidOperationException("JWT_ACCESS_SECRET and JWT_REFRESH_SECRET must be different values in production.");

            var configuredCorsOrigins = Environment.GetEnvironmentVariable("CORS_ORIGINS");
            if (string.IsNullOrWhiteSpace(configuredCorsOrigins))
                throw new InvalidOperationException("Production requires CORS_ORIGINS to list the approved frontend origins explicitly.");
            if (corsOrigins.Length == 0 || corsOrigins.Contains("*", StringComparer.Ordinal))
                throw new InvalidOperationException("Production CORS_ORIGINS must list explicit origins; wildcard origins are not allowed with credentialed cookie authentication.");

            foreach (var origin in corsOrigins)
            {
                if (!Uri.TryCreate(origin, UriKind.Absolute, out var parsedOrigin)
                    || (parsedOrigin.Scheme != Uri.UriSchemeHttp && parsedOrigin.Scheme != Uri.UriSchemeHttps)
                    || !string.IsNullOrEmpty(parsedOrigin.UserInfo)
                    || parsedOrigin.AbsolutePath != "/"
                    || !string.IsNullOrEmpty(parsedOrigin.Query)
                    || !string.IsNullOrEmpty(parsedOrigin.Fragment)
                    || !string.Equals(parsedOrigin.GetLeftPart(UriPartial.Authority), origin, StringComparison.OrdinalIgnoreCase))
                    throw new InvalidOperationException("Each production CORS_ORIGINS entry must be a single HTTP(S) origin (scheme://host[:port]) without a wildcard, path, query, fragment, or credentials.");
            }
        }

        var trustedProxies = ParseTrustedProxies(Get("TRUSTED_PROXIES", "127.0.0.1,::1"));

        var connectionString = Optional("DB_CONNECTION_STRING");
        var requestedProvider = Optional("DB_PROVIDER");
        // The force switch is read first and wins over everything: an operator who needs the local
        // file must never be routed at SQL Server, even when a connection string is present in the
        // same environment and DB_PROVIDER names it.
        var forceSqlite = Bool("DB_FORCE_SQLITE", false);
        var databaseProvider = (forceSqlite ? "sqlite" : requestedProvider?.ToLowerInvariant())
            ?? (connectionString is null ? "sqlite" : "sqlserver");
        if (databaseProvider is not ("sqlite" or "sqlserver"))
            throw new InvalidOperationException("DB_PROVIDER must be sqlite or sqlserver.");
        // A connection string is only mandatory for an explicit SQL Server request. When the provider
        // was merely inferred from the presence of a connection string, an unreachable server is
        // resolved at startup by falling back rather than by refusing to boot.
        if (databaseProvider == "sqlserver" && connectionString is null)
            throw new InvalidOperationException("DB_CONNECTION_STRING is required when DB_PROVIDER is sqlserver.");

        return new AppOptions
        {
            NodeEnv = nodeEnv,
            Host = Get("HOST", "0.0.0.0"),
            Port = Int("PORT", 4000, 1, 65535),
            DatabasePath = Get("DATABASE_PATH", "./data/grievance.sqlite"),
            DatabaseProvider = databaseProvider,
            DatabaseProviderExplicit = requestedProvider is not null,
            ForceSqlite = forceSqlite,
            DatabaseConnectionString = connectionString,
            StoragePath = Get("STORAGE_PATH", "./storage"),
            JwtAccessSecret = accessSecret,
            JwtRefreshSecret = refreshSecret,
            AccessTokenMinutes = Int("ACCESS_TOKEN_MINUTES", 1440, 1),
            RefreshTokenDays = Int("REFRESH_TOKEN_DAYS", 7, 1),
            CookieSecure = Bool("COOKIE_SECURE", false),
            CookieDomain = Optional("COOKIE_DOMAIN"),
            CorsOrigins = corsOrigins,
            TrustProxy = Bool("TRUST_PROXY", false),
            TrustedProxies = trustedProxies,
            LogLevel = Get("LOG_LEVEL", "info"),
            AutoEscalationCron = Get("AUTO_ESCALATION_CRON", "*/5 * * * *"),
            SlaWarningHours = Int("SLA_WARNING_HOURS", 6, 0),
            DevReturnOtp = Bool("DEV_RETURN_OTP", true),
            DevFileScanner = Get("DEV_FILE_SCANNER", "allow").ToLowerInvariant(),
            ClamAvHost = Get("CLAMAV_HOST", "127.0.0.1"),
            ClamAvPort = Int("CLAMAV_PORT", 3310, 1, 65535),
            MaxUploadMb = Math.Clamp(Double("MAX_UPLOAD_MB", 10), 0.1, 50),
            EmailWebhookUrl = Optional("EMAIL_WEBHOOK_URL"),
            EmailWebhookToken = Optional("EMAIL_WEBHOOK_TOKEN"),
            SmsWebhookUrl = Optional("SMS_WEBHOOK_URL"),
            SmsWebhookToken = Optional("SMS_WEBHOOK_TOKEN"),
            NotificationMaxAttempts = Int("NOTIFICATION_MAX_ATTEMPTS", 5, 1, 20),
            NotificationTimeoutMs = Int("NOTIFICATION_TIMEOUT_MS", 10000, 1000, 60000),
            CacheEnabled = Bool("CACHE_ENABLED", true),
            RedisConnection = Get("REDIS_CONNECTION", "localhost:6379,abortConnect=false"),
            RedisInstanceName = Get("REDIS_INSTANCE_NAME", "grievance:"),
            CacheDefaultSeconds = Int("CACHE_DEFAULT_SECONDS", 300, 5, 86400),
            WebexEnabled = Bool("WEBEX_ENABLED", false),
            WebexAccessToken = Optional("WEBEX_ACCESS_TOKEN"),
            WebexHostEmail = Optional("WEBEX_HOST_EMAIL"),
            WebexSiteUrl = Optional("WEBEX_SITE_URL"),
            WebexTimezone = Get("WEBEX_TIMEZONE", "Asia/Kolkata"),
        };
    }
}
