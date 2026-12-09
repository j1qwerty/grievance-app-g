using System.Data;
using System.Data.Common;
using System.Text;
using System.Text.RegularExpressions;
using Microsoft.Data.SqlClient;

namespace Grievance.Persistence.SqlServer;

/// <summary>
/// SQL Server implementation of <see cref="IDb"/>.
/// <para>
/// The application SQL is written once in a portable subset and translated here rather than at
/// each of the several hundred call sites. The translations are:
/// <list type="bullet">
/// <item>positional <c>?</c> parameters become <c>@p0, @p1, ...</c> (same algorithm as SQLite);</item>
/// <item><c>INSERT OR IGNORE INTO t (...) VALUES (...)</c> becomes a guarded insert that tolerates
/// an existing primary key, preserving the seeder's idempotency;</item>
/// <item><c>WITH RECURSIVE</c> becomes <c>WITH</c>, which is how SQL Server spells recursive CTEs;</item>
/// <item><c>LIMIT n [OFFSET m]</c> becomes <c>OFFSET m ROWS FETCH NEXT n ROWS ONLY</c>;</item>
/// <item><c>GROUP_CONCAT(x)</c> becomes <c>STRING_AGG(CAST(x AS nvarchar(max)), ',')</c>;</item>
/// <item><c>date(expr)</c> becomes <c>CAST(expr AS date)</c>.</item>
/// </list>
/// Only statements that are actually executed are covered; anything unusual should be written
/// explicitly for the target engine rather than relying on translation.
/// </para>
/// </summary>
public sealed class SqlServerDb(AppOptions options) : IDb
{
    private readonly System.Collections.Concurrent.ConcurrentDictionary<string, IReadOnlyList<string>> _primaryKeyCache = new(StringComparer.OrdinalIgnoreCase);
    private readonly string _connectionString = options.DatabaseConnectionString
        ?? throw new InvalidOperationException("DB_CONNECTION_STRING is required when DB_PROVIDER is sqlserver.");

    public string DatabasePath => "sqlserver";

    public string ProviderName => "sqlserver";

    public bool RequiresMigrations => true;

    public DbConnection Open()
    {
        var connection = new SqlConnection(_connectionString);
        connection.Open();
        return connection;
    }

    public int Execute(string sql, params object?[] values)
    {
        using var connection = Open();
        using var command = CreateCommand(connection, null, sql, values);
        return command.ExecuteNonQuery();
    }

    public object? Scalar(string sql, params object?[] values)
    {
        using var connection = Open();
        using var command = CreateCommand(connection, null, sql, values);
        var value = command.ExecuteScalar();
        return value is DBNull ? null : value;
    }

    public long Long(string sql, params object?[] values)
        => Convert.ToInt64(Scalar(sql, values) ?? 0, System.Globalization.CultureInfo.InvariantCulture);

    public Dictionary<string, object?>? One(string sql, params object?[] values)
    {
        using var connection = Open();
        using var command = CreateCommand(connection, null, sql, values);
        using var reader = command.ExecuteReader(CommandBehavior.SingleRow);
        return reader.Read() ? ReadRow(reader) : null;
    }

    public List<Dictionary<string, object?>> All(string sql, params object?[] values)
    {
        using var connection = Open();
        using var command = CreateCommand(connection, null, sql, values);
        using var reader = command.ExecuteReader();
        var rows = new List<Dictionary<string, object?>>();
        while (reader.Read()) rows.Add(ReadRow(reader));
        return rows;
    }

    public T Transaction<T>(Func<DbConnection, DbTransaction, T> action)
    {
        using var connection = Open();
        using var transaction = connection.BeginTransaction();
        try
        {
            var value = action(connection, transaction);
            transaction.Commit();
            return value;
        }
        catch
        {
            transaction.Rollback();
            throw;
        }
    }

    public void Transaction(Action<DbConnection, DbTransaction> action)
        => Transaction<object?>((connection, transaction) =>
        {
            action(connection, transaction);
            return null;
        });

