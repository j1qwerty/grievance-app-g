using System.Text;
using System.Text.RegularExpressions;

namespace Grievance.Persistence.SqlServer;

/// <summary>
/// Rewrites the portable SQL subset the application is written in into SQL Server syntax.
/// <para>
/// The application SQL is authored once and translated here rather than at the several hundred call
/// sites that use it, so a dialect difference is fixed in one place. A translator that silently
/// emits wrong SQL is worse than one that refuses, because it returns correct-looking responses
/// over wrong data, so every rewrite is pinned by <c>SqlServerDialectTests</c>.
/// </para>
/// <para>
/// The rewrites are:
/// <list type="bullet">
/// <item>positional <c>?</c> parameters become <c>@p0, @p1, ...</c>;</item>
/// <item><c>INSERT OR IGNORE</c> becomes a guarded insert on the target's primary key;</item>
/// <item><c>INSERT ... ON CONFLICT(k) DO UPDATE SET c=excluded.c</c> becomes update-then-insert;</item>
/// <item><c>julianday(x)</c> becomes a datetime2, <c>julianday('now')</c> the UTC clock;</item>
/// <item><c>strftime(fmt, x)</c> becomes <c>FORMAT</c>;</item>
/// <item><c>date('now', ...)</c> and <c>datetime('now', ...)</c> become DATEADD chains;</item>
/// <item><c>date(x)</c> becomes <c>CAST(x AS date)</c>;</item>
/// <item><c>WITH RECURSIVE</c> becomes <c>WITH</c>;</item>
/// <item>a projected <c>EXISTS (...)</c> select-list item becomes
/// <c>(CASE WHEN EXISTS (...) THEN 1 ELSE 0 END)</c>, because T-SQL has no boolean column;</item>
/// <item><c>GROUP_CONCAT(x)</c> becomes <c>STRING_AGG(x, ',')</c>;</item>
/// <item><c>LIMIT n</c> and <c>LIMIT n OFFSET m</c> become
/// <c>OFFSET m ROWS FETCH NEXT n ROWS ONLY</c>, with <c>ORDER BY</c> injected when absent because
/// SQL Server rejects OFFSET/FETCH without one;</item>
/// <item>a <c>GROUP BY</c> in an aggregate query gains the bare sibling columns from the select
/// list, which SQLite tolerates and SQL Server does not;</item>
/// <item>a predicate used as an <c>ORDER BY</c> term becomes a numeric <c>CASE</c>, because SQLite
/// orders by 0/1 and T-SQL will not;</item>
/// <item><c>substr(x, start, length)</c> becomes <c>LEFT</c> or <c>SUBSTRING</c>, but only in the
/// shapes that are exactly equivalent;</item>
/// <item><c>||</c> concatenation becomes <c>+</c>, because T-SQL has no <c>||</c> operator;
/// </item>
/// </list>
/// </para>
/// </summary>
public static class SqlServerDialect
{
    /// <summary>Returns the primary key columns of a table, used to decide when an insert is ignored.</summary>
    public delegate IReadOnlyList<string> PrimaryKeyResolver(string table);

    public static string Translate(string sql, PrimaryKeyResolver? primaryKey = null)
        => TranslateCore(sql, primaryKey ?? (static _ => Array.Empty<string>()));

    private static string TranslateCore(string sql, PrimaryKeyResolver primaryKey)
    {
        var text = RewriteCurrentTimestamp(sql);
        text = NormalizeRecursiveUnions(text);
        text = HoistInlineCommonTableExpressions(text);
        text = RewriteOnConflict(text);
        // Statement-at-a-time. A greedy SELECT group would otherwise swallow the rest of a batch,
        // copying it into the guard and leaving later statements unrewritten.
        if (text.Contains("INSERT OR IGNORE", StringComparison.OrdinalIgnoreCase))
        {
            var statements = SplitStatements(text);
            if (statements.Count > 1)
                return string.Join(";\n", statements.Select(s => TranslateCore(s, primaryKey)));
        }
        text = RewriteInsertOrIgnore(text, primaryKey);
        text = RewriteGroupByExpansion(text);
        text = RewriteLimit(text);
        text = RewriteBooleanOrderExpressions(text);
        // Before the date and concatenation rewrites: the dynamic modifier is recognised by its
        // SQLite '||' shape, and has to be lifted out before either of those changes its form.
        text = RewriteDynamicJulianday(text);
        text = Regex.Replace(text, @"\bWITH\s+RECURSIVE\b", "WITH", RegexOptions.IgnoreCase);
        text = RewriteGroupConcat(text);
        text = RewriteDateFunctions(text);
        text = RewriteSubstring(text);
        text = RewriteConcatenation(text);
        // A projected EXISTS (SELECT ..., EXISTS (...) AS flag FROM ...) is invalid T-SQL and needs
        // wrapping. It runs after RewriteInsertOrIgnore, so the IF NOT EXISTS guards that function
        // emits are already in the text; RewriteExistsSelectItems leaves those alone.
        text = RewriteExistsSelectItems(text);
        return BracketReservedWords(text);
    }

    /// <summary>SQL Server cannot use a predicate as a numeric ORDER BY term; SQLite treats it as 0/1.</summary>
    private static string RewriteBooleanOrderExpressions(string sql)
    {
        var orderBy = FindTopLevelClause(sql, "ORDER BY");
        if (orderBy < 0) return sql;
        var end = FindNextTopLevelClause(sql, orderBy + "ORDER BY".Length, "LIMIT", "OFFSET", "FETCH", "GROUP BY", "HAVING");
        if (end < 0) end = sql.Length;
        var clause = sql[orderBy..end];
        clause = Regex.Replace(clause,
            @"\(\s*(?<column>(?:\[?[A-Za-z_]\w*\]?\s*\.\s*)?\[?[A-Za-z_]\w*\]?)\s+IS\s+NOT\s+NULL\s*\)",
            "(CASE WHEN ${column} IS NOT NULL THEN 1 ELSE 0 END)", RegexOptions.IgnoreCase);
        return sql[..orderBy] + clause + sql[end..];
    }

    /// <summary>
    /// SQL Server requires every non-aggregate projection in an aggregate query to be grouped.
    /// SQLite permits sibling columns when the grouped key functionally identifies the row. Expand
    /// only a top-level GROUP BY and only with simple, bare column references; uncertain shapes are
    /// intentionally left alone rather than risking a semantic rewrite.
    /// </summary>
    private static string RewriteGroupByExpansion(string sql)
    {
        var groupBy = FindTopLevelClause(sql, "GROUP BY");
        if (groupBy < 0) return sql;

        var select = FindTopLevelClause(sql, "SELECT");
        if (select < 0 || select > groupBy) return sql;
        var from = FindTopLevelClause(sql, "FROM", select + "SELECT".Length);
        if (from < 0 || from > groupBy) return sql;

        var projection = sql[(select + "SELECT".Length)..from];
        var items = SplitTopLevelSql(projection);
        // Whether the select list may be widened. SQLite allows sibling columns only because the
        // grouped key functionally identifies the row; SQL Server wants them listed. This widening is
        // only correct when there is an aggregate to collapse rows, so a plain "GROUP BY bucket" is
        // left exactly as written.
        //
        // GROUP_CONCAT belongs in this list and was missing from it. The users listing aggregates roles
        // with GROUP_CONCAT and nothing else, so it read as aggregate-free, its select list was never
        // widened, and SQL Server rejected the sibling columns with error 8120.
        var hasAggregate = Regex.IsMatch(
            sql,
            @"\b(?:COUNT|SUM|AVG|MIN|MAX|GROUP_CONCAT|STRING_AGG)\s*\(",
            RegexOptions.IgnoreCase);

        var groupStart = groupBy + "GROUP BY".Length;
        var groupEnd = FindNextTopLevelClause(sql, groupStart, "ORDER BY", "HAVING", "LIMIT", "OFFSET", "FETCH");
        if (groupEnd < 0) groupEnd = sql.Length;
        var groupText = sql[groupStart..groupEnd];
        var grouped = SplitTopLevelSql(groupText);
        if (grouped.Count == 0) return sql;

        var additions = new List<string>();
        if (hasAggregate)
        {
            foreach (var item in items)
            {
                var candidate = Regex.Replace(item.Trim(), @"\s+AS\s+\[?\w+\]?\s*$", "", RegexOptions.IgnoreCase);
                // Only an unadorned identifier or qualified identifier is safe to add. Aggregate calls,
                // expressions, literals and aliases are excluded by this deliberately narrow grammar.
                if (!Regex.IsMatch(candidate, @"^(?:\[?[A-Za-z_]\w*\]?\s*\.\s*)?\[?[A-Za-z_]\w*\]?$")) continue;
                if (Regex.IsMatch(candidate, @"\b(?:COUNT|SUM|AVG|MIN|MAX)\s*\(", RegexOptions.IgnoreCase)) continue;
                if (grouped.Any(g => g.Trim().Equals(candidate, StringComparison.OrdinalIgnoreCase))) continue;
                if (additions.Any(g => g.Equals(candidate, StringComparison.OrdinalIgnoreCase))) continue;
                additions.Add(candidate);
            }
        }

        // SQL Server also requires an ORDER BY column to be grouped or aggregated, and this does not
        // depend on the select list containing an aggregate: "SELECT u.id FROM users u GROUP BY u.id
        // ORDER BY u.full_name" is rejected with 8120 even though nothing is being collapsed. SQLite
        // permits it because the grouped key identifies the row.
        //
        // This expansion is therefore not gated on hasAggregate. Only a *qualified* term can be added
        // safely. A bare term is ambiguous between a column and a select-list alias, and the two need
        // opposite treatment: SQL Server resolves an alias in ORDER BY on its own, but rejects a column
        // that is neither grouped nor aggregated. Adding an alias to GROUP BY asks for a column that
        // does not exist, and the dashboard summaries are full of exactly that shape:
        // "COUNT(*) AS value ... ORDER BY value DESC". A qualified term cannot be an alias, so it is
        // always a real column.
        var orderBy = FindTopLevelClause(sql, "ORDER BY", groupStart);
        if (orderBy >= 0)
        {
            var orderStart = orderBy + "ORDER BY".Length;
            var orderEnd = FindNextTopLevelClause(sql, orderStart, "LIMIT", "OFFSET", "FETCH", "HAVING");
            if (orderEnd < 0) orderEnd = sql.Length;
            foreach (var item in SplitTopLevelSql(sql[orderStart..orderEnd]))
            {
                var candidate = Regex.Replace(item.Trim(), @"\s+(?:ASC|DESC)\s*$", "", RegexOptions.IgnoreCase);
                if (!Regex.IsMatch(candidate, @"^(?:\[?[A-Za-z_]\w*\]?\s*\.\s*)?\[?[A-Za-z_]\w*\]?$")) continue;
                if (!candidate.Contains('.')) continue;
                if (grouped.Any(g => g.Trim().Equals(candidate, StringComparison.OrdinalIgnoreCase))) continue;
                if (additions.Any(g => g.Equals(candidate, StringComparison.OrdinalIgnoreCase))) continue;
                additions.Add(candidate);
            }
        }

        if (additions.Count == 0) return sql;
        var trimmed = groupText.TrimEnd();
        var suffix = groupText[trimmed.Length..];
        var expanded = trimmed + ", " + string.Join(", ", additions) + suffix;
        return sql[..groupStart] + expanded + sql[groupEnd..];
    }

