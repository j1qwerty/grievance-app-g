using System.Net;
using Grievance.Api;
using Grievance.Domain.Configuration;
using Grievance.Persistence.Database;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.HttpOverrides;
using AspNetNetwork = Microsoft.AspNetCore.HttpOverrides.IPNetwork;

namespace Grievance.ApiTests;

/// <summary>
/// Fast configuration checks that run before the black-box HTTP suite. These guard against
/// production deployments accidentally starting with example signing keys or permissive CORS.
/// Environment is restored even when an assertion fails so the child test API gets its own setup.
/// </summary>
public static class AppOptionsConfigurationAssertions
{
    private static readonly string[] ManagedVariables =
    [
        "NODE_ENV",
        "JWT_ACCESS_SECRET",
        "JWT_REFRESH_SECRET",
        "CORS_ORIGINS",
        "TRUST_PROXY",
        "TRUSTED_PROXIES",
        "DB_PROVIDER",
        "DB_CONNECTION_STRING",
        "DB_FORCE_SQLITE",
        "DATABASE_PATH"
    ];

    private const string AccessSecret = "0123456789abcdef0123456789abcdef0123456789abcdef0123456789abcdef";
    private const string RefreshSecret = "fedcba9876543210fedcba9876543210fedcba9876543210fedcba9876543210";

    /// <summary>
    /// Points at a port nothing listens on, with a one second connect timeout so the unreachable
    /// cases in <see cref="AssertDatabaseProviderSelection"/> resolve quickly and deterministically.
    /// </summary>
    private const string UnreachableSqlServer =
        "Server=127.0.0.1,1;Database=grievance-v2;User Id=probe;Password=probe;Connect Timeout=1;TrustServerCertificate=True";

    public static void Run()
    {
        var previous = ManagedVariables.ToDictionary(key => key, Environment.GetEnvironmentVariable, StringComparer.Ordinal);
        try
        {
            foreach (var variable in ManagedVariables)
                Environment.SetEnvironmentVariable(variable, null);

            var development = AppOptions.FromEnvironment();
            Require(development.IsDevelopment, "Unset NODE_ENV should retain the development default.");
            Require(development.TrustedProxies.Contains(IPAddress.Loopback), "Loopback IPv4 must be in the default trusted-proxy allow-list.");
            Require(development.TrustedProxies.Contains(IPAddress.IPv6Loopback), "Loopback IPv6 must be in the default trusted-proxy allow-list.");

            SetValidProductionEnvironment();
            var production = AppOptions.FromEnvironment();
            Require(production.IsProduction, "Production configuration was not recognized.");
            Require(production.TrustedProxies.Contains(IPAddress.Parse("10.0.0.5")), "Configured trusted proxy was not parsed.");
            Require(production.CorsOrigins.SequenceEqual(["https://example.gov.in"]), "Explicit CORS origin was not parsed.");

            SetValidProductionEnvironment();
            Environment.SetEnvironmentVariable("TRUSTED_PROXIES", "127.0.0.1,not-an-ip");
            RejectInvalidConfiguration("Invalid proxy hostnames or addresses must be rejected.");

            SetValidProductionEnvironment();
            Environment.SetEnvironmentVariable("JWT_ACCESS_SECRET", null);
            Environment.SetEnvironmentVariable("JWT_REFRESH_SECRET", null);
            RejectInvalidConfiguration("Production must reject fallback development JWT secrets.");

            SetValidProductionEnvironment();
            Environment.SetEnvironmentVariable("JWT_REFRESH_SECRET", AccessSecret);
            RejectInvalidConfiguration("Production must reject identical access and refresh JWT secrets.");

            SetValidProductionEnvironment();
            Environment.SetEnvironmentVariable("CORS_ORIGINS", "*");
            RejectInvalidConfiguration("Production must reject wildcard credentialed CORS origins.");

            SetValidProductionEnvironment();
            Environment.SetEnvironmentVariable("CORS_ORIGINS", "https://example.gov.in/app");
            RejectInvalidConfiguration("Production CORS entries must not contain URL paths.");

            SetValidProductionEnvironment();
            Environment.SetEnvironmentVariable("CORS_ORIGINS", null);
            RejectInvalidConfiguration("Production must require an explicit CORS allow-list.");

            SetValidProductionEnvironment();
            Environment.SetEnvironmentVariable("CORS_ORIGINS", "https://user:pass@example.gov.in");
            RejectInvalidConfiguration("Production CORS entries must not embed credentials.");

            SetValidProductionEnvironment();
            Environment.SetEnvironmentVariable("CORS_ORIGINS", "ftp://example.gov.in");
            RejectInvalidConfiguration("Production CORS entries must use HTTP or HTTPS.");

            AssertForwardedHeaderTrust();
            AssertDatabaseProviderSelection();
        }
        finally
        {
            foreach (var pair in previous)
                Environment.SetEnvironmentVariable(pair.Key, pair.Value);
        }
    }

