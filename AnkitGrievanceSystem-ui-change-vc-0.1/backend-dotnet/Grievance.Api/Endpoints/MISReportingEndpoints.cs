using System.Globalization;
using System.Text;
using ClosedXML.Excel;

namespace Grievance.Api.Endpoints;

public static class MISReportingEndpoints
{
    private sealed record Scope(string Where, object?[] Values);
    private sealed record Window(string Period, string From, string To);
    private sealed record ExportRow(string Section, string Metric, string Value, string Detail);
    private sealed record Snapshot(
        Window Window,
        Dictionary<string, object?> Grievances,
        List<Dictionary<string, object?>> Trend,
        List<Dictionary<string, object?>> ByStatus,
        List<Dictionary<string, object?>> ByJurisdiction,
        List<Dictionary<string, object?>> ByCategory,
        List<Dictionary<string, object?>> Officers,
        Dictionary<string, object?> LegalCases,
        Dictionary<string, object?> Hearings,
        List<Dictionary<string, object?>> UpcomingHearings,
        Dictionary<string, object?>? Compliance,
        bool CaseManagementAccess,
        bool LegalManagementAccess,
        bool ComplianceManagementAccess);

    public static void MapMISReportingEndpoints(this IEndpointRouteBuilder app)
    {
        var reports = app.MapGroup("/api/v1/reports").WithTags("MIS Reports");
        reports.MapGet("/mis", Summary);
        reports.MapGet("/mis.csv", Csv);
        reports.MapGet("/mis.xlsx", Xlsx);
        reports.MapGet("/mis.pdf", Pdf);
    }

    private static IResult Summary(HttpContext c, AuthService auth, IDb db)
        => ApiResults.Ok(Serialize(Build(c, auth.RequireInternal(c, "REPORT_VIEW"), db)));

    private static IResult Csv(HttpContext c, AuthService auth, IDb db, AuditService audit)
    {
        var report = Build(c, auth.RequireInternal(c, "REPORT_EXPORT"), db);
        var rows = Flatten(report);
        var text = new StringBuilder("Section,Metric,Value,Detail\n");
        foreach (var row in rows)
            text.AppendLine(string.Join(',', new[] { row.Section, row.Metric, row.Value, row.Detail }.Select(Quote)));
        audit.Write(c, "MIS_EXPORT_CSV", "REPORT", null, newValue: new { rows = rows.Count, report.Window.Period });
        return Results.File(Encoding.UTF8.GetBytes(text.ToString()), "text/csv; charset=utf-8", "mis-report.csv");
    }

    private static IResult Xlsx(HttpContext c, AuthService auth, IDb db, AuditService audit)
    {
        var report = Build(c, auth.RequireInternal(c, "REPORT_EXPORT"), db);
        var rows = Flatten(report);
        using var workbook = new XLWorkbook();
        var sheet = workbook.Worksheets.Add("MIS");
        var headers = new[] { "Section", "Metric", "Value", "Detail" };
        for (var x = 0; x < headers.Length; x++) sheet.Cell(1, x + 1).Value = headers[x];
        for (var y = 0; y < rows.Count; y++)
        {
            sheet.Cell(y + 2, 1).Value = rows[y].Section;
            sheet.Cell(y + 2, 2).Value = rows[y].Metric;
            sheet.Cell(y + 2, 3).Value = rows[y].Value;
            sheet.Cell(y + 2, 4).Value = rows[y].Detail;
        }
        sheet.Row(1).Style.Font.Bold = true;
        sheet.SheetView.FreezeRows(1);
        sheet.RangeUsed()?.SetAutoFilter();
        sheet.Columns().AdjustToContents();
        foreach (var column in sheet.ColumnsUsed()) column.Width = Math.Clamp(column.Width, 10, 55);
        using var stream = new MemoryStream();
        workbook.SaveAs(stream);
        audit.Write(c, "MIS_EXPORT_XLSX", "REPORT", null, newValue: new { rows = rows.Count, report.Window.Period });
        return Results.File(stream.ToArray(), "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", "mis-report.xlsx");
    }