    private static int FindTopLevelClause(string sql, string clause, int from = 0)
    {
        var index = Math.Max(0, from);
        while (index < sql.Length)
        {
            var found = FindKeyword(sql, clause, index, out var next);
            if (found < 0) return -1;
            if (ParenDepthAt(sql, found) == 0) return found;
            index = Math.Max(next, found + 1);
        }
        return -1;
    }

    private static int FindNextTopLevelClause(string sql, int from, params string[] clauses)
    {
        var end = -1;
        foreach (var clause in clauses)
        {
            var found = FindTopLevelClause(sql, clause, from);
            if (found >= 0 && (end < 0 || found < end)) end = found;
        }
        return end;
    }

    private static List<string> SplitTopLevelSql(string sql)
    {
        var parts = new List<string>();
        var start = 0;
        var depth = 0;
        for (var i = 0; i < sql.Length; i++)
        {
            if (sql[i] == '\'') { i = SkipQuoted(sql, i) - 1; continue; }
            if (sql[i] == '[') { i = SkipBracketed(sql, i) - 1; continue; }
            if (sql[i] == '(') depth++;
            else if (sql[i] == ')') depth--;
            else if (sql[i] == ',' && depth == 0)
            {
                if (!string.IsNullOrWhiteSpace(sql[start..i])) parts.Add(sql[start..i].Trim());
                start = i + 1;
            }
        }
        if (!string.IsNullOrWhiteSpace(sql[start..])) parts.Add(sql[start..].Trim());
        return parts;
    }

    /// <summary>
    /// SQLite accepts a bare <c>EXISTS (...)</c> as a projected column; T-SQL does not, because a
    /// predicate is not a scalar expression, so it must be wrapped. Wrapped in CASE it yields the
    /// same 1/0 integer SQLite returns, which is what the caller compares against.
    /// <para>
    /// Only a projection is rewritten: an <c>EXISTS</c> at parenthesis depth zero whose closing
    /// parenthesis is followed by <c>AS name</c> or by a comma. One in a WHERE or JOIN clause, and
    /// one nested inside a subquery, is valid T-SQL already and is left alone, as is the
    /// <c>IF NOT EXISTS (...)</c> guard <see cref="RewriteInsertOrIgnore"/> emits.
    /// </para>
    /// </summary>
    private static string RewriteExistsSelectItems(string sql)
    {
        var result = new StringBuilder(sql.Length + 32);
        // Two cursors, deliberately not one. The scan position moves past every EXISTS it inspects,
        // including the ones it skips, but text that is merely skipped must still reach the output:
        // sharing one cursor made a skipped `IF NOT EXISTS (...)` swallow everything before it, so
        // the guard's own IF NOT EXISTS prefix was deleted from the emitted statement.
        var emitted = 0;
        var scan = 0;
        while (scan < sql.Length)
        {
            var start = FindKeyword(sql, "EXISTS", scan, out var afterKeyword);
            if (start < 0) break;
            // Strict progress on every iteration, whatever the outcome, so the loop cannot spin and
            // so the text already emitted is never rescanned.
            scan = Math.Max(afterKeyword, scan + 1);

            // `IF NOT EXISTS (...)` is already valid T-SQL and must be left completely alone.
            if (IsPrecededByKeyword(sql, start, "NOT")) continue;
            // Nested in parentheses it is a subquery predicate, not a select-list item.
            if (IsInsideSubquery(sql, start)) continue;

            var open = SkipWhitespace(sql, afterKeyword);
            if (open >= sql.Length || sql[open] != '(') continue;
            var close = MatchingParen(sql, open);
            if (close < 0) continue;

            var tail = SkipWhitespace(sql, close + 1);
            var isProjection = tail < sql.Length
                && (sql[tail] == ',' || FindKeyword(sql, "AS", tail, out _) == tail);
            if (!isProjection) continue;

            var inner = sql[(open + 1)..close];
            result.Append(sql, emitted, start - emitted);
            result.Append("(CASE WHEN EXISTS (").Append(inner).Append(") THEN 1 ELSE 0 END)");
            emitted = close + 1;
            scan = emitted;
        }
        result.Append(sql, emitted, sql.Length - emitted);
        return result.ToString();
    }

    /// <summary>
    /// True when the word immediately preceding <paramref name="position"/> is
    /// <paramref name="keyword"/>.
    /// <para>
    /// <c>IF</c>, <c>NOT</c> and <c>EXISTS</c> are separate whitespace-delimited words separated by
    /// an arbitrary amount of whitespace, so the preceding word is located by scanning backwards
    /// over whitespace and then over word characters. A fixed-width slice of the three characters
    /// before <c>EXISTS</c> only happens to be right when exactly one space separates them, and it
    /// cannot say whether the word it found is <c>NOT</c> or merely ends in it.
    /// </para>
    /// </summary>
    private static bool IsPrecededByKeyword(string sql, int position, string keyword)
    {
        var end = position - 1;
        var index = end;
        while (index >= 0 && char.IsWhiteSpace(sql[index])) index--;
        while (index >= 0 && IsWordChar(sql[index])) index--;
        var start = index + 1;
        var length = end - start + 1;
        return length == keyword.Length
            && sql.AsSpan(start, length).Equals(keyword, StringComparison.OrdinalIgnoreCase);
    }

    private static bool IsWordChar(char value)
        => char.IsLetterOrDigit(value) || value == '_';

    private static int SkipWhitespace(string sql, int from)
    {
        var index = from;
        while (index < sql.Length && char.IsWhiteSpace(sql[index])) index++;
        return index;
    }

    /// <summary>Index of the parenthesis matching the one at <paramref name="open"/>, or -1.</summary>
    private static int MatchingParen(string sql, int open)
    {
        var depth = 0;
        var index = open;
        while (index < sql.Length)
        {
            var c = sql[index];
            // Parentheses inside a literal or a bracketed identifier are text, not structure.
            if (c == '\'') { index = SkipQuoted(sql, index); continue; }
            if (c == '[') { index = SkipBracketed(sql, index); continue; }
            if (c == '(') depth++;
            else if (c == ')' && --depth == 0) return index;
            index++;
        }
        return -1;
    }

    /// <summary>True when the position lies inside parentheses, which marks a subquery rather than a projection.</summary>
    private static bool IsInsideSubquery(string sql, int position)
        => ParenDepthAt(sql, position) > 0;

    /// <summary>Unmatched opening-parenthesis count before <paramref name="position"/>.</summary>
    private static int ParenDepthAt(string sql, int position)
    {
        var depth = 0;
        var index = 0;
        while (index < position)
        {
            var c = sql[index];
            if (c == '\'') { index = SkipQuoted(sql, index); continue; }
            if (c == '[') { index = SkipBracketed(sql, index); continue; }
            if (c == '(') depth++;
            else if (c == ')') depth--;
            index++;
        }
        return depth;
    }

    /// <summary>Index just past the string literal opening at <paramref name="start"/>, honouring '' escapes.</summary>
    private static int SkipQuoted(string sql, int start)
    {
        var index = start + 1;
        while (index < sql.Length)
        {
            if (sql[index] != '\'') { index++; continue; }
            if (index + 1 < sql.Length && sql[index + 1] == '\'') { index += 2; continue; }
            return index + 1;
        }
        return sql.Length;
    }

    /// <summary>Index just past the bracketed identifier opening at <paramref name="start"/>.</summary>
    private static int SkipBracketed(string sql, int start)
    {
        var index = start + 1;
        while (index < sql.Length && sql[index] != ']') index++;
        return index < sql.Length ? index + 1 : sql.Length;
    }

