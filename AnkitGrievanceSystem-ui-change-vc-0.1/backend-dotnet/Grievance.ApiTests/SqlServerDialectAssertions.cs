using Grievance.Persistence.SqlServer;

namespace Grievance.ApiTests;

/// <summary>
/// Pins the SQL Server dialect rewrites.
/// <para>
/// These are asserted on the generated SQL because a translator that silently emits wrong SQL is
/// worse than one that refuses: it produces correct-looking responses over wrong data. Each case
/// below corresponds to a construct the application actually uses, so the suite is a statement about
/// the real call sites rather than a general SQL exercise.
/// </para>
/// </summary>
public static class SqlServerDialectAssertions
{
    private static readonly string[] RolePermissionsKey = ["role_id", "permission_id"];
    private static readonly string[] PermissionsKey = ["id"];

    private static string Translate(string sql)
        => SqlServerDialect.Translate(sql, table => table switch
        {
            "role_permissions" => RolePermissionsKey,
            "permissions" => PermissionsKey,
            _ => Array.Empty<string>()
        });

    public static void Run()
    {
        CompositePrimaryKeyGuardsEveryKeyColumn();
        InsertOrIgnoreFromSelectIsGuarded();
        InsertOrIgnoreSwallowsSecondaryUniqueViolations();
        OnConflictBecomesUpdateThenInsert();
        OnConflictKeepsOneTuple();
        DateFunctionsAreTranslated();
        ExistsProjectionsAreWrapped();
        InsertOrIgnoreGuardsAreNotMistakenForProjections();
        ExistsInLiteralsAndNestedParensSurvive();
        ProjectedExistsAndInsertOrIgnoreTranslateTogether();
        LimitGainsAnOrderByOnlyWhenAbsent();
        GroupByExpansionIsConservative();
        SubstringIsRewrittenOnlyWhenItIsEquivalent();
        ConcatenationUsesPlusNotOr();
        DynamicJuliandayLeavesUnknownShapesAlone();
        InlineCommonTableExpressionsAreHoisted();
        RecursiveUnionsBecomeUnionAll();
        GroupConcatBecomesStringAgg();
        DateCallsHandleNestedArguments();
        CurrentTimestampBecomesUtcDateTime();
        ReservedWordsAreBracketed();
        MultiStatementBatchIsFullyRewritten();
        SimpleRewrites();
        Console.WriteLine("SQL Server dialect rewrites passed.");
    }

    private static void CompositePrimaryKeyGuardsEveryKeyColumn()
    {
        // role_permissions has a composite key and accounts for 27 of the seeder's inserts. Guarding
        // only the first column would attempt the insert anyway and raise a duplicate key error.
        var sql = Translate(
            "INSERT OR IGNORE INTO role_permissions (role_id, permission_id) SELECT r.id, p.id FROM roles r CROSS JOIN permissions p WHERE r.code='X' AND p.code='Y'");
        Require(sql.Contains("role_id = s.role_id AND permission_id = s.permission_id"),
            $"Composite key guard must cover both columns: {sql}");
        Require(sql.Contains("INSERT INTO role_permissions (role_id, permission_id) SELECT"),
            $"The insert itself must be preserved: {sql}");

        var values = Translate("INSERT OR IGNORE INTO permissions (id, code) VALUES ('P1','C1')");
        Require(values.Contains("IF NOT EXISTS (SELECT 1 FROM permissions WHERE id = 'P1')"),
            $"Single key guard must compare the key value: {values}");

        // A table with no declared key falls back to guarding the first inserted column.
        var fallback = Translate("INSERT OR IGNORE INTO widgets (a, b) VALUES (1, 2)");
        Require(fallback.Contains("a = 1"), $"Fallback guard must use the first column: {fallback}");

        // The exact statement the initializer issues, with parameters already substituted, which is
        // the order Translate actually sees them: ReplacePositionalParameters runs first.
        var seeded = Translate("INSERT OR IGNORE INTO system_settings (key,value_json) VALUES (@p0,@p1)");
        Require(!seeded.Contains("INSERT OR IGNORE"), $"No INSERT OR IGNORE may reach SQL Server: {seeded}");
        Require(seeded.Contains("INSERT INTO system_settings ([key],value_json) VALUES (@p0,@p1)"),
            $"The seeded insert must survive translation with the reserved name bracketed: {seeded.Replace("\n", " ")}");
        Require(seeded.Contains("IF NOT EXISTS"), $"The seeded insert must be guarded: {seeded}");
    }

    private static void InsertOrIgnoreFromSelectIsGuarded()
    {
        var sql = Translate(
            "INSERT OR IGNORE INTO role_permissions (role_id, permission_id) SELECT r.id,p.id FROM roles r WHERE r.code='SUPER_ADMIN'");
        Require(sql.Contains("EXISTS (SELECT 1 FROM (SELECT"), $"A SELECT source must be repeated inside the guard: {sql}");
        Require(sql.Contains("AS s WHERE"), $"The guard must alias its derived table: {sql}");
        // The projection must be aliased to the target columns so both sides of the join line up.
        Require(sql.Contains("(r.id) AS role_id") && sql.Contains("(p.id) AS permission_id"),
            $"Projection must be aliased to target columns: {sql}");
    }

    private static void OnConflictBecomesUpdateThenInsert()
    {
        var sql = Translate(
            "INSERT INTO system_settings (key,value_json,updated_by) VALUES (?,?,?) ON CONFLICT(key) DO UPDATE SET value_json=excluded.value_json,updated_by=excluded.updated_by");
        Require(sql.Contains("UPDATE t SET"), $"ON CONFLICT must become an update: {sql}");
        Require(!sql.Contains("excluded."), $"excluded. is SQLite-only and must be rewritten: {sql}");
        Require(sql.Contains("IF @@ROWCOUNT = 0"), $"The insert must run only when the update matched nothing: {sql}");
        Require(sql.Contains("[key] = v.[key]"), $"The conflict key must join through the values table, both sides bracketed: {sql.Replace("\n", " ")}");
    }

    private static void DateFunctionsAreTranslated()
    {
        Require(Translate("SELECT julianday('now')").Contains("SYSUTCDATETIME()"), "julianday('now') must become the UTC clock.");
        Require(!Translate("SELECT julianday(due_date)").Contains("julianday"), "julianday(column) must be rewritten.");
        Require(Translate("SELECT julianday(due_date)").Contains("CAST(due_date AS datetime2)"),
            $"julianday(column) must become a datetime2: {Translate("SELECT julianday(due_date)")}");

        var modified = Translate("SELECT julianday('now','-5 minutes')");
        Require(modified.Contains("DATEADD(MINUTE, -5, SYSUTCDATETIME())"), $"julianday with a modifier must become DATEADD: {modified}");

        var dayOffset = Translate("SELECT datetime('now','-2 days')");
        Require(dayOffset.Contains("DATEADD(DAY, -2, SYSUTCDATETIME())"), $"datetime modifiers must become DATEADD: {dayOffset}");

        var startOfMonth = Translate("SELECT date('now','start of month','-11 months')");
        Require(startOfMonth.Contains("DATEFROMPARTS"), $"start of month must become DATEFROMPARTS: {startOfMonth}");

        var formatted = Translate("SELECT strftime('%Y-%m',created_at)");
        Require(formatted.Contains("FORMAT(") && formatted.Contains("yyyy-MM"), $"strftime must become FORMAT: {formatted}");
        Require(!formatted.Contains("strftime"), $"strftime must not survive: {formatted}");

        Require(Translate("SELECT date(created_at)").Contains("CAST(created_at AS date)"),
            $"date(column) must become a cast: {Translate("SELECT date(created_at)")}");
    }

