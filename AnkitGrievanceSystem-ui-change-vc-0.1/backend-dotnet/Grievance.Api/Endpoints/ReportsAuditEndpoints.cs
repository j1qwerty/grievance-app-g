using System.Globalization;
using System.Text;
using ClosedXML.Excel;

namespace Grievance.Api.Endpoints;

public static class ReportsAuditEndpoints
{
    public static void MapReportsAuditEndpoints(this IEndpointRouteBuilder app)
    {
        var reports = app.MapGroup("/api/v1/reports").WithTags("Reports");
        reports.MapGet("/cases", Cases);
        reports.MapGet("/summary", Summary);
        reports.MapGet("/cases.csv", Csv);
        reports.MapGet("/cases.xlsx", Xlsx);
        reports.MapGet("/cases.pdf", Pdf);
        reports.MapGet("/schedules", ListSchedules);
        reports.MapPost("/schedules", CreateSchedule);
        reports.MapPatch("/schedules/{id}", UpdateSchedule);
        reports.MapPost("/schedules/{id}/run", RunSchedule);
        app.MapPost("/api/v1/admin/jobs/scheduled-reports/run", RunDueSchedules).WithTags("Jobs");
        app.MapGet("/api/v1/admin/audit-logs", AuditLogs).WithTags("Audit");
    }

    private sealed record Filter(string Where, object?[] Values);
    private static Filter BuildFilter(HttpContext c, Actor actor)
    {
        var where = new List<string>(); var values = new List<object?>();
        if (actor.Has("CASE_VIEW_STATE")) where.Add("1=1"); else if (actor.Has("CASE_VIEW_JURISDICTION")) { where.Add("g.jurisdiction_id=?"); values.Add(actor.JurisdictionId); } else { where.Add("g.current_assignee_id=?"); values.Add(actor.Sub); }
        foreach (var (item, column) in new[] { ("status", "g.status"), ("jurisdictionId", "g.jurisdiction_id"), ("categoryId", "g.category_id"), ("priorityId", "g.priority_id"), ("assigneeId", "g.current_assignee_id") }) if (c.Request.Query.Value(item) is string v) { where.Add($"{column}=?"); values.Add(v); }
        if (c.Request.Query.Value("dateFrom") is string from) { where.Add("date(g.created_at)>=date(?)"); values.Add(from); }
        if (c.Request.Query.Value("dateTo") is string to) { where.Add("date(g.created_at)<=date(?)"); values.Add(to); }
        if (c.Request.Query.Value("slaStatus") == "BREACHED") where.Add("julianday(g.sla_due_at)<julianday('now') AND g.status NOT IN ('RESOLVED','CLOSED','REJECTED')");
        if (c.Request.Query.Value("search") is string search)
        {
            var term = "%" + search.Trim() + "%";
            where.Add("(g.reference_no LIKE ? OR g.title LIKE ? OR g.requester_name LIKE ? OR g.requester_mobile LIKE ? OR EXISTS (SELECT 1 FROM users su WHERE su.id=g.current_assignee_id AND su.full_name LIKE ?))");
            values.AddRange([term, term, term, term, term]);
        }
        return new Filter(string.Join(" AND ", where), values.ToArray());
    }
    private static List<Dictionary<string, object?>> ExportRows(HttpContext c, Actor actor, IDb db, CaseService cases)
    { var f = BuildFilter(c, actor); var values = new List<object?> { cases.IsProtectedUser(actor.Sub) ? 1 : 0 }; values.AddRange(f.Values); return db.All($"SELECT g.reference_no AS referenceNo,g.title,g.requester_name AS requesterName,g.requester_mobile AS requesterMobile,g.status,j.name AS jurisdiction,c.name AS category,p.name AS priority,CASE WHEN ?=0 AND EXISTS (SELECT 1 FROM user_roles pur JOIN roles pr ON pr.id=pur.role_id WHERE pur.user_id=u.id AND pr.is_protected=1) THEN NULL ELSE u.full_name END AS assignee,g.sla_due_at AS slaDueAt,g.escalation_level AS escalationLevel,g.created_at AS createdAt,g.resolved_at AS resolvedAt,g.closed_at AS closedAt FROM grievances g JOIN jurisdiction_units j ON j.id=g.jurisdiction_id JOIN categories c ON c.id=g.category_id JOIN priorities p ON p.id=g.priority_id LEFT JOIN users u ON u.id=g.current_assignee_id WHERE {f.Where} ORDER BY g.created_at DESC", values.ToArray()); }