    /// <summary>
    /// Identifiers that are reserved words in SQL Server *and* are used by this schema. Only these are
    /// bracketed: bracketing the full reserved keyword list would turn SELECT, WHERE and JOIN into
    /// identifiers and break every statement. <c>system_settings.key</c> is the one that bites today,
    /// <c>open</c> and <c>value</c> are used as aliases in the dashboard summaries. A new column taking
    /// a reserved name must be added here; the generator's own DDL already brackets everything, so only
    /// the hand-written application SQL needs this.
    /// </summary>
    private static readonly string[] ReservedIdentifiers = ["key", "level", "users", "open", "value"];

    /// <summary>
    /// Wraps the reserved identifiers above in brackets. Only whole words outside string literals and
    /// outside an existing bracket pair are touched, so a value like <c>'KEY'</c> or an
    /// already-bracketed <c>[key]</c> is left alone.
    /// </summary>
    private static string BracketReservedWords(string sql)
    {
        var reserved = new HashSet<string>(ReservedIdentifiers, StringComparer.OrdinalIgnoreCase);
        var result = new StringBuilder(sql.Length + 32);
        var inSingle = false;
        var inBracket = false;
        for (var i = 0; i < sql.Length; i++)
        {
            var c = sql[i];
            if (c == '\'')
            {
                if (inSingle && i + 1 < sql.Length && sql[i + 1] == '\'') { result.Append("''"); i++; continue; }
                inSingle = !inSingle;
                result.Append(c);
                continue;
            }
            if (!inSingle && c == '[') { inBracket = true; result.Append(c); continue; }
            if (!inSingle && c == ']') { inBracket = false; result.Append(c); continue; }
            if (inSingle || inBracket) { result.Append(c); continue; }

            if (char.IsLetter(c) || c == '_')
            {
                var start = i;
                while (i + 1 < sql.Length && (char.IsLetterOrDigit(sql[i + 1]) || sql[i + 1] == '_')) i++;
                var word = sql[start..(i + 1)];
                var before = start == 0 ? ' ' : sql[start - 1];
                // A qualified part such as v.key is bracketed too, so both sides of a comparison
                // referring to the same column agree.
                var wholeWord = !char.IsLetterOrDigit(before) && before != '_';
                // A reserved word directly followed by "(" is a function-like builtin rather than an
                // identifier: OPENJSON( and OPENROWSET( are SQL Server's own. Bracketing the first word
                // of those would turn a valid call into a syntax error, so they are left alone.
                var afterWord = SkipWhitespace(sql, i + 1);
                var functionLike = afterWord < sql.Length && sql[afterWord] == '(';
                result.Append(wholeWord && !functionLike && reserved.Contains(word) ? $"[{word}]" : word);
                continue;
            }
            result.Append(c);
        }
        return result.ToString();
    }

    // ------------------------------------------------------------------ INSERT OR IGNORE

    private static readonly Regex InsertOrIgnore = new(
        @"INSERT\s+OR\s+IGNORE\s+INTO\s+(?<table>[A-Za-z_][\w.]*)\s*\((?<cols>[^)]*)\)\s*(?<source>VALUES\s*\((?<vals>[^;]*)\)|SELECT\b(?<select>.*))",
        RegexOptions.IgnoreCase | RegexOptions.Singleline | RegexOptions.Compiled);

    private static string RewriteInsertOrIgnore(string sql, PrimaryKeyResolver primaryKey)
    {
        // The initializer seeds permissions in one multi-statement batch, so every occurrence has to
        // be rewritten. Rewriting only the first left the rest of the batch as raw INSERT OR IGNORE.
        var text = sql;
        var offset = 0;
        while (true)
        {
            var match = InsertOrIgnore.Match(text, offset);
            if (!match.Success) return text;
            var rewritten = RewriteSingle(text, match, primaryKey);
            if (rewritten is null) return text;
            // Resume immediately after the replacement so the next match is found in the remainder
            // rather than inside the text just inserted.
            var consumed = match.Index + (rewritten.Length - text.Length) + match.Length;
            if (consumed <= match.Index || consumed > rewritten.Length) return rewritten;
            offset = consumed;
            text = rewritten;
        }
    }

    /// <summary>
    /// Length of the rewritten statement produced for a match, so scanning resumes after it rather
    /// than re-matching inside the replacement it just inserted.
    /// </summary>


    private static string? RewriteSingle(string sql, Match match, PrimaryKeyResolver primaryKey)
    {

        var table = match.Groups["table"].Value;
        var columns = SplitTopLevel(match.Groups["cols"].Value);
        if (columns.Count == 0) return null;

        // Guard on every primary key column rather than the first one. role_permissions accounts for
        // 27 of these inserts and its key is (role_id, permission_id); guarding on role_id alone
        // would attempt the insert anyway and raise a duplicate key error instead of ignoring it.
        var keys = primaryKey(table)
            .Where(key => columns.Contains(key, StringComparer.OrdinalIgnoreCase))
            .ToList();
        if (keys.Count == 0) keys.Add(columns[0]);

        var head = sql[..match.Index];
        var tail = sql[(match.Index + match.Length)..];

        string guard;
        string insert;
        if (match.Groups["vals"].Success)
        {
            var values = SplitTopLevel(match.Groups["vals"].Value);
            var conditions = new List<string>();
            foreach (var key in keys)
            {
                var position = IndexOfIgnoreCase(columns, key);
                if (position >= 0 && position < values.Count) conditions.Add($"{key} = {values[position]}");
            }
            guard = $"IF NOT EXISTS (SELECT 1 FROM {table} WHERE {(conditions.Count > 0 ? string.Join(" AND ", conditions) : "1 = 0")})";
            insert = $"INSERT INTO {table} ({match.Groups["cols"].Value}) VALUES ({match.Groups["vals"].Value})";
        }
        else
        {
            // A SELECT cannot be referenced from the guard, so it is repeated inside EXISTS with each
            // projected expression aliased to its target column so the two sides line up.
            var body = match.Groups["select"].Value.TrimEnd().TrimEnd(';');
            var fromIndex = FindTopLevelKeyword(body, "FROM");
            if (fromIndex < 0) return null;
            var projectionItems = SplitTopLevel(body[..fromIndex]);
            if (projectionItems.Count != columns.Count) return null;
            var aliasedProjection = string.Join(", ", projectionItems.Select((item, index) =>
            {
                var column = columns[index];
                return item.Equals(column, StringComparison.OrdinalIgnoreCase)
                    ? item
                    : $"({item}) AS {column}";
            }));
            var remainder = body[fromIndex..];
            var conditions = string.Join(" AND ", keys.Select(key => $"{key} = s.{key}"));
            guard = $"IF NOT EXISTS (SELECT 1 FROM {table} WHERE EXISTS (SELECT 1 FROM (SELECT {aliasedProjection} {remainder}) AS s WHERE {conditions}))";
            insert = $"INSERT INTO {table} ({string.Join(", ", columns)}) SELECT {aliasedProjection} {remainder}";
        }

        // SQLite's "OR IGNORE" suppresses a uniqueness violation of *any* constraint, not only the
        // primary key. Guarding on the primary key alone covers only the keys this statement supplies,
        // so a table carrying a second UNIQUE constraint can still collide: compliance_reminders is
        // keyed by a freshly generated id but also UNIQUE (obligation_id, reminder_type, reminder_day),
        // so every guard passes and the insert then raises 2627. That surfaced as a 409 on the compliance
        // processing job. Wrapping the insert so that a duplicate-key error is swallowed reproduces the
        // original meaning, while any other error is rethrown rather than hidden.
        var guarded = $"{guard}\nBEGIN TRY\n{insert};\nEND TRY\nBEGIN CATCH IF ERROR_NUMBER() NOT IN (2601, 2627) THROW; END CATCH;";
        return $"{head}{guarded}{tail}";
    }

    // ------------------------------------------------------------------ ON CONFLICT DO UPDATE

    private static readonly Regex OnConflict = new(
        @"^(?<insert>INSERT\s+INTO\s+(?<table>[A-Za-z_][\w.]*)\s*\((?<cols>[^)]*)\)\s*VALUES\s*\((?<vals>[^)]*)\))\s*"
        + @"ON\s+CONFLICT\s*\((?<keys>[^)]*)\)\s*DO\s+UPDATE\s+SET\s+(?<sets>.+?);?\s*$",
        RegexOptions.IgnoreCase | RegexOptions.Singleline | RegexOptions.Compiled);

    private static string RewriteOnConflict(string sql)
    {
        var match = OnConflict.Match(sql.TrimEnd());
        if (!match.Success) return sql;

        var table = match.Groups["table"].Value;
        var columns = SplitTopLevel(match.Groups["cols"].Value);
        var values = SplitTopLevel(match.Groups["vals"].Value);
        var keys = SplitTopLevel(match.Groups["keys"].Value);
        if (columns.Count != values.Count) return sql;

        // The key is qualified with the target alias. Both sides of the join have the key column, so an
        // unqualified reference is ambiguous and SQL Server rejects it with "Ambiguous column name".
        var join = string.Join(" AND ", keys.Select(key => $"t.{key} = v.{key}"));
        var assignments = match.Groups["sets"].Value
            .Replace("excluded.", "v.", StringComparison.OrdinalIgnoreCase);

        // The original value list is emitted verbatim inside a single tuple. Splitting it and re-wrapping
        // each value produced "(VALUES (@p0), (@p1), (@p2)) AS v(a,b,c)", three one-column rows against a
        // three-column alias, which SQL Server rejects with "'v' has fewer columns than were specified
        // in the column list". The count check above is what validates the arity; the text is what is used.
        var source = $"(VALUES ({match.Groups["vals"].Value})) AS v({string.Join(", ", columns)})";
        return $"""
            UPDATE t SET {assignments} FROM {table} AS t INNER JOIN {source} ON {join};
            IF @@ROWCOUNT = 0
            {match.Groups["insert"].Value};
            """;
    }

