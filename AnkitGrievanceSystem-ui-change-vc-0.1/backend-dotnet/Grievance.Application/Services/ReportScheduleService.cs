using System.Globalization;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace Grievance.Application.Services;

public sealed partial class ReportScheduleService(IDb db, INotificationService notifications)
{
    public object List(Actor actor)
    {
        var where = actor.IsProtected ? "1=1" : "s.organization_id=?";
        object?[] values = actor.IsProtected ? [] : [actor.OrganizationId];
        return db.All(
            $"""
            SELECT s.id,s.organization_id AS organizationId,s.name,s.report_type AS reportType,
                   s.format,s.frequency,s.filters_json AS filtersJson,s.recipient_emails AS recipientEmails,
                   s.is_active AS isActive,s.last_run_at AS lastRunAt,s.next_run_at AS nextRunAt,
                   u.full_name AS createdByName,s.created_at AS createdAt,s.updated_at AS updatedAt
            FROM report_schedules s
            LEFT JOIN users u ON u.id=s.created_by_internal_user_id
            WHERE {where}
            ORDER BY s.created_at DESC
            """, values);
    }

    public object Create(
        Actor actor,
        string name,
        string reportType,
        string format,
        string frequency,
        IReadOnlyList<string> recipientEmails,
        JsonElement? filters,
        bool isActive)
    {
        if (string.IsNullOrWhiteSpace(actor.OrganizationId))
            throw AppException.Forbidden("An organisation context is required to create report schedules.");
        var cleanEmails = ValidateEmails(recipientEmails);
        var nextRunAt = ComputeNextRun(frequency).ToString("O", CultureInfo.InvariantCulture);
        var id = Ids.New("RSCH");
        var filtersJson = filters is not null && filters.Value.ValueKind is not (JsonValueKind.Null or JsonValueKind.Undefined)
            ? filters.Value.GetRawText()
            : null;

        db.Execute(
            """
            INSERT INTO report_schedules
            (id,organization_id,name,report_type,format,frequency,filters_json,recipient_emails,is_active,next_run_at,created_by_internal_user_id)
            VALUES (?,?,?,?,?,?,?,?,?,?,?)
            """,
            id, actor.OrganizationId, name.Trim(), reportType, format, frequency, filtersJson,
            string.Join(",", cleanEmails), isActive ? 1 : 0, nextRunAt, actor.Sub);

        return GetById(actor, id);
    }

    public object Update(
        Actor actor,
        string id,
        string? name,
        string? format,
        string? frequency,
        IReadOnlyList<string>? recipientEmails,
        bool? isActive)
    {
        var current = GetRow(actor, id);
        var nextEmails = recipientEmails is not null
            ? string.Join(",", ValidateEmails(recipientEmails))
            : Convert.ToString(current["recipient_emails"], CultureInfo.InvariantCulture)!;
        var nextFrequency = frequency ?? Convert.ToString(current["frequency"], CultureInfo.InvariantCulture)!;
        var nextRun = frequency is not null
            ? ComputeNextRun(nextFrequency).ToString("O", CultureInfo.InvariantCulture)
            : Convert.ToString(current["next_run_at"], CultureInfo.InvariantCulture)!;

        db.Execute(
            """
            UPDATE report_schedules
            SET name=?,format=?,frequency=?,recipient_emails=?,is_active=?,next_run_at=?,updated_at=CURRENT_TIMESTAMP
            WHERE id=?
            """,
            string.IsNullOrWhiteSpace(name) ? current["name"] : name.Trim(),
            format ?? current["format"],
            nextFrequency,
            nextEmails,
            isActive.HasValue ? (isActive.Value ? 1 : 0) : current["is_active"],
            nextRun,
            id);

        return GetById(actor, id);
    }

    public async Task<object> RunNowAsync(Actor actor, string id, CancellationToken cancellationToken = default)
    {
        var row = GetRow(actor, id);
        return await ExecuteScheduleAsync(row, cancellationToken);
    }

    public async Task<object> ProcessDueSchedulesAsync(CancellationToken cancellationToken = default)
    {
        var due = db.All("SELECT * FROM report_schedules WHERE is_active=1 AND julianday(next_run_at)<=julianday('now') ORDER BY julianday(next_run_at) LIMIT 50");
        var executed = 0;
        var deliveredEmails = 0;
        foreach (var row in due)
        {
            var result = await ExecuteScheduleAsync(row, cancellationToken);
            deliveredEmails += result.EmailsDispatched;
            executed++;
        }
        return new { due = due.Count, executed, deliveredEmails };
    }