    private static void ReservedWordsAreBracketed()
    {
        // system_settings.key is a real column and KEY is reserved, so every statement naming it
        // fails with "Incorrect syntax near the keyword 'key'" unless it is bracketed.
        var seeded = Translate("INSERT OR IGNORE INTO system_settings (key,value_json) VALUES (@p0,@p1)");
        Require(seeded.Contains("[key]"), $"A reserved column name must be bracketed: {seeded}");

        // A reserved word used as ordinary SQL must keep its meaning: bracketing the WHERE clause
        // keyword would turn a query into a syntax error of a different kind.
        var query = Translate("SELECT id FROM system_settings WHERE key = @p0");
        Require(query.Contains("[key]"), $"The reserved column in a WHERE must be bracketed: {query}");
        Require(query.Contains("WHERE") && !query.Contains("[WHERE]"), $"WHERE must not be bracketed: {query}");
        Require(query.Contains("SELECT") && !query.Contains("[SELECT]"), $"SELECT must not be bracketed: {query}");

        // Values and already-bracketed identifiers are left alone.
        var literal = Translate("SELECT id FROM t WHERE name = 'KEY'");
        Require(literal.Contains("'KEY'") && !literal.Contains("['KEY']"), $"A literal must not be bracketed: {literal}");
        var already = Translate("SELECT [key] FROM t");
        Require(!already.Contains("[[key]]"), $"An already-bracketed identifier must be left alone: {already}");

        // 'open' is reserved too and is used as a column alias in the internal dashboard summary.
        // Unbracketed it fails with "Incorrect syntax near the keyword 'open'".
        var openAlias = Translate("SELECT SUM(CASE WHEN g.status='OPEN' THEN 1 ELSE 0 END) AS open FROM grievances g");
        Require(openAlias.Contains("AS [open]"), $"A reserved alias must be bracketed: {openAlias}");

        // The guard that keeps bracketing from breaking SQL Server's own builtins: a reserved word
        // followed by "(" is a function-like call, not an identifier.
        var openJson = Translate("SELECT * FROM OPENJSON(@p0)");
        Require(openJson.Contains("OPENJSON(@p0)"),
            $"A function-like builtin must not have its first word bracketed: {openJson}");

        // Positive case for the same guard on the pre-existing entries, so the guard is not silently
        // only protecting 'open'.
        var usersFunction = Translate("SELECT users(id) FROM t");
        Require(usersFunction.Contains("users(id)"),
            $"The function-like guard must apply to every reserved entry, not only 'open': {usersFunction}");

        // 'value' is reserved too, and the dashboard summaries alias their counts to it. It is
        // referenced again in ORDER BY, so both the alias and the ordering have to be bracketed.
        var valueAlias = Translate("SELECT g.status AS name,COUNT(*) AS value FROM grievances g GROUP BY g.status ORDER BY value DESC");
        Require(valueAlias.Contains("COUNT(*) AS [value]") && valueAlias.Contains("ORDER BY [value] DESC"),
            $"The reserved alias and its ORDER BY reference must both be bracketed: {valueAlias}");

        // A grouped query must keep the bracketed alias usable as the ORDER BY term; SQL Server will
        // not resolve an alias inside GROUP BY, so only the ORDER BY reference is bracketed.
        var valuePaged = Translate("SELECT c.name,COUNT(*) AS value FROM grievances g JOIN categories c ON c.id=g.category_id GROUP BY c.id ORDER BY value DESC LIMIT 8");
        Require(valuePaged.Contains("ORDER BY [value] DESC") && valuePaged.Contains("ROWS ONLY"),
            $"A grouped, limited dashboard query must keep both its alias and its pagination: {valuePaged}");
    }

    /// <summary>
    /// The initializer seeds permissions in a single multi-statement batch, and a batch is one
    /// transaction scope to SQL Server: every statement must survive translation or the whole batch
    /// is rejected. This is the exact text the initializer issues, so a rewrite that only handles a
    /// lone INSERT OR IGNORE fails here rather than at startup against a live server.
    /// </summary>
    private static void MultiStatementBatchIsFullyRewritten()
    {
        const string batch = """
            INSERT OR IGNORE INTO permissions (id,code,name,module,description)
            VALUES ('PERM_CASE_TRANSFER_REQUEST','CASE_TRANSFER_REQUEST','Request grievance transfer','CASE','Request approval from an eligible higher authority to transfer an assigned grievance');
            UPDATE permissions
            SET description='Approve or reject assigned transfer requests and select the receiving officer'
            WHERE code='CASE_TRANSFER_DECIDE';
            INSERT OR IGNORE INTO role_permissions (role_id,permission_id)
            SELECT r.id,p.id FROM roles r CROSS JOIN permissions p
            WHERE r.code IN ('SUPER_ADMIN','DISTRICT_MANAGER') AND p.code='CASE_TRANSFER_DECIDE';
            """;
        var sql = Translate(batch);
        var flat = sql.Replace("\n", " ");

        Require(!sql.Contains("INSERT OR IGNORE"),
            $"No INSERT OR IGNORE may survive in a batch, or SQL Server reports a syntax error: {flat}");
        Require(flat.Contains("INSERT INTO permissions"),
            $"The permissions insert must survive: {flat}");
        Require(flat.Contains("INSERT INTO role_permissions"),
            $"The role_permissions insert must survive: {flat}");
        // Each guarded insert is a standalone statement; a trailing semicolon directly after the
        // closing parenthesis of the guard is what produced "Incorrect syntax near ')'".
        Require(!flat.Contains(")) ;") && !flat.Contains("));"),
            $"A guard must not be followed by a stray semicolon: {flat}");
        // Two guarded inserts means two guards; one would mean the second INSERT was left alone.
        var guards = flat.Split("IF NOT EXISTS").Length - 1;
        Require(guards == 2, $"Both inserts must be guarded, found {guards}: {flat}");
    }

    /// <summary>
    /// The exact projection AuthService uses to decide whether a user holds a protected role. SQLite
    /// accepts a bare EXISTS in the select list; T-SQL rejects it with "Incorrect syntax near the
    /// keyword 'EXISTS'", which is why login failed against SQL Server.
    /// </summary>
    private static void ExistsProjectionsAreWrapped()
    {
        var sql = Translate(
            "SELECT u.id, EXISTS (SELECT 1 FROM user_roles ur WHERE ur.user_id=u.id AND ur.is_active=1) AS is_protected FROM users u WHERE u.id=@p0");
        Require(sql.Contains("CASE WHEN EXISTS (SELECT 1 FROM user_roles ur WHERE ur.user_id=u.id AND ur.is_active=1) THEN 1 ELSE 0 END"),
            $"A projected EXISTS must be wrapped in a CASE that still yields 1/0: {sql.Replace("\n", " ")}");

        // An EXISTS in a predicate position is already valid T-SQL and must not be wrapped.
        var where = Translate("SELECT id FROM roles r WHERE EXISTS (SELECT 1 FROM user_roles ur WHERE ur.role_id=r.id)");
        Require(!where.Contains("CASE WHEN EXISTS"), $"A WHERE EXISTS must be left alone: {where}");
        var join = Translate("SELECT r.id FROM roles r JOIN user_roles ur ON EXISTS (SELECT 1 FROM roles x WHERE x.id=ur.role_id)");
        Require(!join.Contains("CASE WHEN EXISTS"), $"A JOIN ON EXISTS must be left alone: {join}");
    }

    /// <summary>
    /// The INSERT OR IGNORE guard is emitted as IF NOT EXISTS (...), which is valid T-SQL. The
    /// projected-EXISTS rewrite must not mistake that for a select-list item, or every seeded insert
    /// is mangled into IF NOT (CASE WHEN EXISTS ... END).
    /// </summary>
    private static void InsertOrIgnoreGuardsAreNotMistakenForProjections()
    {
        var raw = Translate("INSERT OR IGNORE INTO permissions (id, code) VALUES ('P1','C1')");
        var sql = raw.Replace("\n", " ");
        Require(sql.StartsWith("IF NOT EXISTS (SELECT 1 FROM permissions WHERE id = 'P1')"),
            $"The guard must survive the projected-EXISTS rewrite: {sql}");
        Require(!sql.Contains("CASE WHEN EXISTS"), $"A guard EXISTS must not be wrapped: {sql}");
        // The guard and the insert it guards stay two separate statements on two lines.
        // The guard and the insert it guards stay separate statements, with the TRY opener between them
        // so that a duplicate-key error raised by a constraint the guard cannot see is swallowed.
        Require(raw.Contains("IF NOT EXISTS (SELECT 1 FROM permissions WHERE id = 'P1')\nBEGIN TRY\nINSERT INTO permissions"),
            $"The guard must stay intact and on its own line ahead of the insert: {sql}");
        Require(!raw.Contains("id = 'P1') INSERT INTO"),
            $"The guard must not be run together with the insert: {sql}");
        // still a guard. Detecting NOT by slicing a fixed number of characters before EXISTS misses
        // this shape and mangles the statement.
        var spaced = Translate("IF NOT\n  EXISTS (SELECT 1 FROM permissions WHERE id = 'P1')\nINSERT INTO permissions (id, code) VALUES ('P1','C1');");
        Require(spaced.Replace("\n", "\\n").StartsWith("IF NOT\\n  EXISTS (SELECT 1 FROM permissions WHERE id = 'P1')"),
            $"A guard with a line break before EXISTS must survive too: {spaced.Replace("\n", "\\n")}");
        Require(!spaced.Contains("CASE WHEN EXISTS"), $"A guard EXISTS must never be wrapped: {spaced.Replace("\n", "\\n")}");

        // A word that merely ends in NOT is not the NOT keyword.
        Require(Translate("SELECT NOTE, EXISTS (SELECT 1 FROM a) AS f FROM t").Contains("(CASE WHEN EXISTS (SELECT 1 FROM a) THEN 1 ELSE 0 END)"),
            "NOTE must not be mistaken for NOT.");

        // The guard for a SELECT-sourced insert nests a second EXISTS inside the guard's parentheses.
        // Both must survive: the outer because NOT precedes it, the inner because it is in a subquery.
        var fromSelect = Translate("INSERT OR IGNORE INTO role_permissions (role_id, permission_id) SELECT r.id,p.id FROM roles r WHERE r.code='X'")
            .Replace("\n", " ");
        Require(fromSelect.StartsWith("IF NOT EXISTS (SELECT 1 FROM role_permissions WHERE EXISTS (SELECT 1 FROM (SELECT"),
            $"A nested guard EXISTS must survive verbatim: {fromSelect}");
        Require(!fromSelect.Contains("CASE WHEN EXISTS"), $"No guard EXISTS may be wrapped: {fromSelect}");
    }