    private static IResult Pdf(HttpContext c, AuthService auth, IDb db, AuditService audit)
    {
        var report = Build(c, auth.RequireInternal(c, "REPORT_EXPORT"), db);
        var rows = Flatten(report).Take(600);
        var lines = new List<string>
        {
            "Management Information System (MIS) Report",
            $"Period: {report.Window.Period}",
            $"Range: {report.Window.From} to {report.Window.To}",
            $"Generated: {DateTimeOffset.UtcNow.ToString("O", CultureInfo.InvariantCulture)}",
            string.Empty
        };
        lines.AddRange(rows.Select(x => $"{x.Section} | {x.Metric}: {x.Value}{(x.Detail.Length == 0 ? string.Empty : " - " + x.Detail)}"));
        var bytes = SimplePdf.Create(lines);
        audit.Write(c, "MIS_EXPORT_PDF", "REPORT", null, newValue: new { report.Window.Period });
        return Results.File(bytes, "application/pdf", "mis-report.pdf");
    }

    private static Snapshot Build(HttpContext c, Actor actor, IDb db)
    {
        var window = ResolveWindow(c.Request.Query);
        var legalManagementEnabled = OptionalModuleSettings.IsEnabled(db, OptionalModuleSettings.LegalManagement);
        var complianceManagementEnabled = OptionalModuleSettings.IsEnabled(db, OptionalModuleSettings.ComplianceManagement);
        var caseManagementAccess = actor.Has("CASEMGMT_VIEW_ASSIGNED") || actor.Has("CASEMGMT_VIEW_JURISDICTION") || actor.Has("CASEMGMT_VIEW_STATE");
        var legalManagementAccess = legalManagementEnabled &&
            (actor.Has("LEGAL_VIEW_ASSIGNED") || actor.Has("LEGAL_VIEW_JURISDICTION") || actor.Has("LEGAL_VIEW_STATE"));
        var complianceManagementAccess = complianceManagementEnabled &&
            (actor.Has("COMPLIANCE_VIEW_ASSIGNED") || actor.Has("COMPLIANCE_VIEW_JURISDICTION") || actor.Has("COMPLIANCE_VIEW_STATE"));
        var grievanceScope = GrievanceScope(c, actor);
        var dateValues = grievanceScope.Values.Concat(new object?[] { window.From, window.To }).ToArray();
        var grievances = db.One($"""
            SELECT COUNT(*) AS total,
              SUM(CASE WHEN g.status NOT IN ('RESOLVED','CLOSED','REJECTED') THEN 1 ELSE 0 END) AS pending,
              SUM(CASE WHEN g.status='RESOLVED' THEN 1 ELSE 0 END) AS resolved,
              SUM(CASE WHEN g.status='CLOSED' THEN 1 ELSE 0 END) AS closed,
              SUM(CASE WHEN g.status='REJECTED' THEN 1 ELSE 0 END) AS rejected,
              SUM(CASE WHEN julianday(g.sla_due_at)<julianday('now') AND g.status NOT IN ('RESOLVED','CLOSED','REJECTED') THEN 1 ELSE 0 END) AS slaBreached,
              SUM(CASE WHEN g.escalation_level>0 THEN 1 ELSE 0 END) AS escalated,
              ROUND(100.0*SUM(CASE WHEN g.status IN ('RESOLVED','CLOSED') THEN 1 ELSE 0 END)/NULLIF(COUNT(*),0),2) AS disposalRate
            FROM grievances g WHERE {grievanceScope.Where} AND date(g.created_at)>=date(?) AND date(g.created_at)<=date(?)
            """, dateValues) ?? new Dictionary<string, object?>();

        var format = window.Period switch { "day" => "%Y-%m-%d", "year" => "%Y", _ => "%Y-%m" };
        var bucketName = window.Period switch { "day" => "day", "year" => "year", _ => "month" };
        var trend = db.All($"""
            WITH scoped AS (SELECT g.* FROM grievances g WHERE {grievanceScope.Where}),
            activity AS (
              SELECT strftime('{format}',created_at) AS bucket,COUNT(*) AS created,0 AS disposed,0 AS escalated
              FROM scoped WHERE date(created_at)>=date(?) AND date(created_at)<=date(?) GROUP BY strftime('{format}',created_at)
              UNION ALL
              SELECT strftime('{format}',COALESCE(resolved_at,closed_at)) AS bucket,0 AS created,COUNT(*) AS disposed,0 AS escalated
              FROM scoped WHERE COALESCE(resolved_at,closed_at) IS NOT NULL AND date(COALESCE(resolved_at,closed_at))>=date(?) AND date(COALESCE(resolved_at,closed_at))<=date(?) GROUP BY strftime('{format}',COALESCE(resolved_at,closed_at))
              UNION ALL
              SELECT strftime('{format}',h.created_at) AS bucket,0 AS created,0 AS disposed,COUNT(*) AS escalated
              FROM grievance_history h JOIN scoped g ON g.id=h.grievance_id
              WHERE h.event_type LIKE '%ESCALAT%' AND date(h.created_at)>=date(?) AND date(h.created_at)<=date(?) GROUP BY strftime('{format}',h.created_at)
            )
            SELECT bucket AS period,SUM(created) AS created,SUM(disposed) AS disposed,SUM(escalated) AS escalated
            FROM activity WHERE bucket IS NOT NULL GROUP BY bucket ORDER BY bucket
            """, grievanceScope.Values.Concat(new object?[] { window.From, window.To, window.From, window.To, window.From, window.To }).ToArray())
            .Select(row => { row[bucketName] = row["period"]; row.Remove("period"); return row; }).ToList();

        var byStatus = db.All($"SELECT g.status AS name,COUNT(*) AS total FROM grievances g WHERE {grievanceScope.Where} AND date(g.created_at)>=date(?) AND date(g.created_at)<=date(?) GROUP BY g.status ORDER BY total DESC", dateValues);
        var byJurisdiction = db.All($"""
            SELECT j.id AS jurisdictionId,j.name AS jurisdictionName,COUNT(*) AS total,
              SUM(CASE WHEN g.status IN ('RESOLVED','CLOSED') THEN 1 ELSE 0 END) AS disposed,
              SUM(CASE WHEN g.status NOT IN ('RESOLVED','CLOSED','REJECTED') THEN 1 ELSE 0 END) AS pending,
              SUM(CASE WHEN julianday(g.sla_due_at)<julianday('now') AND g.status NOT IN ('RESOLVED','CLOSED','REJECTED') THEN 1 ELSE 0 END) AS slaBreached
            FROM grievances g JOIN jurisdiction_units j ON j.id=g.jurisdiction_id
            WHERE {grievanceScope.Where} AND date(g.created_at)>=date(?) AND date(g.created_at)<=date(?)
            GROUP BY j.id,j.name ORDER BY total DESC LIMIT 50
            """, dateValues);
        var byCategory = db.All($"""
            SELECT c.id AS categoryId,c.name AS categoryName,COUNT(*) AS total,
              SUM(CASE WHEN g.status IN ('RESOLVED','CLOSED') THEN 1 ELSE 0 END) AS disposed,
              SUM(CASE WHEN g.status NOT IN ('RESOLVED','CLOSED','REJECTED') THEN 1 ELSE 0 END) AS pending
            FROM grievances g JOIN categories c ON c.id=g.category_id
            WHERE {grievanceScope.Where} AND date(g.created_at)>=date(?) AND date(g.created_at)<=date(?)
            GROUP BY c.id,c.name ORDER BY total DESC LIMIT 50
            """, dateValues);

        var officers = new List<Dictionary<string, object?>>();
        if (actor.Has("CASE_VIEW_STATE") || actor.Has("CASE_VIEW_JURISDICTION") || actor.Has("CASE_VIEW_ASSIGNED"))
            officers = db.All($"""
                SELECT u.id AS officerId,u.full_name AS officerName,d.name AS designation,COUNT(g.id) AS assigned,
                  SUM(CASE WHEN g.status IN ('RESOLVED','CLOSED') THEN 1 ELSE 0 END) AS disposed,
                  SUM(CASE WHEN g.status NOT IN ('RESOLVED','CLOSED','REJECTED') THEN 1 ELSE 0 END) AS pending,
                  SUM(CASE WHEN g.escalation_level>0 THEN 1 ELSE 0 END) AS escalated
                FROM users u JOIN designations d ON d.id=u.designation_id
                JOIN grievances g ON g.current_assignee_id=u.id AND {grievanceScope.Where}
                WHERE date(g.created_at)>=date(?) AND date(g.created_at)<=date(?)
                  AND (?=1 OR NOT EXISTS (SELECT 1 FROM user_roles ur JOIN roles r ON r.id=ur.role_id WHERE ur.user_id=u.id AND r.is_protected=1))
                GROUP BY u.id,u.full_name,d.name ORDER BY pending DESC,disposed DESC,u.full_name LIMIT 50
                """, grievanceScope.Values.Concat(new object?[] { window.From, window.To, actor.IsProtected ? 1 : 0 }).ToArray());

        var legalScope = LegalScope(actor, c.Request.Query, legalManagementEnabled);
        var legalValues = legalScope.Values.Concat(new object?[] { window.From, window.To }).ToArray();
        var hearingFrom = ParseDate(c.Request.Query["hearingDateFrom"].FirstOrDefault(), DateOnly.ParseExact(window.From, "yyyy-MM-dd", CultureInfo.InvariantCulture), "hearingDateFrom").ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
        var hearingTo = ParseDate(c.Request.Query["hearingDateTo"].FirstOrDefault(), DateOnly.ParseExact(window.To, "yyyy-MM-dd", CultureInfo.InvariantCulture), "hearingDateTo").ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
        var hearingValues = legalScope.Values.Concat(new object?[] { hearingFrom, hearingTo }).ToArray();
        var legalCases = db.One($"""
            SELECT COUNT(*) AS total,SUM(CASE WHEN lc.status IN ('OPEN','ACTIVE','IN_PROGRESS') THEN 1 ELSE 0 END) AS active,
              SUM(CASE WHEN lc.status IN ('CLOSED','DISPOSED','COMPLETED') THEN 1 ELSE 0 END) AS disposed
            FROM legal_cases lc WHERE {legalScope.Where} AND date(lc.created_at)>=date(?) AND date(lc.created_at)<=date(?)
            """, legalValues) ?? new Dictionary<string, object?>();

        var hearings = db.One($"""
            SELECT COUNT(*) AS total,
              SUM(CASE WHEN h.status IN ('SCHEDULED','ADJOURNED') AND date(h.scheduled_at)>=date('now') THEN 1 ELSE 0 END) AS upcoming,
              SUM(CASE WHEN h.status='COMPLETED' THEN 1 ELSE 0 END) AS completed,
              SUM(CASE WHEN h.mode='ONLINE' THEN 1 ELSE 0 END) AS online
            FROM case_hearings h JOIN legal_cases lc ON lc.id=h.legal_case_id
            WHERE {legalScope.Where} AND date(h.scheduled_at)>=date(?) AND date(h.scheduled_at)<=date(?)
            """, hearingValues) ?? new Dictionary<string, object?>();

        var upcomingHearings = db.All($"""
            SELECT h.id,h.title,h.scheduled_at AS scheduledAt,h.mode,h.status,lc.id AS legalCaseId,
              lc.case_number AS caseNumber,lc.title AS caseTitle,j.name AS jurisdictionName
            FROM case_hearings h JOIN legal_cases lc ON lc.id=h.legal_case_id JOIN jurisdiction_units j ON j.id=lc.jurisdiction_id
            WHERE {legalScope.Where} AND h.status IN ('SCHEDULED','ADJOURNED') AND date(h.scheduled_at)>=date(?) AND date(h.scheduled_at)<=date(?)
            ORDER BY h.scheduled_at LIMIT 100
            """, hearingValues);

        Dictionary<string, object?>? compliance = null;
        if (complianceManagementAccess)
        {
            var scope = ComplianceScope(actor, c.Request.Query);
            compliance = db.One($"""
                SELECT COUNT(*) AS total,SUM(CASE WHEN o.status NOT IN ('COMPLIED','CLOSED','CANCELLED') THEN 1 ELSE 0 END) AS active,
                  SUM(CASE WHEN julianday(o.due_date)<julianday('now') AND o.status NOT IN ('COMPLIED','CLOSED','CANCELLED') THEN 1 ELSE 0 END) AS overdue,
                  SUM(CASE WHEN o.status='ESCALATED' THEN 1 ELSE 0 END) AS escalated,
                  SUM(CASE WHEN o.contempt_candidate=1 AND o.contempt_review_status IN ('FLAGGED','UNDER_REVIEW') THEN 1 ELSE 0 END) AS contemptCandidates
                FROM compliance_obligations o JOIN legal_cases lc ON lc.id=o.legal_case_id
                WHERE {scope.Where} AND date(o.created_at)>=date(?) AND date(o.created_at)<=date(?)
                """, scope.Values.Concat(new object?[] { window.From, window.To }).ToArray()) ?? new Dictionary<string, object?>();
        }
        return new Snapshot(window, grievances, trend, byStatus, byJurisdiction, byCategory, officers, legalCases, hearings, upcomingHearings, compliance, caseManagementAccess, legalManagementAccess, complianceManagementAccess);
    }