    private async Task<ScheduleExecutionResult> ExecuteScheduleAsync(Dictionary<string, object?> row, CancellationToken cancellationToken)
    {
        var id = Convert.ToString(row["id"], CultureInfo.InvariantCulture)!;
        var orgId = Convert.ToString(row["organization_id"], CultureInfo.InvariantCulture)!;
        var name = Convert.ToString(row["name"], CultureInfo.InvariantCulture) ?? id;
        var reportType = Convert.ToString(row["report_type"], CultureInfo.InvariantCulture) ?? "MIS";
        var format = Convert.ToString(row["format"], CultureInfo.InvariantCulture) ?? "PDF";
        var frequency = Convert.ToString(row["frequency"], CultureInfo.InvariantCulture) ?? "DAILY";

        var summary = db.One(
            """
            SELECT COUNT(*) AS total,
                   SUM(CASE WHEN status NOT IN ('RESOLVED','CLOSED','REJECTED') THEN 1 ELSE 0 END) AS pending,
                   SUM(CASE WHEN status IN ('RESOLVED','CLOSED') THEN 1 ELSE 0 END) AS disposed,
                   SUM(CASE WHEN julianday(sla_due_at)<julianday('now') AND status NOT IN ('RESOLVED','CLOSED','REJECTED') THEN 1 ELSE 0 END) AS breached,
                   SUM(CASE WHEN escalation_level>0 THEN 1 ELSE 0 END) AS escalated
            FROM grievances WHERE organization_id=?
            """, orgId) ?? new Dictionary<string, object?>();

        var subject = $"Scheduled {reportType} Report ({format}) - {name}";
        var body = $"""
            Scheduled Report: {name}
            Type: {reportType} | Format: {format} | Frequency: {frequency}
            Generated UTC: {DateTimeOffset.UtcNow:O}

            Grievance Summary:
            - Total: {summary.GetValueOrDefault("total") ?? 0}
            - Pending: {summary.GetValueOrDefault("pending") ?? 0}
            - Disposed: {summary.GetValueOrDefault("disposed") ?? 0}
            - SLA Breached: {summary.GetValueOrDefault("breached") ?? 0}
            - Escalated: {summary.GetValueOrDefault("escalated") ?? 0}
            """;

        var emails = (Convert.ToString(row["recipient_emails"], CultureInfo.InvariantCulture) ?? string.Empty)
            .Split(',', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries);
        var sentCount = 0;
        foreach (var email in emails)
        {
            try
            {
                if (await notifications.DispatchDirectAsync("EMAIL", email, "SCHEDULED_REPORT", subject, body, id, cancellationToken))
                    sentCount++;
            }
            catch
            {
                // Keep schedule advancing even when an external email webhook is temporarily unavailable.
            }
        }

        var nextRunAt = ComputeNextRun(frequency).ToString("O", CultureInfo.InvariantCulture);
        db.Execute("UPDATE report_schedules SET last_run_at=CURRENT_TIMESTAMP,next_run_at=?,updated_at=CURRENT_TIMESTAMP WHERE id=?", nextRunAt, id);
        return new ScheduleExecutionResult(id, name, emails.Length, sentCount, nextRunAt);
    }

    private Dictionary<string, object?> GetRow(Actor actor, string id)
    {
        var row = db.One("SELECT * FROM report_schedules WHERE id=?", id) ?? throw AppException.NotFound("Report schedule not found.");
        if (!actor.IsProtected && Convert.ToString(row["organization_id"], CultureInfo.InvariantCulture) != actor.OrganizationId)
            throw AppException.NotFound("Report schedule not found.");
        return row;
    }

    private Dictionary<string, object?> GetById(Actor actor, string id)
    {
        var row = GetRow(actor, id);
        return new Dictionary<string, object?>(StringComparer.Ordinal)
        {
            ["id"] = row["id"],
            ["organizationId"] = row["organization_id"],
            ["name"] = row["name"],
            ["reportType"] = row["report_type"],
            ["format"] = row["format"],
            ["frequency"] = row["frequency"],
            ["filtersJson"] = row["filters_json"],
            ["recipientEmails"] = row["recipient_emails"],
            ["isActive"] = Convert.ToInt64(row["is_active"] ?? 0, CultureInfo.InvariantCulture) == 1,
            ["lastRunAt"] = row["last_run_at"],
            ["nextRunAt"] = row["next_run_at"],
            ["createdAt"] = row["created_at"],
            ["updatedAt"] = row["updated_at"]
        };
    }

    private static string[] ValidateEmails(IReadOnlyList<string> emails)
    {
        var clean = emails.Select(e => e.Trim().ToLowerInvariant()).Where(e => e.Length > 0).Distinct(StringComparer.OrdinalIgnoreCase).ToArray();
        if (clean.Length is 0 or > 20)
            throw AppException.Validation(new { recipientEmails = new[] { "Provide between 1 and 20 recipient email addresses." } });
        foreach (var email in clean)
            if (!EmailRegex().IsMatch(email))
                throw AppException.Validation(new { recipientEmails = new[] { $"Invalid email address: {email}" } });
        return clean;
    }

    private static DateTimeOffset ComputeNextRun(string frequency) => frequency switch
    {
        "DAILY" => DateTimeOffset.UtcNow.AddDays(1),
        "WEEKLY" => DateTimeOffset.UtcNow.AddDays(7),
        "MONTHLY" => DateTimeOffset.UtcNow.AddMonths(1),
        _ => DateTimeOffset.UtcNow.AddDays(1)
    };

    [GeneratedRegex("^[^@\\s]+@[^@\\s]+\\.[^@\\s]+$")]
    private static partial Regex EmailRegex();

    private sealed record ScheduleExecutionResult(string ScheduleId, string Name, int RecipientCount, int EmailsDispatched, string NextRunAt);
}