    /// <summary>
    /// The scan must not be fooled by text that merely looks like the construct, and the closing
    /// parenthesis it matches has to be the right one when the subquery nests its own parentheses.
    /// </summary>
    private static void ExistsInLiteralsAndNestedParensSurvive()
    {
        // An EXISTS inside a string literal is data, not a keyword. Wrapping it would corrupt the
        // value, and matching its parentheses would desynchronise the scan for everything after it.
        var literal = Translate("SELECT 'EXISTS (SELECT 1) AS note' AS note, EXISTS (SELECT 1 FROM a) AS flag FROM t");
        Require(literal.Contains("'EXISTS (SELECT 1) AS note'"),
            $"An EXISTS inside a string literal must not be touched: {literal}");
        Require(literal.Contains("(CASE WHEN EXISTS (SELECT 1 FROM a) THEN 1 ELSE 0 END) AS flag"),
            $"The real projection after the literal must still be wrapped: {literal}");

        // Nested parentheses: the scan has to skip past the inner SELECTs and close on the EXISTS's
        // own parenthesis, not on one of theirs. It also has to ignore an unbalanced paren in text.
        var nested = Translate(
            "SELECT u.id, EXISTS (SELECT 1 FROM user_roles ur WHERE ur.user_id=u.id AND ur.role_id IN (SELECT id FROM roles WHERE code IN ('A','B')) AND ur.is_active=1) AS is_protected FROM users u WHERE u.id=@p0");
        Require(nested.Contains("(CASE WHEN EXISTS (SELECT 1 FROM user_roles ur WHERE ur.user_id=u.id AND ur.role_id IN (SELECT id FROM roles WHERE code IN ('A','B')) AND ur.is_active=1) THEN 1 ELSE 0 END) AS is_protected"),
            $"Nested parentheses must be matched as a whole: {nested.Replace("\n", " ")}");

        // The exact statement AuthService.LoadInternalIdentity issues.
        var identity = Translate(
            "SELECT u.id,u.organization_id,u.jurisdiction_id,u.designation_id,u.full_name,u.username, EXISTS (SELECT 1 FROM user_roles ur JOIN roles r ON r.id=ur.role_id WHERE ur.user_id=u.id AND r.is_active=1 AND r.is_protected=1) AS is_protected FROM users u WHERE u.id=@p0 AND u.is_active=1");
        Require(identity.Contains("(CASE WHEN EXISTS (SELECT 1 FROM user_roles ur JOIN roles r ON r.id=ur.role_id WHERE ur.user_id=u.id AND r.is_active=1 AND r.is_protected=1) THEN 1 ELSE 0 END) AS is_protected"),
            $"The identity projection must be wrapped: {identity.Replace("\n", " ")}");
        Require(!identity.Contains(", EXISTS (") && !identity.Contains(")\nEXISTS ("),
            $"No bare projected EXISTS may survive: {identity}");

        // Several projections in one select list, including one followed by a comma rather than AS.
        var several = Translate("SELECT EXISTS (SELECT 1 FROM a) AS a_flag, EXISTS (SELECT 2 FROM b), c FROM t");
        Require(several.Contains("(CASE WHEN EXISTS (SELECT 1 FROM a) THEN 1 ELSE 0 END) AS a_flag, (CASE WHEN EXISTS (SELECT 2 FROM b) THEN 1 ELSE 0 END), c"),
            $"Every projection must be wrapped, and only the projections: {several}");
    }

    /// <summary>
    /// The two rewrites run in the same pass over the same text, so a batch that contains both the
    /// projected EXISTS and a guarded insert is where one of them can break the other.
    /// </summary>
    private static void ProjectedExistsAndInsertOrIgnoreTranslateTogether()
    {
        const string batch = """
            INSERT OR IGNORE INTO permissions (id,code,name) VALUES ('P1','C1','N1');
            SELECT u.id, EXISTS (SELECT 1 FROM user_roles ur WHERE ur.user_id=u.id) AS is_protected
            FROM users u WHERE u.id=@p0;
            """;
        var sql = Translate(batch);
        var flat = sql.Replace("\n", " ");

        Require(!sql.Contains("INSERT OR IGNORE"),
            $"No INSERT OR IGNORE may survive in a batch, or SQL Server reports a syntax error: {flat}");
        Require(flat.Contains("IF NOT EXISTS (SELECT 1 FROM permissions WHERE id = 'P1')"),
            $"The guard must survive alongside the projection: {flat}");
        Require(!flat.Contains("CASE WHEN EXISTS (SELECT 1 FROM permissions"),
            $"Only the projection may be wrapped, never the guard: {flat}");
        Require(flat.Contains("(CASE WHEN EXISTS (SELECT 1 FROM user_roles ur WHERE ur.user_id=u.id) THEN 1 ELSE 0 END) AS is_protected"),
            $"The projection must be wrapped in a batch: {flat}");
        Require(flat.TrimEnd().EndsWith("FROM [users] u WHERE u.id=@p0"),
            $"Nothing may be dropped from the tail of the statement: {flat}");
    }

    private static void LimitGainsAnOrderByOnlyWhenAbsent()
    {
        // SQL Server rejects OFFSET/FETCH without ORDER BY, and sixteen statements have a bare LIMIT.
        var bare = Translate("SELECT id FROM descendants WHERE id=@p0 LIMIT 1");
        Require(bare.Contains("ORDER BY (SELECT NULL) OFFSET 0 ROWS FETCH NEXT 1 ROWS ONLY"),
            $"A bare LIMIT needs an injected ORDER BY: {bare}");

        var ordered = Translate("SELECT id FROM x ORDER BY created_at LIMIT 10");
        Require(ordered.Contains("ORDER BY created_at OFFSET 0 ROWS FETCH NEXT 10 ROWS ONLY"),
            $"An existing ORDER BY must be preserved and not duplicated: {ordered}");
        Require(!ordered.Contains("(SELECT NULL)"), $"An existing ORDER BY must not be replaced: {ordered}");

        Require(!Translate("SELECT total FROM invoices LIMIT 5").Contains("LIMIT"),
            "No LIMIT may survive translation.");

        var paged = Translate("SELECT id FROM invoices ORDER BY id LIMIT @p0 OFFSET @p1");
        Require(paged.Contains("ORDER BY id OFFSET @p1 ROWS FETCH NEXT @p0 ROWS ONLY"),
            $"SQLite LIMIT count/offset parameters must be reordered into valid T-SQL pagination: {paged}");

        var booleanSort = Translate("SELECT id FROM routing_rules WHERE jurisdiction_id IS NULL ORDER BY ((jurisdiction_id IS NOT NULL)+(category_id IS NOT NULL)) DESC LIMIT 1");
        Require(booleanSort.Contains("CASE WHEN jurisdiction_id IS NOT NULL THEN 1 ELSE 0 END")
            && booleanSort.Contains("WHERE jurisdiction_id IS NULL"),
            $"Boolean sort terms must become numeric CASE expressions without rewriting predicates: {booleanSort}");
    }