    // ------------------------------------------------------------------ current timestamp

    /// <summary>
    /// Rewrites <c>CURRENT_TIMESTAMP</c> to <c>SYSUTCDATETIME()</c>.
    /// <para>
    /// Both are UTC now, so the meaning is unchanged. The type is not: T-SQL's
    /// <c>CURRENT_TIMESTAMP</c> is a <c>datetime</c>, and this schema keeps timestamps in text columns
    /// written as round-trip ISO 8601 with an offset, such as 2026-10-18T19:43:22.7905798+00:00. SQL
    /// Server converts a column to the higher-precedence side of a comparison, so comparing that text
    /// with a <c>datetime</c> attempts a conversion to <c>datetime</c>, and an offset-bearing string
    /// cannot become one. The failure is "Conversion failed when converting date and/or time from
    /// character string" on a statement that looks correct. <c>datetime2</c> accepts the same string, so
    /// returning <c>datetime2</c> makes the implicit conversion succeed.
    /// </para>
    /// </summary>
    private static string RewriteCurrentTimestamp(string sql)
    {
        if (!sql.Contains("CURRENT_TIMESTAMP", StringComparison.OrdinalIgnoreCase)) return sql;

        var result = new StringBuilder(sql.Length + 32);
        var scanned = 0;
        var index = 0;
        while (index < sql.Length)
        {
            if (sql[index] == '\'') { index = SkipQuoted(sql, index); continue; }
            if (sql[index] == '[') { index = SkipBracketed(sql, index); continue; }
            if (!IsWordChar(sql[index])) { index++; continue; }

            var start = index;
            while (index < sql.Length && IsWordChar(sql[index])) index++;
            result.Append(sql, scanned, start - scanned);
            scanned = index;
            if (sql[start..index].Equals("CURRENT_TIMESTAMP", StringComparison.OrdinalIgnoreCase))
                result.Append("SYSUTCDATETIME()");
            else
                result.Append(sql, start, index - start);
        }

        result.Append(sql, scanned, sql.Length - scanned);
        return result.ToString();
    }

    // ------------------------------------------------------------------ recursive common table expressions

    /// <summary>
    /// Replaces the set operator between the anchor and recursive members of a recursive CTE.
    /// <para>
    /// SQL Server accepts only <c>UNION ALL</c> there; a plain <c>UNION</c> is rejected outright with
    /// "does not contain a top-level UNION ALL operator". SQLite accepts both. Only the operator at the
    /// top level of the CTE body is touched, so a <c>UNION</c> inside a nested subquery or inside a
    /// different, non-recursive CTE keeps its meaning.
    /// </para>
    /// <para>
    /// This does change behaviour on a cyclic graph, and deliberately so. SQLite's <c>UNION</c>
    /// deduplicates and so stops walking a cycle; <c>UNION ALL</c> does not, and SQL Server's
    /// recursion limit (100 by default) ends the walk by raising an error instead. Silently keeping
    /// <c>UNION</c> is not an option because the statement does not parse, and substituting a
    /// deduplicating rewrite in T-SQL is not possible either. A tree that the application maintains
    /// acyclic is unaffected.
    /// </para>
    /// </summary>
    private static string NormalizeRecursiveUnions(string sql)
    {
        if (!sql.Contains("WITH", StringComparison.OrdinalIgnoreCase)) return sql;

        var result = new StringBuilder(sql.Length + 32);
        var scanned = 0;
        var index = 0;
        while (index < sql.Length)
        {
            if (sql[index] == '\'') { index = SkipQuoted(sql, index); continue; }
            if (sql[index] == '[') { index = SkipBracketed(sql, index); continue; }
            if (!IsWordChar(sql[index])) { index++; continue; }

            var start = index;
            while (index < sql.Length && IsWordChar(sql[index])) index++;
            if (!sql[start..index].Equals("WITH", StringComparison.OrdinalIgnoreCase))
            {
                result.Append(sql, scanned, index - scanned);
                scanned = index;
                continue;
            }

            var cursor = SkipWhitespace(sql, index);
            if (!MatchesKeywordAt(sql, cursor, "RECURSIVE"))
            {
                result.Append(sql, scanned, index - scanned);
                scanned = index;
                continue;
            }
            cursor = SkipWhitespace(sql, cursor + "RECURSIVE".Length);

            var bodyStart = TryFindRecursiveBody(sql, cursor, out var bodyEnd);
            if (bodyStart < 0)
            {
                result.Append(sql, scanned, index - scanned);
                scanned = index;
                continue;
            }

            var body = TopLevelUnionToUnionAll(sql[bodyStart..bodyEnd]);
            result.Append(sql, scanned, bodyStart - scanned).Append(body);
            scanned = bodyEnd;
            index = bodyEnd;
        }

        result.Append(sql, scanned, sql.Length - scanned);
        return result.ToString();
    }

    /// <summary>Finds the parenthesis of the CTE body for a name starting at <paramref name="from"/>, or -1.</summary>
    private static int TryFindRecursiveBody(string sql, int from, out int bodyEnd)
    {
        bodyEnd = -1;
        while (from < sql.Length && IsWordChar(sql[from])) from++;
        var columnsOpen = SkipWhitespace(sql, from);
        if (columnsOpen >= sql.Length || sql[columnsOpen] != '(') return -1;
        var columnsClose = MatchingParen(sql, columnsOpen);
        if (columnsClose < 0) return -1;
        var afterColumns = SkipWhitespace(sql, columnsClose + 1);
        if (!MatchesKeywordAt(sql, afterColumns, "AS")) return -1;
        var bodyOpen = SkipWhitespace(sql, afterColumns + "AS".Length);
        if (bodyOpen >= sql.Length || sql[bodyOpen] != '(') return -1;
        var bodyClose = MatchingParen(sql, bodyOpen);
        if (bodyClose < 0) return -1;
        bodyEnd = bodyClose + 1;
        return bodyOpen + 1;
    }

    /// <summary>Replaces a top-level UNION that is not already UNION ALL with UNION ALL.</summary>
    private static string TopLevelUnionToUnionAll(string body)
    {
        if (!body.Contains("UNION", StringComparison.OrdinalIgnoreCase)) return body;

        var result = new StringBuilder(body.Length + 16);
        var depth = 0;
        var index = 0;
        while (index < body.Length)
        {
            if (body[index] == '\'') { var end = SkipQuoted(body, index); result.Append(body, index, end - index); index = end; continue; }
            if (body[index] == '[') { var end = SkipBracketed(body, index); result.Append(body, index, end - index); index = end; continue; }
            if (body[index] == '(') { depth++; result.Append(body[index]); index++; continue; }
            if (body[index] == ')') { depth--; result.Append(body[index]); index++; continue; }

            if (depth == 0 && MatchesKeywordAt(body, index, "UNION"))
            {
                // The whitespace before an existing ALL has to be stepped over first: testing for "ALL"
                // in the position straight after "UNION" reads " AL" and misses it, which turned an
                // existing "UNION ALL" into "UNION ALL ALL".
                var afterUnion = index + "UNION".Length;
                while (afterUnion < body.Length && char.IsWhiteSpace(body[afterUnion])) afterUnion++;
                var alreadyAll = body.AsSpan(afterUnion).StartsWith("ALL".AsSpan(), StringComparison.OrdinalIgnoreCase)
                    && (afterUnion + 3 >= body.Length || !IsWordChar(body[afterUnion + 3]));
                if (alreadyAll)
                {
                    result.Append("UNION");
                    index += "UNION".Length;
                    continue;
                }
                result.Append("UNION ALL");
                index += "UNION".Length;
                continue;
            }

            result.Append(body[index]);
            index++;
        }
        return result.ToString();
    }

    // ------------------------------------------------------------------ inline common table expressions

    /// <summary>
    /// Hoists a common table expression that SQLite allows to be written inline, as
    /// <c>WHERE x IN (WITH RECURSIVE t(c) AS (...) SELECT c FROM t)</c>, to the front of the statement.
    /// <para>
    /// SQL Server has no form for this. A <c>WITH</c> clause may only start a statement or a
    /// statement block, never sit inside parentheses, so the inline form is a syntax error there
    /// ("Incorrect syntax near the keyword 'WITH'"). Moving the definition to the front and leaving
    /// the subquery to read the name is exactly equivalent, and works on both engines.
    /// </para>
    /// <para>
    /// Fourteen call sites in the application use this one shape for the jurisdiction subtree walk, so
    /// the translator resolves it rather than fourteen endpoints being rewritten by hand.
    /// </para>
    /// </summary>
    private static string HoistInlineCommonTableExpressions(string sql)
    {
        if (!sql.Contains("IN (WITH", StringComparison.OrdinalIgnoreCase)) return sql;

        var hoisted = new List<string>();
        var definitions = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        var result = new StringBuilder(sql.Length + 128);
        var scanned = 0;
        var index = 0;

        while (index < sql.Length)
        {
            if (sql[index] == '\'') { index = SkipQuoted(sql, index); continue; }
            if (sql[index] == '[') { index = SkipBracketed(sql, index); continue; }
            if (!IsWordChar(sql[index])) { index++; continue; }

            var start = index;
            while (index < sql.Length && IsWordChar(sql[index])) index++;
            if (!sql[start..index].Equals("in", StringComparison.OrdinalIgnoreCase))
            {
                result.Append(sql, scanned, index - scanned);
                scanned = index;
                continue;
            }

            var open = SkipWhitespace(sql, index);
            if (open >= sql.Length || sql[open] != '(')
            {
                result.Append(sql, scanned, index - scanned);
                scanned = index;
                continue;
            }

            var parsed = TryReadInlineCommonTableExpression(sql, open, hoisted, definitions, out var end, out var consumedTo);
            if (parsed is null)
            {
                result.Append(sql, scanned, index - scanned);
                scanned = index;
                continue;
            }

            result.Append(sql, scanned, start - scanned).Append(parsed);
            scanned = consumedTo;
            index = consumedTo;
            _ = end;
        }

        result.Append(sql, scanned, sql.Length - scanned);
        var rewritten = result.ToString();
        if (hoisted.Count == 0) return rewritten;

        // Leading semicolon: SQL Server requires the statement before a CTE to be terminated, and an
        // empty statement costs nothing on either engine.
        return ";WITH " + string.Join(", ", hoisted) + " " + rewritten.TrimStart();
    }