    private static IResult Cases(HttpContext c, AuthService auth, IDb db, CaseService cases)
    { var actor = auth.RequireInternal(c, "REPORT_VIEW"); var f = BuildFilter(c, actor); var (page, pageSize, offset) = RequestHelpers.Pagination(c.Request.Query); var total = db.Long($"SELECT COUNT(*) FROM grievances g WHERE {f.Where}", f.Values); var values = new List<object?> { cases.IsProtectedUser(actor.Sub) ? 1 : 0 }; values.AddRange(f.Values); values.Add(pageSize); values.Add(offset); var items = db.All($"SELECT g.id,g.reference_no AS referenceNo,g.title,g.status,j.name AS jurisdictionName,c.name AS categoryName,p.name AS priorityName,CASE WHEN ?=0 AND EXISTS (SELECT 1 FROM user_roles pur JOIN roles pr ON pr.id=pur.role_id WHERE pur.user_id=u.id AND pr.is_protected=1) THEN NULL ELSE u.full_name END AS assigneeName,g.sla_due_at AS slaDueAt,g.created_at AS createdAt FROM grievances g JOIN jurisdiction_units j ON j.id=g.jurisdiction_id JOIN categories c ON c.id=g.category_id JOIN priorities p ON p.id=g.priority_id LEFT JOIN users u ON u.id=g.current_assignee_id WHERE {f.Where} ORDER BY g.created_at DESC LIMIT ? OFFSET ?", values.ToArray()); return ApiResults.Paginated(items, total, page, pageSize); }
    private static IResult Summary(HttpContext c, AuthService auth, IDb db)
    { var actor = auth.RequireInternal(c, "REPORT_VIEW"); var f = BuildFilter(c, actor); var summary = db.One($"SELECT COUNT(*) AS total,SUM(CASE WHEN g.status IN ('RESOLVED','CLOSED') THEN 1 ELSE 0 END) AS resolved,SUM(CASE WHEN julianday(g.sla_due_at)<julianday('now') AND g.status NOT IN ('RESOLVED','CLOSED','REJECTED') THEN 1 ELSE 0 END) AS breached,ROUND(100.0*SUM(CASE WHEN g.status IN ('RESOLVED','CLOSED') THEN 1 ELSE 0 END)/NULLIF(COUNT(*),0),2) AS resolutionRate FROM grievances g WHERE {f.Where}", f.Values) ?? new(); var byJurisdiction = db.All($"SELECT j.name,COUNT(*) AS total,SUM(CASE WHEN g.status IN ('RESOLVED','CLOSED') THEN 1 ELSE 0 END) AS resolved FROM grievances g JOIN jurisdiction_units j ON j.id=g.jurisdiction_id WHERE {f.Where} GROUP BY j.id ORDER BY total DESC LIMIT 20", f.Values); var byCategory = db.All($"SELECT c.name,COUNT(*) AS total FROM grievances g JOIN categories c ON c.id=g.category_id WHERE {f.Where} GROUP BY c.id ORDER BY total DESC LIMIT 20", f.Values); return ApiResults.Ok(new { summary, byJurisdiction, byCategory }); }
    private static IResult Csv(HttpContext c, AuthService auth, IDb db, CaseService cases, AuditService audit)
    {
        var actor = auth.RequireInternal(c, "REPORT_EXPORT");
        var rows = ExportRows(c, actor, db, cases);
        var keys = new[] { "referenceNo", "title", "requesterName", "requesterMobile", "status", "jurisdiction", "category", "priority", "assignee", "slaDueAt", "escalationLevel", "createdAt", "resolvedAt", "closedAt" };
        var labels = new[] { "Reference", "Title", "Requester", "Mobile", "Status", "Jurisdiction", "Category", "Priority", "Assignee", "SLA Due", "Escalation Level", "Created", "Resolved", "Closed" };
        var builder = new StringBuilder();
        builder.AppendLine(string.Join(',', labels.Select(QuoteCsv)));
        foreach (var row in rows)
            builder.AppendLine(string.Join(',', keys.Select(key => QuoteCsv(row.GetValueOrDefault(key)))));

        audit.Write(c, "REPORT_EXPORT_CSV", "REPORT", null, newValue: new { rows = rows.Count });
        return Results.File(Encoding.UTF8.GetBytes(builder.ToString()), "text/csv; charset=utf-8", "grievance-report.csv");
    }