    private static void ConcatenationUsesPlusNotOr()
    {
        // The one real call site, verbatim. Left untranslated the statement is a type error in T-SQL:
        // '+' OR an integer. The whole offset has to survive as a DATEADD, so the modifier is lifted
        // out before the pipes are turned into plus signs.
        var real = Translate(
            "SELECT COUNT(*) FROM compliance_obligations o WHERE julianday(o.due_date)<=julianday('now','+' || COALESCE((SELECT int_value FROM compliance_rules r WHERE r.rule_key='DUE_SOON_DAYS'),3) || ' days')");
        Require(!real.Contains("||"),
            $"T-SQL has no || operator; every occurrence is SQLite concatenation and must be rewritten: {real}");
        Require(!real.ToLowerInvariant().Contains("julianday"),
            $"No julianday may survive translation: {real}");
        Require(real.Contains("DATEADD(DAY, COALESCE((SELECT int_value FROM compliance_rules r WHERE r.rule_key='DUE_SOON_DAYS'),3), SYSUTCDATETIME())"),
            $"A concatenated julianday offset must become the exact DATEADD equivalent: {real}");

        // The sign is honoured, not assumed.
        var negative = Translate("SELECT julianday('now','-' || @p0 || ' days')");
        Require(negative.Contains("DATEADD(DAY, -(@p0), SYSUTCDATETIME())"),
            $"A negative concatenated offset must subtract: {negative}");

        // Plural and singular units, and the full unit table.
        foreach (var (sqlite, tsql) in new[]
                 {
                     ("second", "SECOND"), ("seconds", "SECOND"), ("minute", "MINUTE"), ("minutes", "MINUTE"),
                     ("hour", "HOUR"), ("hours", "HOUR"), ("day", "DAY"), ("days", "DAY"),
                     ("week", "WEEK"), ("weeks", "WEEK"), ("month", "MONTH"), ("months", "MONTH"),
                     ("year", "YEAR"), ("years", "YEAR")
                 })
        {
            var unit = Translate($"SELECT julianday('now','+' || @p0 || ' {sqlite}')");
            Require(unit.Contains($"DATEADD({tsql}, @p0, SYSUTCDATETIME())"),
                $"'{sqlite}' must map to DATEADD({tsql}): {unit}");
        }

        // A literal offset, which the pre-existing date rewrite already handled, must keep its result
        // rather than being re-shaped by this one.
        var literal = Translate("SELECT julianday('now','-5 minutes')");
        Require(literal.Contains("DATEADD(MINUTE, -5, SYSUTCDATETIME())"),
            $"A literal modifier must keep its existing DATEADD form: {literal}");

        // Rejection: an unrecognised unit is refused rather than assumed, because assuming one that
        // happens to parse would silently change the window being counted. The call must also be left
        // whole: the generic julianday fallback must not cast the whole argument list instead.
        var unknownUnit = Translate("SELECT julianday('now','+' || @p0 || ' fortnights')");
        Require(unknownUnit.Contains("julianday('now'"),
            $"An unknown unit must leave the call visible rather than guessed or cast: {unknownUnit}");
        Require(!unknownUnit.Contains("AS datetime2"),
            $"An unhandled 'now' modifier must never be turned into a cast of the argument list: {unknownUnit}");

        // A plain two-operand concatenation is still rewritten.
        var simple = Translate("SELECT a || b FROM t");
        Require(simple.Contains("SELECT a + b FROM t"),
            $"A plain concatenation must become +: {simple}");

        // A single pipe is a bitwise or in T-SQL and has no business appearing from this rewrite.
        var bitwise = Translate("SELECT a | b FROM t");
        Require(bitwise.Contains("a | b"),
            $"A single pipe must be left alone: {bitwise}");

        // Positive case: pipes inside text are not operators.
        var literalPipes = Translate("SELECT * FROM t WHERE note = 'a || b'");
        Require(literalPipes.Contains("'a || b'"),
            $"A string literal containing pipes must survive untouched: {literalPipes}");

        // Positive case: a bracketed identifier is passed through by the same rule.
        var bracketed = Translate("SELECT [a||b] FROM t");
        Require(bracketed.Contains("[a||b]"),
            $"A bracketed identifier must survive untouched: {bracketed}");
    }

    private static void DynamicJuliandayLeavesUnknownShapesAlone()
    {
        // A correlated julianday on a column is not the dynamic modifier and must fall through to the
        // ordinary rewrite, which turns it into a datetime2 comparison.
        var column = Translate("SELECT julianday(o.due_date) FROM compliance_obligations o");
        Require(column.Contains("CAST(o.due_date AS datetime2)"),
            $"A plain julianday on a column must still become a datetime2 cast: {column}");

        // A concatenated offset whose sign is not a single literal token is refused, not guessed.
        var oddSign = Translate("SELECT julianday('now', @p0 || ' days')");
        Require(oddSign.Contains("julianday("),
            $"A modifier without an explicit sign token has no unambiguous DATEADD equivalent: {oddSign}");

        // An argument that contains its own parentheses is beyond what a regular expression argument
        // pattern can reach, and these are ordinary column expressions with an exact equivalent. They
        // are the shape the dashboard resolution buckets and SLA comparisons use.
        var coalesce = Translate("SELECT julianday(COALESCE(g.resolved_at,g.closed_at)) FROM grievances g");
        Require(coalesce.Contains("CAST(COALESCE(g.resolved_at,g.closed_at) AS datetime2)"),
            $"A nested argument must still become a datetime2 cast: {coalesce}");

        var nestedCast = Translate("SELECT julianday(CAST(g.due_date AS date)) FROM t g");
        Require(nestedCast.Contains("CAST(CAST(g.due_date AS date) AS datetime2)"),
            $"A nested cast argument must be wrapped whole: {nestedCast}");

        // The difference of two nested arguments, which is how resolution time is computed.
        var difference = Translate("SELECT julianday(COALESCE(a.x,b.x))-julianday(a.created_at) FROM t a LEFT JOIN t b ON b.id=a.id");
        Require(difference.Contains("(DATEDIFF_BIG(SECOND, a.created_at, COALESCE(a.x,b.x)) / 86400.0)"),
            $"Both operands of a difference, however nested, must be carried into the DATEDIFF: {difference}");

        // Positive case: a 'now' modifier the rules cannot resolve is still refused rather than being
        // cast, which is what a nested-argument scanner could get wrong.
        var unresolved = Translate("SELECT julianday('now', @p0 || ' fortnights')");
        Require(unresolved.Contains("julianday(") && !unresolved.Contains("AS datetime2"),
            $"An unresolved modifier must not be cast by the nested-argument pass: {unresolved}");

        // A literal modifier still resolves through the earlier rule and must be left as a DATEADD.
        var literalModifier = Translate("SELECT julianday('now','+6 hours')");
        Require(literalModifier.Contains("DATEADD(HOUR, +6, SYSUTCDATETIME())"),
            $"A literal modifier must keep its DATEADD form: {literalModifier}");

        // The difference of two dates is its own case. Casting each side to datetime2 looks right and
        // is not: SQL Server refuses that subtraction outright, so it has to become a DATEDIFF.
        var differenceOfDates = Translate("SELECT julianday(COALESCE(g.resolved_at,g.closed_at))-julianday(g.created_at) FROM grievances g");
        Require(differenceOfDates.Contains("(DATEDIFF_BIG(SECOND, g.created_at, COALESCE(g.resolved_at,g.closed_at)) / 86400.0)"),
            $"A julianday difference must become a scaled DATEDIFF: {differenceOfDates}");
        Require(!differenceOfDates.Contains("datetime2"),
            $"Casting both halves of a difference produces a subtraction SQL Server rejects: {differenceOfDates}");

        // The difference must stay parenthesised, because callers embed it in a comparison.
        var compared = Translate("SELECT CASE WHEN julianday(a.x)-julianday(a.y)<=3 THEN 'short' ELSE 'long' END FROM t a");
        Require(compared.Contains("(DATEDIFF_BIG(SECOND, a.y, a.x) / 86400.0)<=3"),
            $"A difference inside a comparison must be grouped so the comparison binds to the whole scale: {compared}");

        // BETWEEN is not a subtraction, and the two sides of a BETWEEN each rewrite independently.
        var between = Translate("SELECT julianday(g.sla_due_at) BETWEEN julianday('now') AND julianday('now','+6 hours') FROM grievances g");
        Require(between.Contains("CAST(g.sla_due_at AS datetime2) BETWEEN CAST(SYSUTCDATETIME() AS datetime2) AND CAST(DATEADD(HOUR, +6, SYSUTCDATETIME()) AS datetime2)"),
            $"A BETWEEN must rewrite each bound and must not be read as a difference: {between}");

        // A difference where one side is a 'now' modifier keeps the refusal: pairing it would drop the
        // modifier rather than translate it.
        var mixed = Translate("SELECT julianday(g.created_at)-julianday('now','-5 minutes') FROM grievances g");
        Require(mixed.Contains("DATEDIFF_BIG(SECOND, DATEADD(MINUTE, -5, SYSUTCDATETIME()), g.created_at)"),
            $"A 'now' modifier on one side of a difference is already a resolved datetime and combines: {mixed}");
    }

