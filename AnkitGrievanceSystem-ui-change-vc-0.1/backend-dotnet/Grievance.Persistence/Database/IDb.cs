using System.Data;
using System.Data.Common;

namespace Grievance.Persistence.Database;

/// <summary>
/// Provider-neutral data access surface. Implementations translate the portable SQL used
/// throughout the application (positional <c>?</c> parameters, dynamic WHERE composition) into
/// their engine's dialect, so services and endpoints never reference a concrete provider type.
/// Transaction callbacks receive <see cref="DbConnection"/>/<see cref="DbTransaction"/> so the
/// same code path compiles and runs against SQLite and SQL Server.
/// </summary>
public interface IDb
{
    /// <summary>Human-readable description of the configured database, used by admin endpoints.</summary>
    string DatabasePath { get; }

    /// <summary>Provider name, for example <c>sqlite</c> or <c>sqlserver</c>.</summary>
    string ProviderName { get; }

    /// <summary>
    /// True when the engine requires an explicit schema to be created before use. SQLite creates
    /// everything from a script; SQL Server needs DDL executed by a migration-capable principal.
    /// </summary>
    bool RequiresMigrations { get; }

    DbConnection Open();

    int Execute(string sql, params object?[] values);

    object? Scalar(string sql, params object?[] values);

    long Long(string sql, params object?[] values);

    Dictionary<string, object?>? One(string sql, params object?[] values);

    List<Dictionary<string, object?>> All(string sql, params object?[] values);

    T Transaction<T>(Func<DbConnection, DbTransaction, T> action);

    void Transaction(Action<DbConnection, DbTransaction> action);

    int Execute(DbConnection connection, DbTransaction transaction, string sql, params object?[] values);

    object? Scalar(DbConnection connection, DbTransaction transaction, string sql, params object?[] values);

    Dictionary<string, object?>? One(DbConnection connection, DbTransaction transaction, string sql, params object?[] values);

    List<Dictionary<string, object?>> All(DbConnection connection, DbTransaction transaction, string sql, params object?[] values);

    void ExecuteScript(string sql);

    /// <summary>
    /// Executes a script written in the portable SQL subset. <see cref="ExecuteScript"/> is for
    /// provider-native DDL such as the schema file and must not be translated; this one is for
    /// hand-written application statements that must be rewritten for the engine.
    /// </summary>
    void ExecutePortableScript(string sql);

    /// <summary>Column names for a table, used by the additive column checks.</summary>
    List<string> ColumnNames(string table);

    /// <summary>
    /// Primary key columns in declaration order. Used by the SQL Server dialect to decide when an
    /// <c>INSERT OR IGNORE</c> may be skipped: guarding on the first inserted column is wrong for a
    /// composite key such as <c>role_permissions(role_id, permission_id)</c>.
    /// </summary>
    List<string> PrimaryKeyColumns(string table);

    /// <summary>True when a table exists in the current database.</summary>
    bool TableExists(string table);
}