    /// <summary>
    /// Parses <c>IN (WITH RECURSIVE name(cols) AS (body) tail)</c> starting at the opening parenthesis,
    /// returning the replacement <c>IN (tail)</c> text and recording the hoisted definition.
    /// <para>
    /// A statement may use the same CTE name more than once with genuinely different definitions. That
    /// happens whenever a caller supplies a jurisdiction filter on top of the caller's own scope: both
    /// walk the subtree, but from a different starting parameter, so they are two different walks. One
    /// hoisted name cannot serve both, so the later one is renamed and its own references follow it.
    /// </para>
    /// </summary>
    private static string? TryReadInlineCommonTableExpression(
        string sql, int open, List<string> hoisted, Dictionary<string, string> definitions, out int end, out int consumedTo)
    {
        end = open;
        consumedTo = open;
        var inClose = MatchingParen(sql, open);
        if (inClose < 0) return null;

        var cursor = SkipWhitespace(sql, open + 1);
        if (!MatchesKeywordAt(sql, cursor, "WITH")) return null;
        cursor = SkipWhitespace(sql, cursor + "WITH".Length);
        if (MatchesKeywordAt(sql, cursor, "RECURSIVE")) cursor = SkipWhitespace(sql, cursor + "RECURSIVE".Length);

        var nameStart = cursor;
        while (cursor < sql.Length && IsWordChar(sql[cursor])) cursor++;
        var name = sql[nameStart..cursor];
        if (name.Length == 0) return null;

        var columnsOpen = SkipWhitespace(sql, cursor);
        if (columnsOpen >= sql.Length || sql[columnsOpen] != '(') return null;
        var columnsClose = MatchingParen(sql, columnsOpen);
        if (columnsClose < 0) return null;
        var columns = sql[columnsOpen..(columnsClose + 1)];

        var afterColumns = SkipWhitespace(sql, columnsClose + 1);
        if (!MatchesKeywordAt(sql, afterColumns, "AS")) return null;
        var bodyOpen = SkipWhitespace(sql, afterColumns + "AS".Length);
        if (bodyOpen >= sql.Length || sql[bodyOpen] != '(') return null;
        var bodyClose = MatchingParen(sql, bodyOpen);
        if (bodyClose < 0) return null;
        var body = sql[bodyOpen..(bodyClose + 1)];

        var tail = sql[(bodyClose + 1)..inClose].Trim();
        if (tail.Length == 0) return null;

        var definition = $"{name}{columns} AS {body}";
        var effective = name;
        if (definitions.TryGetValue(name, out var existing))
        {
            if (string.Equals(existing, definition, StringComparison.OrdinalIgnoreCase))
            {
                // The same definition twice: one hoisted CTE, read twice.
                end = inClose;
                consumedTo = inClose + 1;
                return $"IN ({tail})";
            }

            // A genuinely different walk under the same name. Give it its own name so both can be
            // hoisted, and carry the rename through its body and its own subquery so the recursive
            // step still points at itself and the subquery reads the right walk.
            var suffix = 2;
            while (definitions.ContainsKey($"{name}_{suffix}")) suffix++;
            effective = $"{name}_{suffix}";
            body = ReplaceWholeWord(body, name, effective);
            tail = ReplaceWholeWord(tail, name, effective);
            definition = $"{effective}{columns} AS {body}";
        }

        definitions[effective] = definition;
        hoisted.Add(definition);

        end = inClose;
        consumedTo = inClose + 1;
        return $"IN ({tail})";
    }

    /// <summary>
    /// Replaces whole-word occurrences of <paramref name="word"/> outside string literals and bracketed
    /// identifiers, so a column that merely shares the prefix is left alone.
    /// </summary>
    private static string ReplaceWholeWord(string text, string word, string replacement)
    {
        var result = new StringBuilder(text.Length + 32);
        var index = 0;
        while (index < text.Length)
        {
            if (text[index] == '\'') { var end = SkipQuoted(text, index); result.Append(text, index, end - index); index = end; continue; }
            if (text[index] == '[') { var end = SkipBracketed(text, index); result.Append(text, index, end - index); index = end; continue; }
            if (index + word.Length <= text.Length
                && text.AsSpan(index, word.Length).Equals(word, StringComparison.OrdinalIgnoreCase)
                && (index == 0 || !IsWordChar(text[index - 1]))
                && (index + word.Length >= text.Length || !IsWordChar(text[index + word.Length])))
            {
                result.Append(replacement);
                index += word.Length;
                continue;
            }
            result.Append(text[index]);
            index++;
        }
        return result.ToString();
    }

    private static bool MatchesKeywordAt(string sql, int position, string keyword)
    {
        if (position + keyword.Length > sql.Length) return false;
        if (!sql.AsSpan(position, keyword.Length).Equals(keyword, StringComparison.OrdinalIgnoreCase)) return false;
        var after = position + keyword.Length;
        return after >= sql.Length || !IsWordChar(sql[after]);
    }

    // ------------------------------------------------------------------ group_concat

    /// <summary>
    /// Rewrites SQLite's <c>GROUP_CONCAT</c> into SQL Server's <c>STRING_AGG</c>.
    /// <para>
    /// Two things have to be right, and a plain rename gets neither. SQL Server's
    /// <c>STRING_AGG</c> requires a separator argument, so a one-argument form is a syntax error
    /// ("requires 2 argument(s)"). And <c>STRING_AGG</c> returns at most 4000 characters unless the
    /// expression is cast, whereas <c>GROUP_CONCAT</c> has no such limit, so the value is cast to
    /// <c>nvarchar(max)</c> to preserve the behaviour rather than silently truncating.
    /// </para>
    /// <para>
    /// <c>GROUP_CONCAT(DISTINCT x)</c> has no direct equivalent: <c>STRING_AGG</c> rejects DISTINCT
    /// inside it. That form is left visible so it fails loudly instead of quietly concatenating
    /// duplicates.
    /// </para>
    /// </summary>
    private static string RewriteGroupConcat(string sql)
    {
        if (!sql.Contains("GROUP_CONCAT", StringComparison.OrdinalIgnoreCase)) return sql;

        var result = new StringBuilder(sql.Length + 48);
        var scanned = 0;
        var index = 0;
        while (index < sql.Length)
        {
            if (sql[index] == '\'') { index = SkipQuoted(sql, index); continue; }
            if (sql[index] == '[') { index = SkipBracketed(sql, index); continue; }
            if (!IsWordChar(sql[index])) { index++; continue; }

            var start = index;
            while (index < sql.Length && IsWordChar(sql[index])) index++;
            var after = SkipWhitespace(sql, index);
            if (!sql[start..index].Equals("GROUP_CONCAT", StringComparison.OrdinalIgnoreCase) || after >= sql.Length || sql[after] != '(')
            {
                result.Append(sql, scanned, index - scanned);
                scanned = index;
                continue;
            }

            var close = MatchingParen(sql, after);
            if (close < 0)
            {
                result.Append(sql, scanned, index - scanned);
                scanned = index;
                continue;
            }

            var rewritten = TryRewriteGroupConcat(SplitTopLevel(sql[(after + 1)..close]));
            if (rewritten is null)
            {
                result.Append(sql, scanned, close + 1 - scanned);
                scanned = close + 1;
                index = close + 1;
                continue;
            }

            result.Append(sql, scanned, start - scanned).Append(rewritten);
            scanned = close + 1;
            index = close + 1;
        }

        result.Append(sql, scanned, sql.Length - scanned);
        return result.ToString();
    }

    private static string? TryRewriteGroupConcat(List<string> arguments)
    {
        if (arguments.Count is not (1 or 2)) return null;
        var value = arguments[0].Trim();
        if (value.StartsWith("DISTINCT", StringComparison.OrdinalIgnoreCase)) return null;

        var separator = arguments.Count == 2 ? arguments[1].Trim() : "','";
        return $"STRING_AGG(CAST({value} AS nvarchar(max)), {separator})";
    }

    // ------------------------------------------------------------------ date and time functions