    private static void InlineCommonTableExpressionsAreHoisted()
    {
        // SQLite allows a CTE written inline as a subquery. SQL Server has no such form: a WITH clause
        // may only start a statement, so this exact text is "Incorrect syntax near the keyword 'WITH'"
        // there. Fourteen endpoints use this shape for the jurisdiction subtree walk.
        const string inline =
            "g.jurisdiction_id IN (WITH RECURSIVE descendants(id) AS (SELECT id FROM jurisdiction_units WHERE id=@p0 UNION ALL SELECT j.id FROM jurisdiction_units j JOIN descendants d ON d.id=j.parent_id) SELECT id FROM descendants)";
        var hoisted = Translate("SELECT g.id FROM grievances g WHERE " + inline + " ORDER BY g.id LIMIT 10");
        Require(hoisted.StartsWith(";WITH descendants(id) AS ("),
            $"The CTE definition must move to the front of the statement: {hoisted}");
        Require(hoisted.Contains("IN (SELECT id FROM descendants)"),
            $"The subquery must survive reading the hoisted name: {hoisted}");
        Require(!hoisted.Contains("IN (WITH"),
            $"No CTE may be left inline: {hoisted}");
        Require(!hoisted.Contains("RECURSIVE"),
            $"T-SQL spells the clause WITH, without SQLite's RECURSIVE: {hoisted}");
        Require(hoisted.Contains("ORDER BY g.id OFFSET 0 ROWS FETCH NEXT 10 ROWS ONLY"),
            $"The rest of the statement must be untouched by the hoist: {hoisted}");

        // Positive case: the same definition used twice is one hoisted CTE read twice, not a conflict.
        var twice = Translate("SELECT g.id FROM grievances g WHERE " + inline + " OR g.id IN (WITH RECURSIVE descendants(id) AS (SELECT id FROM jurisdiction_units WHERE id=@p0 UNION ALL SELECT j.id FROM jurisdiction_units j JOIN descendants d ON d.id=j.parent_id) SELECT id FROM descendants)");
        Require(CountOccurrences(twice, "descendants(id) AS (") == 1,
            $"An identical CTE used twice must be hoisted once: {twice}");
        Require(!twice.Contains("IN (WITH"),
            $"Both references must read the hoisted name: {twice}");

        // The same name twice with genuinely different definitions is the real case: a caller supplies
        // a jurisdiction filter on top of the caller's own scope, so there are two subtree walks from
        // two starting parameters. One hoisted name cannot serve both, so the second is renamed and its
        // recursive step and subquery must follow the rename, or the walk would read the wrong one.
        var conflicting = Translate("SELECT g.id FROM grievances g WHERE g.jurisdiction_id IN (WITH RECURSIVE descendants(id) AS (SELECT id FROM jurisdiction_units WHERE id=@p0 UNION ALL SELECT j.id FROM jurisdiction_units j JOIN descendants d ON d.id=j.parent_id) SELECT id FROM descendants) OR g.category_id IN (WITH RECURSIVE descendants(id) AS (SELECT id FROM jurisdictions WHERE id=@p1 UNION ALL SELECT j.id FROM jurisdictions j JOIN descendants d ON d.id=j.parent_id) SELECT id FROM descendants)");
        Require(conflicting.StartsWith(";WITH descendants(id) AS (") && conflicting.Contains(", descendants_2(id) AS ("),
            $"Two different walks must become two named CTEs: {conflicting}");
        Require(!conflicting.Contains("IN (WITH"),
            $"Neither CTE may be left inline: {conflicting}");
        Require(conflicting.Contains("SELECT j.id FROM jurisdictions j JOIN descendants_2 d ON d.id=j.parent_id"),
            $"The recursive step of the renamed walk must point at itself: {conflicting}");
        Require(conflicting.Contains("IN (SELECT id FROM descendants_2)"),
            $"The subquery of the renamed walk must read the renamed walk: {conflicting}");

        // Positive case: a statement with no inline CTE is not given a spurious WITH clause.
        var ordinary = Translate("SELECT id FROM grievances g WHERE g.status='OPEN' ORDER BY id");
        Require(!ordinary.Contains("WITH"),
            $"A statement without an inline CTE must not gain one: {ordinary}");

        // Positive case: the word WITH inside a literal is not a CTE and must not trigger the hoist.
        var literal = Translate("SELECT * FROM t WHERE note = 'IN (WITH RECURSIVE x AS (SELECT 1) SELECT 1)'");
        Require(!literal.StartsWith(";WITH"),
            $"A CTE shape inside a string literal must not be hoisted: {literal}");
    }

    private static int CountOccurrences(string text, string needle)
    {
        var count = 0;
        var index = 0;
        while ((index = text.IndexOf(needle, index, StringComparison.OrdinalIgnoreCase)) >= 0)
        {
            count++;
            index += needle.Length;
        }
        return count;
    }

    private static void RecursiveUnionsBecomeUnionAll()
    {
        // The jurisdiction cycle check. SQLite accepts UNION between the anchor and the recursive
        // member; SQL Server accepts only UNION ALL and rejects the rest with "does not contain a
        // top-level UNION ALL operator".
        const string cycleCheck =
            "WITH RECURSIVE descendants(id) AS (SELECT id FROM jurisdiction_units WHERE parent_id=@p0 UNION SELECT child.id FROM jurisdiction_units child JOIN descendants parentNode ON child.parent_id=parentNode.id) SELECT id FROM descendants WHERE id=@p1 LIMIT 1";
        var rewritten = Translate(cycleCheck);
        Require(rewritten.Contains("WHERE parent_id=@p0 UNION ALL SELECT child.id"),
            $"The set operator between anchor and recursive member must become UNION ALL: {rewritten}");
        Require(rewritten.Contains("JOIN descendants parentNode ON"),
            $"The recursive reference must survive the operator change: {rewritten}");

        // An existing UNION ALL must not be doubled. The ALL is separated by whitespace, and a check that
        // does not step over it reads " AL" and misses, producing "UNION ALL ALL".
        var alreadyAll = Translate(cycleCheck.Replace("UNION SELECT", "UNION ALL SELECT"));
        Require(CountOccurrences(alreadyAll, "UNION ALL") == 1,
            $"An existing UNION ALL must be left exactly once: {alreadyAll}");
        Require(!alreadyAll.Contains("UNION ALL ALL"),
            $"An existing UNION ALL must not gain a second ALL: {alreadyAll}");

        // The same, with newlines between the tokens, which is how the application writes them. The
        // original spacing is preserved rather than collapsed, so what matters is that there is still
        // exactly one ALL and no second one is appended.
        var spaced = Translate(cycleCheck.Replace("UNION SELECT", "UNION\n    ALL SELECT"));
        Require(CountOccurrences(spaced, "ALL") == 1,
            $"UNION and ALL separated by a newline must still read as one operator: {spaced}");
        Require(!spaced.Contains("UNION ALL ALL"),
            $"UNION and ALL separated by a newline must not gain a second ALL: {spaced}");

        // Positive case: a UNION nested inside the CTE body belongs to a different set operation and
        // must keep its own semantics. Only the top-level operator changes.
        var nested = Translate("WITH RECURSIVE d(id) AS (SELECT id FROM jurisdiction_units WHERE parent_id=@p0 UNION SELECT c.id FROM jurisdiction_units c JOIN d p ON c.parent_id=p.id) SELECT id FROM (SELECT id FROM jurisdiction_units WHERE id IN (SELECT id FROM jurisdiction_units UNION SELECT id FROM jurisdiction_units)) x WHERE x.id IN (SELECT id FROM d)");
        Require(nested.Contains("WHERE parent_id=@p0 UNION ALL SELECT c.id"),
            $"The top-level operator must change: {nested}");
        Require(nested.Contains("FROM jurisdiction_units UNION SELECT id FROM jurisdiction_units"),
            $"A UNION nested in a subquery must keep its deduplicating meaning: {nested}");

        // Positive case: a non-recursive CTE is untouched, because UNION is legal there in T-SQL.
        var plain = Translate("WITH x(id) AS (SELECT id FROM jurisdiction_units UNION SELECT id FROM jurisdiction_units) SELECT id FROM x");
        Require(!plain.Contains("UNION ALL"),
            $"A non-recursive CTE must keep UNION, which T-SQL allows: {plain}");

        // Positive case: the inline form is normalized too, since it is hoisted into a recursive CTE.
        var inline = Translate("SELECT g.id FROM grievances g WHERE g.jurisdiction_id IN (WITH RECURSIVE descendants(id) AS (SELECT id FROM jurisdiction_units WHERE parent_id=@p0 UNION SELECT child.id FROM jurisdiction_units child JOIN descendants d ON child.parent_id=d.id) SELECT id FROM descendants)");
        Require(inline.Contains("parent_id=@p0 UNION ALL SELECT child.id") && !inline.Contains("IN (WITH"),
            $"An inline recursive CTE must be normalized and hoisted: {inline}");
    }

