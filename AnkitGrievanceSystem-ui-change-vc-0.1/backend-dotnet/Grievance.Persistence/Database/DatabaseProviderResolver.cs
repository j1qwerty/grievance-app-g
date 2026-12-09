using Grievance.Domain.Configuration;
using Grievance.Persistence.Sqlite;
using Grievance.Persistence.SqlServer;

namespace Grievance.Persistence.Database;

/// <summary>
/// Records which engine the process actually ended up on and why, so the decision is visible in
/// logs and on the readiness endpoint rather than only inferable from a file path.
/// </summary>
/// <param name="Provider">The engine in use: <c>sqlite</c> or <c>sqlserver</c>.</param>
/// <param name="FellBackToSqlite">True when SQL Server was configured but unreachable and SQLite was used instead.</param>
/// <param name="Reason">Short machine-readable explanation of the decision.</param>
/// <param name="Detail">Human-readable detail, typically the connection error when a fallback occurred.</param>
public sealed record DatabaseSelection(string Provider, bool FellBackToSqlite, string Reason, string? Detail)
{
    public const string ReasonForcedSqlite = "forced-sqlite";
    public const string ReasonExplicitSqlite = "explicit-sqlite";
    public const string ReasonExplicitSqlServer = "explicit-sqlserver";
    public const string ReasonNoSqlServerConfigured = "no-sqlserver-configured";
    public const string ReasonSqlServerUnreachable = "sqlserver-unreachable";
}

/// <summary>
/// Chooses the database engine for the process.
/// <para>
/// The intended final deployment is SQL Server. SQLite remains supported for local development,
/// the isolated SQLite deployment stack, and as a fallback when no SQL Server is configured.
/// </para>
/// <para>
/// The rules are deliberately asymmetric, because a silent substitution of the datastore is far
/// more damaging than a failed start:
/// <list type="number">
/// <item><c>DB_FORCE_SQLITE=true</c> or <c>--sqlite</c> always wins, and suppresses the probe.</item>
/// <item>An explicit <c>DB_PROVIDER=sqlserver</c> never falls back. The operator asked for SQL
/// Server; if it is unreachable the process fails to start, because silently writing grievance
/// records to a local file on one machine is not a recovery.</item>
/// <item>An explicit <c>DB_PROVIDER=sqlite</c> never probes.</item>
/// <item>When the provider was only inferred from the presence of a connection string, an
/// unreachable server falls back to SQLite with a warning. This is the development convenience
/// case, and it is loud in production.</item>
/// </list>
/// </para>
/// </summary>
public static class DatabaseProviderResolver
{
    public static (IDb Database, DatabaseSelection Selection) Resolve(AppOptions options, Action<string>? warn = null, Action<string>? error = null)
    {
        ArgumentNullException.ThrowIfNull(options);

        if (options.ForceSqlite || options.DatabaseProvider == "sqlite")
        {
            var reason = options.ForceSqlite ? DatabaseSelection.ReasonForcedSqlite : DatabaseSelection.ReasonExplicitSqlite;
            warn?.Invoke(options.ForceSqlite
                ? "DB_FORCE_SQLITE is set: using SQLite and not contacting SQL Server."
                : "DB_PROVIDER=sqlite: using SQLite and not contacting SQL Server.");
            return (new SqliteDb(options), new DatabaseSelection("sqlite", false, reason, null));
        }

        if (string.IsNullOrWhiteSpace(options.DatabaseConnectionString))
            throw new InvalidOperationException("DB_CONNECTION_STRING is required when DB_PROVIDER is sqlserver.");

        IDb candidate;
        try
        {
            candidate = new SqlServerDb(options);
        }
        catch (Exception exception)
        {
            throw new InvalidOperationException(
                "DB_PROVIDER=sqlserver was requested explicitly, so startup will not fall back to SQLite. " +
                $"The SQL Server configuration could not be used: {exception.Message}", exception);
        }

        string? failure = null;
        try
        {
            using var connection = candidate.Open();
            using var command = connection.CreateCommand();
            command.CommandText = "SELECT 1";
            command.ExecuteScalar();
        }
        catch (Exception exception)
        {
            failure = exception.Message;
        }

        if (failure is null)
            return (candidate, new DatabaseSelection("sqlserver", false, DatabaseSelection.ReasonExplicitSqlServer, null));

        if (options.DatabaseProviderExplicit)
        {
            error?.Invoke("DB_PROVIDER=sqlserver is set explicitly, so the application will not fall back to SQLite.");
            throw new InvalidOperationException(
                "DB_PROVIDER=sqlserver was requested explicitly, so startup will not fall back to SQLite, " +
                $"which would store grievance records outside the configured database. SQL Server was unreachable: {failure}",
                new InvalidOperationException(failure));
        }

        warn?.Invoke(
            $"SQL Server was configured but is unreachable ({failure}). Falling back to SQLite at {options.DatabasePath}." +
            (options.IsProduction
                ? " THIS IS A PRODUCTION INSTANCE: grievance records will be written to the local SQLite file and will not be present in SQL Server."
                : string.Empty));
        return (new SqliteDb(options), new DatabaseSelection("sqlite", true, DatabaseSelection.ReasonSqlServerUnreachable, failure));
    }
}