    /// <summary>
    /// Guards the trusted-proxy allow-lists themselves, which is the actual vulnerability: with them
    /// cleared the framework accepts X-Forwarded-For and X-Forwarded-Proto from any remote client, so a
    /// caller can spoof its own address and scheme. Parsing TRUSTED_PROXIES correctly is not enough,
    /// because re-adding a Clear() call to the configuration would silently undo the whole fix while
    /// every configuration assertion above still passed.
    /// </summary>
    private static void AssertForwardedHeaderTrust()
    {
        SetValidProductionEnvironment();
        var appOptions = AppOptions.FromEnvironment();

        var options = new ForwardedHeadersOptions();
        var frameworkDefaults = new List<AspNetNetwork>(options.KnownNetworks);
        var frameworkDefaultProxies = new List<IPAddress>(options.KnownProxies);

        ProxyTrustConfiguration.Apply(options, appOptions);

        Require(options.ForwardedHeaders == (ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto),
            "Only the X-Forwarded-For and X-Forwarded-Proto headers may be consumed.");
        Require(options.KnownNetworks.Count >= frameworkDefaults.Count,
            $"The known-network allow-list must not shrink: it went from {frameworkDefaults.Count} to {options.KnownNetworks.Count}.");
        foreach (var network in frameworkDefaults)
            Require(options.KnownNetworks.Contains(network), $"The framework's known network {network} must remain trusted.");
        foreach (var proxy in frameworkDefaultProxies)
            Require(options.KnownProxies.Contains(proxy), $"The framework's known proxy {proxy} must remain trusted.");

        foreach (var configured in appOptions.TrustedProxies)
            Require(options.KnownProxies.Contains(configured), $"Configured proxy {configured} was not added to the allow-list.");

        // The decisive property: an address that was never configured must not be trusted.
        var unconfigured = IPAddress.Parse("203.0.113.7");
        Require(!options.KnownProxies.Contains(unconfigured), "An unconfigured address must not appear in the proxy allow-list.");
        Require(!options.KnownNetworks.Any(network => network.Contains(unconfigured)),
            "An unconfigured address must not be covered by a known network.");
    }