    private static void GroupConcatBecomesStringAgg()
    {
        // The users listing. SQL Server's STRING_AGG needs two arguments, so the plain rename this
        // replaces produced "STRING_AGG(r.code)" and the endpoint returned 500.
        const string usersListing =
            "SELECT u.id,u.username,u.full_name AS fullName,u.email,GROUP_CONCAT(r.code) AS roleCodes FROM users u JOIN jurisdiction_units j ON j.id=u.jurisdiction_id LEFT JOIN user_roles ur ON ur.user_id=u.id LEFT JOIN roles r ON r.id=ur.role_id WHERE u.is_active=1 GROUP BY u.id ORDER BY u.full_name LIMIT @p0 OFFSET @p1";
        var listing = Translate(usersListing);
        Require(listing.Contains("STRING_AGG(CAST(r.code AS nvarchar(max)), ',')"),
            $"GROUP_CONCAT must gain a separator and an unbounded cast: {listing}");
        Require(!listing.Contains("GROUP_CONCAT"),
            $"No GROUP_CONCAT may survive: {listing}");
        // Without the cast, STRING_AGG returns at most 4000 characters and fails where SQLite's
        // GROUP_CONCAT would have returned everything.
        Require(listing.Contains("nvarchar(max)"),
            $"The aggregate must not be capped at STRING_AGG's 4000 character default: {listing}");

        // An explicit SQLite separator is carried across rather than replaced with a comma.
        var separator = Translate("SELECT GROUP_CONCAT(r.code, '|') FROM t r");
        Require(separator.Contains("STRING_AGG(CAST(r.code AS nvarchar(max)), '|')"),
            $"An explicit separator must be preserved: {separator}");

        // Rejection: STRING_AGG rejects DISTINCT inside it and GROUP_CONCAT has no equivalent that
        // does, so this is left visible rather than concatenating duplicates.
        var distinct = Translate("SELECT GROUP_CONCAT(DISTINCT r.code) FROM t r");
        Require(distinct.Contains("GROUP_CONCAT(DISTINCT"),
            $"DISTINCT inside an aggregate has no STRING_AGG equivalent and must not be silently dropped: {distinct}");

        // Positive case: the word inside a literal is text, not a call.
        var literal = Translate("SELECT * FROM t WHERE note = 'GROUP_CONCAT(x)'");
        Require(literal.Contains("'GROUP_CONCAT(x)'"),
            $"GROUP_CONCAT inside a string literal must survive untouched: {literal}");

        // The two rewrites interact, and the GROUP BY expansion has to recognise GROUP_CONCAT as the
        // aggregate that makes it safe. This listing aggregates nothing else, so when GROUP_CONCAT was
        // missing from that list the select list was never widened and SQL Server rejected the sibling
        // columns with 8120 while the GROUP_CONCAT rewrite itself looked perfectly correct.
        var widened = Translate(listing);
        Require(widened.Contains("GROUP BY u.id, u.username, u.full_name, u.email"),
            $"GROUP_CONCAT must count as an aggregate when deciding to widen the GROUP BY: {widened}");

        // Positive case: a genuinely aggregate-free grouping is still left alone.
        var plain = Translate("SELECT bucket,created_at FROM events GROUP BY bucket");
        Require(plain.Contains("GROUP BY bucket") && !plain.Contains("GROUP BY bucket, created_at"),
            $"A grouping with no aggregate of any kind must not be widened: {plain}");
    }

    private static void OnConflictKeepsOneTuple()
    {
        // The settings upsert. Every value of a three-column insert must stay in one tuple: re-wrapping
        // each value separately produced "(VALUES (@p0), (@p1), (@p2)) AS v(a,b,c)", which SQL Server
        // rejects with "'v' has fewer columns than were specified in the column list".
        var upsert = Translate("INSERT INTO system_settings (key,value_json,updated_by) VALUES (@p0,@p1,@p2) ON CONFLICT(key) DO UPDATE SET value_json=excluded.value_json,updated_by=excluded.updated_by,updated_at=CURRENT_TIMESTAMP");
        Require(upsert.Contains("(VALUES (@p0,@p1,@p2)) AS v([key], value_json, updated_by)"),
            $"The value list must stay a single tuple matching the column list: {upsert}");
        Require(!upsert.Contains("(@p0), (@p1)"),
            $"Re-wrapping each value makes one row per value against a multi-column alias: {upsert}");

        // Both sides of the join carry the key column, so the target side must be qualified. An
        // unqualified reference is ambiguous and SQL Server rejects the whole statement.
        Require(upsert.Contains("ON t.[key] = v.[key]"),
            $"The conflict key must be qualified with the target alias: {upsert}");

        // Positive case: two columns, to show the shape is not tied to three.
        var pair = Translate("INSERT INTO t (a,b) VALUES (@p0,@p1) ON CONFLICT(a) DO UPDATE SET b=excluded.b");
        Require(pair.Contains("(VALUES (@p0,@p1)) AS v(a, b)"),
            $"A two-column upsert must also stay one tuple: {pair}");

        // Positive case: a value containing a comma inside a literal is one value, not two.
        var literal = Translate("INSERT INTO t (a,b) VALUES ('x,y',@p0) ON CONFLICT(a) DO UPDATE SET b=excluded.b");
        Require(literal.Contains("(VALUES ('x,y',@p0)) AS v(a, b)"),
            $"A comma inside a literal must not split the tuple: {literal}");

        // Rejection: an arity that does not match the column list is refused rather than emitted,
        // because T-SQL would reject the derived table outright.
        const string mismatched = "INSERT INTO t (a,b,c) VALUES (@p0,@p1) ON CONFLICT(a) DO UPDATE SET b=excluded.b";
        Require(Translate(mismatched).Contains("ON CONFLICT"),
            $"A value list that does not match the column list must be left visible: {mismatched}");
    }

