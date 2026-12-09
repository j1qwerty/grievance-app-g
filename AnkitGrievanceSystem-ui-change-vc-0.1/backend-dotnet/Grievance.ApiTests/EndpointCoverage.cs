namespace Grievance.ApiTests;

public sealed class EndpointCoverage
{
    private readonly HashSet<string> _visited = new(StringComparer.OrdinalIgnoreCase);

    public static IReadOnlySet<string> Expected { get; } = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
    {
        "GET /health/live", "GET /health/ready", "GET /openapi.json", "GET /reference",
        "POST /api/v1/auth/login", "POST /api/v1/auth/refresh", "POST /api/v1/auth/logout", "GET /api/v1/auth/me",
        "POST /api/v1/auth/forgot-password", "POST /api/v1/auth/reset-password",
        "POST /api/v1/public/auth/request-otp", "POST /api/v1/public/auth/verify-otp",
        "POST /api/v1/public/auth/request-email-verification", "POST /api/v1/public/auth/verify-email",
        "PUT /api/v1/public/profile",
        "POST /api/v1/public/grievances", "GET /api/v1/public/grievances", "GET /api/v1/public/grievances/{id}",
        "GET /api/v1/public/grievances/{id}/timeline", "POST /api/v1/public/grievances/{id}/acknowledge", "POST /api/v1/public/grievances/{id}/reopen",
        "POST /api/v1/public/grievances/{id}/documents", "PATCH /api/v1/public/grievances/{id}",
        "GET /api/v1/public/grievances/{id}/documents/{documentId}/download", "GET /api/v1/public/track/{referenceNo}",
        "GET /api/v1/lookups/public", "GET /api/v1/lookups/internal", "GET /api/v1/dashboard/internal", "GET /api/v1/dashboard/public",
        "GET /api/v1/system/modules",
        "GET /api/v1/notifications/", "GET /api/v1/notifications/unread-count", "PATCH /api/v1/notifications/{id}/read", "PATCH /api/v1/notifications/read-all",
        "PUT /api/v1/profile/", "PUT /api/v1/profile/password",
        "GET /api/v1/admin/organizations", "POST /api/v1/admin/organizations", "PUT /api/v1/admin/organizations/{id}",
        "GET /api/v1/admin/jurisdictions", "POST /api/v1/admin/jurisdictions", "PUT /api/v1/admin/jurisdictions/{id}",
        "GET /api/v1/admin/designations", "POST /api/v1/admin/designations", "PUT /api/v1/admin/designations/{id}",
        "GET /api/v1/admin/categories", "POST /api/v1/admin/categories", "PUT /api/v1/admin/categories/{id}",
        "GET /api/v1/admin/priorities", "POST /api/v1/admin/priorities", "PUT /api/v1/admin/priorities/{id}",
        "GET /api/v1/admin/routing-rules", "POST /api/v1/admin/routing-rules", "PUT /api/v1/admin/routing-rules/{id}",
        "GET /api/v1/admin/escalation-rules", "POST /api/v1/admin/escalation-rules", "PUT /api/v1/admin/escalation-rules/{id}",
        "GET /api/v1/admin/notification-templates", "POST /api/v1/admin/notification-templates", "PUT /api/v1/admin/notification-templates/{id}",
        "GET /api/v1/admin/settings", "PUT /api/v1/admin/settings/{key}",
        "GET /api/v1/admin/users", "GET /api/v1/admin/users/eligible-managers", "GET /api/v1/admin/users/eligible-assignees",
        "GET /api/v1/admin/users/{id}", "POST /api/v1/admin/users", "PUT /api/v1/admin/users/{id}", "PATCH /api/v1/admin/users/{id}/status",
        "GET /api/v1/admin/roles", "POST /api/v1/admin/roles", "GET /api/v1/admin/roles/{id}", "PUT /api/v1/admin/roles/{id}",
        "PUT /api/v1/admin/roles/{id}/permissions", "GET /api/v1/admin/permissions",
        "GET /api/v1/cases/", "GET /api/v1/cases/assigned", "GET /api/v1/cases/jurisdiction", "GET /api/v1/cases/escalated",
        "GET /api/v1/cases/sla-breached", "GET /api/v1/cases/sla-warning", "POST /api/v1/cases/helpdesk", "GET /api/v1/cases/{id}", "GET /api/v1/cases/{id}/history",
        "POST /api/v1/cases/{id}/assign", "PATCH /api/v1/cases/{id}/status", "POST /api/v1/cases/{id}/remarks",
        "GET /api/v1/cases/{id}/transfer-request-designations", "POST /api/v1/cases/{id}/transfer-requests", "GET /api/v1/cases/{id}/transfer-requests/{requestId}/eligible-assignees",
        "POST /api/v1/cases/{id}/transfer-requests/{requestId}/decision", "POST /api/v1/cases/{id}/transfer",
        "POST /api/v1/cases/{id}/escalate", "POST /api/v1/cases/{id}/resolve", "POST /api/v1/cases/{id}/review",
        "POST /api/v1/cases/{id}/close", "POST /api/v1/cases/{id}/documents", "GET /api/v1/cases/{id}/documents/{documentId}/download",
        "POST /api/v1/cases/{id}/acknowledge-citizen-update",
        "GET /api/v1/reports/cases", "GET /api/v1/reports/summary", "GET /api/v1/reports/cases.csv",
        "GET /api/v1/reports/cases.xlsx", "GET /api/v1/reports/cases.pdf", "GET /api/v1/reports/mis", "GET /api/v1/reports/mis.csv", "GET /api/v1/reports/mis.xlsx", "GET /api/v1/reports/mis.pdf",
        "GET /api/v1/reports/schedules", "POST /api/v1/reports/schedules", "PATCH /api/v1/reports/schedules/{id}", "POST /api/v1/reports/schedules/{id}/run",
        "GET /api/v1/admin/audit-logs",
        "POST /api/v1/admin/jobs/automatic-escalation/run",
        "POST /api/v1/admin/jobs/hearing-reminders/run",
        "POST /api/v1/admin/jobs/scheduled-reports/run",
        "POST /api/v1/webhooks/notifications/delivery",
        "GET /api/v1/case-management/cases", "GET /api/v1/case-management/hearings", "POST /api/v1/case-management/cases",
        "GET /api/v1/case-management/cases/{id}", "PATCH /api/v1/case-management/cases/{id}",
        "POST /api/v1/case-management/cases/{id}/hearings", "PATCH /api/v1/case-management/cases/{id}/hearings/{hearingId}",
        "POST /api/v1/case-management/cases/{id}/hearings/{hearingId}/proceedings",
        "POST /api/v1/case-management/cases/{id}/orders",
        "GET /api/v1/case-management/cases/{id}/hearings/{hearingId}/whatsapp",
        "POST /api/v1/case-management/cases/{id}/hearings/{hearingId}/whatsapp/log",
        "GET /api/v1/notice-management/notices", "GET /api/v1/notice-management/templates", "POST /api/v1/notice-management/notices",
        "GET /api/v1/notice-management/notices/{id}", "PATCH /api/v1/notice-management/notices/{id}",
        "POST /api/v1/notice-management/notices/{id}/generate", "POST /api/v1/notice-management/notices/{id}/issue",
        "POST /api/v1/notice-management/notices/{id}/reminders",
        "POST /api/v1/notice-management/notices/{id}/cancel",
        "POST /api/v1/notice-management/notices/{id}/recipients/{recipientId}/deliveries",
        "GET /api/v1/file-movements/", "POST /api/v1/file-movements/dispatch", "GET /api/v1/file-movements/{id}",
        "POST /api/v1/file-movements/{id}/receive", "POST /api/v1/file-movements/{id}/return",
        "GET /api/v1/document-repository/documents", "POST /api/v1/document-repository/documents",
        "GET /api/v1/document-repository/documents/{id}", "POST /api/v1/document-repository/documents/{id}/versions",
        "GET /api/v1/document-repository/documents/{id}/download",
        "GET /api/v1/document-repository/documents/{id}/versions/{version}/download",
        "GET /api/v1/admin/notice-templates", "POST /api/v1/admin/notice-templates", "PATCH /api/v1/admin/notice-templates/{id}",
        "GET /api/v1/legal-management/advisers", "POST /api/v1/legal-management/advisers",
        "GET /api/v1/legal-management/advisers/{id}", "PATCH /api/v1/legal-management/advisers/{id}",
        "GET /api/v1/legal-management/dashboard",
        "GET /api/v1/legal-management/cases/{id}",
        "GET /api/v1/legal-management/cases/{id}/advisers",
        "POST /api/v1/legal-management/cases/{id}/advisers",
        "POST /api/v1/legal-management/cases/{id}/opinions",
        "GET /api/v1/legal-management/cases/{id}/opinions",
        "PATCH /api/v1/legal-management/opinions/{id}",
        "POST /api/v1/legal-management/cases/{id}/actions",
        "GET /api/v1/legal-management/cases/{id}/actions",
        "PATCH /api/v1/legal-management/assignments/{id}",
        "POST /api/v1/legal-management/assignments/{id}/progress",
        "PATCH /api/v1/legal-management/actions/{id}",
        "GET /api/v1/compliance/dashboard", "GET /api/v1/compliance/obligations", "POST /api/v1/compliance/obligations",
        "GET /api/v1/compliance/obligations/{id}", "PATCH /api/v1/compliance/obligations/{id}",
        "POST /api/v1/compliance/obligations/{id}/atrs", "GET /api/v1/compliance/obligations/{id}/atrs",
        "PATCH /api/v1/compliance/atrs/{id}/review", "POST /api/v1/compliance/obligations/{id}/escalate",
        "POST /api/v1/compliance/obligations/{id}/contempt-review", "POST /api/v1/compliance/obligations/{id}/close",
        "GET /api/v1/compliance/reports/summary", "GET /api/v1/compliance/rules", "PUT /api/v1/compliance/rules/{key}",
        "POST /api/v1/admin/jobs/compliance-processing/run",
    };

    public void Hit(string method, string pattern) => _visited.Add($"{method.ToUpperInvariant()} {pattern}");

    public void AssertComplete()
    {
        var missing = Expected.Except(_visited, StringComparer.OrdinalIgnoreCase).Order().ToArray();
        if (missing.Length > 0)
            throw new InvalidOperationException("The test flow did not execute these endpoints:\n" + string.Join("\n", missing.Select(x => "  - " + x)));

        // A route the flow exercises but that is absent from Expected is not covered by this
        // guarantee: nothing would fail if it stopped being called. Fail loudly instead of
        // reporting an impossible ratio such as "143/142".
        var unregistered = _visited.Except(Expected, StringComparer.OrdinalIgnoreCase).Order().ToArray();
        if (unregistered.Length > 0)
            throw new InvalidOperationException("The test flow exercised routes that are not registered as expected:\n" + string.Join("\n", unregistered.Select(x => "  - " + x)));

        Console.WriteLine($"Endpoint coverage: {_visited.Count}/{Expected.Count} expected routes executed.");
    }
}