    private static string RewriteDateFunctions(string text)
    {
        // The 'now' forms first. Their modifiers are always single quoted literals, so a pattern that
        // requires quotes and excludes parentheses is safe here, and handling them first means the
        // scanner below never has to interpret a modifier.
        text = Regex.Replace(
            text,
            @"\bjulianday\s*\(\s*'now'\s*(?:,\s*'(?<mod>[^']*)'\s*)?\)",
            match => SqlDate(match.Groups["mod"].Success ? match.Groups["mod"].Value : null, "datetime2"),
            RegexOptions.IgnoreCase);

        text = Regex.Replace(
            text,
            @"\b(?<kind>date|datetime)\s*\(\s*'now'\s*(?:,\s*'(?<mod>[^']*)'\s*)*\)",
            match => SqlDate(string.Join(",", Regex.Matches(match.Value, "'([^']*)'").Select(m => m.Groups[1].Value).Skip(1)),
                match.Groups["kind"].Value.Equals("datetime", StringComparison.OrdinalIgnoreCase) ? "datetime2" : "date"),
            RegexOptions.IgnoreCase);

        // Everything else, by scanner rather than by pattern. A pattern cannot tell the closing
        // parenthesis of a call from one nested inside its argument list, which produced two distinct
        // failures here: strftime('%Y-%m',COALESCE(a,b)) was cut at COALESCE's own parenthesis and had
        // "AS datetime2" spliced into the middle of it, and date(COALESCE(a,b)) was not matched at all
        // and reached SQL Server as a call to a function that does not exist.
        text = RewriteDateCalls(text);

        // Last, so that it sees the resolved forms of every operand. A difference of two dates cannot be
        // left as a subtraction of the casts above: SQL Server rejects that outright with "Operand data
        // type datetime2 is invalid for subtract operator", because only datetime and date subtract.
        // DATEDIFF_BIG over seconds, scaled to days, is the equivalent that keeps the fractional result
        // SQLite produces, so a comparison such as "<= 3" still means three days.
        text = RewriteDateTimeDifferences(text);

        return text;
    }

    /// <summary>
    /// Rewrites <c>CAST(a AS datetime2) - CAST(b AS datetime2)</c>, which is what a
    /// <c>julianday(a) - julianday(b)</c> has already become, into a <c>DATEDIFF_BIG</c>.
    /// <para>
    /// Only casts to <c>datetime2</c> are paired, and only when the '-' immediately follows the first
    /// one. Anything else is left alone: a subtraction between unrelated columns is the author's, and
    /// guessing at it would change arithmetic the translator has no business changing.
    /// </para>
    /// </summary>
    private static string RewriteDateTimeDifferences(string text)
    {
        if (!text.Contains("datetime2", StringComparison.OrdinalIgnoreCase)) return text;

        var result = new StringBuilder(text.Length + 64);
        var scanned = 0;
        var index = 0;
        while (index < text.Length)
        {
            if (text[index] == '\'') { index = SkipQuoted(text, index); continue; }
            if (text[index] == '[') { index = SkipBracketed(text, index); continue; }
            if (!IsWordChar(text[index])) { index++; continue; }

            var start = index;
            while (index < text.Length && IsWordChar(text[index])) index++;
            var after = SkipWhitespace(text, index);
            if (!text[start..index].Equals("cast", StringComparison.OrdinalIgnoreCase) || after >= text.Length || text[after] != '(')
            {
                result.Append(text, scanned, index - scanned);
                scanned = index;
                continue;
            }

            var close = MatchingParen(text, after);
            if (close < 0)
            {
                result.Append(text, scanned, index - scanned);
                scanned = index;
                continue;
            }

            var pair = TryReadDateTimePair(text, after, close, out var end);
            if (pair is null)
            {
                result.Append(text, scanned, index - scanned);
                scanned = index;
                continue;
            }

            result.Append(text, scanned, start - scanned).Append(pair);
            scanned = end;
            index = end;
        }

        result.Append(text, scanned, text.Length - scanned);
        return result.ToString();
    }

    private static string? TryReadDateTimePair(string text, int open, int close, out int end)
    {
        end = open;
        if (!TryReadDateTimeCast(text, open, close, out var left)) return null;

        var minus = SkipWhitespace(text, close + 1);
        if (minus >= text.Length || text[minus] != '-') return null;

        var second = SkipWhitespace(text, minus + 1);
        if (second + 4 > text.Length || !text.AsSpan(second, 4).Equals("cast", StringComparison.OrdinalIgnoreCase)) return null;
        var secondOpen = SkipWhitespace(text, second + 4);
        if (secondOpen >= text.Length || text[secondOpen] != '(') return null;
        var secondClose = MatchingParen(text, secondOpen);
        if (secondClose < 0) return null;
        if (!TryReadDateTimeCast(text, secondOpen, secondClose, out var right)) return null;

        end = secondClose + 1;
        // Parenthesised because callers embed the difference in a comparison, and the scaling has to
        // apply to the whole difference rather than to the first operand.
        return $"(DATEDIFF_BIG(SECOND, {right}, {left}) / 86400.0)";
    }

    /// <summary>Returns the expression inside a <c>CAST(expr AS datetime2)</c>, or false for any other cast.</summary>
    private static bool TryReadDateTimeCast(string text, int open, int close, out string expression)
    {
        expression = string.Empty;
        var inner = text[(open + 1)..close];
        var suffix = " AS datetime2";
        if (inner.Length <= suffix.Length) return false;
        if (!inner.EndsWith(suffix, StringComparison.OrdinalIgnoreCase)) return false;
        expression = inner[..^suffix.Length].Trim();
        return expression.Length > 0;
    }

    // ------------------------------------------------------------------ substr

    /// <summary>
    /// SQLite's <c>substr(x, start, length)</c> has no SQL Server equivalent by that name. Both count
    /// from one, so the three-argument form maps directly onto <c>SUBSTRING</c>, and the common
    /// "first n characters" form maps onto <c>LEFT</c>.
    /// <para>
    /// Only the shape that is actually equivalent is rewritten. SQLite also accepts a two-argument
    /// <c>substr(x, start)</c> and a negative <c>start</c> that counts back from the end of the
    /// string; SQL Server has neither, and guessing would return silently wrong text. Those forms are
    /// deliberately left in place so they fail loudly rather than truncate the wrong way.
    /// </para>
    /// </summary>
    private static string RewriteSubstring(string sql)
    {
        var result = new StringBuilder(sql.Length + 32);
        var scanned = 0;
        var index = 0;
        while (index < sql.Length)
        {
            if (sql[index] == '\'') { index = SkipQuoted(sql, index); continue; }
            if (sql[index] == '[') { index = SkipBracketed(sql, index); continue; }
            if (!IsWordChar(sql[index]))
            {
                index++;
                continue;
            }

            var start = index;
            while (index < sql.Length && IsWordChar(sql[index])) index++;
            var word = sql[start..index];
            var after = SkipWhitespace(sql, index);
            // Only SQLite's own spelling is rewritten. SQL Server's SUBSTRING is already correct and
            // is left exactly as written rather than round-tripped through this path.
            if (!word.Equals("substr", StringComparison.OrdinalIgnoreCase) || after >= sql.Length || sql[after] != '(')
            {
                // Not a call: emit the word verbatim and carry on from just after it.
                result.Append(sql, scanned, index - scanned);
                scanned = index;
                continue;
            }

            var close = MatchingParen(sql, after);
            if (close < 0)
            {
                result.Append(sql, scanned, index - scanned);
                scanned = index;
                continue;
            }

            var arguments = SplitTopLevel(sql[(after + 1)..close]);
            var rewritten = TryRewriteSubstring(arguments);
            if (rewritten is null)
            {
                // An unrecognised shape stays visible so the failing statement can be read and fixed,
                // rather than being rewritten into something plausible and wrong.
                result.Append(sql, scanned, close + 1 - scanned);
                scanned = close + 1;
                index = close + 1;
                continue;
            }

            result.Append(sql, scanned, start - scanned).Append(rewritten);
            scanned = close + 1;
            index = close + 1;
        }

        result.Append(sql, scanned, sql.Length - scanned);
        return result.ToString();
    }

    /// <summary>Returns the T-SQL equivalent of a three-argument substr, or null when it has none.</summary>
    private static string? TryRewriteSubstring(List<string> arguments)
    {
        if (arguments.Count != 3) return null;
        var start = arguments[1].Trim();
        // A negative or non-literal start is the SQLite "count back from the end" form, or an
        // expression whose value is unknown here. Neither can be mapped without guessing.
        if (!Regex.IsMatch(start, @"^(?:\d+|@p\d+|\?)$")) return null;
        if (start.StartsWith('-')) return null;

        var value = arguments[0];
        var length = arguments[2];
        // LEFT is exact only for a literal leading window. A parameterised start is unknown here, so
        // it keeps the general form rather than being assumed to be one.
        return start == "1" && Regex.IsMatch(length, @"^\d+$")
            ? $"LEFT({value}, {length})"
            : $"SUBSTRING({value}, {start}, {length})";
    }

    // ------------------------------------------------------------------ date and format calls

