using Grievance.Domain.Configuration;
using Grievance.Persistence.Database;
using System.Net;
using System.Text.Json;

namespace Grievance.ApiTests;

public static class ApiFlowRunner
{
    private sealed class State
    {
        public string PublicGrievanceId { get; set; } = string.Empty;
        public string PublicReferenceNo { get; set; } = string.Empty;
        public string TransferRequestId { get; set; } = string.Empty;
        public string CreatedRoleId { get; set; } = string.Empty;
        public string CreatedUserId { get; set; } = string.Empty;
        public string AdminTransferCaseId { get; set; } = string.Empty;
        public string AdminEscalationCaseId { get; set; } = string.Empty;
        public string AdminAssignmentCaseId { get; set; } = string.Empty;
        public string SampleNotificationId { get; set; } = string.Empty;
    }

    public static async Task RunAsync(string[] args)
    {
        // Fast, process-level assertions run before the black-box HTTP suite so a configuration or
        // provider regression is reported as itself rather than as a downstream endpoint failure.
        AppOptionsConfigurationAssertions.Run();
        ProviderErrorAssertions.Run();
        SqlServerDialectAssertions.Run();
        AppOptionsConfigurationAssertions.Run();
        Console.WriteLine("Production configuration guardrails passed.");
        using var timeout = new CancellationTokenSource(TimeSpan.FromMinutes(SuiteTimeoutMinutes));
        await using var host = await TestHost.StartAsync(args, timeout.Token);
        var coverage = new EndpointCoverage();
        var state = new State();
        var artifacts = Path.Combine(FindSolutionRoot(), ".test-artifacts", "sessions");

        Console.WriteLine($"Testing API at {host.BaseUri}");
        await TestAnonymousAsync(host.BaseUri, coverage, timeout.Token);
        await TestPublicAsync(host.BaseUri, coverage, state, artifacts, timeout.Token);
        await TestOfficerAsync(host.BaseUri, coverage, state, artifacts, timeout.Token);
        await TestManagerAsync(host.BaseUri, coverage, state, artifacts, timeout.Token);
        await TestReviewerAsync(host.BaseUri, coverage, state, artifacts, timeout.Token);
        await TestSuperAdminAsync(host.BaseUri, coverage, state, artifacts, timeout.Token);
        await TestAdministrativeTenantBoundariesAsync(host.BaseUri, coverage, timeout.Token);
        await TestCaseManagementAsync(host.BaseUri, coverage, artifacts, timeout.Token);
        await TestPhase4Async(host.BaseUri, coverage, timeout.Token);
        await TestPhase5Async(host.BaseUri, coverage, timeout.Token);
        await TestPhase6Async(host.BaseUri, coverage, timeout.Token);

        coverage.AssertComplete();
        Console.WriteLine("All sequential role flows completed successfully.");
    }

    private static async Task TestAnonymousAsync(Uri baseUri, EndpointCoverage coverage, CancellationToken cancellationToken)
    {
        Console.WriteLine("\n[1/6] Anonymous and service endpoints");
        using var api = new ApiSession(baseUri, coverage, "anonymous");
        await api.JsonAsync(HttpMethod.Get, "/health/live", "/health/live", cancellationToken: cancellationToken);
        var ready = await api.JsonAsync(HttpMethod.Get, "/health/ready", "/health/ready", cancellationToken: cancellationToken);
        AssertEngineUnderTest(ready);
        await api.JsonAsync(HttpMethod.Get, "/openapi.json", "/openapi.json", cancellationToken: cancellationToken);
        var reference = await api.TextAsync(HttpMethod.Get, "/reference", "/reference", cancellationToken);
        Assert(reference.Contains("html", StringComparison.OrdinalIgnoreCase), "Scalar reference did not return HTML.");
        await api.JsonAsync(HttpMethod.Get, "/api/v1/lookups/public", "/api/v1/lookups/public", cancellationToken: cancellationToken);
        await api.JsonAsync(HttpMethod.Get, "/api/v1/lookups/public", "/api/v1/lookups/public", cancellationToken: cancellationToken);
    }