    private static void DateCallsHandleNestedArguments()
    {
        // These come from the MIS trend query, and both were broken by pattern-matching the arguments.
        // strftime was cut at COALESCE's own parenthesis and had "AS datetime2" spliced into the middle
        // of it; date(COALESCE(...)) was not matched at all and reached SQL Server as a call to a
        // function that does not exist there.
        const string mis =
            "SELECT strftime('%Y-%m',COALESCE(resolved_at,closed_at)) AS bucket FROM grievances g WHERE date(COALESCE(resolved_at,closed_at))>=date(@p0) GROUP BY strftime('%Y-%m',COALESCE(resolved_at,closed_at))";
        var translated = Translate(mis);
        Require(translated.Contains("FORMAT(CAST(COALESCE(resolved_at,closed_at) AS datetime2), 'yyyy-MM')"),
            $"A strftime over a nested argument must wrap the whole argument: {translated}");
        Require(translated.Contains("CAST(COALESCE(resolved_at,closed_at) AS date)>=CAST(@p0 AS date)"),
            $"date over a nested argument must become a cast: {translated}");
        Require(!translated.Contains("b AS datetime2"),
            $"A strftime cast must close after its whole argument: {translated}");

        // Positive case: the simple forms the patterns used to handle must still work.
        var simple = Translate("SELECT strftime('%Y-%m',created_at) FROM t WHERE date(created_at)>=date(@p0) AND datetime(t.at)<=datetime(@p1)");
        Require(simple.Contains("FORMAT(CAST(created_at AS datetime2), 'yyyy-MM')"),
            $"A simple strftime must still become FORMAT: {simple}");
        Require(simple.Contains("CAST(created_at AS date)>=CAST(@p0 AS date)"),
            $"A simple date comparison must still become casts: {simple}");
        Require(simple.Contains("CAST(t.at AS datetime2)<=CAST(@p1 AS datetime2)"),
            $"datetime must cast to datetime2, not date: {simple}");

        // Positive case: the 'now' forms are owned by the earlier rules and keep their DATEADD shape.
        var now = Translate("SELECT date('now','-6 days'),datetime('now','start of month'),julianday('now','+6 hours') FROM t");
        Require(now.Contains("CAST(DATEADD(DAY, -6, SYSUTCDATETIME()) AS date)"),
            $"A date modifier must keep its DATEADD form: {now}");
        Require(now.Contains("CAST(DATEFROMPARTS(YEAR(SYSUTCDATETIME()), MONTH(SYSUTCDATETIME()), 1) AS datetime2)"),
            $"A start-of-month modifier must keep its DATEFROMPARTS form: {now}");

        // Rejection: a format expression that is not a literal has no reliable T-SQL equivalent, because
        // the format is a .NET format string rather than SQLite's.
        var dynamicFormat = Translate("SELECT strftime(@p0, created_at) FROM t");
        Require(dynamicFormat.Contains("strftime(@p0"),
            $"A dynamic format string must be left visible rather than guessed: {dynamicFormat}");

        // Rejection: a modifier form the earlier rules declined is not silently cast.
        var unresolved = Translate("SELECT date('now', @p0 || ' days') FROM t");
        Require(unresolved.Contains("date('now'") && !unresolved.Contains("AS date)"),
            $"An unresolved modifier must not be turned into a cast of the argument list: {unresolved}");
    }

    private static void CurrentTimestampBecomesUtcDateTime()
    {
        // Timestamps live in text columns written as round-trip ISO 8601 with an offset. SQL Server
        // converts a column to the higher-precedence side of a comparison, so comparing that text with
        // T-SQL's CURRENT_TIMESTAMP tries a conversion to datetime, which an offset-bearing string
        // cannot satisfy. datetime2 can, so returning it is what makes the statement run.
        var comparison = Translate("SELECT id FROM case_hearings h WHERE h.scheduled_at>=CURRENT_TIMESTAMP ORDER BY h.scheduled_at");
        Require(comparison.Contains("h.scheduled_at>=SYSUTCDATETIME()"),
            $"CURRENT_TIMESTAMP must become the datetime2-returning UTC clock: {comparison}");
        Require(!comparison.Contains("CURRENT_TIMESTAMP"),
            $"No CURRENT_TIMESTAMP may survive: {comparison}");

        // Positive case: assignment, which the hearing schedule and most audit columns use.
        var assignment = Translate("INSERT INTO t (id,created_at) VALUES (@p0,CURRENT_TIMESTAMP)");
        Require(assignment.Contains("VALUES (@p0,SYSUTCDATETIME())"),
            $"An assigned CURRENT_TIMESTAMP must also become the UTC clock: {assignment}");

        // Positive case: an update, the other common shape.
        var update = Translate("UPDATE t SET updated_at=CURRENT_TIMESTAMP WHERE id=@p0");
        Require(update.Contains("SET updated_at=SYSUTCDATETIME()"),
            $"An updated_at assignment must become the UTC clock: {update}");

        // Positive case: a column whose name merely contains the keyword is untouched.
        var named = Translate("SELECT current_timestamp_label FROM t");
        Require(named.Contains("current_timestamp_label"),
            $"A column whose name contains the keyword must not be rewritten: {named}");

        // Rejection: the keyword inside a literal is text, not an expression.
        var literal = Translate("SELECT * FROM t WHERE note='CURRENT_TIMESTAMP is the default'");
        Require(literal.Contains("'CURRENT_TIMESTAMP is the default'"),
            $"The keyword inside a literal must survive untouched: {literal}");
    }

    private static void InsertOrIgnoreSwallowsSecondaryUniqueViolations()
    {
        // SQLite's OR IGNORE suppresses a uniqueness violation of any constraint. Guarding on the
        // primary key alone does not, because this statement supplies a freshly generated id that can
        // never collide, while the table is also UNIQUE (obligation_id, reminder_type, reminder_day).
        // Every guard passes and the insert then raises 2627, which surfaced as a 409 on the compliance
        // processing job.
        var reminder = Translate("INSERT OR IGNORE INTO compliance_reminders (id,obligation_id,reminder_type,reminder_day,recipient_count) VALUES (@p0,@p1,@p2,@p3,0)");
        Require(reminder.Contains("BEGIN TRY") && reminder.Contains("END TRY"),
            $"The insert must be wrapped so a duplicate-key error can be swallowed: {reminder}");
        Require(reminder.Contains("BEGIN CATCH IF ERROR_NUMBER() NOT IN (2601, 2627) THROW; END CATCH;"),
            $"Only duplicate-key errors may be swallowed; anything else must be rethrown: {reminder}");
        Require(reminder.Contains("INSERT INTO compliance_reminders"),
            $"The insert itself must survive: {reminder}");
        // 2601 is a unique index and 2627 a unique constraint; both are the "OR IGNORE" case.
        Require(reminder.Contains("2601") && reminder.Contains("2627"),
            $"Both unique-index and unique-constraint violations count as ignore: {reminder}");

        // Positive case: the primary key guard is still there and still the cheap path.
        Require(reminder.Contains("IF NOT EXISTS (SELECT 1 FROM compliance_reminders WHERE id = @p0)"),
            $"The primary key guard must remain, since it avoids raising at all: {reminder}");

        // Positive case: the SELECT-sourced form is wrapped too.
        var select = Translate("INSERT OR IGNORE INTO role_permissions (role_id, permission_id) SELECT r.id, p.id FROM roles r CROSS JOIN permissions p WHERE r.code='X' AND p.code='Y'");
        Require(select.Contains("BEGIN TRY") && select.Contains("END CATCH"),
            $"A SELECT-sourced insert must be wrapped the same way: {select}");

        // Rejection: this must not become a blanket catch. A foreign key or NOT NULL failure is a real
        // defect, and swallowing it would write nothing while reporting success.
        Require(reminder.Contains("THROW;"),
            $"A non-duplicate error must be rethrown rather than silently ignored: {reminder}");
        Require(!reminder.Contains("BEGIN CATCH END") && !reminder.Contains("CATCH\n"),
            $"The catch must not be unconditional: {reminder}");
    }