    private static string QuoteCsv(object? value)
    {
        var text = Convert.ToString(value, CultureInfo.InvariantCulture) ?? string.Empty;
        return "\"" + text.Replace("\"", "\"\"", StringComparison.Ordinal) + "\"";
    }
    private static IResult Xlsx(HttpContext c, AuthService auth, IDb db, CaseService cases, AuditService audit)
    { var actor = auth.RequireInternal(c, "REPORT_EXPORT"); var rows = ExportRows(c, actor, db, cases); using var workbook = new XLWorkbook(); var sheet = workbook.Worksheets.Add("Grievances"); var columns = new[] { ("Reference", "referenceNo"), ("Title", "title"), ("Requester", "requesterName"), ("Mobile", "requesterMobile"), ("Status", "status"), ("Jurisdiction", "jurisdiction"), ("Category", "category"), ("Priority", "priority"), ("Assignee", "assignee"), ("SLA Due", "slaDueAt"), ("Escalation Level", "escalationLevel"), ("Created", "createdAt") }; for (var x = 0; x < columns.Length; x++) sheet.Cell(1, x + 1).Value = columns[x].Item1; for (var y = 0; y < rows.Count; y++) for (var x = 0; x < columns.Length; x++) sheet.Cell(y + 2, x + 1).Value = Convert.ToString(rows[y].GetValueOrDefault(columns[x].Item2), CultureInfo.InvariantCulture) ?? string.Empty; sheet.Row(1).Style.Font.Bold = true; sheet.SheetView.FreezeRows(1); sheet.RangeUsed()?.SetAutoFilter(); sheet.Columns().AdjustToContents(); foreach (var column in sheet.ColumnsUsed()) column.Width = Math.Clamp(column.Width, 8, 45); using var stream = new MemoryStream(); workbook.SaveAs(stream); audit.Write(c, "REPORT_EXPORT_XLSX", "REPORT", null, newValue: new { rows = rows.Count }); return Results.File(stream.ToArray(), "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", "grievance-report.xlsx"); }
    private static IResult Pdf(HttpContext c, AuthService auth, IDb db, CaseService cases, AuditService audit)
    {
        var actor = auth.RequireInternal(c, "REPORT_EXPORT");
        var rows = ExportRows(c, actor, db, cases).Take(500).ToList();
        var lines = new List<string>
        {
            "Grievance Report",
            string.Concat("Generated: ", DateTimeOffset.UtcNow.ToString("O", CultureInfo.InvariantCulture)),
            string.Empty
        };

        var rowNumber = 1;
        foreach (var row in rows)
        {
            lines.Add(FormattableString.Invariant($"{rowNumber++}. {row.GetValueOrDefault("referenceNo")} - {row.GetValueOrDefault("status")}"));
            lines.Add(FormattableString.Invariant($"   {row.GetValueOrDefault("title")}"));
            lines.Add(FormattableString.Invariant($"   {row.GetValueOrDefault("jurisdiction")} | {row.GetValueOrDefault("category")} | {row.GetValueOrDefault("priority")} | {row.GetValueOrDefault("assignee") ?? "Unassigned"}"));
            lines.Add(FormattableString.Invariant($"   Created: {row.GetValueOrDefault("createdAt")} | SLA: {row.GetValueOrDefault("slaDueAt")}"));
            lines.Add(string.Empty);
        }

        var bytes = SimplePdf.Create(lines);
        audit.Write(c, "REPORT_EXPORT_PDF", "REPORT", null, newValue: new { rows = rows.Count });
        return Results.File(bytes, "application/pdf", "grievance-report.pdf");
    }