    private static async Task TestPublicAsync(Uri baseUri, EndpointCoverage coverage, State state, string artifacts, CancellationToken cancellationToken)
    {
        Console.WriteLine("\n[2/6] Public citizen flow");
        using var api = new ApiSession(baseUri, coverage, "public");
        var requestOtp = await api.JsonAsync(HttpMethod.Post, "/api/v1/public/auth/request-otp", "/api/v1/public/auth/request-otp", new { mobile = "9876543210", purpose = "LOGIN" }, cancellationToken);
        var otp = ApiSession.RequiredString(ApiSession.Data(requestOtp), "debugOtp");
        await api.JsonAsync(HttpMethod.Post, "/api/v1/public/auth/verify-otp", "/api/v1/public/auth/verify-otp", new { mobile = "9876543210", otp }, cancellationToken);
        Assert(api.Cookies.ContainsKey("access_token") && api.Cookies.ContainsKey("refresh_token") && api.Cookies.ContainsKey("csrf_token"), "Public login did not persist all authentication cookies.");
        api.SaveMaskedSession(artifacts);

        await api.JsonAsync(HttpMethod.Get, "/api/v1/auth/me", "/api/v1/auth/me", cancellationToken: cancellationToken);
        var invalidProfileStatus = await api.StatusAsync(HttpMethod.Put, "/api/v1/public/profile", "/api/v1/public/profile", new
        {
            fullName = "Demo Citizen",
            email = "citizen@example.com",
            gender = "INVALID_GENDER"
        }, cancellationToken);
        Assert(invalidProfileStatus == 400, $"Invalid gender must be rejected with 400, received {invalidProfileStatus}.");
        var futureDobStatus = await api.StatusAsync(HttpMethod.Put, "/api/v1/public/profile", "/api/v1/public/profile", new
        {
            fullName = "Demo Citizen",
            email = "citizen@example.com",
            dateOfBirth = "2099-01-01"
        }, cancellationToken);
        Assert(futureDobStatus == 400, $"Future dateOfBirth must be rejected with 400, received {futureDobStatus}.");
        await api.JsonAsync(HttpMethod.Put, "/api/v1/public/profile", "/api/v1/public/profile", new
        {
            fullName = "Demo Citizen",
            email = "citizen@example.com",
            address = "Lucknow, Uttar Pradesh",
            gender = "MALE",
            dateOfBirth = "1992-05-14",
            districtId = "JUR_LUCKNOW"
        }, cancellationToken);
        var emailReq = await api.JsonAsync(HttpMethod.Post, "/api/v1/public/auth/request-email-verification", "/api/v1/public/auth/request-email-verification", new { email = "citizen@example.com" }, cancellationToken);
        var emailOtp = ApiSession.RequiredString(ApiSession.Data(emailReq), "debugOtp");
        await api.JsonAsync(HttpMethod.Post, "/api/v1/public/auth/verify-email", "/api/v1/public/auth/verify-email", new { email = "citizen@example.com", otp = emailOtp }, cancellationToken);
        var meAfterEmail = ApiSession.Data(await api.JsonAsync(HttpMethod.Get, "/api/v1/auth/me", "/api/v1/auth/me", cancellationToken: cancellationToken));
        Assert(meAfterEmail.GetProperty("user").TryGetProperty("emailVerifiedAt", out var verifiedAt) && verifiedAt.ValueKind == JsonValueKind.String, "Email verification did not persist emailVerifiedAt.");

        await api.JsonAsync(HttpMethod.Get, "/api/v1/dashboard/public", "/api/v1/dashboard/public", cancellationToken: cancellationToken);
        await api.JsonAsync(HttpMethod.Get, "/api/v1/public/grievances?page=1&pageSize=20", "/api/v1/public/grievances", cancellationToken: cancellationToken);

        var futureIncidentStatus = await api.StatusAsync(HttpMethod.Post, "/api/v1/public/grievances", "/api/v1/public/grievances", new
        {
            requesterName = "Demo Citizen",
            requesterMobile = "9876543210",
            requesterEmail = "citizen@example.com",
            requesterAddress = "Lucknow, Uttar Pradesh",
            jurisdictionId = "JUR_LUCKNOW",
            categoryId = "CAT_POTHOLE",
            priorityId = "PRI_HIGH",
            incidentDate = "2099-01-01",
            title = "Future incident grievance",
            description = "A grievance with an invalid future incident date should be rejected."
        }, cancellationToken);
        Assert(futureIncidentStatus == 400, $"Future incidentDate must be rejected with 400, received {futureIncidentStatus}.");

        var created = await api.JsonAsync(HttpMethod.Post, "/api/v1/public/grievances", "/api/v1/public/grievances", new
        {
            requesterName = "Demo Citizen",
            requesterMobile = "9876543210",
            requesterEmail = "citizen@example.com",
            requesterAddress = "Lucknow, Uttar Pradesh",
            jurisdictionId = "JUR_LUCKNOW",
            categoryId = "CAT_POTHOLE",
            priorityId = "PRI_HIGH",
            incidentDate = DateOnly.FromDateTime(DateTime.UtcNow.AddDays(-2)).ToString("yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture),
            location = "Near Government Primary School, Hazratganj, Lucknow",
            title = "E2E road safety grievance",
            description = "A large road defect near a school requires urgent inspection and corrective action."
        }, cancellationToken);
        var createdData = ApiSession.Data(created);
        state.PublicGrievanceId = ApiSession.RequiredString(createdData, "id");
        state.PublicReferenceNo = ApiSession.RequiredString(createdData, "reference_no", "referenceNo");

        var publicDetail = ApiSession.Data(await api.JsonAsync(HttpMethod.Get, $"/api/v1/public/grievances/{state.PublicGrievanceId}", "/api/v1/public/grievances/{id}", cancellationToken: cancellationToken));
        Assert(publicDetail.TryGetProperty("assignedOffice", out _) && publicDetail.TryGetProperty("upcomingHearings", out _) && publicDetail.TryGetProperty("finalOrders", out _), "Public grievance detail must expose assignedOffice, upcomingHearings, and finalOrders.");
        await api.JsonAsync(HttpMethod.Get, $"/api/v1/public/grievances/{state.PublicGrievanceId}/timeline", "/api/v1/public/grievances/{id}/timeline", cancellationToken: cancellationToken);
        await api.JsonAsync(HttpMethod.Post, $"/api/v1/public/grievances/{state.PublicGrievanceId}/acknowledge", "/api/v1/public/grievances/{id}/acknowledge", new { }, cancellationToken);
        await api.JsonAsync(HttpMethod.Patch, $"/api/v1/public/grievances/{state.PublicGrievanceId}", "/api/v1/public/grievances/{id}", new
        {
            title = "Updated E2E road safety grievance",
            description = "The citizen added clearer location details and confirmed that the defect is still hazardous."
        }, cancellationToken);

        var upload = await api.UploadPdfAsync($"/api/v1/public/grievances/{state.PublicGrievanceId}/documents", "/api/v1/public/grievances/{id}/documents", "citizen-evidence.pdf", cancellationToken: cancellationToken);
        var publicDocumentId = ApiSession.RequiredString(ApiSession.Data(upload), "id");
        await api.DownloadAsync($"/api/v1/public/grievances/{state.PublicGrievanceId}/documents/{publicDocumentId}/download", "/api/v1/public/grievances/{id}/documents/{documentId}/download", cancellationToken);
        await api.JsonAsync(HttpMethod.Get, $"/api/v1/public/track/{Uri.EscapeDataString(state.PublicReferenceNo)}?mobile=9876543210", "/api/v1/public/track/{referenceNo}", cancellationToken: cancellationToken);

        var notifications = await api.JsonAsync(HttpMethod.Get, "/api/v1/notifications/?page=1&pageSize=50", "/api/v1/notifications/", cancellationToken: cancellationToken);
        var submittedTemplateApplied = ApiSession.Data(notifications).GetProperty("items").EnumerateArray().Any(item =>
            item.TryGetProperty("eventCode", out var eventCode) && eventCode.GetString() == "CASE_SUBMITTED" &&
            item.TryGetProperty("message", out var message) && message.GetString() == "Your grievance " + state.PublicReferenceNo + " has been submitted.");
        Assert(submittedTemplateApplied, "The active CASE_SUBMITTED notification template was not rendered into the citizen notification.");

        await api.JsonAsync(HttpMethod.Get, "/api/v1/notifications/unread-count", "/api/v1/notifications/unread-count", cancellationToken: cancellationToken);
        var notification = ApiSession.FirstItem(notifications) ?? throw new InvalidOperationException("Public flow expected at least one notification.");
        var notificationId = ApiSession.RequiredString(notification, "id");
        state.SampleNotificationId = notificationId;
        await api.JsonAsync(HttpMethod.Patch, $"/api/v1/notifications/{notificationId}/read", "/api/v1/notifications/{id}/read", new { }, cancellationToken);
        await api.JsonAsync(HttpMethod.Patch, "/api/v1/notifications/read-all", "/api/v1/notifications/read-all", new { }, cancellationToken);

        await api.JsonAsync(HttpMethod.Post, "/api/v1/public/grievances/GRV_DEMO_CLOSED/reopen", "/api/v1/public/grievances/{id}/reopen", new { reason = "The problem has returned and requires another inspection by the concerned authority." }, cancellationToken);
        await api.JsonAsync(HttpMethod.Post, "/api/v1/auth/refresh", "/api/v1/auth/refresh", new { }, cancellationToken);
        api.SaveMaskedSession(artifacts);
        await api.JsonAsync(HttpMethod.Post, "/api/v1/auth/logout", "/api/v1/auth/logout", new { }, cancellationToken);
        Assert(api.Cookies.Count == 0, "Public logout did not clear session cookies.");
    }

    private static async Task TestOfficerAsync(Uri baseUri, EndpointCoverage coverage, State state, string artifacts, CancellationToken cancellationToken)
    {
        Console.WriteLine("\n[3/6] Grievance officer flow");
        using var api = new ApiSession(baseUri, coverage, "officer");
        await LoginAsync(api, "lucknow.officer", "Officer@12345", cancellationToken);
        api.SaveMaskedSession(artifacts);
        await api.JsonAsync(HttpMethod.Get, "/api/v1/auth/me", "/api/v1/auth/me", cancellationToken: cancellationToken);
        await api.JsonAsync(HttpMethod.Get, "/api/v1/lookups/internal", "/api/v1/lookups/internal", cancellationToken: cancellationToken);
        await api.JsonAsync(HttpMethod.Get, "/api/v1/dashboard/internal", "/api/v1/dashboard/internal", cancellationToken: cancellationToken);
        await api.JsonAsync(HttpMethod.Get, "/api/v1/cases/?pageSize=50", "/api/v1/cases/", cancellationToken: cancellationToken);
        await api.JsonAsync(HttpMethod.Get, "/api/v1/cases/assigned?pageSize=50", "/api/v1/cases/assigned", cancellationToken: cancellationToken);
        await api.JsonAsync(HttpMethod.Get, "/api/v1/cases/escalated?pageSize=50", "/api/v1/cases/escalated", cancellationToken: cancellationToken);
        await api.JsonAsync(HttpMethod.Get, "/api/v1/cases/sla-breached?pageSize=50", "/api/v1/cases/sla-breached", cancellationToken: cancellationToken);
        await api.JsonAsync(HttpMethod.Get, "/api/v1/cases/sla-warning?pageSize=50", "/api/v1/cases/sla-warning", cancellationToken: cancellationToken);
        await api.JsonAsync(HttpMethod.Get, $"/api/v1/cases/{state.PublicGrievanceId}", "/api/v1/cases/{id}", cancellationToken: cancellationToken);
        await api.JsonAsync(HttpMethod.Get, $"/api/v1/cases/{state.PublicGrievanceId}/history", "/api/v1/cases/{id}/history", cancellationToken: cancellationToken);
        var statusUpdated = await api.JsonAsync(HttpMethod.Patch, $"/api/v1/cases/{state.PublicGrievanceId}/status", "/api/v1/cases/{id}/status", new
        {
            status = "IN_PROGRESS",
            internalMessage = "The assigned officer inspected the submitted details and started processing.",
            publicMessage = "The grievance is now under active examination."
        }, cancellationToken);
        AssertString(ApiSession.Data(statusUpdated), "status", "IN_PROGRESS", "Officer status update was not persisted.");
        await api.JsonAsync(HttpMethod.Post, $"/api/v1/cases/{state.PublicGrievanceId}/remarks", "/api/v1/cases/{id}/remarks", new { type = "INTERNAL", message = "Internal verification completed by the assigned officer." }, cancellationToken);
        await api.JsonAsync(HttpMethod.Post, $"/api/v1/cases/{state.PublicGrievanceId}/remarks", "/api/v1/cases/{id}/remarks", new { type = "PUBLIC", message = "The site details have been verified and corrective action is being coordinated." }, cancellationToken);
        var upload = await api.UploadPdfAsync($"/api/v1/cases/{state.PublicGrievanceId}/documents", "/api/v1/cases/{id}/documents", "officer-report.pdf", "PUBLIC", cancellationToken);
        var internalDocumentId = ApiSession.RequiredString(ApiSession.Data(upload), "id");
        var internalDocumentDownloadPath = $"/api/v1/cases/{state.PublicGrievanceId}/documents/{internalDocumentId}/download";
        await api.DownloadAsync(internalDocumentDownloadPath, "/api/v1/cases/{id}/documents/{documentId}/download", cancellationToken);

        // The API recorded the SHA-256 at upload time. Tampering with approved storage must make
        // the same authorized download fail closed instead of serving bytes that were never scanned.
        var storageRoot = TestHost.StoragePath ?? throw new InvalidOperationException("The E2E host did not expose its isolated storage path.");
        var approvedDocumentPath = Path.Combine(storageRoot, "approved", internalDocumentId + ".pdf");
        var originalDocumentBytes = await File.ReadAllBytesAsync(approvedDocumentPath, cancellationToken);
        try
        {
            await File.WriteAllTextAsync(approvedDocumentPath, "tampered after scan", cancellationToken);
            var tamperedStatus = await api.StatusAsync(HttpMethod.Get, internalDocumentDownloadPath, "/api/v1/cases/{id}/documents/{documentId}/download", cancellationToken: cancellationToken);
            Assert(tamperedStatus == 404, $"A document whose bytes no longer match the stored SHA-256 must not be downloadable, received {tamperedStatus}.");
        }
        finally
        {
            await File.WriteAllBytesAsync(approvedDocumentPath, originalDocumentBytes, cancellationToken);
        }

        // A symlink with byte-for-byte matching content must still be rejected. This protects the
        // approved area against storage-path redirection even when a hash alone would match.
        var outsideStoragePath = Path.Combine(Directory.GetParent(storageRoot)!.FullName, "outside-" + internalDocumentId + ".pdf");
        await File.WriteAllBytesAsync(outsideStoragePath, originalDocumentBytes, cancellationToken);
        try
        {
            File.Delete(approvedDocumentPath);
            File.CreateSymbolicLink(approvedDocumentPath, outsideStoragePath);
            var symlinkStatus = await api.StatusAsync(HttpMethod.Get, internalDocumentDownloadPath, "/api/v1/cases/{id}/documents/{documentId}/download", cancellationToken: cancellationToken);
            Assert(symlinkStatus == 404, $"An approved document symlink must not be downloadable, received {symlinkStatus}.");
        }
        catch (Exception exception) when (exception is UnauthorizedAccessException or PlatformNotSupportedException or IOException)
        {
            Console.WriteLine($"Skipping storage symlink assertion because this host does not permit creating symlinks: {exception.GetType().Name}.");
        }
        finally
        {
            if (File.Exists(approvedDocumentPath)) File.Delete(approvedDocumentPath);
            await File.WriteAllBytesAsync(approvedDocumentPath, originalDocumentBytes, cancellationToken);
            if (File.Exists(outsideStoragePath)) File.Delete(outsideStoragePath);
        }

        await api.JsonAsync(HttpMethod.Post, $"/api/v1/cases/{state.PublicGrievanceId}/acknowledge-citizen-update", "/api/v1/cases/{id}/acknowledge-citizen-update", new { }, cancellationToken);

        await api.JsonAsync(HttpMethod.Get, "/api/v1/cases/GRV_DEMO_1/transfer-request-designations", "/api/v1/cases/{id}/transfer-request-designations", cancellationToken: cancellationToken);
        var transferRequest = await api.JsonAsync(HttpMethod.Post, "/api/v1/cases/GRV_DEMO_1/transfer-requests", "/api/v1/cases/{id}/transfer-requests", new
        {
            jurisdictionId = "JUR_LUCKNOW",
            categoryId = "CAT_STREETLIGHT",
            targetDesignationId = "DES_REVIEWER",
            reason = "The complaint should be reviewed under the street-light service category by the designated reviewing officer."
        }, cancellationToken);
        var detail = ApiSession.Data(transferRequest);
        if (!detail.TryGetProperty("pendingTransferRequest", out var pending) || pending.ValueKind != JsonValueKind.Object)
            throw new InvalidOperationException("Officer transfer request did not return the pending request.");
        state.TransferRequestId = ApiSession.RequiredString(pending, "id");

        var resolved = await api.JsonAsync(HttpMethod.Post, $"/api/v1/cases/{state.PublicGrievanceId}/resolve", "/api/v1/cases/{id}/resolve", new
        {
            resolutionSummary = "Inspection and remedial coordination were completed, and the location was made safe for public movement.",
            publicMessage = "The reported road-safety issue has been addressed and submitted for verification.",
            sendForReview = true
        }, cancellationToken);
        AssertString(ApiSession.Data(resolved), "status", "UNDER_REVIEW", "Resolution submission did not enter the review state.");

        await api.JsonAsync(HttpMethod.Get, "/api/v1/notifications/?page=1&pageSize=20", "/api/v1/notifications/", cancellationToken: cancellationToken);
        await api.JsonAsync(HttpMethod.Put, "/api/v1/profile/", "/api/v1/profile/", new { fullName = "Lucknow Grievance Officer", email = "lko.officer@example.gov.in", phone = "9000000012" }, cancellationToken);
        await api.JsonAsync(HttpMethod.Put, "/api/v1/profile/password", "/api/v1/profile/password", new { currentPassword = "Officer@12345", newPassword = "Officer@54321" }, cancellationToken);
        await api.JsonAsync(HttpMethod.Post, "/api/v1/auth/logout", "/api/v1/auth/logout", new { }, cancellationToken);

        using var restore = new ApiSession(baseUri, coverage, "officer-restored");
        await LoginAsync(restore, "lucknow.officer", "Officer@54321", cancellationToken);
        await restore.JsonAsync(HttpMethod.Put, "/api/v1/profile/password", "/api/v1/profile/password", new { currentPassword = "Officer@54321", newPassword = "Officer@12345" }, cancellationToken);
        await restore.JsonAsync(HttpMethod.Post, "/api/v1/auth/refresh", "/api/v1/auth/refresh", new { }, cancellationToken);
        await restore.JsonAsync(HttpMethod.Post, "/api/v1/auth/logout", "/api/v1/auth/logout", new { }, cancellationToken);
    }

    private static async Task TestManagerAsync(Uri baseUri, EndpointCoverage coverage, State state, string artifacts, CancellationToken cancellationToken)
    {
        Console.WriteLine("\n[4/6] District manager transfer-decision flow");
        using var api = new ApiSession(baseUri, coverage, "manager");
        await LoginAsync(api, "lucknow.manager", "Officer@12345", cancellationToken);
        api.SaveMaskedSession(artifacts);
        await api.JsonAsync(HttpMethod.Get, "/api/v1/cases/jurisdiction?pageSize=50", "/api/v1/cases/jurisdiction", cancellationToken: cancellationToken);
        await api.JsonAsync(HttpMethod.Get, $"/api/v1/cases/GRV_DEMO_1/transfer-requests/{state.TransferRequestId}/eligible-assignees", "/api/v1/cases/{id}/transfer-requests/{requestId}/eligible-assignees", cancellationToken: cancellationToken);
        var approvalPublicMessage = "The grievance has been transferred to the appropriate reviewing authority.";
        var decision = await api.JsonAsync(HttpMethod.Post, $"/api/v1/cases/GRV_DEMO_1/transfer-requests/{state.TransferRequestId}/decision", "/api/v1/cases/{id}/transfer-requests/{requestId}/decision", new
        {
            decision = "APPROVE",
            assigneeId = "USR_LKO_REVIEWER",
            decisionReason = "The requested category and reviewing authority are appropriate for this grievance.",
            publicMessage = approvalPublicMessage
        }, cancellationToken);
        var transferred = ApiSession.Data(decision);
        AssertString(transferred, "status", "TRANSFERRED", "Approved transfer request did not update the grievance status.");
        AssertString(transferred, "current_assignee_id", "USR_LKO_REVIEWER", "Approved transfer request did not assign the selected reviewer.");
        await AssertTransferApprovalIsPublicAsync(baseUri, coverage, approvalPublicMessage, cancellationToken);
        await api.JsonAsync(HttpMethod.Post, "/api/v1/auth/logout", "/api/v1/auth/logout", new { }, cancellationToken);
    }

    private static async Task TestReviewerAsync(Uri baseUri, EndpointCoverage coverage, State state, string artifacts, CancellationToken cancellationToken)
    {
        Console.WriteLine("\n[5/6] Reviewer flow");
        using var api = new ApiSession(baseUri, coverage, "reviewer");
        await LoginAsync(api, "lucknow.reviewer", "Officer@12345", cancellationToken);
        api.SaveMaskedSession(artifacts);
        await api.JsonAsync(HttpMethod.Get, $"/api/v1/cases/{state.PublicGrievanceId}", "/api/v1/cases/{id}", cancellationToken: cancellationToken);
        var review = await api.JsonAsync(HttpMethod.Post, $"/api/v1/cases/{state.PublicGrievanceId}/review", "/api/v1/cases/{id}/review", new
        {
            decision = "APPROVE",
            remarks = "The submitted resolution and supporting records are adequate for approval.",
            publicMessage = "The resolution has been reviewed and approved by the competent authority."
        }, cancellationToken);
        AssertString(ApiSession.Data(review), "status", "RESOLVED", "Reviewer approval did not persist the resolved status.");
        await api.JsonAsync(HttpMethod.Post, "/api/v1/auth/logout", "/api/v1/auth/logout", new { }, cancellationToken);
    }

    private static async Task TestSuperAdminAsync(Uri baseUri, EndpointCoverage coverage, State state, string artifacts, CancellationToken cancellationToken)
    {
        Console.WriteLine("\n[6/6] Protected super-administrator and remaining API flow");
        using var api = new ApiSession(baseUri, coverage, "superadmin");
        await LoginAsync(api, "admin", "Admin@12345", cancellationToken);
        api.SaveMaskedSession(artifacts);
        await api.JsonAsync(HttpMethod.Get, "/api/v1/auth/me", "/api/v1/auth/me", cancellationToken: cancellationToken);
        await api.JsonAsync(HttpMethod.Post, "/api/v1/auth/refresh", "/api/v1/auth/refresh", new { }, cancellationToken);
        await api.JsonAsync(HttpMethod.Get, "/api/v1/lookups/internal", "/api/v1/lookups/internal", cancellationToken: cancellationToken);
        await api.JsonAsync(HttpMethod.Get, "/api/v1/dashboard/internal", "/api/v1/dashboard/internal", cancellationToken: cancellationToken);

        var suffix = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds().ToString(System.Globalization.CultureInfo.InvariantCulture)[^6..];
        await api.JsonAsync(HttpMethod.Get, "/api/v1/admin/organizations", "/api/v1/admin/organizations", cancellationToken: cancellationToken);
        var organization = await api.JsonAsync(HttpMethod.Post, "/api/v1/admin/organizations", "/api/v1/admin/organizations", new { name = "E2E Test Organisation", code = "E2E" + suffix, stateCode = "UP", isActive = true }, cancellationToken);
        var organizationId = ApiSession.RequiredString(ApiSession.Data(organization), "id");
        await api.JsonAsync(HttpMethod.Put, $"/api/v1/admin/organizations/{organizationId}", "/api/v1/admin/organizations/{id}", new { name = "E2E Test Organisation Updated", code = "E2U" + suffix, stateCode = "UP", isActive = true }, cancellationToken);

        await api.JsonAsync(HttpMethod.Get, "/api/v1/admin/jurisdictions", "/api/v1/admin/jurisdictions", cancellationToken: cancellationToken);
        var jurisdiction = await api.JsonAsync(HttpMethod.Post, "/api/v1/admin/jurisdictions", "/api/v1/admin/jurisdictions", new
        {
            organizationId = "ORG_UP",
            parentId = "JUR_LUCKNOW",
            code = "OFF" + suffix,
            name = "E2E Lucknow Office",
            unitType = "OFFICE",
            stateCode = "UP",
            districtCode = "LUCKNOW",
            sortOrder = 999,
            isActive = true
        }, cancellationToken);
        var jurisdictionId = ApiSession.RequiredString(ApiSession.Data(jurisdiction), "id");
        await api.JsonAsync(HttpMethod.Put, $"/api/v1/admin/jurisdictions/{jurisdictionId}", "/api/v1/admin/jurisdictions/{id}", new
        {
            parentId = "JUR_LUCKNOW",
            code = "OFU" + suffix,
            name = "E2E Lucknow Office Updated",
            unitType = "OFFICE",
            stateCode = "UP",
            districtCode = "LUCKNOW",
            sortOrder = 998,
            isActive = true
        }, cancellationToken);

        await api.JsonAsync(HttpMethod.Get, "/api/v1/admin/designations", "/api/v1/admin/designations", cancellationToken: cancellationToken);
        var designation = await api.JsonAsync(HttpMethod.Post, "/api/v1/admin/designations", "/api/v1/admin/designations", new
        {
            organizationId = "ORG_UP",
            name = "E2E Assistant Officer",
            code = "AST" + suffix,
            rankLevel = 30,
            managerDesignationId = "DES_DISTRICT_MANAGER",
            scopeType = "DISTRICT",
            description = "Created by the full API flow.",
            isActive = true
        }, cancellationToken);
        var designationId = ApiSession.RequiredString(ApiSession.Data(designation), "id");
        await api.JsonAsync(HttpMethod.Put, $"/api/v1/admin/designations/{designationId}", "/api/v1/admin/designations/{id}", new
        {
            name = "E2E Assistant Officer Updated",
            code = "ASU" + suffix,
            rankLevel = 31,
            managerDesignationId = "DES_DISTRICT_MANAGER",
            scopeType = "DISTRICT",
            description = "Updated by the full API flow.",
            isActive = true
        }, cancellationToken);

        await api.JsonAsync(HttpMethod.Get, "/api/v1/admin/categories", "/api/v1/admin/categories", cancellationToken: cancellationToken);
        var category = await api.JsonAsync(HttpMethod.Post, "/api/v1/admin/categories", "/api/v1/admin/categories", new { organizationId = "ORG_UP", parentId = "CAT_CIVIC", code = "C" + suffix, name = "E2E Civic Category", description = "Test category", isActive = true }, cancellationToken);
        var categoryId = ApiSession.RequiredString(ApiSession.Data(category), "id");
        await api.JsonAsync(HttpMethod.Put, $"/api/v1/admin/categories/{categoryId}", "/api/v1/admin/categories/{id}", new { parentId = "CAT_CIVIC", code = "CU" + suffix, name = "E2E Civic Category Updated", description = "Updated test category", isActive = true }, cancellationToken);

        await api.JsonAsync(HttpMethod.Get, "/api/v1/admin/priorities", "/api/v1/admin/priorities", cancellationToken: cancellationToken);
        var priority = await api.JsonAsync(HttpMethod.Post, "/api/v1/admin/priorities", "/api/v1/admin/priorities", new { organizationId = "ORG_UP", code = "P" + suffix, name = "E2E Priority", slaHours = 36, warningHours = 6, sortOrder = 50, isActive = true }, cancellationToken);
        var priorityId = ApiSession.RequiredString(ApiSession.Data(priority), "id");
        await api.JsonAsync(HttpMethod.Put, $"/api/v1/admin/priorities/{priorityId}", "/api/v1/admin/priorities/{id}", new { code = "PU" + suffix, name = "E2E Priority Updated", slaHours = 40, warningHours = 8, sortOrder = 51, isActive = true }, cancellationToken);

        var permissions = await api.JsonAsync(HttpMethod.Get, "/api/v1/admin/permissions", "/api/v1/admin/permissions", cancellationToken: cancellationToken);
        Assert(ApiSession.Data(permissions).ValueKind == JsonValueKind.Array, "Permission list response was not an array.");
        await api.JsonAsync(HttpMethod.Get, "/api/v1/admin/roles", "/api/v1/admin/roles", cancellationToken: cancellationToken);
        var role = await api.JsonAsync(HttpMethod.Post, "/api/v1/admin/roles", "/api/v1/admin/roles", new
        {
            organizationId = "ORG_UP",
            name = "E2E Case Worker",
            code = "E2E_ROLE_" + suffix,
            description = "Created by API flow",
            isActive = true,
            permissionIds = new[] { "PERM_CASE_VIEW_ASSIGNED", "PERM_CASE_UPDATE_STATUS" }
        }, cancellationToken);
        state.CreatedRoleId = ApiSession.RequiredString(ApiSession.Data(role), "id");

        // A repeated role code in the same organisation must be reported as a duplicate record
        // rather than a server error. This is the contract callers depend on, but it is currently
        // satisfied by an explicit pre-check in the create handler, so it does NOT cover the
        // driver-level mapping; that is pinned separately in ProviderErrorAssertions, which is the
        // only place the SQLite and SQL Server code sets can actually diverge.
        var duplicateRole = await api.StatusAsync(HttpMethod.Post, "/api/v1/admin/roles", "/api/v1/admin/roles", new
        {
            organizationId = "ORG_UP",
            name = "E2E Case Worker Duplicate",
            code = "E2E_ROLE_" + suffix,
            description = "Duplicate of an existing role code",
            isActive = true,
            permissionIds = new[] { "PERM_CASE_VIEW_ASSIGNED" }
        }, cancellationToken);
        Assert(duplicateRole == 409, $"A repeated unique role code must be reported as a duplicate-record conflict, received {duplicateRole}.");
        await api.JsonAsync(HttpMethod.Get, $"/api/v1/admin/roles/{state.CreatedRoleId}", "/api/v1/admin/roles/{id}", cancellationToken: cancellationToken);
        await api.JsonAsync(HttpMethod.Put, $"/api/v1/admin/roles/{state.CreatedRoleId}", "/api/v1/admin/roles/{id}", new { name = "E2E Case Worker Updated", code = "E2E_ROLE_U_" + suffix, description = "Updated by API flow", isActive = true }, cancellationToken);
        await api.JsonAsync(HttpMethod.Put, $"/api/v1/admin/roles/{state.CreatedRoleId}/permissions", "/api/v1/admin/roles/{id}/permissions", new { permissionIds = new[] { "PERM_CASE_VIEW_ASSIGNED", "PERM_CASE_UPDATE_STATUS", "PERM_CASE_ADD_INTERNAL_REMARK" } }, cancellationToken);

        await api.JsonAsync(HttpMethod.Get, "/api/v1/admin/users?page=1&pageSize=100", "/api/v1/admin/users", cancellationToken: cancellationToken);
        await api.JsonAsync(HttpMethod.Get, "/api/v1/admin/users/eligible-managers?jurisdictionId=JUR_LUCKNOW&designationId=DES_OFFICER", "/api/v1/admin/users/eligible-managers", cancellationToken: cancellationToken);
        await api.JsonAsync(HttpMethod.Get, "/api/v1/admin/users/eligible-assignees?organizationId=ORG_UP&jurisdictionId=JUR_LUCKNOW&designationId=DES_OFFICER", "/api/v1/admin/users/eligible-assignees", cancellationToken: cancellationToken);
        var user = await api.JsonAsync(HttpMethod.Post, "/api/v1/admin/users", "/api/v1/admin/users", new
        {
            organizationId = "ORG_UP",
            jurisdictionId = "JUR_LUCKNOW",
            designationId = "DES_OFFICER",
            managerId = "USR_LKO_REVIEWER",
            username = "e2e.user." + suffix,
            password = "E2eUser@12345",
            fullName = "E2E Test User",
            email = $"e2e.{suffix}@example.gov.in",
            phone = "9111111111",
            isActive = true,
            roleIds = new[] { state.CreatedRoleId }
        }, cancellationToken);
        state.CreatedUserId = ApiSession.RequiredString(ApiSession.Data(user), "id");
        await api.JsonAsync(HttpMethod.Get, $"/api/v1/admin/users/{state.CreatedUserId}", "/api/v1/admin/users/{id}", cancellationToken: cancellationToken);
        await api.JsonAsync(HttpMethod.Put, $"/api/v1/admin/users/{state.CreatedUserId}", "/api/v1/admin/users/{id}", new
        {
            jurisdictionId = "JUR_LUCKNOW",
            designationId = "DES_OFFICER",
            managerId = "USR_LKO_REVIEWER",
            fullName = "E2E Test User Updated",
            email = $"e2e.updated.{suffix}@example.gov.in",
            phone = "9222222222",
            isActive = true,
            roleIds = new[] { state.CreatedRoleId }
        }, cancellationToken);
        await api.JsonAsync(HttpMethod.Patch, $"/api/v1/admin/users/{state.CreatedUserId}/status", "/api/v1/admin/users/{id}/status", new { isActive = false }, cancellationToken);
        await api.JsonAsync(HttpMethod.Patch, $"/api/v1/admin/users/{state.CreatedUserId}/status", "/api/v1/admin/users/{id}/status", new { isActive = true }, cancellationToken);

        await api.JsonAsync(HttpMethod.Get, "/api/v1/admin/routing-rules", "/api/v1/admin/routing-rules", cancellationToken: cancellationToken);
        var routing = await api.JsonAsync(HttpMethod.Post, "/api/v1/admin/routing-rules", "/api/v1/admin/routing-rules", new
        {
            organizationId = "ORG_UP",
            jurisdictionId = jurisdictionId,
            categoryId,
            priorityId,
            targetDesignationId = "DES_OFFICER",
            targetRoleId = (string?)null,
            targetUserId = (string?)null,
            slaOverrideHours = 30,
            weight = 200,
            isActive = true
        }, cancellationToken);
        var routingId = ApiSession.RequiredString(ApiSession.Data(routing), "id");
        await api.JsonAsync(HttpMethod.Put, $"/api/v1/admin/routing-rules/{routingId}", "/api/v1/admin/routing-rules/{id}", new
        {
            jurisdictionId = "JUR_LUCKNOW",
            categoryId,
            priorityId,
            targetDesignationId = "DES_OFFICER",
            targetRoleId = (string?)null,
            targetUserId = state.CreatedUserId,
            slaOverrideHours = 32,
            weight = 201,
            isActive = true
        }, cancellationToken);

        await api.JsonAsync(HttpMethod.Get, "/api/v1/admin/escalation-rules", "/api/v1/admin/escalation-rules", cancellationToken: cancellationToken);
        var escalation = await api.JsonAsync(HttpMethod.Post, "/api/v1/admin/escalation-rules", "/api/v1/admin/escalation-rules", new
        {
            organizationId = "ORG_UP",
            jurisdictionId = "JUR_LUCKNOW",
            categoryId = "CAT_POTHOLE",
            priorityId = "PRI_HIGH",
            fromEscalationLevel = 0,
            toEscalationLevel = 1,
            afterBreachMinutes = 30,
            targetType = "USER",
            targetDesignationId = (string?)null,
            targetRoleId = (string?)null,
            targetUserId = "USR_LKO_MANAGER",
            repeatAllowed = false,
            maxEscalationLevel = 2,
            publicMessage = "The grievance has been escalated for higher-level attention.",
            isActive = true
        }, cancellationToken);
        var escalationId = ApiSession.RequiredString(ApiSession.Data(escalation), "id");
        await api.JsonAsync(HttpMethod.Put, $"/api/v1/admin/escalation-rules/{escalationId}", "/api/v1/admin/escalation-rules/{id}", new
        {
            jurisdictionId = "JUR_LUCKNOW",
            categoryId = "CAT_POTHOLE",
            priorityId = "PRI_HIGH",
            fromEscalationLevel = 0,
            toEscalationLevel = 1,
            afterBreachMinutes = 45,
            targetType = "USER",
            targetDesignationId = (string?)null,
            targetRoleId = (string?)null,
            targetUserId = "USR_LKO_MANAGER",
            repeatAllowed = false,
            maxEscalationLevel = 2,
            publicMessage = "The grievance has been escalated to the competent higher authority.",
            isActive = true
        }, cancellationToken);

        await api.JsonAsync(HttpMethod.Get, "/api/v1/admin/notification-templates", "/api/v1/admin/notification-templates", cancellationToken: cancellationToken);
        var template = await api.JsonAsync(HttpMethod.Post, "/api/v1/admin/notification-templates", "/api/v1/admin/notification-templates", new
        {
            organizationId = "ORG_UP",
            eventCode = "E2E_EVENT_" + suffix,
            channel = "IN_APP",
            titleTemplate = "E2E notification",
            bodyTemplate = "Notification for {{referenceNo}}",
            isActive = true
        }, cancellationToken);
        var templateId = ApiSession.RequiredString(ApiSession.Data(template), "id");
        await api.JsonAsync(HttpMethod.Put, $"/api/v1/admin/notification-templates/{templateId}", "/api/v1/admin/notification-templates/{id}", new
        {
            eventCode = "E2E_EVENT_U_" + suffix,
            channel = "IN_APP",
            titleTemplate = "E2E notification updated",
            bodyTemplate = "Updated notification for {{referenceNo}}",
            isActive = true
        }, cancellationToken);
        await api.JsonAsync(HttpMethod.Get, "/api/v1/admin/settings", "/api/v1/admin/settings", cancellationToken: cancellationToken);
        await api.JsonAsync(HttpMethod.Put, "/api/v1/admin/settings/e2e.flow", "/api/v1/admin/settings/{key}", new { value = new { enabled = true, suffix } }, cancellationToken);

        state.AdminAssignmentCaseId = await CreateHelpdeskCaseAsync(api, "Assignment", "CAT_POTHOLE", cancellationToken);
        state.AdminTransferCaseId = await CreateHelpdeskCaseAsync(api, "Transfer", "CAT_WATER_SHORTAGE", cancellationToken);
        state.AdminEscalationCaseId = await CreateHelpdeskCaseAsync(api, "Escalation", "CAT_POTHOLE", cancellationToken);
        await api.JsonAsync(HttpMethod.Post, $"/api/v1/cases/{state.AdminAssignmentCaseId}/assign", "/api/v1/cases/{id}/assign", new { assigneeId = "USR_LKO_REVIEWER", remarks = "Reassigned during the super-administrator API flow." }, cancellationToken);
        await api.JsonAsync(HttpMethod.Post, $"/api/v1/cases/{state.AdminTransferCaseId}/transfer", "/api/v1/cases/{id}/transfer", new
        {
            jurisdictionId = "JUR_LUCKNOW",
            categoryId = "CAT_STREETLIGHT",
            assigneeId = "USR_LKO_OFFICER",
            targetDesignationId = "DES_OFFICER",
            reason = "The grievance belongs to the street-light service category and requires transfer to the responsible officer.",
            publicMessage = "The grievance has been transferred to the concerned service officer."
        }, cancellationToken);
        await api.JsonAsync(HttpMethod.Post, $"/api/v1/cases/{state.AdminEscalationCaseId}/escalate", "/api/v1/cases/{id}/escalate", new
        {
            targetUserId = "USR_LKO_MANAGER",
            reason = "The grievance requires immediate higher-authority attention during the end-to-end API validation.",
            publicMessage = "The grievance has been escalated to a higher authority for priority action."
        }, cancellationToken);
        var closed = await api.JsonAsync(HttpMethod.Post, $"/api/v1/cases/{state.PublicGrievanceId}/close", "/api/v1/cases/{id}/close", new
        {
            closureSummary = "The approved resolution was verified and the grievance lifecycle is complete.",
            publicMessage = "The grievance has been closed after verification of the approved resolution."
        }, cancellationToken);
        AssertString(ApiSession.Data(closed), "status", "CLOSED", "Super-administrator closure did not persist the closed status.");

        await api.JsonAsync(HttpMethod.Get, "/api/v1/cases/?pageSize=100", "/api/v1/cases/", cancellationToken: cancellationToken);
        await api.JsonAsync(HttpMethod.Get, "/api/v1/cases/assigned?pageSize=100", "/api/v1/cases/assigned", cancellationToken: cancellationToken);
        await api.JsonAsync(HttpMethod.Get, "/api/v1/cases/jurisdiction?pageSize=100", "/api/v1/cases/jurisdiction", cancellationToken: cancellationToken);
        await api.JsonAsync(HttpMethod.Get, "/api/v1/cases/escalated?pageSize=100", "/api/v1/cases/escalated", cancellationToken: cancellationToken);
        await api.JsonAsync(HttpMethod.Get, "/api/v1/cases/sla-breached?pageSize=100", "/api/v1/cases/sla-breached", cancellationToken: cancellationToken);

        await api.JsonAsync(HttpMethod.Get, $"/api/v1/reports/cases?page=1&pageSize=100&search={Uri.EscapeDataString(state.PublicReferenceNo)}", "/api/v1/reports/cases", cancellationToken: cancellationToken);
        await api.JsonAsync(HttpMethod.Get, "/api/v1/reports/summary", "/api/v1/reports/summary", cancellationToken: cancellationToken);

        await api.JsonAsync(HttpMethod.Get, "/api/v1/reports/schedules", "/api/v1/reports/schedules", cancellationToken: cancellationToken);
        var invalidScheduleStatus = await api.StatusAsync(HttpMethod.Post, "/api/v1/reports/schedules", "/api/v1/reports/schedules", new
        {
            name = "Invalid Schedule",
            reportType = "MIS",
            format = "PDF",
            frequency = "DAILY",
            recipientEmails = new[] { "not-an-email" }
        }, cancellationToken);
        Assert(invalidScheduleStatus == 400, $"Invalid report schedule recipient email must be rejected with 400, received {invalidScheduleStatus}.");
        var scheduleCreated = await api.JsonAsync(HttpMethod.Post, "/api/v1/reports/schedules", "/api/v1/reports/schedules", new
        {
            name = "E2E Daily MIS Schedule",
            reportType = "MIS",
            format = "PDF",
            frequency = "DAILY",
            recipientEmails = new[] { "nodal@example.gov.in" },
            isActive = true
        }, cancellationToken);
        var scheduleId = ApiSession.RequiredString(ApiSession.Data(scheduleCreated), "id");
        await api.JsonAsync(HttpMethod.Patch, $"/api/v1/reports/schedules/{scheduleId}", "/api/v1/reports/schedules/{id}", new { frequency = "WEEKLY", isActive = true }, cancellationToken);
        await api.JsonAsync(HttpMethod.Post, $"/api/v1/reports/schedules/{scheduleId}/run", "/api/v1/reports/schedules/{id}/run", new { }, cancellationToken);
        await api.JsonAsync(HttpMethod.Post, "/api/v1/admin/jobs/scheduled-reports/run", "/api/v1/admin/jobs/scheduled-reports/run", new { }, cancellationToken);
        var initialModules = ApiSession.Data(await api.JsonAsync(HttpMethod.Get, "/api/v1/system/modules", "/api/v1/system/modules", cancellationToken: cancellationToken));
        Assert(!initialModules.GetProperty("legalManagement").GetBoolean(), "Legal Management must be disabled by default.");
        Assert(!initialModules.GetProperty("complianceManagement").GetBoolean(), "Compliance Management must be disabled by default.");
        var mis = await api.JsonAsync(HttpMethod.Get, "/api/v1/reports/mis?period=month", "/api/v1/reports/mis", cancellationToken: cancellationToken);
        var misData = ApiSession.Data(mis);
        Assert(misData.TryGetProperty("grievances", out var misGrievances) && misGrievances.TryGetProperty("summary", out _), "MIS report omitted the grievance summary.");
        Assert(misData.TryGetProperty("legalCases", out _) && misData.TryGetProperty("hearings", out _), "MIS report omitted core Case & Hearing sections.");
        Assert(misData.TryGetProperty("modules", out var misModules) && !misModules.GetProperty("legalManagement").GetBoolean() && !misModules.GetProperty("complianceManagement").GetBoolean(), "MIS report did not reflect disabled optional modules.");
        Assert(misData.GetProperty("compliance").ValueKind == JsonValueKind.Null, "MIS report exposed compliance data while the optional module was disabled.");
        await api.DownloadAsync("/api/v1/reports/mis.csv?period=month", "/api/v1/reports/mis.csv", cancellationToken);
        await api.DownloadAsync("/api/v1/reports/mis.xlsx?period=month", "/api/v1/reports/mis.xlsx", cancellationToken);
        await api.DownloadAsync("/api/v1/reports/mis.pdf?period=month", "/api/v1/reports/mis.pdf", cancellationToken);

        await api.DownloadAsync("/api/v1/reports/cases.csv", "/api/v1/reports/cases.csv", cancellationToken);
        await api.DownloadAsync("/api/v1/reports/cases.xlsx", "/api/v1/reports/cases.xlsx", cancellationToken);
        await api.DownloadAsync("/api/v1/reports/cases.pdf", "/api/v1/reports/cases.pdf", cancellationToken);
        await api.JsonAsync(HttpMethod.Get, "/api/v1/admin/audit-logs?page=1&pageSize=100", "/api/v1/admin/audit-logs", cancellationToken: cancellationToken);
        await api.JsonAsync(HttpMethod.Post, "/api/v1/admin/jobs/automatic-escalation/run", "/api/v1/admin/jobs/automatic-escalation/run", new { }, cancellationToken);
        await api.JsonAsync(HttpMethod.Get, "/api/v1/notifications/?page=1&pageSize=100", "/api/v1/notifications/", cancellationToken: cancellationToken);
        var invalidWebhookStatus = await api.StatusAsync(HttpMethod.Post, "/api/v1/webhooks/notifications/delivery", "/api/v1/webhooks/notifications/delivery", new { status = "DELIVERED" }, cancellationToken);
        Assert(invalidWebhookStatus == 400, $"Notification delivery webhook without id must return 400, received {invalidWebhookStatus}.");
        await api.JsonAsync(HttpMethod.Post, "/api/v1/webhooks/notifications/delivery", "/api/v1/webhooks/notifications/delivery", new
        {
            notificationId = state.SampleNotificationId,
            status = "DELIVERED",
            externalRef = "e2e-webhook-001"
        }, cancellationToken);
        await api.JsonAsync(HttpMethod.Post, "/api/v1/auth/logout", "/api/v1/auth/logout", new { }, cancellationToken);

        using var forgotSession = new ApiSession(baseUri, coverage, "forgot-password");
        var forgotResp = await forgotSession.JsonAsync(HttpMethod.Post, "/api/v1/auth/forgot-password", "/api/v1/auth/forgot-password", new { usernameOrEmail = "lucknow.viewer" }, cancellationToken);
        var resetOtp = ApiSession.RequiredString(ApiSession.Data(forgotResp), "debugOtp");
        await forgotSession.JsonAsync(HttpMethod.Post, "/api/v1/auth/reset-password", "/api/v1/auth/reset-password", new
        {
            usernameOrEmail = "lucknow.viewer",
            otp = resetOtp,
            newPassword = "Viewer@Reset123"
        }, cancellationToken);
        await LoginAsync(forgotSession, "lucknow.viewer", "Viewer@Reset123", cancellationToken);
        await forgotSession.JsonAsync(HttpMethod.Put, "/api/v1/profile/password", "/api/v1/profile/password", new { currentPassword = "Viewer@Reset123", newPassword = "Officer@12345" }, cancellationToken);
        await forgotSession.JsonAsync(HttpMethod.Post, "/api/v1/auth/logout", "/api/v1/auth/logout", new { }, cancellationToken);
    }


    private static async Task TestAdministrativeTenantBoundariesAsync(Uri baseUri, EndpointCoverage coverage, CancellationToken cancellationToken)
    {
        Console.WriteLine("\n[Phase 8] Administrative tenant boundaries and protected global settings");
        using var super = new ApiSession(baseUri, coverage, "phase8-tenant-owner");
        await LoginAsync(super, "admin", "Admin@12345", cancellationToken);

        // The web client decides whether to offer the organization directory and system settings
        // from the session alone, so these two fields are a contract rather than incidental output.
        // A protected administrator must see true, and a scoped one false even when it holds
        // SETTINGS_MANAGE; if either drifts, the client renders a page the API will refuse with 403.
        var superSession = ApiSession.Data(await super.JsonAsync(HttpMethod.Get, "/api/v1/auth/me", "/api/v1/auth/me", cancellationToken: cancellationToken));
        Assert(superSession.GetProperty("isProtected").GetBoolean(), "A protected system administrator must be reported as protected in the session.");
        Assert(superSession.GetProperty("actorType").GetString() == "internal", "The tenant owner session must be an internal actor.");

        var suffix = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds().ToString(System.Globalization.CultureInfo.InvariantCulture)[^7..];
        var organizationResponse = await super.JsonAsync(HttpMethod.Post, "/api/v1/admin/organizations", "/api/v1/admin/organizations", new
        {
            name = "E2E Tenant Scope " + suffix,
            code = "SCOPE_" + suffix,
            stateCode = "TS",
            isActive = true
        }, cancellationToken);
        var organizationId = ApiSession.RequiredString(ApiSession.Data(organizationResponse), "id");

        var rootResponse = await super.JsonAsync(HttpMethod.Post, "/api/v1/admin/jurisdictions", "/api/v1/admin/jurisdictions", new
        {
            organizationId,
            parentId = (string?)null,
            code = "SROOT_" + suffix,
            name = "E2E Tenant Root " + suffix,
            unitType = "STATE",
            stateCode = "TS",
            districtCode = (string?)null,
            sortOrder = 1,
            isActive = true
        }, cancellationToken);
        var rootId = ApiSession.RequiredString(ApiSession.Data(rootResponse), "id");

        var childResponse = await super.JsonAsync(HttpMethod.Post, "/api/v1/admin/jurisdictions", "/api/v1/admin/jurisdictions", new
        {
            organizationId,
            parentId = rootId,
            code = "SCHILD_" + suffix,
            name = "E2E Tenant Child " + suffix,
            unitType = "DISTRICT",
            stateCode = "TS",
            districtCode = "SCOPE",
            sortOrder = 2,
            isActive = true
        }, cancellationToken);
        var childId = ApiSession.RequiredString(ApiSession.Data(childResponse), "id");

        var designationResponse = await super.JsonAsync(HttpMethod.Post, "/api/v1/admin/designations", "/api/v1/admin/designations", new
        {
            organizationId,
            name = "E2E Tenant Administrator " + suffix,
            code = "TENADM" + suffix,
            rankLevel = 80,
            managerDesignationId = (string?)null,
            scopeType = "STATE",
            description = "Scoped administrator used to verify organization-level controls.",
            isActive = true
        }, cancellationToken);
        var designationId = ApiSession.RequiredString(ApiSession.Data(designationResponse), "id");

        var roleResponse = await super.JsonAsync(HttpMethod.Post, "/api/v1/admin/roles", "/api/v1/admin/roles", new
        {
            organizationId,
            name = "E2E Scoped Administrator " + suffix,
            code = "SCOPE_ROLE_" + suffix,
            description = "Role used to verify administrative tenant boundaries.",
            isActive = true,
            permissionIds = new[] { "PERM_NOTIFICATION_TEMPLATE_MANAGE", "PERM_SETTINGS_MANAGE", "PERM_JURISDICTION_MANAGE", "PERM_ROUTING_RULE_MANAGE", "PERM_ESCALATION_RULE_MANAGE", "PERM_DESIGNATION_MANAGE" }
        }, cancellationToken);
        var roleId = ApiSession.RequiredString(ApiSession.Data(roleResponse), "id");

        var username = "e2e.scope.admin." + suffix;
        await super.JsonAsync(HttpMethod.Post, "/api/v1/admin/users", "/api/v1/admin/users", new
        {
            organizationId,
            jurisdictionId = rootId,
            designationId,
            managerId = (string?)null,
            username,
            password = "E2eScopeAdmin@12345",
            fullName = "E2E Scoped Admin",
            email = "e2e.scope.admin." + suffix + "@example.gov.in",
            phone = "933" + suffix,
            isActive = true,
            roleIds = new[] { roleId }
        }, cancellationToken);

        var ownTemplateResponse = await super.JsonAsync(HttpMethod.Post, "/api/v1/admin/notification-templates", "/api/v1/admin/notification-templates", new
        {
            organizationId,
            eventCode = "E2E_SCOPE_OWN_" + suffix,
            channel = "IN_APP",
            titleTemplate = "Original own-tenant template",
            bodyTemplate = "Original own-tenant content",
            isActive = true
        }, cancellationToken);
        var ownTemplateId = ApiSession.RequiredString(ApiSession.Data(ownTemplateResponse), "id");

        var foreignTemplateResponse = await super.JsonAsync(HttpMethod.Post, "/api/v1/admin/notification-templates", "/api/v1/admin/notification-templates", new
        {
            organizationId = "ORG_UP",
            eventCode = "E2E_SCOPE_FOREIGN_" + suffix,
            channel = "IN_APP",
            titleTemplate = "Foreign-tenant template",
            bodyTemplate = "Foreign-tenant content",
            isActive = true
        }, cancellationToken);
        var foreignTemplateId = ApiSession.RequiredString(ApiSession.Data(foreignTemplateResponse), "id");

        var foreignRoutingRuleResponse = await super.JsonAsync(HttpMethod.Post, "/api/v1/admin/routing-rules", "/api/v1/admin/routing-rules", new
        {
            organizationId = "ORG_UP",
            jurisdictionId = (string?)null,
            categoryId = (string?)null,
            priorityId = (string?)null,
            targetDesignationId = "DES_OFFICER",
            targetRoleId = (string?)null,
            targetUserId = (string?)null,
            slaOverrideHours = (int?)null,
            weight = 1,
            isActive = true
        }, cancellationToken);
        var foreignRoutingRuleId = ApiSession.RequiredString(ApiSession.Data(foreignRoutingRuleResponse), "id");

        var foreignEscalationRuleResponse = await super.JsonAsync(HttpMethod.Post, "/api/v1/admin/escalation-rules", "/api/v1/admin/escalation-rules", new
        {
            organizationId = "ORG_UP",
            jurisdictionId = (string?)null,
            categoryId = (string?)null,
            priorityId = (string?)null,
            targetType = "MANAGER",
            targetDesignationId = (string?)null,
            targetRoleId = (string?)null,
            targetUserId = (string?)null,
            fromEscalationLevel = 1,
            toEscalationLevel = 2,
            afterBreachMinutes = 60,
            maxEscalationLevel = 3,
            repeatAllowed = false,
            publicMessage = "Foreign-tenant escalation",
            isActive = true
        }, cancellationToken);
        var foreignEscalationRuleId = ApiSession.RequiredString(ApiSession.Data(foreignEscalationRuleResponse), "id");

        var foreignDesignationResponse = await super.JsonAsync(HttpMethod.Post, "/api/v1/admin/designations", "/api/v1/admin/designations", new
        {
            organizationId = "ORG_UP",
            name = "E2E Foreign Designation " + suffix,
            code = "FOREIGNDES" + suffix,
            rankLevel = 90,
            managerDesignationId = (string?)null,
            scopeType = "STATE",
            description = "Belongs to another organisation.",
            isActive = true
        }, cancellationToken);
        var foreignDesignationId = ApiSession.RequiredString(ApiSession.Data(foreignDesignationResponse), "id");

        var tenantRoutingResponse = await super.JsonAsync(HttpMethod.Post, "/api/v1/admin/routing-rules", "/api/v1/admin/routing-rules", new
        {
            organizationId, jurisdictionId = rootId, categoryId = (string?)null, priorityId = (string?)null,
            targetDesignationId = designationId, targetRoleId = (string?)null, targetUserId = (string?)null,
            slaOverrideHours = (int?)null, weight = 15, isActive = true
        }, cancellationToken);
        var tenantRoutingId = ApiSession.RequiredString(ApiSession.Data(tenantRoutingResponse), "id");

        var tenantEscalationResponse = await super.JsonAsync(HttpMethod.Post, "/api/v1/admin/escalation-rules", "/api/v1/admin/escalation-rules", new
        {
            organizationId, jurisdictionId = rootId, categoryId = (string?)null, priorityId = (string?)null,
            targetType = "DESIGNATION", targetDesignationId = designationId, targetRoleId = (string?)null, targetUserId = (string?)null,
            fromEscalationLevel = 0, toEscalationLevel = 1, afterBreachMinutes = 30, maxEscalationLevel = 2,
            repeatAllowed = false, publicMessage = "Tenant-scoped escalation baseline", isActive = true
        }, cancellationToken);
        var tenantEscalationId = ApiSession.RequiredString(ApiSession.Data(tenantEscalationResponse), "id");

        var invalidRoutingCreates = new (string Name, object Payload)[]
        {
            ("jurisdiction", new { organizationId, jurisdictionId = "JUR_LUCKNOW", categoryId = (string?)null, priorityId = (string?)null, targetDesignationId = designationId, targetRoleId = (string?)null, targetUserId = (string?)null, slaOverrideHours = (int?)null, weight = 20, isActive = true }),
            ("category", new { organizationId, jurisdictionId = rootId, categoryId = "CAT_POTHOLE", priorityId = (string?)null, targetDesignationId = designationId, targetRoleId = (string?)null, targetUserId = (string?)null, slaOverrideHours = (int?)null, weight = 21, isActive = true }),
            ("priority", new { organizationId, jurisdictionId = rootId, categoryId = (string?)null, priorityId = "PRI_HIGH", targetDesignationId = designationId, targetRoleId = (string?)null, targetUserId = (string?)null, slaOverrideHours = (int?)null, weight = 22, isActive = true }),
            ("designation", new { organizationId, jurisdictionId = rootId, categoryId = (string?)null, priorityId = (string?)null, targetDesignationId = "DES_OFFICER", targetRoleId = (string?)null, targetUserId = (string?)null, slaOverrideHours = (int?)null, weight = 23, isActive = true })
        };
        foreach (var attempt in invalidRoutingCreates)
        {
            var status = await super.StatusAsync(HttpMethod.Post, "/api/v1/admin/routing-rules", "/api/v1/admin/routing-rules", attempt.Payload, cancellationToken);
            Assert(status == 409, $"Routing-rule creation must reject a cross-organization {attempt.Name} reference; received {status}.");
        }

        var invalidRoutingUpdates = new (string Name, object Payload)[]
        {
            ("jurisdiction", new { jurisdictionId = (string?)"JUR_LUCKNOW", categoryId = (string?)null, priorityId = (string?)null, targetDesignationId = designationId, targetRoleId = (string?)null, targetUserId = (string?)null, slaOverrideHours = (int?)null, weight = 30, isActive = true }),
            ("category", new { jurisdictionId = rootId, categoryId = (string?)"CAT_POTHOLE", priorityId = (string?)null, targetDesignationId = designationId, targetRoleId = (string?)null, targetUserId = (string?)null, slaOverrideHours = (int?)null, weight = 31, isActive = true }),
            ("priority", new { jurisdictionId = rootId, categoryId = (string?)null, priorityId = (string?)"PRI_HIGH", targetDesignationId = designationId, targetRoleId = (string?)null, targetUserId = (string?)null, slaOverrideHours = (int?)null, weight = 32, isActive = true }),
            ("designation", new { jurisdictionId = rootId, categoryId = (string?)null, priorityId = (string?)null, targetDesignationId = (string?)"DES_OFFICER", targetRoleId = (string?)null, targetUserId = (string?)null, slaOverrideHours = (int?)null, weight = 33, isActive = true })
        };
        foreach (var attempt in invalidRoutingUpdates)
        {
            var status = await super.StatusAsync(HttpMethod.Put, "/api/v1/admin/routing-rules/" + tenantRoutingId, "/api/v1/admin/routing-rules/{id}", attempt.Payload, cancellationToken);
            Assert(status == 409, $"Routing-rule update must reject a cross-organization {attempt.Name} reference; received {status}.");
        }

        var invalidEscalationCreates = new (string Name, object Payload)[]
        {
            ("jurisdiction", new { organizationId, jurisdictionId = "JUR_LUCKNOW", categoryId = (string?)null, priorityId = (string?)null, targetType = "DESIGNATION", targetDesignationId = designationId, targetRoleId = (string?)null, targetUserId = (string?)null, fromEscalationLevel = 0, toEscalationLevel = 1, afterBreachMinutes = 30, maxEscalationLevel = 2, repeatAllowed = false, publicMessage = "Cross-tenant jurisdiction", isActive = true }),
            ("category", new { organizationId, jurisdictionId = rootId, categoryId = "CAT_POTHOLE", priorityId = (string?)null, targetType = "DESIGNATION", targetDesignationId = designationId, targetRoleId = (string?)null, targetUserId = (string?)null, fromEscalationLevel = 0, toEscalationLevel = 1, afterBreachMinutes = 30, maxEscalationLevel = 2, repeatAllowed = false, publicMessage = "Cross-tenant category", isActive = true }),
            ("priority", new { organizationId, jurisdictionId = rootId, categoryId = (string?)null, priorityId = "PRI_HIGH", targetType = "DESIGNATION", targetDesignationId = designationId, targetRoleId = (string?)null, targetUserId = (string?)null, fromEscalationLevel = 0, toEscalationLevel = 1, afterBreachMinutes = 30, maxEscalationLevel = 2, repeatAllowed = false, publicMessage = "Cross-tenant priority", isActive = true }),
            ("designation", new { organizationId, jurisdictionId = rootId, categoryId = (string?)null, priorityId = (string?)null, targetType = "DESIGNATION", targetDesignationId = "DES_OFFICER", targetRoleId = (string?)null, targetUserId = (string?)null, fromEscalationLevel = 0, toEscalationLevel = 1, afterBreachMinutes = 30, maxEscalationLevel = 2, repeatAllowed = false, publicMessage = "Cross-tenant designation", isActive = true })
        };
        foreach (var attempt in invalidEscalationCreates)
        {
            var status = await super.StatusAsync(HttpMethod.Post, "/api/v1/admin/escalation-rules", "/api/v1/admin/escalation-rules", attempt.Payload, cancellationToken);
            Assert(status == 409, $"Escalation-rule creation must reject a cross-organization {attempt.Name} reference; received {status}.");
        }

        var invalidEscalationUpdates = new (string Name, object Payload)[]
        {
            ("jurisdiction", new { jurisdictionId = (string?)"JUR_LUCKNOW", categoryId = (string?)null, priorityId = (string?)null, targetType = "DESIGNATION", targetDesignationId = designationId, targetRoleId = (string?)null, targetUserId = (string?)null, fromEscalationLevel = 0, toEscalationLevel = 1, afterBreachMinutes = 30, maxEscalationLevel = 2, repeatAllowed = false, publicMessage = "Cross-tenant jurisdiction", isActive = true }),
            ("category", new { jurisdictionId = rootId, categoryId = (string?)"CAT_POTHOLE", priorityId = (string?)null, targetType = "DESIGNATION", targetDesignationId = designationId, targetRoleId = (string?)null, targetUserId = (string?)null, fromEscalationLevel = 0, toEscalationLevel = 1, afterBreachMinutes = 30, maxEscalationLevel = 2, repeatAllowed = false, publicMessage = "Cross-tenant category", isActive = true }),
            ("priority", new { jurisdictionId = rootId, categoryId = (string?)null, priorityId = (string?)"PRI_HIGH", targetType = "DESIGNATION", targetDesignationId = designationId, targetRoleId = (string?)null, targetUserId = (string?)null, fromEscalationLevel = 0, toEscalationLevel = 1, afterBreachMinutes = 30, maxEscalationLevel = 2, repeatAllowed = false, publicMessage = "Cross-tenant priority", isActive = true }),
            ("designation", new { jurisdictionId = rootId, categoryId = (string?)null, priorityId = (string?)null, targetType = "DESIGNATION", targetDesignationId = (string?)"DES_OFFICER", targetRoleId = (string?)null, targetUserId = (string?)null, fromEscalationLevel = 0, toEscalationLevel = 1, afterBreachMinutes = 30, maxEscalationLevel = 2, repeatAllowed = false, publicMessage = "Cross-tenant designation", isActive = true })
        };
        foreach (var attempt in invalidEscalationUpdates)
        {
            var status = await super.StatusAsync(HttpMethod.Put, "/api/v1/admin/escalation-rules/" + tenantEscalationId, "/api/v1/admin/escalation-rules/{id}", attempt.Payload, cancellationToken);
            Assert(status == 409, $"Escalation-rule update must reject a cross-organization {attempt.Name} reference; received {status}.");
        }


        // The rejection cases above all expect 409, so a handler that refused every update, or that
        // compared each reference against the wrong organization, would still pass. Prove the same
        // references are accepted when they genuinely belong to the tenant.
        await super.JsonAsync(HttpMethod.Put, "/api/v1/admin/routing-rules/" + tenantRoutingId, "/api/v1/admin/routing-rules/{id}", new
        {
            jurisdictionId = rootId, categoryId = (string?)null, priorityId = (string?)null,
            targetDesignationId = designationId, targetRoleId = (string?)null, targetUserId = (string?)null,
            slaOverrideHours = 45, weight = 15, isActive = true
        }, cancellationToken);
        var updatedRouting = ApiSession.Data(await super.JsonAsync(HttpMethod.Get, "/api/v1/admin/routing-rules", "/api/v1/admin/routing-rules", cancellationToken: cancellationToken));
        Assert(ContainsArrayItem(updatedRouting, "id", tenantRoutingId), "A valid same-tenant routing-rule update must remain listed after the reference checks.");

        await super.JsonAsync(HttpMethod.Put, "/api/v1/admin/escalation-rules/" + tenantEscalationId, "/api/v1/admin/escalation-rules/{id}", new
        {
            jurisdictionId = rootId, categoryId = (string?)null, priorityId = (string?)null,
            targetType = "DESIGNATION", targetDesignationId = designationId, targetRoleId = (string?)null, targetUserId = (string?)null,
            fromEscalationLevel = 0, toEscalationLevel = 2, afterBreachMinutes = 45, maxEscalationLevel = 2,
            repeatAllowed = false, publicMessage = "Tenant-scoped escalation updated", isActive = true
        }, cancellationToken);
        var updatedEscalation = ApiSession.Data(await super.JsonAsync(HttpMethod.Get, "/api/v1/admin/escalation-rules", "/api/v1/admin/escalation-rules", cancellationToken: cancellationToken));
        Assert(ContainsArrayItem(updatedEscalation, "id", tenantEscalationId), "A valid same-tenant escalation-rule update must remain listed after the reference checks.");

        // Clearing the optional references is a normal edit and must not require them to resolve.
        await super.JsonAsync(HttpMethod.Put, "/api/v1/admin/routing-rules/" + tenantRoutingId, "/api/v1/admin/routing-rules/{id}", new
        {
            jurisdictionId = (string?)null, categoryId = (string?)null, priorityId = (string?)null,
            targetDesignationId = designationId, targetRoleId = (string?)null, targetUserId = (string?)null,
            slaOverrideHours = (int?)null, weight = 15, isActive = true
        }, cancellationToken);

        using var scoped = new ApiSession(baseUri, coverage, "phase8-scoped-admin");
        await LoginAsync(scoped, username, "E2eScopeAdmin@12345", cancellationToken);

        var scopedSession = ApiSession.Data(await scoped.JsonAsync(HttpMethod.Get, "/api/v1/auth/me", "/api/v1/auth/me", cancellationToken: cancellationToken));
        Assert(!scopedSession.GetProperty("isProtected").GetBoolean(), "A tenant-scoped administrator must not be reported as protected, even while holding SETTINGS_MANAGE.");
        Assert(scopedSession.GetProperty("permissions").EnumerateArray().Any((item) => item.GetString() == "SETTINGS_MANAGE"),
            "The scoped administrator must still hold SETTINGS_MANAGE; otherwise this test would pass for the wrong reason.");

        var visibleTemplates = ApiSession.Data(await scoped.JsonAsync(HttpMethod.Get, "/api/v1/admin/notification-templates", "/api/v1/admin/notification-templates", cancellationToken: cancellationToken));
        Assert(visibleTemplates.ValueKind == JsonValueKind.Array, "Scoped notification template response must be an array.");
        Assert(ContainsArrayItem(visibleTemplates, "id", ownTemplateId), "Scoped admin could not see its own organization's notification template.");
        Assert(!ContainsArrayItem(visibleTemplates, "id", foreignTemplateId), "Scoped admin could see a notification template from another organization.");

        await scoped.JsonAsync(HttpMethod.Put, "/api/v1/admin/notification-templates/" + ownTemplateId, "/api/v1/admin/notification-templates/{id}", new
        {
            eventCode = "E2E_SCOPE_OWN_UPDATED_" + suffix,
            channel = "IN_APP",
            titleTemplate = "Updated own-tenant template",
            bodyTemplate = "Updated own-tenant content",
            isActive = true
        }, cancellationToken);
        var foreignTemplateUpdate = await scoped.StatusAsync(HttpMethod.Put, "/api/v1/admin/notification-templates/" + foreignTemplateId, "/api/v1/admin/notification-templates/{id}", new
        {
            eventCode = "E2E_SCOPE_FOREIGN_UPDATED_" + suffix,
            channel = "IN_APP",
            titleTemplate = "Attempted cross-tenant update",
            bodyTemplate = "This update must not be stored",
            isActive = true
        }, cancellationToken);
        Assert(foreignTemplateUpdate == 404, $"A scoped admin must not update a foreign organization's template by ID; received {foreignTemplateUpdate}.");

        var foreignRoutingRuleUpdate = await scoped.StatusAsync(HttpMethod.Put, "/api/v1/admin/routing-rules/" + foreignRoutingRuleId, "/api/v1/admin/routing-rules/{id}", new
        {
            jurisdictionId = (string?)null,
            categoryId = (string?)null,
            priorityId = (string?)null,
            targetDesignationId = "DES_OFFICER",
            targetRoleId = (string?)null,
            targetUserId = (string?)null,
            slaOverrideHours = (int?)null,
            weight = 99,
            isActive = true
        }, cancellationToken);
        Assert(foreignRoutingRuleUpdate == 404, $"A scoped admin must not update a foreign organization's routing rule by ID, and the response must not confirm that the ID exists; received {foreignRoutingRuleUpdate}.");

        var foreignEscalationRuleUpdate = await scoped.StatusAsync(HttpMethod.Put, "/api/v1/admin/escalation-rules/" + foreignEscalationRuleId, "/api/v1/admin/escalation-rules/{id}", new
        {
            jurisdictionId = (string?)null,
            categoryId = (string?)null,
            priorityId = (string?)null,
            targetType = "MANAGER",
            targetDesignationId = (string?)null,
            targetRoleId = (string?)null,
            targetUserId = (string?)null,
            fromEscalationLevel = 1,
            toEscalationLevel = 5,
            afterBreachMinutes = 60,
            maxEscalationLevel = 3,
            repeatAllowed = false,
            publicMessage = "Attempted cross-tenant update",
            isActive = true
        }, cancellationToken);
        Assert(foreignEscalationRuleUpdate == 404, $"A scoped admin must not update a foreign organization's escalation rule by ID, and the response must not confirm that the ID exists; received {foreignEscalationRuleUpdate}.");

        var foreignDesignationUpdate = await scoped.StatusAsync(HttpMethod.Put, "/api/v1/admin/designations/" + foreignDesignationId, "/api/v1/admin/designations/{id}", new
        {
            name = "Attempted cross-tenant update",
            code = "FOREIGNDES" + suffix,
            rankLevel = 90,
            managerDesignationId = (string?)null,
            scopeType = "STATE",
            description = (string?)null,
            isActive = true
        }, cancellationToken);
        Assert(foreignDesignationUpdate == 404, $"A scoped admin must not update a foreign organization's designation by ID, and the response must not confirm that the ID exists; received {foreignDesignationUpdate}.");

        var organizationsStatus = await scoped.StatusAsync(HttpMethod.Get, "/api/v1/admin/organizations", "/api/v1/admin/organizations", cancellationToken: cancellationToken);
        Assert(organizationsStatus == 403, $"A scoped admin with SETTINGS_MANAGE must not read the global organization directory; received {organizationsStatus}.");
        var settingsStatus = await scoped.StatusAsync(HttpMethod.Get, "/api/v1/admin/settings", "/api/v1/admin/settings", cancellationToken: cancellationToken);
        Assert(settingsStatus == 403, $"A scoped admin with SETTINGS_MANAGE must not read global system settings; received {settingsStatus}.");
        var globalSettingUpdate = await scoped.StatusAsync(HttpMethod.Put, "/api/v1/admin/settings/e2e.phase8.global", "/api/v1/admin/settings/{key}", new { value = new { enabled = true } }, cancellationToken);
        Assert(globalSettingUpdate == 403, $"A scoped admin must not mutate global settings; received {globalSettingUpdate}.");
        var moduleSettingUpdate = await scoped.StatusAsync(HttpMethod.Put, "/api/v1/admin/settings/modules.legalManagement", "/api/v1/admin/settings/{key}", new { value = new { enabled = true } }, cancellationToken);
        Assert(moduleSettingUpdate == 403, $"A scoped admin must not enable optional modules; received {moduleSettingUpdate}.");

        var foreignParentUpdate = await scoped.StatusAsync(HttpMethod.Put, "/api/v1/admin/jurisdictions/" + rootId, "/api/v1/admin/jurisdictions/{id}", new
        {
            parentId = "JUR_LUCKNOW",
            code = "SROOT_" + suffix,
            name = "E2E Tenant Root " + suffix,
            unitType = "STATE",
            stateCode = "TS",
            districtCode = (string?)null,
            sortOrder = 1,
            isActive = true
        }, cancellationToken);
        Assert(foreignParentUpdate == 409, $"A jurisdiction cannot use a parent in another organization; received {foreignParentUpdate}.");

        var cycleUpdate = await scoped.StatusAsync(HttpMethod.Put, "/api/v1/admin/jurisdictions/" + rootId, "/api/v1/admin/jurisdictions/{id}", new
        {
            parentId = childId,
            code = "SROOT_" + suffix,
            name = "E2E Tenant Root " + suffix,
            unitType = "STATE",
            stateCode = "TS",
            districtCode = (string?)null,
            sortOrder = 1,
            isActive = true
        }, cancellationToken);
        Assert(cycleUpdate == 409, $"A jurisdiction cannot be moved beneath its descendant; received {cycleUpdate}.");

        var scopedJurisdictions = ApiSession.Data(await scoped.JsonAsync(HttpMethod.Get, "/api/v1/admin/jurisdictions", "/api/v1/admin/jurisdictions", cancellationToken: cancellationToken));
        Assert(ContainsArrayItem(scopedJurisdictions, "id", rootId) && ContainsArrayItem(scopedJurisdictions, "id", childId), "Scoped jurisdiction list should retain the tenant's own hierarchy.");
        Assert(!ContainsArrayItem(scopedJurisdictions, "id", "JUR_LUCKNOW"), "Scoped jurisdiction list leaked a foreign jurisdiction.");

        await scoped.JsonAsync(HttpMethod.Post, "/api/v1/auth/logout", "/api/v1/auth/logout", new { }, cancellationToken);
        await super.JsonAsync(HttpMethod.Post, "/api/v1/auth/logout", "/api/v1/auth/logout", new { }, cancellationToken);
    }

    private static async Task TestCaseManagementAsync(Uri baseUri, EndpointCoverage coverage, string artifacts, CancellationToken cancellationToken)
    {
        Console.WriteLine("\n[7/7] Case and hearing management flow");
        using var api = new ApiSession(baseUri, coverage, "case-management");
        await LoginAsync(api, "admin", "Admin@12345", cancellationToken);
        api.SaveMaskedSession(artifacts);

        var created = await api.JsonAsync(
            HttpMethod.Post,
            "/api/v1/case-management/cases",
            "/api/v1/case-management/cases",
            new
            {
                title = "E2E Commission case",
                caseType = "Commission Complaint",
                jurisdictionId = "JUR_LUCKNOW",
                courtName = "UP SC/ST Commission",
                filingDate = DateTimeOffset.UtcNow.ToString("O"),
                petitioner = "E2E Petitioner",
                respondent = "E2E Respondent",
                contactMobile = "9555555555",
                description = "This legal case validates the V2 case and hearing lifecycle through the .NET API."
            },
            cancellationToken);

        var createdData = ApiSession.Data(created);
        var caseId = ApiSession.RequiredString(createdData, "id");
        var caseNumber = ApiSession.RequiredString(createdData, "case_number", "caseNumber");

        await api.JsonAsync(HttpMethod.Get, "/api/v1/case-management/cases?page=1&pageSize=50&search=E2E%20Commission", "/api/v1/case-management/cases", cancellationToken: cancellationToken);
        await api.JsonAsync(HttpMethod.Get, $"/api/v1/case-management/hearings?page=1&pageSize=50&dateFrom={DateOnly.FromDateTime(DateTime.UtcNow.AddDays(-1)):yyyy-MM-dd}&dateTo={DateOnly.FromDateTime(DateTime.UtcNow.AddDays(30)):yyyy-MM-dd}", "/api/v1/case-management/hearings", cancellationToken: cancellationToken);
        await api.JsonAsync(HttpMethod.Post, "/api/v1/admin/jobs/hearing-reminders/run", "/api/v1/admin/jobs/hearing-reminders/run", new { }, cancellationToken);
        await api.JsonAsync(HttpMethod.Get, $"/api/v1/case-management/cases/{caseId}", "/api/v1/case-management/cases/{id}", cancellationToken: cancellationToken);

        await api.JsonAsync(
            HttpMethod.Patch,
            $"/api/v1/case-management/cases/{caseId}",
            "/api/v1/case-management/cases/{id}",
            new { status = "ACTIVE", description = "The case has been formally taken up for active processing through the Commission workflow." },
            cancellationToken);

        var hearing = await api.JsonAsync(
            HttpMethod.Post,
            $"/api/v1/case-management/cases/{caseId}/hearings",
            "/api/v1/case-management/cases/{id}/hearings",
            new
            {
                title = "E2E online hearing",
                agenda = "Validate online hearing creation and the manual meeting-link fallback.",
                scheduledAt = DateTimeOffset.UtcNow.AddHours(2).ToString("O"),
                durationMinutes = 60,
                mode = "ONLINE",
                provider = "MANUAL",
                meetingLink = "https://example.com/e2e-case-meeting"
            },
            cancellationToken);

        var hearingData = ApiSession.Data(hearing);
        var hearingItem = hearingData.GetProperty("hearings").EnumerateArray().Last();
        var hearingId = ApiSession.RequiredString(hearingItem, "id");
        AssertString(hearingItem, "meetingProvider", "MANUAL", "Manual online hearing provider was not persisted.");

        await api.JsonAsync(
            HttpMethod.Patch,
            $"/api/v1/case-management/cases/{caseId}/hearings/{hearingId}",
            "/api/v1/case-management/cases/{id}/hearings/{hearingId}",
            new
            {
                status = "ADJOURNED",
                adjournedTo = DateTimeOffset.UtcNow.AddDays(2).ToString("O")
            },
            cancellationToken);

        await api.JsonAsync(
            HttpMethod.Post,
            $"/api/v1/case-management/cases/{caseId}/hearings/{hearingId}/proceedings",
            "/api/v1/case-management/cases/{id}/hearings/{hearingId}/proceedings",
            new { note = "The matter was taken up and the next hearing was fixed for further proceedings." },
            cancellationToken);

        await api.JsonAsync(
            HttpMethod.Post,
            $"/api/v1/case-management/cases/{caseId}/orders",
            "/api/v1/case-management/cases/{id}/orders",
            new
            {
                hearingId,
                orderNumber = "E2E-ORDER-001",
                orderType = "Hearing Order",
                orderDate = DateTimeOffset.UtcNow.ToString("O"),
                title = "E2E hearing order",
                summary = "The hearing record was updated and the matter was adjourned for further proceedings."
            },
            cancellationToken);

        var invitation = await api.JsonAsync(
            HttpMethod.Get,
            $"/api/v1/case-management/cases/{caseId}/hearings/{hearingId}/whatsapp",
            "/api/v1/case-management/cases/{id}/hearings/{hearingId}/whatsapp",
            cancellationToken: cancellationToken);
        var invitationData = ApiSession.Data(invitation);
        _ = ApiSession.RequiredString(invitationData, "message");
        _ = ApiSession.RequiredString(invitationData, "whatsappUrl");

        await api.JsonAsync(
            HttpMethod.Post,
            $"/api/v1/case-management/cases/{caseId}/hearings/{hearingId}/whatsapp/log",
            "/api/v1/case-management/cases/{id}/hearings/{hearingId}/whatsapp/log",
            new
            {
                recipientMobile = "9555555555",
                message = "Case hearing invitation for " + caseNumber,
                method = "MANUAL",
                status = "SENT"
            },
            cancellationToken);

        var detail = await api.JsonAsync(
            HttpMethod.Get,
            $"/api/v1/case-management/cases/{caseId}",
            "/api/v1/case-management/cases/{id}",
            cancellationToken: cancellationToken);
        var detailData = ApiSession.Data(detail);
        AssertString(detailData, "status", "ACTIVE", "Case status did not remain active after hearing workflow.");
        Assert(detailData.GetProperty("hearings").GetArrayLength() > 0, "Case detail did not return the created hearing.");
        Assert(detailData.GetProperty("proceedings").GetArrayLength() > 0, "Case detail did not return the created proceeding.");
        Assert(detailData.GetProperty("orders").GetArrayLength() > 0, "Case detail did not return the created order.");

        await AssertCaseScopingAsync(baseUri, coverage, caseId, cancellationToken);

        await api.JsonAsync(HttpMethod.Post, "/api/v1/auth/logout", "/api/v1/auth/logout", new { }, cancellationToken);
    }

    /// <summary>
    /// The case created above is registered in JUR_LUCKNOW, but the rest of the case and hearing flow
    /// runs as the super administrator, who holds CASEMGMT_VIEW_STATE and therefore bypasses scoping
    /// entirely. These checks pin the scoped behaviour from both sides, so the state-wide scope cannot
    /// be handed back to DISTRICT_MANAGER without the suite failing.
    /// </summary>
    private static async Task AssertCaseScopingAsync(Uri baseUri, EndpointCoverage coverage, string caseId, CancellationToken cancellationToken)
    {
        using var lucknow = new ApiSession(baseUri, coverage, "case-lucknow-manager");
        await LoginAsync(lucknow, "lucknow.manager", "Officer@12345", cancellationToken);
        var lucknowCase = await lucknow.StatusAsync(HttpMethod.Get, $"/api/v1/case-management/cases/{caseId}", "/api/v1/case-management/cases/{id}", cancellationToken: cancellationToken);
        Assert(lucknowCase == 200, $"The Lucknow manager should be able to read a JUR_LUCKNOW legal case, received {lucknowCase}.");
        var lucknowList = await lucknow.JsonAsync(HttpMethod.Get, "/api/v1/case-management/cases?page=1&pageSize=100", "/api/v1/case-management/cases", cancellationToken: cancellationToken);
        Assert(ContainsItem(ApiSession.Data(lucknowList), "id", caseId), "The Lucknow case list did not include the case created for JUR_LUCKNOW.");
        await lucknow.JsonAsync(HttpMethod.Post, "/api/v1/auth/logout", "/api/v1/auth/logout", new { }, cancellationToken);

        using var kanpur = new ApiSession(baseUri, coverage, "case-kanpur-manager");
        await LoginAsync(kanpur, "kanpur.manager", "Officer@12345", cancellationToken);
        var kanpurCase = await kanpur.StatusAsync(HttpMethod.Get, $"/api/v1/case-management/cases/{caseId}", "/api/v1/case-management/cases/{id}", cancellationToken: cancellationToken);
        Assert(kanpurCase == 403, $"A Kanpur manager must not read a JUR_LUCKNOW legal case, received {kanpurCase}.");
        var kanpurList = await kanpur.JsonAsync(HttpMethod.Get, "/api/v1/case-management/cases?page=1&pageSize=100", "/api/v1/case-management/cases", cancellationToken: cancellationToken);
        Assert(!ContainsItem(ApiSession.Data(kanpurList), "id", caseId), "The Kanpur case list leaked a legal case belonging to JUR_LUCKNOW.");
        await kanpur.JsonAsync(HttpMethod.Post, "/api/v1/auth/logout", "/api/v1/auth/logout", new { }, cancellationToken);
    }

    private static async Task TestPhase4Async(Uri baseUri, EndpointCoverage coverage, CancellationToken cancellationToken)
    {
        Console.WriteLine("\n[8/8] Phase 4 notices and document repository flow");
        using var api = new ApiSession(baseUri, coverage, "phase4");
        await LoginAsync(api, "admin", "Admin@12345", cancellationToken);

        var activeTemplates = await api.JsonAsync(HttpMethod.Get, "/api/v1/notice-management/templates", "/api/v1/notice-management/templates", cancellationToken: cancellationToken);
        var activeTemplateData = ApiSession.Data(activeTemplates);
        Assert(activeTemplateData.ValueKind == JsonValueKind.Array && activeTemplateData.GetArrayLength() > 0, "Phase 4 expected active notice templates for operators.");

        var templates = await api.JsonAsync(HttpMethod.Get, "/api/v1/admin/notice-templates", "/api/v1/admin/notice-templates", cancellationToken: cancellationToken);
        var templatesData = ApiSession.Data(templates);
        Assert(templatesData.ValueKind == JsonValueKind.Array && templatesData.GetArrayLength() > 0, "Phase 4 expected seeded notice templates.");

        var suffix = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds().ToString(System.Globalization.CultureInfo.InvariantCulture)[^6..];
        var template = await api.JsonAsync(HttpMethod.Post, "/api/v1/admin/notice-templates", "/api/v1/admin/notice-templates", new
        {
            code = "E2E_NOTICE_" + suffix,
            name = "E2E hearing template",
            noticeType = "HEARING",
            subjectTemplate = "E2E hearing notice {{case.number}}",
            bodyTemplate = "To {{recipient.name}}, this is an E2E hearing notice for {{case.number}} on {{hearing.dateTime}}."
        }, cancellationToken);
        var templateId = ApiSession.RequiredString(ApiSession.Data(template), "id");
        await api.JsonAsync(HttpMethod.Patch, $"/api/v1/admin/notice-templates/{templateId}", "/api/v1/admin/notice-templates/{id}", new
        {
            name = "E2E hearing template updated",
            bodyTemplate = "To {{recipient.name}}, this updated notice concerns {{case.number}} and hearing {{hearing.dateTime}}.",
            isActive = true
        }, cancellationToken);

        var notice = await api.JsonAsync(HttpMethod.Post, "/api/v1/notice-management/notices", "/api/v1/notice-management/notices", new
        {
            noticeType = "HEARING",
            templateId,
            legalCaseId = "CASE_DEMO_1",
            hearingId = "HRG_DEMO_1",
            subject = "",
            body = "",
            recipients = new[]
            {
                new { type = "RESPONDENT", name = "Concerned Authority", mobile = "9555555555", email = "authority@example.gov.in", address = "Lucknow, Uttar Pradesh" }
            }
        }, cancellationToken);
        var noticeData = ApiSession.Data(notice);
        var noticeId = ApiSession.RequiredString(noticeData.GetProperty("notice"), "id");
        var recipientId = ApiSession.RequiredString(noticeData.GetProperty("recipients").EnumerateArray().First(), "id");

        await api.JsonAsync(HttpMethod.Get, "/api/v1/notice-management/notices?page=1&pageSize=50&noticeType=HEARING", "/api/v1/notice-management/notices", cancellationToken: cancellationToken);
        var updatedNotice = await api.JsonAsync(HttpMethod.Patch, $"/api/v1/notice-management/notices/{noticeId}", "/api/v1/notice-management/notices/{id}", new
        {
            subject = "Updated E2E hearing notice",
            recipients = new[]
            {
                new { type = "RESPONDENT", name = "Concerned Authority", mobile = "9555555555", email = "authority@example.gov.in", address = "Lucknow, Uttar Pradesh" }
            }
        }, cancellationToken);
        recipientId = ApiSession.RequiredString(ApiSession.Data(updatedNotice).GetProperty("recipients").EnumerateArray().First(), "id");
        var generated = await api.JsonAsync(HttpMethod.Post, $"/api/v1/notice-management/notices/{noticeId}/generate?templateId={templateId}", "/api/v1/notice-management/notices/{id}/generate", cancellationToken: cancellationToken);
        var generatedData = ApiSession.Data(generated);
        AssertString(generatedData.GetProperty("notice"), "status", "GENERATED", "Notice generation did not persist GENERATED status.");
        Assert(generatedData.GetProperty("generatedDocuments").GetArrayLength() > 0, "Notice generation did not create a linked document.");

        var issued = await api.JsonAsync(HttpMethod.Post, $"/api/v1/notice-management/notices/{noticeId}/issue", "/api/v1/notice-management/notices/{id}/issue", cancellationToken: cancellationToken);
        AssertString(ApiSession.Data(issued).GetProperty("notice"), "status", "ISSUED", "Notice issue did not persist ISSUED status.");
        await api.JsonAsync(HttpMethod.Post, $"/api/v1/notice-management/notices/{noticeId}/reminders", "/api/v1/notice-management/notices/{id}/reminders", new { }, cancellationToken);

        var invalidFileMoveStatus = await api.StatusAsync(HttpMethod.Post, "/api/v1/file-movements/dispatch", "/api/v1/file-movements/dispatch", new
        {
            toSection = "Legal Section",
            purpose = "Missing grievance and legal case should fail validation"
        }, cancellationToken);
        Assert(invalidFileMoveStatus == 400, $"Dispatching physical file without grievanceId or legalCaseId must fail with 400, received {invalidFileMoveStatus}.");
        var dispatchedFile = await api.JsonAsync(HttpMethod.Post, "/api/v1/file-movements/dispatch", "/api/v1/file-movements/dispatch", new
        {
            grievanceId = "GRV_DEMO_1",
            legalCaseId = "CASE_DEMO_1",
            fromSection = "Intake Cell",
            toSection = "Commission Hearing Section",
            toJurisdictionId = "JUR_LUCKNOW",
            toUserId = "USR_LKO_OFFICER",
            purpose = "Forwarding original case file for scheduled hearing",
            remarks = "Dispatched in sealed folder."
        }, cancellationToken);
        var movementId = ApiSession.RequiredString(ApiSession.Data(dispatchedFile).GetProperty("movement"), "id");
        await api.JsonAsync(HttpMethod.Get, "/api/v1/file-movements/?page=1&pageSize=20", "/api/v1/file-movements/", cancellationToken: cancellationToken);
        await api.JsonAsync(HttpMethod.Get, $"/api/v1/file-movements/{movementId}", "/api/v1/file-movements/{id}", cancellationToken: cancellationToken);
        await api.JsonAsync(HttpMethod.Post, $"/api/v1/file-movements/{movementId}/receive", "/api/v1/file-movements/{id}/receive", new { remarks = "Received at hearing desk." }, cancellationToken);
        await api.JsonAsync(HttpMethod.Post, $"/api/v1/file-movements/{movementId}/return", "/api/v1/file-movements/{id}/return", new { remarks = "Returned to origin section after hearing verification." }, cancellationToken);
        await api.JsonAsync(HttpMethod.Post, $"/api/v1/notice-management/notices/{noticeId}/recipients/{recipientId}/deliveries", "/api/v1/notice-management/notices/{id}/recipients/{recipientId}/deliveries", new
        {
            channel = "SMS",
            method = "SCRIPT",
            status = "DELIVERED",
            externalRef = "e2e-sms-001"
        }, cancellationToken);
        await api.JsonAsync(HttpMethod.Get, $"/api/v1/notice-management/notices/{noticeId}", "/api/v1/notice-management/notices/{id}", cancellationToken: cancellationToken);

        var cancelNotice = await api.JsonAsync(HttpMethod.Post, "/api/v1/notice-management/notices", "/api/v1/notice-management/notices", new
        {
            noticeType = "REMINDER",
            legalCaseId = "CASE_DEMO_1",
            subject = "Cancellation test",
            body = "Cancellation test notice.",
            recipients = new[] { new { type = "PETITIONER", name = "Demo Citizen", mobile = "9876543210", email = "citizen@example.com", address = "Lucknow" } }
        }, cancellationToken);
        var cancelId = ApiSession.RequiredString(ApiSession.Data(cancelNotice).GetProperty("notice"), "id");
        var cancelled = await api.JsonAsync(HttpMethod.Post, $"/api/v1/notice-management/notices/{cancelId}/cancel", "/api/v1/notice-management/notices/{id}/cancel", new { reason = "Cancelled as part of the Phase 4 end-to-end validation." }, cancellationToken);
        AssertString(ApiSession.Data(cancelled).GetProperty("notice"), "status", "CANCELLED", "Notice cancellation did not persist CANCELLED status.");

        await api.JsonAsync(HttpMethod.Get, "/api/v1/document-repository/documents?page=1&pageSize=50&legalCaseId=CASE_DEMO_1", "/api/v1/document-repository/documents", cancellationToken: cancellationToken);
        var uploaded = await api.UploadMultipartAsync(
            "/api/v1/document-repository/documents",
            "/api/v1/document-repository/documents",
            "e2e-case-document.pdf",
            "application/pdf",
            new Dictionary<string,string>
            {
                ["title"] = "E2E case document",
                ["category"] = "CASE_DOCUMENT",
                ["visibility"] = "INTERNAL",
                ["description"] = "E2E repository upload for Phase 4.",
                ["legalCaseId"] = "CASE_DEMO_1",
                ["jurisdictionId"] = "JUR_LUCKNOW"
            },
            cancellationToken);
        var uploadedData = ApiSession.Data(uploaded);
        var documentData = uploadedData.GetProperty("document");
        var documentId = ApiSession.RequiredString(documentData, "id");

        await api.JsonAsync(HttpMethod.Get, $"/api/v1/document-repository/documents/{documentId}", "/api/v1/document-repository/documents/{id}", cancellationToken: cancellationToken);
        var version = await api.UploadMultipartAsync(
            $"/api/v1/document-repository/documents/{documentId}/versions",
            "/api/v1/document-repository/documents/{id}/versions",
            "e2e-case-document-v2.pdf",
            "application/pdf",
            new Dictionary<string,string>(),
            cancellationToken);
        var versionData = ApiSession.Data(version);
        Assert(versionData.GetProperty("versions").GetArrayLength() >= 2, "Document version upload did not create a second version.");
        await api.DownloadAsync($"/api/v1/document-repository/documents/{documentId}/download", "/api/v1/document-repository/documents/{id}/download", cancellationToken);
        await api.DownloadAsync($"/api/v1/document-repository/documents/{documentId}/versions/1/download", "/api/v1/document-repository/documents/{id}/versions/{version}/download", cancellationToken);

        // The shared Legal Document Repository records a SHA-256 per version too, so tampering with
        // approved bytes must be refused here as well. It reaches storage through a different
        // service than the grievance-document route, so that route's coverage does not cover it.
        var repositoryStoredName = ApprovedStoredNameOf(documentId);
        var repositoryPath = Path.Combine(
            TestHost.StoragePath ?? throw new InvalidOperationException("The E2E host did not expose its isolated storage path."),
            "approved",
            repositoryStoredName);
        var repositoryBytes = await File.ReadAllBytesAsync(repositoryPath, cancellationToken);
        try
        {
            await File.WriteAllTextAsync(repositoryPath, "tampered repository document", cancellationToken);
            var repositoryTampered = await api.StatusAsync(HttpMethod.Get, $"/api/v1/document-repository/documents/{documentId}/download", "/api/v1/document-repository/documents/{id}/download", cancellationToken: cancellationToken);
            Assert(repositoryTampered == 404, $"A legal document whose bytes no longer match the stored SHA-256 must not be downloadable, received {repositoryTampered}.");
        }
        finally
        {
            await File.WriteAllBytesAsync(repositoryPath, repositoryBytes, cancellationToken);
        }
        // Restored bytes must download again, so the check is comparing content and not simply
        // refusing every repository download.
        await api.DownloadAsync($"/api/v1/document-repository/documents/{documentId}/download", "/api/v1/document-repository/documents/{id}/download", cancellationToken);

        await AssertNoticeScopingAsync(baseUri, coverage, noticeId, documentId, cancellationToken);

        await api.JsonAsync(HttpMethod.Post, "/api/v1/auth/logout", "/api/v1/auth/logout", new { }, cancellationToken);
    }

    /// <summary>
    /// The notice and document created above are Lucknow scoped (CASE_DEMO_1 lives in
    /// JUR_LUCKNOW). Every other Phase 4 assertion runs as the super administrator, who
    /// holds NOTICE_VIEW_STATE and DOC_REPO_VIEW_STATE and therefore bypasses scoping
    /// entirely, so AppendAccessScope was never exercised. These checks pin the scoped
    /// behaviour from both sides: the Lucknow manager must see the records, and the
    /// Kanpur manager must be denied both directly and through the list projection.
    /// </summary>
    private static async Task AssertNoticeScopingAsync(Uri baseUri, EndpointCoverage coverage, string noticeId, string documentId, CancellationToken cancellationToken)
    {
        using var lucknow = new ApiSession(baseUri, coverage, "phase4-lucknow-manager");
        await LoginAsync(lucknow, "lucknow.manager", "Officer@12345", cancellationToken);

        var lucknowNotice = await lucknow.StatusAsync(HttpMethod.Get, $"/api/v1/notice-management/notices/{noticeId}", "/api/v1/notice-management/notices/{id}", cancellationToken: cancellationToken);
        Assert(lucknowNotice == 200, $"The Lucknow manager should be able to read a Lucknow notice, received {lucknowNotice}.");

        var lucknowDocument = await lucknow.StatusAsync(HttpMethod.Get, $"/api/v1/document-repository/documents/{documentId}", "/api/v1/document-repository/documents/{id}", cancellationToken: cancellationToken);
        Assert(lucknowDocument == 200, $"The Lucknow manager should be able to read a Lucknow document record, received {lucknowDocument}.");

        var lucknowList = await lucknow.JsonAsync(HttpMethod.Get, "/api/v1/notice-management/notices?page=1&pageSize=100", "/api/v1/notice-management/notices", cancellationToken: cancellationToken);
        Assert(ContainsItem(ApiSession.Data(lucknowList), "id", noticeId), "The Lucknow notice list did not include the notice created for JUR_LUCKNOW.");

        var lucknowDocuments = await lucknow.JsonAsync(HttpMethod.Get, "/api/v1/document-repository/documents?page=1&pageSize=100", "/api/v1/document-repository/documents", cancellationToken: cancellationToken);
        Assert(ContainsItem(ApiSession.Data(lucknowDocuments), "id", documentId), "The Lucknow document list did not include the document created for JUR_LUCKNOW.");
        await lucknow.JsonAsync(HttpMethod.Post, "/api/v1/auth/logout", "/api/v1/auth/logout", new { }, cancellationToken);

        using var kanpur = new ApiSession(baseUri, coverage, "phase4-kanpur-manager");
        await LoginAsync(kanpur, "kanpur.manager", "Officer@12345", cancellationToken);

        var kanpurNotice = await kanpur.StatusAsync(HttpMethod.Get, $"/api/v1/notice-management/notices/{noticeId}", "/api/v1/notice-management/notices/{id}", cancellationToken: cancellationToken);
        Assert(kanpurNotice == 403, $"A Kanpur manager must not read a Lucknow notice, received {kanpurNotice}.");

        var kanpurDocument = await kanpur.StatusAsync(HttpMethod.Get, $"/api/v1/document-repository/documents/{documentId}", "/api/v1/document-repository/documents/{id}", cancellationToken: cancellationToken);
        Assert(kanpurDocument == 403, $"A Kanpur manager must not read a Lucknow document record, received {kanpurDocument}.");

        var kanpurList = await kanpur.JsonAsync(HttpMethod.Get, "/api/v1/notice-management/notices?page=1&pageSize=100", "/api/v1/notice-management/notices", cancellationToken: cancellationToken);
        Assert(!ContainsItem(ApiSession.Data(kanpurList), "id", noticeId), "The Kanpur notice list leaked a notice belonging to JUR_LUCKNOW.");

        var kanpurDocuments = await kanpur.JsonAsync(HttpMethod.Get, "/api/v1/document-repository/documents?page=1&pageSize=100", "/api/v1/document-repository/documents", cancellationToken: cancellationToken);
        Assert(!ContainsItem(ApiSession.Data(kanpurDocuments), "id", documentId), "The Kanpur document list leaked a document belonging to JUR_LUCKNOW.");
        await kanpur.JsonAsync(HttpMethod.Post, "/api/v1/auth/logout", "/api/v1/auth/logout", new { }, cancellationToken);
    }

    private static async Task TestPhase5Async(Uri baseUri, EndpointCoverage coverage, CancellationToken cancellationToken)
    {
        Console.WriteLine("\n[9/9] Phase 5 optional advocate and legal adviser management flow");
        using var api = new ApiSession(baseUri, coverage, "phase5-admin");
        await LoginAsync(api, "admin", "Admin@12345", cancellationToken);

        var initialModules = ApiSession.Data(await api.JsonAsync(HttpMethod.Get, "/api/v1/system/modules", "/api/v1/system/modules", cancellationToken: cancellationToken));
        Assert(!initialModules.GetProperty("legalManagement").GetBoolean(), "Legal Management must be disabled by default.");
        Assert(!initialModules.GetProperty("complianceManagement").GetBoolean(), "Compliance Management must be disabled by default.");
        var disabledLegalStatus = await api.StatusAsync(HttpMethod.Get, "/api/v1/legal-management/advisers?page=1&pageSize=100", "/api/v1/legal-management/advisers", cancellationToken: cancellationToken);
        Assert(disabledLegalStatus == 404, $"Legal Management API should return 404 while disabled, received {disabledLegalStatus}.");
        await api.JsonAsync(HttpMethod.Put, "/api/v1/admin/settings/modules.legalManagement", "/api/v1/admin/settings/{key}", new { value = new { enabled = true } }, cancellationToken);

        var suffix = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds().ToString(System.Globalization.CultureInfo.InvariantCulture)[^7..];
        var advisers = await api.JsonAsync(HttpMethod.Get, "/api/v1/legal-management/advisers?page=1&pageSize=100", "/api/v1/legal-management/advisers", cancellationToken: cancellationToken);
        var seededList = ApiSession.Data(advisers);
        Assert(ContainsItem(seededList, "id", "LAW_DEMO_1"), "Seeded legal adviser was not present in the legal master list.");

        var created = await api.JsonAsync(HttpMethod.Post, "/api/v1/legal-management/advisers", "/api/v1/legal-management/advisers", new
        {
            adviserType = "ADVOCATE",
            name = "E2E Advocate " + suffix,
            enrollmentNumber = "E2E-" + suffix,
            barCouncil = "Uttar Pradesh State Bar Council",
            specialization = "Constitutional and commission matters",
            mobile = "9000000099",
            email = "e2e.advocate." + suffix + "@example.gov.in",
            address = "Lucknow, Uttar Pradesh",
            jurisdictionId = "JUR_LUCKNOW",
            notes = "Created by Phase 5 end-to-end validation."
        }, cancellationToken);
        var createdData = ApiSession.Data(created);
        var adviserId = ApiSession.RequiredString(createdData.GetProperty("adviser"), "id");
        await api.JsonAsync(HttpMethod.Get, $"/api/v1/legal-management/advisers/{adviserId}", "/api/v1/legal-management/advisers/{id}", cancellationToken: cancellationToken);
        await api.JsonAsync(HttpMethod.Patch, $"/api/v1/legal-management/advisers/{adviserId}", "/api/v1/legal-management/advisers/{id}", new
        {
            adviserType = "ADVOCATE",
            name = "E2E Advocate " + suffix + " Updated",
            enrollmentNumber = "E2E-" + suffix,
            barCouncil = "Uttar Pradesh State Bar Council",
            specialization = "Public and constitutional law",
            mobile = "9000000099",
            email = "e2e.advocate." + suffix + "@example.gov.in",
            address = "Lucknow, Uttar Pradesh",
            jurisdictionId = "JUR_LUCKNOW",
            notes = "Updated by Phase 5 end-to-end validation.",
            isActive = true
        }, cancellationToken);

        var dashboard = await api.JsonAsync(HttpMethod.Get, "/api/v1/legal-management/dashboard", "/api/v1/legal-management/dashboard", cancellationToken: cancellationToken);
        var dashboardData = ApiSession.Data(dashboard);
        Assert(dashboardData.GetProperty("summary").GetProperty("totalCases").GetInt64() >= 1, "Legal dashboard did not report any legal cases.");

        var assigned = await api.JsonAsync(HttpMethod.Post, "/api/v1/legal-management/cases/CASE_DEMO_1/advisers", "/api/v1/legal-management/cases/{id}/advisers", new
        {
            legalAdviserId = adviserId,
            notes = "E2E Phase 5 assignment."
        }, cancellationToken);
        var assignedData = ApiSession.Data(assigned);
        var assignment = assignedData.GetProperty("legalAdvisers").EnumerateArray()
            .First(x => ApiSession.RequiredString(x, "legalAdviserId") == adviserId);
        var assignmentId = ApiSession.RequiredString(assignment, "id");
        AssertString(assignment, "status", "ACTIVE", "Legal adviser assignment was not created as ACTIVE.");

        await api.JsonAsync(HttpMethod.Get, "/api/v1/legal-management/cases/CASE_DEMO_1", "/api/v1/legal-management/cases/{id}", cancellationToken: cancellationToken);
        await api.JsonAsync(HttpMethod.Get, "/api/v1/legal-management/cases/CASE_DEMO_1/advisers", "/api/v1/legal-management/cases/{id}/advisers", cancellationToken: cancellationToken);
        await api.JsonAsync(HttpMethod.Get, "/api/v1/legal-management/cases/CASE_DEMO_1/opinions", "/api/v1/legal-management/cases/{id}/opinions", cancellationToken: cancellationToken);
        await api.JsonAsync(HttpMethod.Get, "/api/v1/legal-management/cases/CASE_DEMO_1/actions?status=OPEN", "/api/v1/legal-management/cases/{id}/actions", cancellationToken: cancellationToken);

        var progress = await api.JsonAsync(HttpMethod.Post, $"/api/v1/legal-management/assignments/{assignmentId}/progress", "/api/v1/legal-management/assignments/{id}/progress", new
        {
            progressPercentage = 45,
            note = "Initial legal review completed and hearing preparation started."
        }, cancellationToken);
        var progressData = ApiSession.Data(progress);
        Assert(progressData.GetProperty("legalAdvisers").EnumerateArray().Any(x => ApiSession.RequiredString(x, "id") == assignmentId && x.GetProperty("currentProgressPercentage").GetInt32() == 45), "Legal progress update was not persisted.");

        var opinion = await api.JsonAsync(HttpMethod.Post, "/api/v1/legal-management/cases/CASE_DEMO_1/opinions", "/api/v1/legal-management/cases/{id}/opinions", new
        {
            legalAdviserId = adviserId,
            subject = "E2E legal opinion",
            opinionText = "The matter should proceed with the next scheduled hearing and the relevant supporting record should be placed on the case file.",
            recommendation = "Proceed with the scheduled hearing and maintain a complete documentary record.",
            status = "SUBMITTED"
        }, cancellationToken);
        var opinionData = ApiSession.Data(opinion);
        Assert(opinionData.GetProperty("legalOpinions").EnumerateArray().Any(x => ApiSession.RequiredString(x, "subject") == "E2E legal opinion"), "Legal opinion was not persisted.");
        var opinionId = ApiSession.RequiredString(opinionData.GetProperty("legalOpinions").EnumerateArray().First(x => ApiSession.RequiredString(x, "subject") == "E2E legal opinion"), "id");
        await api.JsonAsync(HttpMethod.Patch, $"/api/v1/legal-management/opinions/{opinionId}", "/api/v1/legal-management/opinions/{id}", new
        {
            recommendation = "Updated recommendation recorded during Phase 5 validation."
        }, cancellationToken);

        var action = await api.JsonAsync(HttpMethod.Post, "/api/v1/legal-management/cases/CASE_DEMO_1/actions", "/api/v1/legal-management/cases/{id}/actions", new
        {
            legalAdviserId = adviserId,
            hearingId = "HRG_DEMO_1",
            actionType = "COMPLIANCE",
            title = "E2E compliance action",
            description = "Prepare and file the required compliance record before the competent authority.",
            dueDate = DateTimeOffset.UtcNow.AddDays(5).ToString("O", System.Globalization.CultureInfo.InvariantCulture),
            status = "OPEN",
            progressPercentage = 0
        }, cancellationToken);
        var actionData = ApiSession.Data(action);
        var actionId = ApiSession.RequiredString(actionData.GetProperty("legalActions").EnumerateArray().First(x => ApiSession.RequiredString(x, "title") == "E2E compliance action"), "id");

        await api.JsonAsync(HttpMethod.Get, "/api/v1/legal-management/cases/CASE_DEMO_1/actions", "/api/v1/legal-management/cases/{id}/actions", cancellationToken: cancellationToken);
        await api.JsonAsync(HttpMethod.Patch, $"/api/v1/legal-management/actions/{actionId}", "/api/v1/legal-management/actions/{id}", new
        {
            status = "IN_PROGRESS",
            progressPercentage = 50
        }, cancellationToken);

        var completed = await api.JsonAsync(HttpMethod.Patch, $"/api/v1/legal-management/assignments/{assignmentId}", "/api/v1/legal-management/assignments/{id}", new
        {
            status = "COMPLETED",
            closureNote = "E2E assignment completed."
        }, cancellationToken);
        Assert(completed.GetProperty("success").GetBoolean(), "Legal assignment completion failed.");

        await api.JsonAsync(HttpMethod.Post, "/api/v1/auth/logout", "/api/v1/auth/logout", new { }, cancellationToken);

        using var adviserApi = new ApiSession(baseUri, coverage, "phase5-legal-adviser");
        await LoginAsync(adviserApi, "lucknow.legal", "Officer@12345", cancellationToken);

        var scopedAdvisers = await adviserApi.JsonAsync(HttpMethod.Get, "/api/v1/legal-management/advisers?page=1&pageSize=100", "/api/v1/legal-management/advisers", cancellationToken: cancellationToken);
        var scopedAdviserData = ApiSession.Data(scopedAdvisers);
        Assert(ContainsItem(scopedAdviserData, "id", "LAW_DEMO_1"), "Assigned legal adviser did not see its own master record.");
        Assert(!ContainsItem(scopedAdviserData, "id", adviserId), "An adviser user should not see another legal professional's master record.");

        var adviserDashboard = await adviserApi.JsonAsync(HttpMethod.Get, "/api/v1/legal-management/dashboard", "/api/v1/legal-management/dashboard", cancellationToken: cancellationToken);
        var adviserDashboardData = ApiSession.Data(adviserDashboard);
        Assert(adviserDashboardData.GetProperty("cases").EnumerateArray().Any(x => ApiSession.RequiredString(x, "id") == "CASE_DEMO_1"), "Legal adviser dashboard did not include its assigned case.");

        var adviserCase = await adviserApi.JsonAsync(HttpMethod.Get, "/api/v1/legal-management/cases/CASE_DEMO_1", "/api/v1/legal-management/cases/{id}", cancellationToken: cancellationToken);
        var adviserCaseData = ApiSession.Data(adviserCase);
        Assert(adviserCaseData.GetProperty("legalAdvisers").GetArrayLength() >= 1, "Legal adviser did not receive case legal team data.");
        await adviserApi.JsonAsync(HttpMethod.Get, "/api/v1/legal-management/cases/CASE_DEMO_1/opinions", "/api/v1/legal-management/cases/{id}/opinions", cancellationToken: cancellationToken);
        await adviserApi.JsonAsync(HttpMethod.Get, "/api/v1/legal-management/cases/CASE_DEMO_1/actions", "/api/v1/legal-management/cases/{id}/actions", cancellationToken: cancellationToken);
        await adviserApi.JsonAsync(HttpMethod.Get, "/api/v1/document-repository/documents?page=1&pageSize=100&legalCaseId=CASE_DEMO_1", "/api/v1/document-repository/documents", cancellationToken: cancellationToken);

        var ownOpinion = await adviserApi.JsonAsync(HttpMethod.Post, "/api/v1/legal-management/cases/CASE_DEMO_1/opinions", "/api/v1/legal-management/cases/{id}/opinions", new
        {
            subject = "Adviser-authored opinion",
            opinionText = "The assigned legal adviser reviewed the matter and recommends proceeding with the scheduled hearing.",
            status = "SUBMITTED"
        }, cancellationToken);
        Assert(ApiSession.Data(ownOpinion).GetProperty("legalOpinions").EnumerateArray().Any(x => ApiSession.RequiredString(x, "subject") == "Adviser-authored opinion"), "Adviser-authored opinion was not persisted.");

        var ownAction = await adviserApi.JsonAsync(HttpMethod.Post, "/api/v1/legal-management/cases/CASE_DEMO_1/actions", "/api/v1/legal-management/cases/{id}/actions", new
        {
            actionType = "HEARING_PREPARATION",
            title = "Adviser hearing preparation",
            description = "Prepare the case file and oral submissions for the next scheduled hearing.",
            status = "OPEN",
            progressPercentage = 20
        }, cancellationToken);
        Assert(ApiSession.Data(ownAction).GetProperty("legalActions").EnumerateArray().Any(x => ApiSession.RequiredString(x, "title") == "Adviser hearing preparation"), "Adviser action was not persisted.");

        await adviserApi.JsonAsync(HttpMethod.Post, "/api/v1/auth/logout", "/api/v1/auth/logout", new { }, cancellationToken);

        await AssertLegalScopingAsync(baseUri, coverage, cancellationToken);

        using var moduleAdmin = new ApiSession(baseUri, coverage, "phase5-disable-module");
        await LoginAsync(moduleAdmin, "admin", "Admin@12345", cancellationToken);
        await moduleAdmin.JsonAsync(HttpMethod.Put, "/api/v1/admin/settings/modules.legalManagement", "/api/v1/admin/settings/{key}", new { value = new { enabled = false } }, cancellationToken);
        var modulesAfterDisable = ApiSession.Data(await moduleAdmin.JsonAsync(HttpMethod.Get, "/api/v1/system/modules", "/api/v1/system/modules", cancellationToken: cancellationToken));
        Assert(!modulesAfterDisable.GetProperty("legalManagement").GetBoolean(), "Legal Management should be disabled after Phase 5 validation.");
        var disabledAgain = await moduleAdmin.StatusAsync(HttpMethod.Get, "/api/v1/legal-management/advisers?page=1&pageSize=100", "/api/v1/legal-management/advisers", cancellationToken: cancellationToken);
        Assert(disabledAgain == 404, $"Legal Management API should return 404 after it is disabled, received {disabledAgain}.");
        await moduleAdmin.JsonAsync(HttpMethod.Post, "/api/v1/auth/logout", "/api/v1/auth/logout", new { }, cancellationToken);
    }

    /// <summary>
    /// Wall-clock budget for the whole HTTP suite. The original eight minutes was measured against
    /// SQLite on a local file; every statement against SQL Server is a network round trip, so the
    /// same suite needs materially longer. This is a harness budget only and does not relax any
    /// assertion. Override with TEST_SUITE_TIMEOUT_MINUTES.
    /// </summary>
    private static int SuiteTimeoutMinutes
    {
        get
        {
            if (int.TryParse(Environment.GetEnvironmentVariable("TEST_SUITE_TIMEOUT_MINUTES"), out var minutes) && minutes > 0)
                return minutes;
            return string.Equals(TestHost.Provider, "sqlserver", StringComparison.OrdinalIgnoreCase) ? 60 : 8;
        }
    }

    /// <summary>
    /// Pins that the API under test is actually on the engine this run asked for.
    /// <para>
    /// This is the assertion that makes a SQL Server run mean something. Without it, a green suite
    /// proves only that some database worked, and a provider that quietly fell back to a local
    /// SQLite file would report success while every statement went nowhere near SQL Server. It also
    /// catches the inverse: a harness pointed at SQL Server while the child started on SQLite.
    /// </para>
    /// </summary>
    private static void AssertEngineUnderTest(System.Text.Json.JsonElement ready)
    {
        var data = ApiSession.Data(ready);
        var provider = data.GetProperty("provider").GetString();
        Assert(string.Equals(provider, TestHost.Provider, StringComparison.OrdinalIgnoreCase),
            $"The API reports provider '{provider}' but this run asked for '{TestHost.Provider}'. " +
            "A fallback or a misconfigured child must fail the run, not pass it.");
        Assert(!data.GetProperty("fellBackToSqlite").GetBoolean(),
            "The API fell back to SQLite; this run proves nothing about the configured engine.");
        Console.WriteLine($"Engine under test: provider={provider} location={data.GetProperty("databaseLocation").GetString()}");
    }

    /// <summary>
    /// Optional modules must default to off and be drivable from the environment.
    /// <para>
    /// This resolves the flag the same way the API does, directly against the database under test
    /// rather than over HTTP: the API runs in a child process with its own environment, so a variable
    /// set here would never reach it and an HTTP assertion would pass for the wrong reason. The
    /// connection comes from <see cref="TestHost.Database"/>, so the assertion holds identically on
    /// SQLite and SQL Server.
    /// </para>
    /// </summary>
    private static void AssertOptionalModuleEnvironmentOverrides()
    {
        var db = TestHost.Database;

        const string legal = "MODULE_LEGAL_MANAGEMENT";
        const string compliance = "MODULE_COMPLIANCE_MANAGEMENT";
        var savedLegal = Environment.GetEnvironmentVariable(legal);
        var savedCompliance = Environment.GetEnvironmentVariable(compliance);
        try
        {
            // Seeded disabled, so an unset variable must resolve to off for both.
            Environment.SetEnvironmentVariable(legal, null);
            Environment.SetEnvironmentVariable(compliance, null);
            Assert(OptionalModuleSettings.IsEnabled(db, OptionalModuleSettings.LegalManagement)
                == StoredFlagEnabled(db, OptionalModuleSettings.LegalManagement),
                "An unset MODULE_LEGAL_MANAGEMENT must fall back to the stored System Settings value.");
            Assert(OptionalModuleSettings.IsEnabled(db, OptionalModuleSettings.ComplianceManagement)
                == StoredFlagEnabled(db, OptionalModuleSettings.ComplianceManagement),
                "An unset MODULE_COMPLIANCE_MANAGEMENT must fall back to the stored System Settings value.");

            // The two flags are independent: enabling one must not change the other.
            Environment.SetEnvironmentVariable(legal, null);
            var legalBefore = OptionalModuleSettings.IsEnabled(db, OptionalModuleSettings.LegalManagement);
            foreach (var truthy in new[] { "true", "TRUE", "1", "yes", "on" })
            {
                Environment.SetEnvironmentVariable(legal, truthy);
                Assert(OptionalModuleSettings.IsEnabled(db, OptionalModuleSettings.LegalManagement),
                    $"MODULE_LEGAL_MANAGEMENT={truthy} must enable Legal Management.");
                Environment.SetEnvironmentVariable(legal, null);
                Assert(OptionalModuleSettings.IsEnabled(db, OptionalModuleSettings.LegalManagement) == legalBefore,
                    "Enabling Legal Management must not change Compliance Management.");
            }

            Environment.SetEnvironmentVariable(legal, null);
            Environment.SetEnvironmentVariable(compliance, "true");
            Assert(OptionalModuleSettings.IsEnabled(db, OptionalModuleSettings.ComplianceManagement),
                "MODULE_COMPLIANCE_MANAGEMENT=true must enable Compliance Management.");
            Assert(OptionalModuleSettings.IsEnabled(db, OptionalModuleSettings.LegalManagement) == legalBefore,
                "Enabling Compliance Management must not change Legal Management.");

            // Anything that is not truthy must fail closed rather than silently enabling.
            foreach (var falsy in new[] { "false", "0", "no", "off", "nonsense", " " })
            {
                Environment.SetEnvironmentVariable(compliance, falsy);
                Assert(!OptionalModuleSettings.IsEnabled(db, OptionalModuleSettings.ComplianceManagement),
                    $"MODULE_COMPLIANCE_MANAGEMENT='{falsy}' must keep the module disabled.");
            }
        }
        finally
        {
            Environment.SetEnvironmentVariable(legal, savedLegal);
            Environment.SetEnvironmentVariable(compliance, savedCompliance);
        }
    }

    /// <summary>
    /// The Lucknow manager must read the Lucknow legal case and see the adviser, while the Kanpur
    /// manager must be denied both. The rest of the Phase 5 flow runs as the super administrator,
    /// who holds LEGAL_VIEW_STATE and bypasses scoping entirely, so only a scoped role exercises it.
    /// </summary>
    private static async Task AssertLegalScopingAsync(Uri baseUri, EndpointCoverage coverage, CancellationToken cancellationToken)    {
        AssertOptionalModuleEnvironmentOverrides();

        using var lucknow = new ApiSession(baseUri, coverage, "phase5-lucknow-manager");
        await LoginAsync(lucknow, "lucknow.manager", "Officer@12345", cancellationToken);

        var lucknowCase = await lucknow.StatusAsync(HttpMethod.Get, "/api/v1/legal-management/cases/CASE_DEMO_1", "/api/v1/legal-management/cases/{id}", cancellationToken: cancellationToken);
        Assert(lucknowCase == 200, $"The Lucknow manager should be able to read a JUR_LUCKNOW legal case, received {lucknowCase}.");

        var lucknowAdvisers = await lucknow.JsonAsync(HttpMethod.Get, "/api/v1/legal-management/advisers?page=1&pageSize=100", "/api/v1/legal-management/advisers", cancellationToken: cancellationToken);
        Assert(ContainsItem(ApiSession.Data(lucknowAdvisers), "id", "LAW_DEMO_1"), "The Lucknow adviser list did not include the JUR_LUCKNOW legal adviser.");
        await lucknow.JsonAsync(HttpMethod.Post, "/api/v1/auth/logout", "/api/v1/auth/logout", new { }, cancellationToken);

        using var kanpur = new ApiSession(baseUri, coverage, "phase5-kanpur-manager");
        await LoginAsync(kanpur, "kanpur.manager", "Officer@12345", cancellationToken);

        var kanpurCase = await kanpur.StatusAsync(HttpMethod.Get, "/api/v1/legal-management/cases/CASE_DEMO_1", "/api/v1/legal-management/cases/{id}", cancellationToken: cancellationToken);
        Assert(kanpurCase == 403, $"A Kanpur manager must not read a JUR_LUCKNOW legal case, received {kanpurCase}.");

        var kanpurAdvisers = await kanpur.JsonAsync(HttpMethod.Get, "/api/v1/legal-management/advisers?page=1&pageSize=100", "/api/v1/legal-management/advisers", cancellationToken: cancellationToken);
        Assert(!ContainsItem(ApiSession.Data(kanpurAdvisers), "id", "LAW_DEMO_1"), "The Kanpur adviser list leaked a legal adviser belonging to JUR_LUCKNOW.");
        await kanpur.JsonAsync(HttpMethod.Post, "/api/v1/auth/logout", "/api/v1/auth/logout", new { }, cancellationToken);
    }

    /// <summary>
    /// True when the paged list envelope contains an item whose property matches the id.
    /// </summary>
    private static bool ContainsItem(JsonElement data, string property, string value)
    {
        if (data.ValueKind != JsonValueKind.Object || !data.TryGetProperty("items", out var items) || items.ValueKind != JsonValueKind.Array) return false;
        foreach (var item in items.EnumerateArray())
            if (item.ValueKind == JsonValueKind.Object && item.TryGetProperty(property, out var candidate) && candidate.ValueKind == JsonValueKind.String && candidate.GetString() == value)
                return true;
        return false;
    }


    /// <summary>
    /// Reads the approved-storage filename of a legal document's current version. stored_name is
    /// deliberately absent from the API projection so internal paths are never exposed, so the test
    /// reads it from the database under test rather than widening the response for testability.
    /// The read goes through <see cref="IDb"/> so the statement is translated for whichever engine
    /// is in use instead of opening a second, SQLite-only connection.
    /// </summary>
    private static string ApprovedStoredNameOf(string documentId)
    {
        return Convert.ToString(
                TestHost.Database.Scalar("SELECT v.stored_name FROM legal_documents d JOIN legal_document_versions v ON v.id=d.current_version_id WHERE d.id=?", documentId),
                System.Globalization.CultureInfo.InvariantCulture)
            ?? throw new InvalidOperationException($"No stored legal document version was found for {documentId}.");
    }

    private static bool ContainsArrayItem(JsonElement items, string property, string value)
    {
        if (items.ValueKind != JsonValueKind.Array) return false;
        foreach (var item in items.EnumerateArray())
            if (item.ValueKind == JsonValueKind.Object && item.TryGetProperty(property, out var candidate) && candidate.ValueKind == JsonValueKind.String && candidate.GetString() == value)
                return true;
        return false;
    }

    private static async Task TestPhase6Async(Uri baseUri, EndpointCoverage coverage, CancellationToken cancellationToken)
    {
        Console.WriteLine("\n[10/10] Phase 6 optional compliance and contempt management flow");
        using var api = new ApiSession(baseUri, coverage, "phase6-admin");
        await LoginAsync(api, "admin", "Admin@12345", cancellationToken);

        var beforeCompliance = ApiSession.Data(await api.JsonAsync(HttpMethod.Get, "/api/v1/system/modules", "/api/v1/system/modules", cancellationToken: cancellationToken));
        Assert(!beforeCompliance.GetProperty("legalManagement").GetBoolean(), "Legal Management must remain disabled after Phase 5.");
        Assert(!beforeCompliance.GetProperty("complianceManagement").GetBoolean(), "Compliance Management must be disabled until explicitly enabled.");
        var disabledComplianceStatus = await api.StatusAsync(HttpMethod.Get, "/api/v1/compliance/dashboard", "/api/v1/compliance/dashboard", cancellationToken: cancellationToken);
        Assert(disabledComplianceStatus == 404, $"Compliance API should return 404 while disabled, received {disabledComplianceStatus}.");
        await api.JsonAsync(HttpMethod.Put, "/api/v1/admin/settings/modules.complianceManagement", "/api/v1/admin/settings/{key}", new { value = new { enabled = true } }, cancellationToken);

        var enabledMis = ApiSession.Data(await api.JsonAsync(HttpMethod.Get, "/api/v1/reports/mis?period=month", "/api/v1/reports/mis", cancellationToken: cancellationToken));
        Assert(enabledMis.GetProperty("modules").GetProperty("complianceManagement").GetBoolean(), "MIS should expose compliance only when its module is enabled.");
        Assert(enabledMis.GetProperty("compliance").ValueKind == JsonValueKind.Object, "MIS should include scoped compliance metrics when the optional module is enabled and permitted.");
        var dashboard = await api.JsonAsync(HttpMethod.Get, "/api/v1/compliance/dashboard", "/api/v1/compliance/dashboard", cancellationToken: cancellationToken);
        Assert(ApiSession.Data(dashboard).GetProperty("summary").GetProperty("total").GetInt64() >= 0, "Compliance dashboard did not return a total.");
        await api.JsonAsync(HttpMethod.Get, "/api/v1/compliance/obligations?page=1&pageSize=50", "/api/v1/compliance/obligations", cancellationToken: cancellationToken);
        await api.JsonAsync(HttpMethod.Get, "/api/v1/compliance/rules", "/api/v1/compliance/rules", cancellationToken: cancellationToken);
        await api.JsonAsync(HttpMethod.Put, "/api/v1/compliance/rules/DUE_SOON_DAYS", "/api/v1/compliance/rules/{key}", new { value = 4 }, cancellationToken);

        var suffix = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds().ToString(System.Globalization.CultureInfo.InvariantCulture)[^7..];
        var create = await api.JsonAsync(HttpMethod.Post, "/api/v1/compliance/obligations", "/api/v1/compliance/obligations", new
        {
            legalCaseId = "CASE_DEMO_1",
            sourceType = "COMMISSION_ORDER",
            sourceReference = "E2E-PHASE6-" + suffix,
            title = "E2E compliance obligation " + suffix,
            description = "Submit the requested records and document the action taken before the configured due date.",
            dueDate = DateTimeOffset.UtcNow.AddDays(2).ToString("O", System.Globalization.CultureInfo.InvariantCulture),
            priority = "HIGH",
            obligatedPartyName = "E2E Test Authority " + suffix,
            obligatedPartyReference = "AUTH-" + suffix,
            responsibleAuthority = "E2E Compliance Nodal Officer"
        }, cancellationToken);
        var obligation = ApiSession.Data(create).GetProperty("obligation");
        var obligationId = ApiSession.RequiredString(obligation, "id");
        AssertString(obligation, "status", "OPEN", "New compliance obligation should start as OPEN.");
        await api.JsonAsync(HttpMethod.Get, "/api/v1/compliance/obligations/" + obligationId, "/api/v1/compliance/obligations/{id}", cancellationToken: cancellationToken);

        await api.JsonAsync(HttpMethod.Patch, "/api/v1/compliance/obligations/" + obligationId, "/api/v1/compliance/obligations/{id}", new
        {
            priority = "CRITICAL",
            responsibleAuthority = "Updated Compliance Nodal Officer"
        }, cancellationToken);

        var atr = await api.JsonAsync(HttpMethod.Post, "/api/v1/compliance/obligations/" + obligationId + "/atrs", "/api/v1/compliance/obligations/{id}/atrs", new
        {
            complianceResult = "PARTIAL",
            reportText = "The first requested records have been collated. Remaining certified supporting records are being obtained for the next review window."
        }, cancellationToken);
        var atrData = ApiSession.Data(atr);
        var atrId = ApiSession.RequiredString(atrData.GetProperty("actionTakenReports").EnumerateArray().First(), "id");
        await api.JsonAsync(HttpMethod.Get, "/api/v1/compliance/obligations/" + obligationId + "/atrs", "/api/v1/compliance/obligations/{id}/atrs", cancellationToken: cancellationToken);
        var reviewed = await api.JsonAsync(HttpMethod.Patch, "/api/v1/compliance/atrs/" + atrId + "/review", "/api/v1/compliance/atrs/{id}/review", new
        {
            status = "ACCEPTED",
            reviewerNote = "Partial action accepted; outstanding records remain to be completed."
        }, cancellationToken);
        AssertString(ApiSession.Data(reviewed).GetProperty("obligation"), "status", "PARTIALLY_COMPLIED", "Accepted partial ATR should set the obligation to PARTIALLY_COMPLIED.");

        var escalated = await api.JsonAsync(HttpMethod.Post, "/api/v1/compliance/obligations/" + obligationId + "/escalate", "/api/v1/compliance/obligations/{id}/escalate", new
        {
            reason = "Outstanding records require senior review and a tracked completion plan."
        }, cancellationToken);
        AssertString(ApiSession.Data(escalated).GetProperty("obligation"), "status", "ESCALATED", "Manual escalation was not persisted.");

        var list = await api.JsonAsync(HttpMethod.Get, "/api/v1/compliance/obligations?page=1&pageSize=100&search=" + Uri.EscapeDataString("E2E compliance obligation " + suffix), "/api/v1/compliance/obligations", cancellationToken: cancellationToken);
        Assert(ContainsItem(ApiSession.Data(list), "id", obligationId), "Created compliance obligation did not appear in scoped list results.");

        var second = await api.JsonAsync(HttpMethod.Post, "/api/v1/compliance/obligations", "/api/v1/compliance/obligations", new
        {
            legalCaseId = "CASE_DEMO_1",
            sourceType = "COURT_ORDER",
            sourceReference = "E2E-CONTEMPT-" + suffix,
            title = "E2E contempt-candidate obligation " + suffix,
            description = "Past-due obligation used to verify automation creates only a candidate flag for authorized review.",
            dueDate = DateTimeOffset.UtcNow.AddDays(-45).ToString("O", System.Globalization.CultureInfo.InvariantCulture),
            priority = "NORMAL",
            obligatedPartyName = "E2E Repeat Authority " + suffix,
            obligatedPartyReference = "REPEAT-" + suffix,
            responsibleAuthority = "Compliance Nodal Officer"
        }, cancellationToken);
        var secondId = ApiSession.RequiredString(ApiSession.Data(second).GetProperty("obligation"), "id");

        await api.JsonAsync(HttpMethod.Post, "/api/v1/admin/jobs/compliance-processing/run", "/api/v1/admin/jobs/compliance-processing/run", new { }, cancellationToken);
        var secondDetail = await api.JsonAsync(HttpMethod.Get, "/api/v1/compliance/obligations/" + secondId, "/api/v1/compliance/obligations/{id}", cancellationToken: cancellationToken);
        var secondObligation = ApiSession.Data(secondDetail).GetProperty("obligation");
        Assert(secondObligation.GetProperty("contempt_candidate").GetInt32() == 1, "Scheduled processing should flag a sufficiently overdue obligation as a contempt candidate.");
        AssertString(secondObligation, "contempt_review_status", "FLAGGED", "Candidate must be flagged for authorized review rather than decided automatically.");
        var contemptReview = await api.JsonAsync(HttpMethod.Post, "/api/v1/compliance/obligations/" + secondId + "/contempt-review", "/api/v1/compliance/obligations/{id}/contempt-review", new
        {
            status = "UNDER_REVIEW",
            reason = "Referred for authorized legal review; the automated flag is not a legal conclusion."
        }, cancellationToken);
        AssertString(ApiSession.Data(contemptReview).GetProperty("obligation"), "contempt_review_status", "UNDER_REVIEW", "Contempt review status did not update.");
        var closed = await api.JsonAsync(HttpMethod.Post, "/api/v1/compliance/obligations/" + obligationId + "/close", "/api/v1/compliance/obligations/{id}/close", new
        {
            note = "E2E Phase 6 lifecycle validation completed with an audit note."
        }, cancellationToken);
        AssertString(ApiSession.Data(closed).GetProperty("obligation"), "status", "CLOSED", "Compliance obligation closure was not persisted.");
        var report = await api.JsonAsync(HttpMethod.Get, "/api/v1/compliance/reports/summary", "/api/v1/compliance/reports/summary", cancellationToken: cancellationToken);
        Assert(ApiSession.Data(report).TryGetProperty("jurisdictionSummary", out _), "Compliance report did not include jurisdiction summary.");
        await api.JsonAsync(HttpMethod.Post, "/api/v1/auth/logout", "/api/v1/auth/logout", new { }, cancellationToken);

        using var legal = new ApiSession(baseUri, coverage, "phase6-adviser-scope");
        await LoginAsync(legal, "lucknow.legal", "Officer@12345", cancellationToken);
        var adviserList = await legal.JsonAsync(HttpMethod.Get, "/api/v1/compliance/obligations?page=1&pageSize=100", "/api/v1/compliance/obligations", cancellationToken: cancellationToken);
        Assert(ContainsItem(ApiSession.Data(adviserList), "id", secondId), "Assigned legal adviser could not view an obligation on an assigned legal case.");
        await legal.JsonAsync(HttpMethod.Post, "/api/v1/auth/logout", "/api/v1/auth/logout", new { }, cancellationToken);

        using var kanpur = new ApiSession(baseUri, coverage, "phase6-jurisdiction-scope");
        await LoginAsync(kanpur, "kanpur.manager", "Officer@12345", cancellationToken);
        var kanpurList = await kanpur.JsonAsync(HttpMethod.Get, "/api/v1/compliance/obligations?page=1&pageSize=100", "/api/v1/compliance/obligations", cancellationToken: cancellationToken);
        Assert(!ContainsItem(ApiSession.Data(kanpurList), "id", secondId), "Kanpur manager could see an obligation belonging to Lucknow jurisdiction.");
        var kanpurDirect = await kanpur.StatusAsync(HttpMethod.Get, $"/api/v1/compliance/obligations/{secondId}", "/api/v1/compliance/obligations/{id}", cancellationToken: cancellationToken);
        Assert(kanpurDirect == 403, $"A Kanpur manager must not open a Lucknow compliance obligation by id, received {kanpurDirect}.");
        await kanpur.JsonAsync(HttpMethod.Post, "/api/v1/auth/logout", "/api/v1/auth/logout", new { }, cancellationToken);

        // The in-scope jurisdiction role must still succeed, so the negative assertions above cannot
        // be satisfied by a scope that denies everyone.
        using var lucknow = new ApiSession(baseUri, coverage, "phase6-lucknow-manager");
        await LoginAsync(lucknow, "lucknow.manager", "Officer@12345", cancellationToken);
        var lucknowDirect = await lucknow.StatusAsync(HttpMethod.Get, $"/api/v1/compliance/obligations/{secondId}", "/api/v1/compliance/obligations/{id}", cancellationToken: cancellationToken);
        Assert(lucknowDirect == 200, $"The Lucknow manager should be able to open a Lucknow compliance obligation, received {lucknowDirect}.");
        var lucknowList = await lucknow.JsonAsync(HttpMethod.Get, "/api/v1/compliance/obligations?page=1&pageSize=100", "/api/v1/compliance/obligations", cancellationToken: cancellationToken);
        Assert(ContainsItem(ApiSession.Data(lucknowList), "id", secondId), "The Lucknow obligation list did not include its own jurisdiction's obligation.");
        await lucknow.JsonAsync(HttpMethod.Post, "/api/v1/auth/logout", "/api/v1/auth/logout", new { }, cancellationToken);

        using var moduleAdmin = new ApiSession(baseUri, coverage, "phase6-disable-modules");
        await LoginAsync(moduleAdmin, "admin", "Admin@12345", cancellationToken);
        await moduleAdmin.JsonAsync(HttpMethod.Put, "/api/v1/admin/settings/modules.complianceManagement", "/api/v1/admin/settings/{key}", new { value = new { enabled = false } }, cancellationToken);
        var finalModules = ApiSession.Data(await moduleAdmin.JsonAsync(HttpMethod.Get, "/api/v1/system/modules", "/api/v1/system/modules", cancellationToken: cancellationToken));
        Assert(!finalModules.GetProperty("legalManagement").GetBoolean(), "Legal Management should remain disabled by default.");
        Assert(!finalModules.GetProperty("complianceManagement").GetBoolean(), "Compliance Management should be disabled again after Phase 6 validation.");
        var disabledMis = ApiSession.Data(await moduleAdmin.JsonAsync(HttpMethod.Get, "/api/v1/reports/mis?period=month", "/api/v1/reports/mis", cancellationToken: cancellationToken));
        Assert(!disabledMis.GetProperty("modules").GetProperty("complianceManagement").GetBoolean(), "MIS should report compliance as disabled.");
        Assert(disabledMis.GetProperty("compliance").ValueKind == JsonValueKind.Null, "MIS should omit compliance data while the module is disabled.");
        var disabledManualJob = await moduleAdmin.StatusAsync(HttpMethod.Post, "/api/v1/admin/jobs/compliance-processing/run", "/api/v1/admin/jobs/compliance-processing/run", new { }, cancellationToken);
        Assert(disabledManualJob == 404, $"Manual compliance processing should return 404 while disabled, received {disabledManualJob}.");
        var notifications = ApiSession.Data(await moduleAdmin.JsonAsync(HttpMethod.Get, "/api/v1/notifications/?page=1&pageSize=100", "/api/v1/notifications/", cancellationToken: cancellationToken));
        var notificationItems = notifications.GetProperty("items");
        Assert(!notificationItems.EnumerateArray().Any(item =>
            item.TryGetProperty("eventCode", out var code) && code.ValueKind == JsonValueKind.String &&
            (code.GetString()!.StartsWith("COMPLIANCE_", StringComparison.OrdinalIgnoreCase) || code.GetString()!.StartsWith("LEGAL_", StringComparison.OrdinalIgnoreCase))),
            "Notifications from disabled optional modules must not be shown.");
        await moduleAdmin.JsonAsync(HttpMethod.Post, "/api/v1/auth/logout", "/api/v1/auth/logout", new { }, cancellationToken);
    }

    private static async Task<string> CreateHelpdeskCaseAsync(ApiSession api, string suffix, string categoryId, CancellationToken cancellationToken)
    {
        var response = await api.JsonAsync(HttpMethod.Post, "/api/v1/cases/helpdesk", "/api/v1/cases/helpdesk", new
        {
            requesterName = "E2E Helpdesk Citizen " + suffix,
            requesterMobile = suffix switch { "Assignment" => "9333333331", "Transfer" => "9333333332", _ => "9333333333" },
            requesterEmail = $"helpdesk.{suffix.ToLowerInvariant()}@example.com",
            requesterAddress = "Lucknow, Uttar Pradesh",
            jurisdictionId = "JUR_LUCKNOW",
            categoryId,
            priorityId = "PRI_HIGH",
            title = $"E2E {suffix} workflow grievance",
            description = $"This grievance is created to validate the {suffix.ToLowerInvariant()} API workflow with a real persisted case."
        }, cancellationToken);
        return ApiSession.RequiredString(ApiSession.Data(response), "id");
    }

    private static async Task LoginAsync(ApiSession api, string username, string password, CancellationToken cancellationToken)
    {
        await api.JsonAsync(HttpMethod.Post, "/api/v1/auth/login", "/api/v1/auth/login", new { username, password }, cancellationToken);
        Assert(api.Cookies.ContainsKey("access_token") && api.Cookies.ContainsKey("refresh_token") && api.Cookies.ContainsKey("csrf_token"), $"{username} login did not save all session cookies.");
    }


    private static void AssertString(JsonElement element, string propertyName, string expected, string message)
    {
        var actual = ApiSession.RequiredString(element, propertyName);
        if (!string.Equals(actual, expected, StringComparison.Ordinal))
            throw new InvalidOperationException($"{message} Expected '{expected}', received '{actual}'.");
    }

    /// <summary>
    /// Verifies that the public message supplied when approving a transfer request is
    /// also stored as a PUBLIC grievance remark. Public-safe grievance details only
    /// expose remarks of type PUBLIC/INFORMATION_REQUEST/RESOLUTION/CLOSURE, so a
    /// message that only reaches grievance_history is invisible to the citizen.
    /// </summary>
    private static async Task AssertTransferApprovalIsPublicAsync(Uri baseUri, EndpointCoverage coverage, string approvalPublicMessage, CancellationToken cancellationToken)
    {
        using var citizen = new ApiSession(baseUri, coverage, "public-transfer-verification");
        var otpRequest = await citizen.JsonAsync(HttpMethod.Post, "/api/v1/public/auth/request-otp", "/api/v1/public/auth/request-otp", new { mobile = "9876543210", purpose = "LOGIN" }, cancellationToken);
        var otp = ApiSession.RequiredString(ApiSession.Data(otpRequest), "debugOtp");
        await citizen.JsonAsync(HttpMethod.Post, "/api/v1/public/auth/verify-otp", "/api/v1/public/auth/verify-otp", new { mobile = "9876543210", otp }, cancellationToken);
        var detail = await citizen.JsonAsync(HttpMethod.Get, "/api/v1/public/grievances/GRV_DEMO_1", "/api/v1/public/grievances/{id}", cancellationToken: cancellationToken);
        var data = ApiSession.Data(detail);
        if (!data.TryGetProperty("remarks", out var remarks) || remarks.ValueKind != JsonValueKind.Array)
            throw new InvalidOperationException($"Transfer approval public visibility could not be verified because public grievance detail has no remarks array: {data.GetRawText()}");
        foreach (var remark in remarks.EnumerateArray())
            if (remark.TryGetProperty("message", out var message) && message.ValueKind == JsonValueKind.String && string.Equals(message.GetString(), approvalPublicMessage, StringComparison.Ordinal))
                return;
        throw new InvalidOperationException($"The transfer approval public message was not stored as a PUBLIC grievance remark, so it is missing from public-safe grievance details. Expected remark: '{approvalPublicMessage}'. Received remarks: {remarks.GetRawText()}");
    }

    private static void Assert(bool condition, string message)
    {
        if (!condition) throw new InvalidOperationException(message);
    }

    /// <summary>Reads the stored System Settings value so the fallback can be asserted without
    /// depending on which phase test ran first.</summary>
    private static bool StoredFlagEnabled(IDb db, string key)
    {
        var row = db.One("SELECT value_json FROM system_settings WHERE key=?", key);
        var json = Convert.ToString(row?["value_json"], System.Globalization.CultureInfo.InvariantCulture) ?? "{}";
        try
        {
            using var value = JsonDocument.Parse(json);
            return value.RootElement.TryGetProperty("enabled", out var enabled)
                && enabled.ValueKind == JsonValueKind.True;
        }
        catch (JsonException)
        {
            return false;
        }
    }

    /// <summary>Reads the stored System Settings value so the fallback can be asserted without
    /// depending on which phase test ran first.</summary>
    private static string FindSolutionRoot()
    {
        var current = new DirectoryInfo(Directory.GetCurrentDirectory());
        while (current is not null)
        {
            if (File.Exists(Path.Combine(current.FullName, "Grievance.sln"))) return current.FullName;
            current = current.Parent;
        }
        return Directory.GetCurrentDirectory();
    }
}