    /// <summary>
    /// Rewrites the SQLite date and format functions by scanning the real parenthesis of each call
    /// rather than by pattern.
    /// <para>
    /// A pattern cannot distinguish a call's closing parenthesis from one nested inside its arguments,
    /// and that ambiguity produced two separate defects: <c>strftime('%Y-%m',COALESCE(a,b))</c> was cut
    /// at COALESCE's own parenthesis and had <c>AS datetime2</c> spliced into the middle of it, and
    /// <c>date(COALESCE(a,b))</c> did not match at all and reached SQL Server as a call to a function
    /// that does not exist there.
    /// </para>
    /// <para>
    /// <c>date</c>, <c>datetime</c> and <c>julianday</c> of one argument become a cast; <c>strftime</c>
    /// of a literal format and one argument becomes FORMAT. Anything else, including a <c>'now'</c>
    /// modifier the earlier rules declined, is left visible so it fails loudly rather than being guessed.
    /// </para>
    /// </summary>
    private static string RewriteDateCalls(string text)
    {
        var result = new StringBuilder(text.Length + 64);
        var scanned = 0;
        var index = 0;
        while (index < text.Length)
        {
            if (text[index] == '\'') { index = SkipQuoted(text, index); continue; }
            if (text[index] == '[') { index = SkipBracketed(text, index); continue; }
            if (!IsWordChar(text[index])) { index++; continue; }

            var start = index;
            while (index < text.Length && IsWordChar(text[index])) index++;
            var after = SkipWhitespace(text, index);
            if (after >= text.Length || text[after] != '(' || !IsDateFunction(text[start..index]))
            {
                result.Append(text, scanned, index - scanned);
                scanned = index;
                continue;
            }

            var close = MatchingParen(text, after);
            if (close < 0)
            {
                result.Append(text, scanned, index - scanned);
                scanned = index;
                continue;
            }

            var function = text[start..index];
            var arguments = SplitTopLevel(text[(after + 1)..close]);
            var rewritten = function.Equals("strftime", StringComparison.OrdinalIgnoreCase)
                ? TryRewriteStrftime(arguments)
                : TryRewriteDateCall(function, arguments);

            if (rewritten is null)
            {
                result.Append(text, scanned, close + 1 - scanned);
                scanned = close + 1;
                index = close + 1;
                continue;
            }

            result.Append(text, scanned, start - scanned).Append(rewritten);
            scanned = close + 1;
            index = close + 1;
        }

        result.Append(text, scanned, text.Length - scanned);
        return result.ToString();
    }

    private static bool IsDateFunction(string word)
        => word.Equals("julianday", StringComparison.OrdinalIgnoreCase)
            || word.Equals("date", StringComparison.OrdinalIgnoreCase)
            || word.Equals("datetime", StringComparison.OrdinalIgnoreCase)
            || word.Equals("strftime", StringComparison.OrdinalIgnoreCase);

    /// <summary>A single-argument date call becomes a cast; a modifier form is refused.</summary>
    private static string? TryRewriteDateCall(string function, List<string> arguments)
    {
        var type = function.Equals("date", StringComparison.OrdinalIgnoreCase) ? "date" : "datetime2";
        if (arguments.Count != 1) return null;
        var argument = arguments[0].Trim();
        // 'now' means a date with modifiers, which the earlier rules own. Reaching one here means they
        // declined it, and casting its argument list would be meaningless.
        if (argument.StartsWith("'now'", StringComparison.OrdinalIgnoreCase)) return null;
        if (argument.Length == 0) return null;
        return $"CAST({argument} AS {type})";
    }

    private static string? TryRewriteStrftime(List<string> arguments)
    {
        if (arguments.Count != 2) return null;
        var format = Regex.Match(arguments[0].Trim(), @"^'(?<fmt>[^']*)'$", RegexOptions.IgnoreCase);
        if (!format.Success) return null;
        var expression = arguments[1].Trim();
        if (expression.Length == 0) return null;
        return SqlFormat(format.Groups["fmt"].Value, expression);
    }

    // ------------------------------------------------------------------ dynamic date modifiers

    /// <summary>
    /// <summary>
    /// Handles <c>julianday('now', '&lt;sign&gt;' || n || ' &lt;unit&gt;')</c>, where the offset is
    /// assembled from an expression rather than written as one literal.
    /// <para>
    /// This runs before the concatenation rewrite, because once <c>||</c> has become <c>+</c> the
    /// statement no longer has the shape this recognises, and it runs before the general
    /// <c>julianday</c> handling, which only matches a literal modifier and would otherwise leave the
    /// call untranslated and fail at the server. The result is the exact T-SQL equivalent:
    /// <c>DATEADD(unit, n, SYSUTCDATETIME())</c>.
    /// </para>
    /// </summary>
    private static string RewriteDynamicJulianday(string sql)
    {
        if (!sql.Contains("julianday", StringComparison.OrdinalIgnoreCase)) return sql;

        var result = new StringBuilder(sql.Length + 48);
        var scanned = 0;
        var index = 0;
        while (index < sql.Length)
        {
            if (sql[index] == '\'') { index = SkipQuoted(sql, index); continue; }
            if (sql[index] == '[') { index = SkipBracketed(sql, index); continue; }
            if (!IsWordChar(sql[index])) { index++; continue; }

            var start = index;
            while (index < sql.Length && IsWordChar(sql[index])) index++;
            var after = SkipWhitespace(sql, index);
            if (!sql[start..index].Equals("julianday", StringComparison.OrdinalIgnoreCase) || after >= sql.Length || sql[after] != '(')
            {
                result.Append(sql, scanned, index - scanned);
                scanned = index;
                continue;
            }

            var close = MatchingParen(sql, after);
            if (close < 0)
            {
                result.Append(sql, scanned, index - scanned);
                scanned = index;
                continue;
            }

            var rewritten = TryRewriteDynamicJulianday(SplitTopLevel(sql[(after + 1)..close]));
            if (rewritten is null)
            {
                result.Append(sql, scanned, close + 1 - scanned);
                scanned = close + 1;
                index = close + 1;
                continue;
            }

            result.Append(sql, scanned, start - scanned).Append(rewritten);
            scanned = close + 1;
            index = close + 1;
        }

        result.Append(sql, scanned, sql.Length - scanned);
        return result.ToString();
    }

    /// <summary>Returns the DATEADD equivalent of a concatenated julianday offset, or null if unrecognised.</summary>
    private static string? TryRewriteDynamicJulianday(List<string> arguments)
    {
        if (arguments.Count != 2) return null;
        if (arguments[0].Trim() != "'now'") return null;

        var parts = SplitConcatenation(arguments[1]);
        if (parts.Count != 3) return null;
        var sign = parts[0].Trim();
        var amount = parts[1].Trim();
        var unitLiteral = Regex.Match(parts[2].Trim(), @"^'\s*(?<unit>\w+)\s*'$", RegexOptions.IgnoreCase);
        if (!unitLiteral.Success || amount.Length == 0) return null;
        if (sign is not ("'+'" or "'-'")) return null;

        var unit = unitLiteral.Groups["unit"].Value.ToLowerInvariant() switch
        {
            "second" or "seconds" => "SECOND",
            "minute" or "minutes" => "MINUTE",
            "hour" or "hours" => "HOUR",
            "day" or "days" => "DAY",
            "week" or "weeks" => "WEEK",
            "month" or "months" => "MONTH",
            "year" or "years" => "YEAR",
            _ => null
        };
        // An unrecognised unit is refused rather than assumed, because DATEADD would reject it too and
        // guessing one that happens to parse would change the window being counted.
        if (unit is null) return null;

        return sign == "'+'"
            ? $"DATEADD({unit}, {amount}, SYSUTCDATETIME())"
            : $"DATEADD({unit}, -({amount}), SYSUTCDATETIME())";
    }

    /// <summary>
    /// Splits a SQLite <c>||</c> concatenation into its operands. Pairs inside parentheses belong to
    /// the operands, not to the chain, so the depth has to be tracked; a '||' inside a literal is text.
    /// </summary>
    private static List<string> SplitConcatenation(string text)
    {
        var parts = new List<string>();
        var start = 0;
        var depth = 0;
        for (var i = 0; i < text.Length; i++)
        {
            if (text[i] == '\'') { i = SkipQuoted(text, i) - 1; continue; }
            if (text[i] == '[') { i = SkipBracketed(text, i) - 1; continue; }
            if (text[i] == '(') depth++;
            else if (text[i] == ')') depth--;
            else if (depth == 0 && i + 1 < text.Length && text[i] == '|' && text[i + 1] == '|')
            {
                if (!string.IsNullOrWhiteSpace(text[start..i])) parts.Add(text[start..i].Trim());
                i++;
                start = i + 1;
            }
        }
        if (!string.IsNullOrWhiteSpace(text[start..])) parts.Add(text[start..].Trim());
        return parts;
    }

    // ------------------------------------------------------------------ concatenation

    /// <summary>
    /// SQLite writes string concatenation as <c>||</c>. T-SQL has no <c>||</c> operator at all, so
    /// every occurrence in the application's SQLite-authored SQL is concatenation and becomes
    /// <c>+</c>.
    /// <para>
    /// This is a token substitution rather than a rebuild into <c>CONCAT</c>, so chained expressions
    /// such as <c>'+' || COALESCE(x,3) || ' days'</c> need no chain handling: they simply read
    /// <c>'+' + COALESCE(x,3) + ' days'</c>. <c>+</c> also matches SQLite on null, where
    /// <c>CONCAT</c> would not; SQLite yields null and <c>+</c> yields null, while
    /// <c>CONCAT</c> would silently substitute an empty string.
    /// </para>
    /// </summary>
    private static string RewriteConcatenation(string sql)
    {
        if (!sql.Contains("||", StringComparison.Ordinal)) return sql;

        var result = new StringBuilder(sql.Length + 16);
        var scanned = 0;
        var index = 0;
        while (index < sql.Length)
        {
            // A doubled pipe inside a literal or a bracketed identifier is text, not an operator.
            if (sql[index] == '\'') { index = SkipQuoted(sql, index); continue; }
            if (sql[index] == '[') { index = SkipBracketed(sql, index); continue; }
            if (index + 1 < sql.Length && sql[index] == '|' && sql[index + 1] == '|')
            {
                result.Append(sql, scanned, index - scanned).Append("+");
                scanned = index + 2;
                index += 2;
                continue;
            }
            index++;
        }
        result.Append(sql, scanned, sql.Length - scanned);
        return result.ToString();
    }