    /// <summary>
    /// Pins the database provider resolution rules. SQL Server is the intended production engine and
    /// SQLite remains supported, so the only dangerous failure mode is a silent substitution: an
    /// instance that quietly writes grievance records to a local file because SQL Server was
    /// unreachable, while an operator believes it is on the shared database.
    /// </summary>
    private static void AssertDatabaseProviderSelection()
    {
        // Nothing configured: SQLite with no probe and no fallback, so local development works with
        // no configuration at all.
        Environment.SetEnvironmentVariable("DB_PROVIDER", null);
        Environment.SetEnvironmentVariable("DB_CONNECTION_STRING", null);
        Environment.SetEnvironmentVariable("DB_FORCE_SQLITE", null);
        var (plainDatabase, plainSelection) = DatabaseProviderResolver.Resolve(AppOptions.FromEnvironment());
        Require(plainDatabase.ProviderName == "sqlite", "With no database configuration the provider must be SQLite.");
        Require(!plainSelection.FellBackToSqlite, "Selecting SQLite with nothing configured is not a fallback.");
        Require(plainSelection.Reason == DatabaseSelection.ReasonNoSqlServerConfigured || plainSelection.Reason == DatabaseSelection.ReasonExplicitSqlite,
            $"Unexpected reason for a plain SQLite start: {plainSelection.Reason}.");

        // The force switch must beat an explicit DB_PROVIDER=sqlserver and a connection string.
        // This is the lever the deployment scripts and the test harness rely on.
        Environment.SetEnvironmentVariable("DB_PROVIDER", "sqlserver");
        Environment.SetEnvironmentVariable("DB_CONNECTION_STRING", UnreachableSqlServer);
        Environment.SetEnvironmentVariable("DB_FORCE_SQLITE", "true");
        var (forcedDatabase, forcedSelection) = DatabaseProviderResolver.Resolve(AppOptions.FromEnvironment());
        Require(forcedDatabase.ProviderName == "sqlite", "DB_FORCE_SQLITE must win over DB_PROVIDER=sqlserver.");
        Require(!forcedSelection.FellBackToSqlite, "A forced SQLite start is a decision, not a fallback.");
        Require(forcedSelection.Reason == DatabaseSelection.ReasonForcedSqlite, $"Forced SQLite reported the wrong reason: {forcedSelection.Reason}.");

        // An explicit SQL Server request must never fall back. Failing to start is the correct
        // outcome; silently using SQLite would split the data away from the configured database.
        Environment.SetEnvironmentVariable("DB_FORCE_SQLITE", null);
        RequireThrows(() => DatabaseProviderResolver.Resolve(AppOptions.FromEnvironment()),
            "An explicit DB_PROVIDER=sqlserver with an unreachable server must fail startup rather than fall back to SQLite.");

        // An inferred provider (no DB_PROVIDER, connection string present) may fall back, and must
        // say so: this is the development convenience path.
        Environment.SetEnvironmentVariable("DB_PROVIDER", null);
        var (inferredDatabase, inferredSelection) = DatabaseProviderResolver.Resolve(AppOptions.FromEnvironment());
        Require(inferredDatabase.ProviderName == "sqlite", "An inferred provider with an unreachable server should fall back to SQLite.");
        Require(inferredSelection.FellBackToSqlite, "A fallback to SQLite must be reported as a fallback, not as a normal start.");
        Require(inferredSelection.Reason == DatabaseSelection.ReasonSqlServerUnreachable, $"Fallback reported the wrong reason: {inferredSelection.Reason}.");

        // An explicit SQLite request must not probe or fall back either.
        Environment.SetEnvironmentVariable("DB_PROVIDER", "sqlite");
        var (explicitDatabase, explicitSelection) = DatabaseProviderResolver.Resolve(AppOptions.FromEnvironment());
        Require(explicitDatabase.ProviderName == "sqlite", "An explicit DB_PROVIDER=sqlite must use SQLite.");
        Require(!explicitSelection.FellBackToSqlite, "An explicit SQLite request is not a fallback.");

        // An unrecognised provider is a configuration error, never a silent default.
        Environment.SetEnvironmentVariable("DB_PROVIDER", "mysql");
        RejectInvalidConfiguration("An unknown DB_PROVIDER must be rejected rather than defaulting.");
    }

    private static void RequireThrows(Action action, string message)
    {
        try
        {
            action();
        }
        catch (InvalidOperationException)
        {
            return;
        }

        throw new InvalidOperationException(message);
    }

    private static void SetValidProductionEnvironment()
    {
        Environment.SetEnvironmentVariable("NODE_ENV", "production");
        Environment.SetEnvironmentVariable("JWT_ACCESS_SECRET", AccessSecret);
        Environment.SetEnvironmentVariable("JWT_REFRESH_SECRET", RefreshSecret);
        Environment.SetEnvironmentVariable("CORS_ORIGINS", "https://example.gov.in");
        Environment.SetEnvironmentVariable("TRUST_PROXY", "true");
        Environment.SetEnvironmentVariable("TRUSTED_PROXIES", "127.0.0.1,10.0.0.5");
    }

    private static void RejectInvalidConfiguration(string message)
    {
        try
        {
            _ = AppOptions.FromEnvironment();
        }
        catch (InvalidOperationException)
        {
            return;
        }

        throw new InvalidOperationException(message);
    }

    private static void Require(bool condition, string message)
    {
        if (!condition)
            throw new InvalidOperationException(message);
    }
}