    private static IResult AuditLogs(HttpContext c, AuthService auth, IDb db, AdminPolicy policy)
    { var actor = auth.RequireInternal(c, "AUDIT_LOG_VIEW"); var admin = policy.Load(actor.Sub); var (page, pageSize, offset) = RequestHelpers.Pagination(c.Request.Query); var where = new List<string> { "1=1" }; var values = new List<object?>(); if (!admin.IsProtected) { where.Add("(a.internal_user_id IS NULL OR a.internal_user_id=? OR (u.organization_id=? AND ud.rank_level<? AND u.jurisdiction_id IN (WITH RECURSIVE descendants(id) AS (SELECT id FROM jurisdiction_units WHERE id=? UNION ALL SELECT j.id FROM jurisdiction_units j JOIN descendants d ON d.id=j.parent_id) SELECT id FROM descendants) AND NOT EXISTS (SELECT 1 FROM user_roles pur JOIN roles pr ON pr.id=pur.role_id WHERE pur.user_id=u.id AND pr.is_protected=1)))"); values.Add(admin.UserId); values.Add(admin.OrganizationId); values.Add(admin.RankLevel); values.Add(admin.JurisdictionId); where.Add("NOT (a.entity_type='USER' AND a.entity_id IN (SELECT ur.user_id FROM user_roles ur JOIN roles r ON r.id=ur.role_id WHERE r.is_protected=1))"); where.Add("NOT (a.entity_type='ROLE' AND a.entity_id IN (SELECT id FROM roles WHERE is_protected=1))"); } foreach (var (item, column) in new[] { ("action", "a.action"), ("entityType", "a.entity_type"), ("outcome", "a.outcome") }) if (c.Request.Query.Value(item) is string v) { where.Add($"{column}=?"); values.Add(v); } if (c.Request.Query.Value("dateFrom") is string from) { where.Add("date(a.created_at)>=date(?)"); values.Add(from); } if (c.Request.Query.Value("dateTo") is string to) { where.Add("date(a.created_at)<=date(?)"); values.Add(to); } var clause = string.Join(" AND ", where); var baseSql = "FROM audit_logs a LEFT JOIN users u ON u.id=a.internal_user_id LEFT JOIN designations ud ON ud.id=u.designation_id"; var total = db.Long($"SELECT COUNT(*) {baseSql} WHERE {clause}", values.ToArray()); var queryValues = new List<object?>(values) { pageSize, offset }; var items = db.All($"SELECT a.*,u.full_name AS internal_user_name,pu.full_name AS public_user_name {baseSql} LEFT JOIN public_users pu ON pu.id=a.public_user_id WHERE {clause} ORDER BY a.created_at DESC LIMIT ? OFFSET ?", queryValues.ToArray()); return ApiResults.Paginated(items, total, page, pageSize); }

    private static IResult ListSchedules(HttpContext c, AuthService auth, ReportScheduleService schedules)
    {
        var actor = auth.RequireInternal(c, "REPORT_VIEW");
        return ApiResults.Ok(schedules.List(actor));
    }

    private static async Task<IResult> CreateSchedule(HttpContext c, AuthService auth, ReportScheduleService schedules, AuditService audit, CancellationToken ct)
    {
        var actor = auth.RequireInternalAny(c, "REPORT_SCHEDULE_MANAGE", "REPORT_EXPORT");
        var b = await JsonBody.ReadAsync(c.Request, ct);
        var result = schedules.Create(
            actor,
            b.RequiredString("name", 3, 150),
            b.Enum("reportType", "CASES", "MIS"),
            b.Enum("format", "CSV", "XLSX", "PDF"),
            b.Enum("frequency", "DAILY", "WEEKLY", "MONTHLY"),
            b.OptionalStringArray("recipientEmails"),
            b.OptionalElement("filters"),
            b.OptionalBool("isActive", true));
        audit.Write(c, "REPORT_SCHEDULE_CREATED", "REPORT_SCHEDULE", ((IDictionary<string, object?>)result)["id"]?.ToString());
        return ApiResults.Created(result, "Report schedule created successfully.");
    }

    private static async Task<IResult> UpdateSchedule(string id, HttpContext c, AuthService auth, ReportScheduleService schedules, AuditService audit, CancellationToken ct)
    {
        var actor = auth.RequireInternalAny(c, "REPORT_SCHEDULE_MANAGE", "REPORT_EXPORT");
        var b = await JsonBody.ReadAsync(c.Request, ct);
        var result = schedules.Update(
            actor,
            id,
            b.OptionalString("name", 150),
            b.Root.TryGetProperty("format", out _) ? b.Enum("format", "CSV", "XLSX", "PDF") : null,
            b.Root.TryGetProperty("frequency", out _) ? b.Enum("frequency", "DAILY", "WEEKLY", "MONTHLY") : null,
            b.Root.TryGetProperty("recipientEmails", out _) ? b.OptionalStringArray("recipientEmails") : null,
            b.Root.TryGetProperty("isActive", out _) ? b.RequiredBool("isActive") : null);
        audit.Write(c, "REPORT_SCHEDULE_UPDATED", "REPORT_SCHEDULE", id);
        return ApiResults.Ok(result, "Report schedule updated successfully.");
    }