    private static string SqlFormat(string sqliteFormat, string expression)
    {
        var mapped = sqliteFormat
            .Replace("%Y", "yyyy").Replace("%m", "MM").Replace("%d", "dd")
            .Replace("%H", "HH").Replace("%M", "mm").Replace("%S", "ss");
        return $"FORMAT(CAST({expression} AS datetime2), '{mapped}')";
    }

    /// <summary>Turns SQLite's modifier arguments ("start of month", "-11 months") into a SQL Server expression.</summary>
    private static string SqlDate(string? modifiers, string type)
    {
        if (string.IsNullOrWhiteSpace(modifiers)) return $"CAST(SYSUTCDATETIME() AS {type})";
        var expression = "SYSUTCDATETIME()";
        foreach (var part in modifiers.Split(',', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries))
        {
            if (part.StartsWith("start of", StringComparison.OrdinalIgnoreCase))
            {
                if (part.Contains("month", StringComparison.OrdinalIgnoreCase))
                    expression = "DATEFROMPARTS(YEAR(SYSUTCDATETIME()), MONTH(SYSUTCDATETIME()), 1)";
                continue;
            }
            var modifier = Regex.Match(part, @"^(?<sign>[+-])(?<amount>\d+)\s+(?<unit>\w+)$");
            if (!modifier.Success) continue;
            // SQLite modifiers are plural in every call site ("-5 minutes", "-2 days"), so both
            // forms are accepted. Matching only the singular silently dropped every offset.
            var unit = modifier.Groups["unit"].Value.ToLowerInvariant() switch
            {
                "second" or "seconds" => "SECOND",
                "minute" or "minutes" => "MINUTE",
                "hour" or "hours" => "HOUR",
                "day" or "days" => "DAY",
                "week" or "weeks" => "WEEK",
                "month" or "months" => "MONTH",
                "year" or "years" => "YEAR",
                _ => null
            };
            if (unit is null) continue;
            expression = $"DATEADD({unit}, {modifier.Groups["sign"].Value}{modifier.Groups["amount"].Value}, {expression})";
        }
        return $"CAST({expression} AS {type})";
    }

    // ------------------------------------------------------------------ LIMIT

    /// <summary>
    /// SQL Server rejects OFFSET/FETCH without an ORDER BY, so one is injected per LIMIT that has no
    /// ORDER BY earlier in the same statement. Sixteen statements in the suite carry a bare LIMIT,
    /// including a recursive-CTE existence probe.
    /// </summary>
    private static string RewriteLimit(string sql)
    {
        var result = new StringBuilder(sql.Length + 64);
        var index = 0;
        var scanned = 0;
        while (true)
        {
            var found = FindKeyword(sql, "LIMIT", index, out var next);
            if (found < 0) break;
            var limit = Regex.Match(sql[next..], @"^\s*(?<count>@p\d+|\?|\d+)(?:\s+OFFSET\s+(?<offset>@p\d+|\?|\d+))?", RegexOptions.IgnoreCase);
            if (!limit.Success)
            {
                // Unknown LIMIT syntax is not safe to guess at; leave it visible for diagnosis.
                result.Append(sql, scanned, next - scanned);
                scanned = next;
                index = next;
                continue;
            }
            var hasOrderBy = ContainsKeyword(sql, "ORDER BY", scanned, found);
            result.Append(sql, scanned, found - scanned);
            if (!hasOrderBy) result.Append("ORDER BY (SELECT NULL) ");
            result.Append("OFFSET ")
                .Append(limit.Groups["offset"].Success ? limit.Groups["offset"].Value : "0")
                .Append(" ROWS FETCH NEXT ")
                .Append(limit.Groups["count"].Value)
                .Append(" ROWS ONLY");
            scanned = next + limit.Length;
            index = scanned;
        }
        result.Append(sql, scanned, sql.Length - scanned);
        return result.ToString();
    }

    private static bool ContainsKeyword(string sql, string keyword, int from, int to)
    {
        // One occurrence before the LIMIT is enough; searching for a second one made this always
        // report false and duplicated ORDER BY in every statement that already had one.
        var found = FindKeyword(sql, keyword, from, out _);
        return found >= 0 && found < to;
    }

    /// <summary>Finds a keyword outside string literals and bracketed identifiers.</summary>
    private static int FindKeyword(string sql, string keyword, int from, out int next)
    {
        var inSingle = false;
        var inBracket = false;
        next = sql.Length;
        for (var i = Math.Max(from, 0); i < sql.Length; i++)
        {
            var c = sql[i];
            if (c == '\'')
            {
                if (inSingle && i + 1 < sql.Length && sql[i + 1] == '\'') { i++; continue; }
                inSingle = !inSingle;
                continue;
            }
            if (inSingle) continue;
            if (c == '[') { inBracket = true; continue; }
            if (c == ']') { inBracket = false; continue; }
            if (inBracket) continue;
            if (i + keyword.Length > sql.Length) break;
            if (!sql.AsSpan(i, keyword.Length).Equals(keyword, StringComparison.OrdinalIgnoreCase)) continue;
            var before = i == 0 ? ' ' : sql[i - 1];
            var afterIndex = i + keyword.Length;
            var after = afterIndex >= sql.Length ? ' ' : sql[afterIndex];
            if (char.IsLetterOrDigit(before) || before == '_' || char.IsLetterOrDigit(after) || after == '_') continue;
            next = i + keyword.Length;
            return i;
        }
        return -1;
    }

    private static int FindTopLevelKeyword(string text, string keyword)
    {
        var depth = 0;
        var inSingle = false;
        for (var i = 0; i < text.Length; i++)
        {
            var c = text[i];
            if (c == '\'') { inSingle = !inSingle; continue; }
            if (inSingle) continue;
            if (c == '(') { depth++; continue; }
            if (c == ')') { depth--; continue; }
            if (depth != 0 || i + keyword.Length > text.Length) continue;
            if (text.AsSpan(i, keyword.Length).Equals(keyword, StringComparison.OrdinalIgnoreCase)
                && (i == 0 || (!char.IsLetterOrDigit(text[i - 1]) && text[i - 1] != '_')))
                return i;
        }
        return -1;
    }

    private static List<string> SplitTopLevel(string text)
        => SplitTopLevelCore(text, stopAtRightParen: false);

    private static List<string> SplitTopLevelCore(string text, bool stopAtRightParen)
    {
        var parts = new List<string>();
        var builder = new StringBuilder();
        var depth = 0;
        var inSingle = false;
        foreach (var c in text)
        {
            if (c == '\'')
            {
                if (inSingle) { inSingle = false; builder.Append(c); continue; }
                inSingle = true;
                builder.Append(c);
                continue;
            }
            if (inSingle) { builder.Append(c); continue; }
            if (c == '(') depth++;
            else if (c == ')')
            {
                depth--;
                if (depth == 0 && stopAtRightParen)
                {
                    var closing = builder.ToString().Trim();
                    if (closing.Length > 0) parts.Add(closing);
                    return parts;
                }
            }
            if (c == ',' && depth == 0)
            {
                var part = builder.ToString().Trim();
                if (part.Length > 0) parts.Add(part);
                builder.Clear();
                continue;
            }
            builder.Append(c);
        }
        var last = builder.ToString().Trim();
        if (last.Length > 0) parts.Add(last);
        return parts;
    }

    /// <summary>
    /// Translates a single schema statement. Separate from <see cref="Translate"/> because
    /// <c>ALTER TABLE ... ADD COLUMN</c> has no T-SQL equivalent: SQL Server spells it
    /// <c>ADD</c>, and the column types differ too.
    /// </summary>
    public static string TranslateDdl(string statement)
    {
        var text = Regex.Replace(statement, @"\bADD\s+COLUMN\b", "ADD", RegexOptions.IgnoreCase);
        text = Regex.Replace(text, @"\bTEXT\b", "NVARCHAR(450)", RegexOptions.IgnoreCase);
        text = Regex.Replace(text, @"\bINTEGER\b", "BIGINT", RegexOptions.IgnoreCase);
        return text;
    }

    /// <summary>
    /// Splits a batch into statements on semicolons that are outside string literals and outside an
    /// existing bracket pair, so a value containing ';' is not treated as a terminator.
    /// </summary>
    public static List<string> SplitStatements(string batch)
    {
        var statements = new List<string>();
        var builder = new StringBuilder();
        var inSingle = false;
        var inBracket = false;
        foreach (var c in batch)
        {
            if (c == '\'')
            {
                if (inSingle && builder.Length > 0 && builder[^1] == '\'') { builder.Append(c); continue; }
                inSingle = !inSingle;
                builder.Append(c);
                continue;
            }
            if (!inSingle && c == '[') { inBracket = true; builder.Append(c); continue; }
            if (!inSingle && c == ']') { inBracket = false; builder.Append(c); continue; }
            if (c == ';' && !inSingle && !inBracket)
            {
                var statement = builder.ToString().Trim();
                if (statement.Length > 0) statements.Add(statement);
                builder.Clear();
                continue;
            }
            builder.Append(c);
        }
        var last = builder.ToString().Trim();
        if (last.Length > 0) statements.Add(last);
        return statements;
    }

    private static int IndexOfIgnoreCase(List<string> items, string value)
    {
        for (var i = 0; i < items.Count; i++)
            if (items[i].Equals(value, StringComparison.OrdinalIgnoreCase)) return i;
        return -1;
    }
}
