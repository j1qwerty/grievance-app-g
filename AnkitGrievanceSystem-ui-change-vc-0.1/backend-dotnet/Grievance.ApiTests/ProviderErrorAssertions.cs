using Grievance.Persistence.Database;

namespace Grievance.ApiTests;

/// <summary>
/// Pins the database error-code classification that decides whether a failed write is reported to
/// the caller as a 409 duplicate record or as a 500.
/// <para>
/// This is asserted directly rather than through an HTTP route on purpose. The create endpoints that
/// can be driven from the flow suite all pre-check uniqueness and raise an explicit conflict, so an
/// HTTP test against them proves nothing about the driver-level mapping — it passes whether or not
/// the mapping is correct. Provider exceptions also cannot be constructed in a test, so the code
/// predicates are the only part that can be pinned, and they are the part that differs per engine.
/// </para>
/// <para>
/// The original defect: the middleware matched <c>SqliteException</c> only, so on SQL Server a
/// duplicate key (<c>SqlException</c> 2627/2601) would have fallen through to a 500. No SQLite test
/// could ever catch that.
/// </para>
/// </summary>
public static class ProviderErrorAssertions
{
    public static void Run()
    {
        // SQLite: SQLITE_CONSTRAINT_PRIMARYKEY (1555) and SQLITE_CONSTRAINT_UNIQUE (2067) are the
        // extended result codes the seeder and create paths can raise.
        Require(ProviderErrors.IsUniqueSqliteCode(1555), "SQLite primary key violation was not classified as a duplicate.");
        Require(ProviderErrors.IsUniqueSqliteCode(2067), "SQLite unique constraint violation was not classified as a duplicate.");
        Require(!ProviderErrors.IsUniqueSqliteCode(19), "The SQLite umbrella constraint code must not be treated as a uniqueness violation on its own.");
        Require(!ProviderErrors.IsUniqueSqliteCode(787), "SQLITE_CONSTRAINT_FOREIGNKEY must not be classified as a duplicate.");

        // SQL Server: 2627 and 2601 are the unique-violation numbers. Missing them is exactly the
        // bug this suite exists to prevent.
        Require(ProviderErrors.IsUniqueSqlErrorNumber(2627), "SQL Server 2627 (unique constraint) was not classified as a duplicate.");
        Require(ProviderErrors.IsUniqueSqlErrorNumber(2601), "SQL Server 2601 (duplicate key) was not classified as a duplicate.");
        Require(!ProviderErrors.IsUniqueSqlErrorNumber(547), "SQL Server 547 (constraint violation) must not be classified as a duplicate.");
        Require(!ProviderErrors.IsUniqueSqlErrorNumber(515), "SQL Server 515 (NOT NULL) must not be classified as a duplicate.");

        // Other SQL Server constraint failures remain constraint violations, which the API reports as
        // a server error rather than a conflict, because they indicate a malformed request.
        Require(ProviderErrors.IsSqlConstraintNumber(547), "SQL Server 547 was not classified as a constraint violation.");
        Require(ProviderErrors.IsSqlConstraintNumber(515), "SQL Server 515 was not classified as a constraint violation.");
        Require(ProviderErrors.IsSqlConstraintNumber(471), "SQL Server 471 was not classified as a constraint violation.");

        // The two engines must agree: the same repeated value has to produce the same HTTP status on
        // both, which is the whole point of classifying by meaning rather than by provider.
        foreach (var sqliteCode in new[] { 1555, 2067 })
        {
            var unique = ProviderErrors.IsUniqueSqliteCode(sqliteCode);
            foreach (var sqlNumber in new[] { 2601, 2627 })
                Require(unique == ProviderErrors.IsUniqueSqlErrorNumber(sqlNumber),
                    $"SQLite extended code {sqliteCode} and SQL Server number {sqlNumber} disagree on whether the same violation is a duplicate.");
        }

        Console.WriteLine("Provider database error-code mapping passed.");
    }

    private static void Require(bool condition, string message)
    {
        if (!condition)
            throw new InvalidOperationException(message);
    }
}