    private static object Serialize(Snapshot report) => new
    {
        generatedAt = DateTimeOffset.UtcNow,
        period = report.Window.Period,
        dateFrom = report.Window.From,
        dateTo = report.Window.To,
        grievances = new { summary = report.Grievances, trend = report.Trend, byStatus = report.ByStatus, byJurisdiction = report.ByJurisdiction, byCategory = report.ByCategory, officerPerformance = report.Officers },
        legalCases = report.LegalCases,
        hearings = new { summary = report.Hearings, upcoming = report.UpcomingHearings },
        compliance = report.Compliance,
        modules = new { caseManagement = report.CaseManagementAccess, legalManagement = report.LegalManagementAccess, complianceManagement = report.ComplianceManagementAccess }
    };

    private static List<ExportRow> Flatten(Snapshot report)
    {
        var rows = new List<ExportRow>();
        void Add(string section, IReadOnlyDictionary<string, object?> values)
        {
            foreach (var item in values)
                rows.Add(new ExportRow(section, item.Key, Convert.ToString(item.Value, CultureInfo.InvariantCulture) ?? string.Empty, string.Empty));
        }
        Add("Grievances", report.Grievances);
        Add("Legal cases", report.LegalCases);
        Add("Hearings", report.Hearings);
        if (report.Compliance is not null) Add("Compliance", report.Compliance);
        foreach (var item in report.Trend)
            rows.Add(new ExportRow("Trend", Text(item, report.Window.Period switch { "day" => "day", "year" => "year", _ => "month" }), "Created=" + Text(item, "created"), "Disposed=" + Text(item, "disposed") + "; Escalated=" + Text(item, "escalated")));
        foreach (var item in report.ByStatus) rows.Add(new ExportRow("Status", Text(item, "name"), Text(item, "total"), string.Empty));
        foreach (var item in report.ByJurisdiction) rows.Add(new ExportRow("Jurisdiction", Text(item, "jurisdictionName"), Text(item, "total"), "Disposed=" + Text(item, "disposed") + "; Pending=" + Text(item, "pending") + "; SLA breached=" + Text(item, "slaBreached")));
        foreach (var item in report.ByCategory) rows.Add(new ExportRow("Category", Text(item, "categoryName"), Text(item, "total"), "Disposed=" + Text(item, "disposed") + "; Pending=" + Text(item, "pending")));
        foreach (var item in report.Officers) rows.Add(new ExportRow("Officer", Text(item, "officerName"), "Assigned=" + Text(item, "assigned"), "Disposed=" + Text(item, "disposed") + "; Pending=" + Text(item, "pending") + "; Escalated=" + Text(item, "escalated")));
        foreach (var item in report.UpcomingHearings) rows.Add(new ExportRow("Upcoming hearing", Text(item, "caseNumber") + " — " + Text(item, "title"), Text(item, "scheduledAt"), Text(item, "jurisdictionName") + "; " + Text(item, "mode") + "; " + Text(item, "status")));
        return rows;
    }