    public int Execute(DbConnection connection, DbTransaction transaction, string sql, params object?[] values)
    {
        using var command = CreateCommand(connection, transaction, sql, values);
        return command.ExecuteNonQuery();
    }

    public object? Scalar(DbConnection connection, DbTransaction transaction, string sql, params object?[] values)
    {
        using var command = CreateCommand(connection, transaction, sql, values);
        var value = command.ExecuteScalar();
        return value is DBNull ? null : value;
    }

    public Dictionary<string, object?>? One(DbConnection connection, DbTransaction transaction, string sql, params object?[] values)
    {
        using var command = CreateCommand(connection, transaction, sql, values);
        using var reader = command.ExecuteReader(CommandBehavior.SingleRow);
        return reader.Read() ? ReadRow(reader) : null;
    }

    public List<Dictionary<string, object?>> All(DbConnection connection, DbTransaction transaction, string sql, params object?[] values)
    {
        using var command = CreateCommand(connection, transaction, sql, values);
        using var reader = command.ExecuteReader();
        var rows = new List<Dictionary<string, object?>>();
        while (reader.Read()) rows.Add(ReadRow(reader));
        return rows;
    }

    public void ExecuteScript(string sql)
    {
        using var connection = Open();
        foreach (var batch in SplitBatches(sql))
        {
            using var command = connection.CreateCommand();
            command.CommandText = batch;
            command.ExecuteNonQuery();
        }
    }

    public void ExecutePortableScript(string sql)
    {
        using var connection = Open();
        foreach (var batch in SplitBatches(sql))
        {
            if (batch.Trim().Length == 0) continue;
            var translated = Translate(batch);
            using var command = connection.CreateCommand();
            command.CommandText = translated;
            try
            {
                command.ExecuteNonQuery();
            }
            catch (SqlException exception)
            {
                // The server reports a position in a batch the caller never wrote, so the translated
                // text is the only way to tell which rewrite produced it.
                throw new InvalidOperationException(
                    $"SQL Server rejected a translated statement (error {exception.Number}): {translated}", exception);
            }
        }
    }
    public List<string> ColumnNames(string table)
    {
        var rows = All(
            "SELECT COLUMN_NAME AS name FROM INFORMATION_SCHEMA.COLUMNS WHERE TABLE_NAME = ? ORDER BY ORDINAL_POSITION",
            table);
        return rows.Select(row => Convert.ToString(row["name"], System.Globalization.CultureInfo.InvariantCulture)!).ToList();
    }

    public List<string> PrimaryKeyColumns(string table)
    {
        // Cached: the seeder issues roughly seventy INSERT OR IGNORE statements, and asking the
        // server for the key of the same handful of tables each time made startup take minutes.
        if (_primaryKeyCache.TryGetValue(table, out var cached)) return cached.ToList();
        var rows = All(
            """
            SELECT c.name AS name
            FROM sys.indexes i
            JOIN sys.index_columns ic ON ic.object_id = i.object_id AND ic.index_id = i.index_id
            JOIN sys.columns c ON c.object_id = i.object_id AND c.column_id = ic.column_id
            WHERE i.is_primary_key = 1 AND i.object_id = OBJECT_ID(N'[dbo].' + ?)
            ORDER BY ic.key_ordinal
            """,
            table);
        var keys = rows.Select(row => Convert.ToString(row["name"], System.Globalization.CultureInfo.InvariantCulture)!).ToList();
        _primaryKeyCache[table] = keys;
        return keys.ToList();
    }

    public bool TableExists(string table)
        => Convert.ToInt64(Scalar(
            "SELECT CASE WHEN OBJECT_ID(N'[dbo].' + ?, N'U') IS NULL THEN 0 ELSE 1 END",
            table) ?? 0L, System.Globalization.CultureInfo.InvariantCulture) != 0L;