    private static async Task<IResult> RunSchedule(string id, HttpContext c, AuthService auth, ReportScheduleService schedules, AuditService audit, CancellationToken ct)
    {
        var actor = auth.RequireInternalAny(c, "REPORT_SCHEDULE_MANAGE", "REPORT_EXPORT");
        var result = await schedules.RunNowAsync(actor, id, ct);
        audit.Write(c, "REPORT_SCHEDULE_EXECUTED", "REPORT_SCHEDULE", id);
        return ApiResults.Ok(result, "Scheduled report executed.");
    }

    private static async Task<IResult> RunDueSchedules(HttpContext c, AuthService auth, ReportScheduleService schedules, AuditService audit, CancellationToken ct)
    {
        var actor = auth.RequireInternalAny(c, "REPORT_SCHEDULE_MANAGE", "ESCALATION_RULE_MANAGE");
        var result = await schedules.ProcessDueSchedulesAsync(ct);
        audit.Write(c, "SCHEDULED_REPORTS_JOB_RUN", "JOB", null, newValue: new { actor = actor.Sub });
        return ApiResults.Ok(result, "Scheduled report distribution job completed.");
    }
}

internal static class SimplePdf
{
    public static byte[] Create(IEnumerable<string> lines)
    {
        var pages = lines.Chunk(52).ToArray();
        var objects = new List<string>
        {
            "<< /Type /Catalog /Pages 2 0 R >>"
        };
        var pageRefs = Enumerable.Range(0, pages.Length)
            .Select(index => FormattableString.Invariant($"{3 + index * 2} 0 R"));
        objects.Add(FormattableString.Invariant($"<< /Type /Pages /Kids [{string.Join(" ", pageRefs)}] /Count {pages.Length} >>"));

        for (var index = 0; index < pages.Length; index++)
        {
            var pageObject = 3 + index * 2;
            var contentObject = pageObject + 1;
            objects.Add(FormattableString.Invariant($"<< /Type /Page /Parent 2 0 R /MediaBox [0 0 595 842] /Resources << /Font << /F1 {3 + pages.Length * 2} 0 R >> >> /Contents {contentObject} 0 R >>"));

            var text = new StringBuilder("BT /F1 9 Tf 36 806 Td 12 TL\n");
            foreach (var line in pages[index])
                text.Append('(').Append(Escape(line)).Append(") Tj T*\n");
            text.Append("ET");

            var payload = text.ToString();
            objects.Add(FormattableString.Invariant($"<< /Length {Encoding.ASCII.GetByteCount(payload)} >>\nstream\n{payload}\nendstream"));
        }

        objects.Add("<< /Type /Font /Subtype /Type1 /BaseFont /Helvetica >>");

        using var stream = new MemoryStream();
        using var writer = new StreamWriter(stream, Encoding.ASCII, 1024, true) { NewLine = "\n" };
        writer.WriteLine("%PDF-1.4");
        writer.Flush();

        var offsets = new List<long> { 0 };
        for (var index = 0; index < objects.Count; index++)
        {
            offsets.Add(stream.Position);
            writer.WriteLine(FormattableString.Invariant($"{index + 1} 0 obj"));
            writer.WriteLine(objects[index]);
            writer.WriteLine("endobj");
            writer.Flush();
        }

        var xref = stream.Position;
        writer.WriteLine("xref");
        writer.WriteLine(FormattableString.Invariant($"0 {objects.Count + 1}"));
        writer.WriteLine("0000000000 65535 f ");
        for (var index = 1; index < offsets.Count; index++)
            writer.WriteLine(offsets[index].ToString("D10", CultureInfo.InvariantCulture) + " 00000 n ");
        writer.WriteLine(FormattableString.Invariant($"trailer << /Size {objects.Count + 1} /Root 1 0 R >>"));
        writer.WriteLine("startxref");
        writer.WriteLine(xref.ToString(CultureInfo.InvariantCulture));
        writer.WriteLine("%%EOF");
        writer.Flush();
        return stream.ToArray();
    }

    private static string Escape(string value) => value
        .Replace("\\", "\\\\", StringComparison.Ordinal)
        .Replace("(", "\\(", StringComparison.Ordinal)
        .Replace(")", "\\)", StringComparison.Ordinal)
        .Select(character => character <= 127 ? character : '?')
        .Aggregate(new StringBuilder(), (builder, character) => builder.Append(character))
        .ToString();
}