    private static Scope GrievanceScope(HttpContext c, Actor actor)
    {
        var where = new List<string>(); var values = new List<object?>();
        if (!actor.IsProtected) { if (actor.OrganizationId is null) where.Add("0=1"); else { where.Add("g.organization_id=?"); values.Add(actor.OrganizationId); } }
        if (actor.Has("CASE_VIEW_STATE")) { }
        else if (actor.Has("CASE_VIEW_JURISDICTION") && actor.JurisdictionId is not null)
        {
            where.Add("g.jurisdiction_id IN (WITH RECURSIVE descendants(id) AS (SELECT id FROM jurisdiction_units WHERE id=? UNION ALL SELECT j.id FROM jurisdiction_units j JOIN descendants d ON j.parent_id=d.id) SELECT id FROM descendants)");
            values.Add(actor.JurisdictionId);
        }
        else if (actor.Has("CASE_VIEW_ASSIGNED")) { where.Add("g.current_assignee_id=?"); values.Add(actor.Sub); }
        else where.Add("0=1");
        AddJurisdiction(c.Request.Query, "g.jurisdiction_id", where, values);
        AddOptional(c, "status", "g.status", where, values);
        AddOptional(c, "categoryId", "g.category_id", where, values);
        AddOptional(c, "priorityId", "g.priority_id", where, values);
        AddOptional(c, "assigneeId", "g.current_assignee_id", where, values);
        if (string.Equals(c.Request.Query["slaStatus"].FirstOrDefault(), "BREACHED", StringComparison.OrdinalIgnoreCase))
            where.Add("julianday(g.sla_due_at)<julianday('now') AND g.status NOT IN ('RESOLVED','CLOSED','REJECTED')");
        var search = c.Request.Query["search"].FirstOrDefault();
        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = "%" + search.Trim() + "%";
            where.Add("(g.reference_no LIKE ? OR g.title LIKE ? OR g.requester_name LIKE ? OR g.requester_mobile LIKE ?)");
            values.AddRange([term, term, term, term]);
        }
        return new Scope(string.Join(" AND ", where.Count == 0 ? ["1=1"] : where), values.ToArray());
    }

    private static Scope LegalScope(Actor actor, IQueryCollection query, bool legalManagementEnabled)
    {
        var where = new List<string>(); var values = new List<object?>();
        if (!actor.IsProtected) { if (actor.OrganizationId is null) where.Add("0=1"); else { where.Add("lc.organization_id=?"); values.Add(actor.OrganizationId); } }
        if (actor.Has("CASEMGMT_VIEW_STATE") || (legalManagementEnabled && actor.Has("LEGAL_VIEW_STATE"))) { }
        else if ((actor.Has("CASEMGMT_VIEW_JURISDICTION") || (legalManagementEnabled && actor.Has("LEGAL_VIEW_JURISDICTION"))) && actor.JurisdictionId is not null)
        {
            where.Add("lc.jurisdiction_id IN (WITH RECURSIVE descendants(id) AS (SELECT id FROM jurisdiction_units WHERE id=? UNION ALL SELECT j.id FROM jurisdiction_units j JOIN descendants d ON j.parent_id=d.id) SELECT id FROM descendants)");
            values.Add(actor.JurisdictionId);
        }
        else if (legalManagementEnabled && actor.Has("LEGAL_VIEW_ASSIGNED"))
        {
            where.Add("EXISTS (SELECT 1 FROM legal_case_adviser_assignments aa JOIN legal_advisers adv ON adv.id=aa.legal_adviser_id WHERE aa.legal_case_id=lc.id AND aa.status IN ('ACTIVE','COMPLETED','CLOSED') AND adv.user_id=? AND adv.is_active=1)");
            values.Add(actor.Sub);
        }
        else if (actor.Has("CASEMGMT_VIEW_ASSIGNED")) { where.Add("(lc.current_assignee_id=? OR lc.created_by_internal_user_id=?)"); values.Add(actor.Sub); values.Add(actor.Sub); }
        else where.Add("0=1");
        AddJurisdiction(query, "lc.jurisdiction_id", where, values);
        return new Scope(string.Join(" AND ", where.Count == 0 ? ["1=1"] : where), values.ToArray());
    }

    private static Scope ComplianceScope(Actor actor, IQueryCollection query)
    {
        var where = new List<string>(); var values = new List<object?>();
        if (!actor.IsProtected) { if (actor.OrganizationId is null) where.Add("0=1"); else { where.Add("o.organization_id=?"); values.Add(actor.OrganizationId); } }
        if (actor.Has("COMPLIANCE_VIEW_STATE")) { }
        else if (actor.Has("COMPLIANCE_VIEW_JURISDICTION") && actor.JurisdictionId is not null)
        {
            where.Add("o.jurisdiction_id IN (WITH RECURSIVE descendants(id) AS (SELECT id FROM jurisdiction_units WHERE id=? UNION ALL SELECT j.id FROM jurisdiction_units j JOIN descendants d ON j.parent_id=d.id) SELECT id FROM descendants)");
            values.Add(actor.JurisdictionId);
        }
        else if (actor.Has("COMPLIANCE_VIEW_ASSIGNED"))
        {
            where.Add("EXISTS (SELECT 1 FROM legal_case_adviser_assignments aa JOIN legal_advisers adv ON adv.id=aa.legal_adviser_id WHERE aa.legal_case_id=o.legal_case_id AND aa.status IN ('ACTIVE','COMPLETED','CLOSED') AND adv.user_id=? AND adv.is_active=1)");
            values.Add(actor.Sub);
        }
        else where.Add("0=1");
        AddJurisdiction(query, "o.jurisdiction_id", where, values);
        return new Scope(string.Join(" AND ", where.Count == 0 ? ["1=1"] : where), values.ToArray());
    }

    private static void AddJurisdiction(IQueryCollection query, string column, List<string> where, List<object?> values)
    {
        var id = query["jurisdictionId"].FirstOrDefault();
        if (string.IsNullOrWhiteSpace(id)) return;
        where.Add($"{column} IN (WITH RECURSIVE descendants(id) AS (SELECT id FROM jurisdiction_units WHERE id=? UNION ALL SELECT j.id FROM jurisdiction_units j JOIN descendants d ON j.parent_id=d.id) SELECT id FROM descendants)");
        values.Add(id);
    }

    private static void AddOptional(HttpContext c, string name, string column, List<string> where, List<object?> values)
    {
        var value = c.Request.Query[name].FirstOrDefault();
        if (!string.IsNullOrWhiteSpace(value)) { where.Add(column + "=?"); values.Add(value); }
    }

    private static Window ResolveWindow(IQueryCollection query)
    {
        var period = query["period"].FirstOrDefault()?.Trim().ToLowerInvariant();
        if (period is not ("day" or "month" or "year")) period = "month";
        var today = DateOnly.FromDateTime(DateTime.UtcNow);
        var defaultFrom = period switch { "day" => today.AddDays(-29), "year" => new DateOnly(today.Year - 4, 1, 1), _ => new DateOnly(today.Year, today.Month, 1).AddMonths(-11) };
        var from = ParseDate(query["dateFrom"].FirstOrDefault(), defaultFrom, "dateFrom");
        var to = ParseDate(query["dateTo"].FirstOrDefault(), today, "dateTo");
        if (from > to) throw AppException.Validation(new { dateFrom = new[] { "The start date must be on or before the end date." } });
        return new Window(period, from.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture), to.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture));
    }

    private static DateOnly ParseDate(string? value, DateOnly fallback, string field)
    {
        if (string.IsNullOrWhiteSpace(value)) return fallback;
        if (DateOnly.TryParseExact(value, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var parsed)) return parsed;
        throw AppException.Validation(new Dictionary<string, string[]> { [field] = ["Use YYYY-MM-DD date format."] });
    }

    private static string Text(IReadOnlyDictionary<string, object?> row, string key)
        => Convert.ToString(row.GetValueOrDefault(key), CultureInfo.InvariantCulture) ?? string.Empty;

    private static string Quote(string value) => "\"" + value.Replace("\"", "\"\"", StringComparison.Ordinal) + "\"";
}