    private static void SubstringIsRewrittenOnlyWhenItIsEquivalent()
    {
        // The two real call sites, verbatim. substr(x,1,n) is the leading window, which is LEFT.
        var leading = Translate("SELECT * FROM notifications WHERE substr(ge.event_code,1,6) <> 'LEGAL_'");
        Require(leading.Contains("LEFT(ge.event_code, 6)"),
            $"substr(x,1,n) must become LEFT(x, n): {leading}");
        Require(!leading.ToLowerInvariant().Contains("substr("),
            $"No substr may survive translation: {leading}");

        var wider = Translate("SELECT substr(t.code,1,11) FROM t");
        Require(wider.Contains("LEFT(t.code, 11)"), $"A longer window must map to LEFT too: {wider}");

        // A start other than one is still one-based in both engines, so SUBSTRING is exact.
        var offset = Translate("SELECT substr(t.code,7,4) FROM t");
        Require(offset.Contains("SUBSTRING(t.code, 7, 4)"),
            $"A non-leading start must map to SUBSTRING with the same one-based offset: {offset}");

        // Positive case for a parameterised start: rewritten, not refused, and not assumed to be 1.
        var parameterised = Translate("SELECT substr(t.code,@p0,4) FROM t");
        Require(parameterised.Contains("SUBSTRING(t.code, @p0, 4)") && !parameterised.Contains("LEFT("),
            $"A parameterised start must keep the general form rather than being assumed to be one: {parameterised}");

        // Positive case for a nested expression as the value: LEFT accepts any expression.
        var nested = Translate("SELECT substr(COALESCE(a.code,b.code),1,6) FROM t");
        Require(nested.Contains("LEFT(COALESCE(a.code,b.code), 6)"),
            $"An expression value must still be split on the top-level commas only: {nested}");

        // Rejection cases. Each is paired with a positive case above, because a block of tests that
        // only asserts refusal also passes against an implementation that refuses everything.
        var negativeStart = Translate("SELECT substr(t.code,-3,2) FROM t");
        Require(negativeStart.Contains("substr(t.code,-3,2)"),
            $"A negative start counts back from the end in SQLite and has no SQL Server equivalent; it must be left visible: {negativeStart}");

        var twoArgument = Translate("SELECT substr(t.code,4) FROM t");
        Require(twoArgument.Contains("substr(t.code,4)"),
            $"The two-argument form has no length and no SQL Server equivalent; it must be left visible: {twoArgument}");

        var expressionStart = Translate("SELECT substr(t.code,LEN(t.code)-3,3) FROM t");
        Require(expressionStart.Contains("substr("),
            $"A start that is an expression could be negative at runtime; it must be left visible: {expressionStart}");

        // The word must not be rewritten where it is only text.
        var literal = Translate("SELECT * FROM t WHERE note = 'call substr(x,1,6)'");
        Require(literal.Contains("'call substr(x,1,6)'"),
            $"A string literal mentioning substr must survive untouched: {literal}");

        // A column merely named like the function, and a longer name with the same prefix.
        var nearMiss = Translate("SELECT substr_count, substring_total FROM t");
        Require(nearMiss.Contains("substr_count, substring_total"),
            $"Identifiers that merely start with substr must not be rewritten: {nearMiss}");
    }

    private static void GroupByExpansionIsConservative()
    {
        var roles = Translate("SELECT r.id,r.organization_id,r.name,COUNT(DISTINCT ur.user_id) AS user_count FROM roles r LEFT JOIN user_roles ur ON ur.role_id=r.id GROUP BY r.id ORDER BY r.name");
        Require(roles.Contains("GROUP BY r.id, r.organization_id, r.name ORDER BY r.name"),
            $"Bare sibling columns must be added before ORDER BY: {roles}");
        Require(roles.Contains("COUNT(DISTINCT ur.user_id) AS user_count"),
            $"Columns inside aggregates must remain untouched: {roles}");

        var orderSibling = Translate("SELECT u.id FROM users u LEFT JOIN grievances g ON g.current_assignee_id=u.id GROUP BY u.id ORDER BY COUNT(g.id),u.full_name LIMIT 1");
        Require(orderSibling.Contains("GROUP BY u.id, u.full_name ORDER BY COUNT(g.id),u.full_name"),
            $"Bare sibling ORDER BY columns must be grouped in aggregate queries: {orderSibling}");

        var orderMixed = Translate("SELECT u.id FROM users u LEFT JOIN grievances g ON g.current_assignee_id=u.id GROUP BY u.id ORDER BY MIN(s.depth),COUNT(g.id),u.full_name LIMIT 1");
        Require(orderMixed.Contains("GROUP BY u.id, u.full_name ORDER BY MIN(s.depth),COUNT(g.id),u.full_name"),
            $"Aggregate and bare ORDER BY terms must be handled independently: {orderMixed}");

        var multi = Translate("SELECT j.id,j.name,COUNT(*) AS total FROM jobs j GROUP BY j.id,j.name HAVING COUNT(*)>0 ORDER BY j.name");
        Require(multi.Contains("GROUP BY j.id,j.name HAVING COUNT(*)>0 ORDER BY j.name"),
            $"Already grouped columns and clause boundaries must be preserved: {multi}");

        var plain = Translate("SELECT bucket,created_at FROM events GROUP BY bucket");
        Require(plain.Contains("GROUP BY bucket") && !plain.Contains("GROUP BY bucket, created_at"),
            $"A non-aggregate GROUP BY must not be expanded: {plain}");

        var expression = Translate("SELECT strftime('%Y-%m',created_at) AS bucket,COUNT(*) AS total FROM events GROUP BY bucket");
        Require(!expression.Contains("GROUP BY bucket,") && expression.Contains("FORMAT("),
            $"Expressions and aliases must not be expanded as bare columns: {expression}");

        var nested = Translate("SELECT x.id,x.name,COUNT(*) AS total FROM (SELECT id,name FROM items GROUP BY id) x GROUP BY x.id");
        Require(nested.Contains("GROUP BY x.id, x.name") && nested.Contains("FROM (SELECT id,name FROM items GROUP BY id) x"),
            $"Only the outer GROUP BY may expand: {nested}");

        var literal = Translate("SELECT t.id,t.name,COUNT(*) AS total FROM t WHERE t.note='GROUP BY hidden, comma' GROUP BY t.id");
        Require(literal.Contains("GROUP BY t.id, t.name") && literal.Contains("'GROUP BY hidden, comma'"),
            $"Keywords and commas inside literals must not affect the rewrite: {literal}");

        // An ORDER BY term that names a select-list alias must not be added to GROUP BY. SQL Server
        // resolves the alias itself, and grouping by it asks for a column that does not exist. This is
        // the shape of every dashboard summary: "COUNT(*) AS value ... ORDER BY value DESC".
        var aliasOrder = Translate("SELECT g.status AS name,COUNT(*) AS value FROM grievances g GROUP BY g.status ORDER BY value DESC");
        Require(aliasOrder.Contains("GROUP BY g.status ORDER BY [value] DESC"),
            $"An aliased ORDER BY term must not be forced into GROUP BY: {aliasOrder}");
        Require(!aliasOrder.Contains("GROUP BY g.status, [value]"),
            $"Adding an alias to GROUP BY asks SQL Server for a column that does not exist: {aliasOrder}");

        // Same shape with an aggregate aliased for a different name, which is the case that surfaced it.
        var totalOrder = Translate("SELECT j.name AS jurisdictionName,COUNT(g.id) AS total FROM jurisdiction_units j GROUP BY j.id,j.name ORDER BY total DESC LIMIT 10");
        Require(totalOrder.Contains("GROUP BY j.id,j.name ORDER BY total DESC"),
            $"An aggregate alias in ORDER BY must be left to alias resolution: {totalOrder}");
        Require(!totalOrder.Contains("GROUP BY j.id,j.name, total"),
            $"An aggregate alias must never be forced into GROUP BY: {totalOrder}");

        // A qualified ORDER BY term is always a real column, so it is still grouped even when it is
        // not selected. This is the sibling-column case the expansion exists for.
        var qualifiedOrder = Translate("SELECT u.id FROM users u LEFT JOIN grievances g ON g.current_assignee_id=u.id GROUP BY u.id ORDER BY u.full_name DESC");
        Require(qualifiedOrder.Contains("GROUP BY u.id, u.full_name ORDER BY u.full_name DESC"),
            $"A qualified sibling ORDER BY term must be grouped even when unselected: {qualifiedOrder}");

        // The literal, non-aggregate GROUP BY must still be left alone even with an ORDER BY present.
        var plainOrder = Translate("SELECT bucket,COUNT(*) AS n FROM events GROUP BY bucket ORDER BY bucket");
        Require(plainOrder.Contains("GROUP BY bucket ORDER BY"),
            $"An already sufficient GROUP BY must not be widened: {plainOrder}");
    }

    private static void SimpleRewrites()
    {
        Require(Translate("WITH RECURSIVE t(n) AS (SELECT 1) SELECT * FROM t").StartsWith("WITH t(n)"),
            "WITH RECURSIVE must lose the RECURSIVE keyword.");
        Require(Translate("SELECT GROUP_CONCAT(x) FROM t").Contains("STRING_AGG(CAST(x AS nvarchar(max)), ',')"),
            "GROUP_CONCAT must become STRING_AGG with a separator and an unbounded cast.");

        // A keyword inside a string literal or a bracketed identifier is not a keyword.
        var literal = Translate("SELECT 'LIMIT 5' AS note FROM t");
        Require(literal.Contains("'LIMIT 5'"), $"A LIMIT inside a string literal must be left alone: {literal}");
        var bracketed = Translate("SELECT [LIMIT] FROM t");
        Require(bracketed.Contains("[LIMIT]"), $"A bracketed identifier must be left alone: {bracketed}");
    }

    private static void Require(bool condition, string message)
    {
        if (!condition) throw new InvalidOperationException(message);
    }
}
