using System.Data.Common;
using Microsoft.Data.SqlClient;
using Microsoft.Data.Sqlite;

namespace Grievance.Persistence.Database;

/// <summary>
/// Maps provider-specific database error codes to the meanings the application acts on.
/// <para>
/// Constraint violations must be recognised by error code rather than by provider, because the
/// HTTP contract promises a 409 <c>DUPLICATE_RECORD</c> for a repeated unique value on every
/// engine. Catching a provider's exception type in shared middleware instead would leave SQL Server
/// returning 500 for the same input, and no SQLite test would notice.
/// </para>
/// </summary>
public static class ProviderErrors
{
    /// <summary>
    /// True when the failure is a unique/primary key violation, which the API surfaces as a
    /// duplicate-record conflict rather than a server error.
    /// </summary>
    public static bool IsUniqueConstraintViolation(DbException exception) => exception switch
    {
        SqliteException sqlite => IsUniqueSqliteCode(sqlite.SqliteExtendedErrorCode),
        SqlException sql => IsUniqueSqlErrorNumber(sql.Number),
        _ => false
    };

    /// <summary>
    /// True for any other constraint violation, such as a failed CHECK, FOREIGN KEY or NOT NULL.
    /// These indicate a malformed request rather than a conflicting one, so they are reported as a
    /// server error rather than a duplicate.
    /// </summary>
    public static bool IsConstraintViolation(DbException exception) => exception switch
    {
        SqliteException sqlite => sqlite.SqliteErrorCode == SqliteConstraint,
        SqlException sql => IsSqlConstraintNumber(sql.Number),
        _ => false
    };

    // SQLITE_CONSTRAINT_PRIMARYKEY (1555) and SQLITE_CONSTRAINT_UNIQUE (2067). The primary key code
    // is included because the seeder relies on INSERT OR IGNORE against existing keys. 19 is
    // SQLITE_CONSTRAINT, the umbrella code for every constraint class.
    private const int SqliteConstraint = 19;

    /// <summary>
    /// SQLite unique/primary key classification, by extended result code. Exposed separately from
    /// the exception overload because provider exceptions cannot be constructed in a test, and this
    /// mapping is the part that must not drift between engines.
    /// </summary>
    public static bool IsUniqueSqliteCode(int extendedErrorCode) => extendedErrorCode is 1555 or 2067;

    /// <summary>
    /// SQL Server unique/primary key classification, by error number: 2627 violates a unique
    /// constraint (including a unique index) and 2601 is a duplicate key in an index.
    /// </summary>
    public static bool IsUniqueSqlErrorNumber(int number) => number is 2601 or 2627;

    /// <summary>
    /// SQL Server constraint violations that are not uniqueness: 547 constraint violation,
    /// 515 NOT NULL, 471 CHECK.
    /// </summary>
    public static bool IsSqlConstraintNumber(int number) => number is 471 or 515 or 547;
}