    private static IEnumerable<string> SplitBatches(string sql)
        => Regex.Split(sql, @"^\s*GO\s*$", RegexOptions.Multiline | RegexOptions.IgnoreCase)
            .Select(part => part.Trim())
            .Where(part => part.Length > 0);

    private DbCommand CreateCommand(DbConnection connection, DbTransaction? transaction, string sql, IReadOnlyList<object?> values)
    {
        var command = connection.CreateCommand();
        command.Transaction = transaction;
        command.CommandText = Translate(ReplacePositionalParameters(sql, values.Count));
        // Set DB_TRACE_SQL=true to see the generated SQL. A dual-provider app reports failures as a
        // line and column in a batch the caller never wrote, so without this the text is unobtainable.
        if (Environment.GetEnvironmentVariable("DB_TRACE_SQL") is "true" or "1")
            Console.Error.WriteLine($"[sqlserver] {command.CommandText}");
        for (var i = 0; i < values.Count; i++)
        {
            var parameter = command.CreateParameter();
            parameter.ParameterName = $"@p{i}";
            parameter.Value = values[i] ?? DBNull.Value;
            command.Parameters.Add(parameter);
        }
        return command;
    }

    /// <summary>
    /// Rewrites the portable SQL subset into SQL Server syntax. The rewrites themselves live in
    /// <see cref="SqlServerDialect"/>; this only supplies the primary-key resolver the
    /// INSERT OR IGNORE guard needs, which requires reading the live schema.
    /// </summary>
    internal string Translate(string sql)
    {
        return SqlServerDialect.Translate(sql, PrimaryKeyColumns);
    }


    private static string ReplacePositionalParameters(string sql, int count)
    {
        if (count == 0) return sql;
        var builder = new StringBuilder(sql.Length + count * 3);
        var inSingle = false;
        var inDouble = false;
        var parameter = 0;
        for (var index = 0; index < sql.Length; index++)
        {
            var character = sql[index];
            if (character == '\'' && !inDouble)
            {
                if (inSingle && index + 1 < sql.Length && sql[index + 1] == '\'')
                {
                    builder.Append("''");
                    index++;
                    continue;
                }
                inSingle = !inSingle;
                builder.Append(character);
                continue;
            }
            if (character == '"' && !inSingle)
            {
                inDouble = !inDouble;
                builder.Append(character);
                continue;
            }
            if (character == '?' && !inSingle && !inDouble && parameter < count)
            {
                builder.Append("@p").Append(parameter++);
                continue;
            }
            builder.Append(character);
        }
        if (parameter != count)
            throw new InvalidOperationException($"SQL parameter count mismatch. Expected {count}, replaced {parameter}.");
        return builder.ToString();
    }

    private static Dictionary<string, object?> ReadRow(DbDataReader reader)
    {
        var row = new Dictionary<string, object?>(reader.FieldCount, StringComparer.Ordinal);
        for (var i = 0; i < reader.FieldCount; i++)
            row[reader.GetName(i)] = reader.IsDBNull(i) ? null : Normalize(reader.GetValue(i));
        return row;
    }

    /// <summary>
    /// SQL Server returns <c>DateTime</c> for temporal columns and <c>long</c>/<c>decimal</c> shapes
    /// that differ from SQLite's text. Normalising to ISO-8601 text keeps the JSON contract and the
    /// string comparisons in the application identical across providers.
    /// </summary>
    private static object? Normalize(object value) => value switch
    {
        DateTime dateTime => dateTime.ToString("yyyy-MM-dd HH:mm:ss", System.Globalization.CultureInfo.InvariantCulture),
        DateTimeOffset dateTimeOffset => dateTimeOffset.ToString("yyyy-MM-dd HH:mm:ss", System.Globalization.CultureInfo.InvariantCulture),
        DateOnly dateOnly => dateOnly.ToString("yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture),
        TimeOnly timeOnly => timeOnly.ToString("HH:mm:ss", System.Globalization.CultureInfo.InvariantCulture),
        bool flag => flag ? 1L : 0L,
        _ => value
    };
}
