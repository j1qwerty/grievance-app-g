using System.Data;
using System.Data.Common;
using System.Text;
using Microsoft.Data.Sqlite;

namespace Grievance.Persistence.Sqlite;

public sealed class SqliteDb(AppOptions options) : IDb
{
    private readonly string _connectionString = new SqliteConnectionStringBuilder
    {
        DataSource = options.AbsoluteDatabasePath,
        Mode = SqliteOpenMode.ReadWriteCreate,
        Cache = SqliteCacheMode.Shared,
        Pooling = true,
        ForeignKeys = true,
        DefaultTimeout = 5
    }.ToString();

    public string DatabasePath => options.AbsoluteDatabasePath;

    public string ProviderName => "sqlite";

    public bool RequiresMigrations => false;

    public DbConnection Open()
    {
        var directory = Path.GetDirectoryName(DatabasePath);
        if (!string.IsNullOrEmpty(directory)) Directory.CreateDirectory(directory);
        var connection = new SqliteConnection(_connectionString);
        connection.Open();
        using var command = connection.CreateCommand();
        command.CommandText = "PRAGMA foreign_keys=ON; PRAGMA busy_timeout=5000;";
        command.ExecuteNonQuery();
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
        using var command = connection.CreateCommand();
        command.CommandText = sql;
        command.ExecuteNonQuery();
    }

    public void ExecutePortableScript(string sql) => ExecuteScript(sql);

    public List<string> ColumnNames(string table)
        => All($"PRAGMA table_info({table})")
            .Select(item => Convert.ToString(item["name"], System.Globalization.CultureInfo.InvariantCulture)!)
            .ToList();

    public List<string> PrimaryKeyColumns(string table)
    {
        // PRAGMA table_info marks key columns with pk > 0, where the value is the column's 1-based
        // position within the key, so ordering by it reconstructs the declared key order.
        return All($"PRAGMA table_info({table})")
            .Where(item => Convert.ToInt64(item["pk"] ?? 0L, System.Globalization.CultureInfo.InvariantCulture) > 0)
            .OrderBy(item => Convert.ToInt64(item["pk"], System.Globalization.CultureInfo.InvariantCulture))
            .Select(item => Convert.ToString(item["name"], System.Globalization.CultureInfo.InvariantCulture)!)
            .ToList();
    }

    public bool TableExists(string table)
    {
        using var connection = Open();
        using var command = connection.CreateCommand();
        command.CommandText = "SELECT 1 FROM sqlite_master WHERE type='table' AND name=@name";
        var parameter = command.CreateParameter();
        parameter.ParameterName = "@name";
        parameter.Value = table;
        command.Parameters.Add(parameter);
        return command.ExecuteScalar() is not null;
    }

    private static DbCommand CreateCommand(DbConnection connection, DbTransaction? transaction, string sql, IReadOnlyList<object?> values)
    {
        var command = connection.CreateCommand();
        command.Transaction = transaction;
        command.CommandText = ReplacePositionalParameters(sql, values.Count);
        for (var i = 0; i < values.Count; i++)
        {
            var parameter = command.CreateParameter();
            parameter.ParameterName = $"@p{i}";
            parameter.Value = values[i] ?? DBNull.Value;
            command.Parameters.Add(parameter);
        }
        return command;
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
            row[reader.GetName(i)] = reader.IsDBNull(i) ? null : reader.GetValue(i);
        return row;
    }
}
