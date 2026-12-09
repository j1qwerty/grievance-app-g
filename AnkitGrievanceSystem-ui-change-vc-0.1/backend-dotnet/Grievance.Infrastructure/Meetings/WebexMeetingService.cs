using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Grievance.Application.Meetings;

namespace Grievance.Infrastructure.Meetings;

public sealed class WebexMeetingService(AppOptions options, IHttpClientFactory httpClientFactory) : IWebexMeetingService
{
    private const string BaseUrl = "https://webexapis.com/v1/";
    public bool IsConfigured => options.WebexEnabled && !string.IsNullOrWhiteSpace(options.WebexAccessToken);

    public async Task<WebexMeetingResult> CreateAsync(
        string title,
        string agenda,
        DateTimeOffset start,
        DateTimeOffset end,
        CancellationToken cancellationToken = default)
    {
        EnsureConfigured();
        using var request = CreateRequest(HttpMethod.Post, "meetings");
        request.Content = JsonContent.Create(BuildPayload(title, agenda, start, end));

        using var response = await httpClientFactory.CreateClient(nameof(WebexMeetingService)).SendAsync(request, cancellationToken);
        if (!response.IsSuccessStatusCode)
            throw await IntegrationError(response, "Webex meeting creation failed.", cancellationToken);

        using var document = await response.Content.ReadFromJsonAsync<JsonDocument>(cancellationToken: cancellationToken)
            ?? throw new InvalidOperationException("Webex returned an empty response.");
        var root = document.RootElement;

        var id = root.TryGetProperty("id", out var idValue) ? idValue.GetString() : null;
        var link = root.TryGetProperty("webLink", out var linkValue) ? linkValue.GetString() : null;
        if (string.IsNullOrWhiteSpace(id) || string.IsNullOrWhiteSpace(link))
            throw new InvalidOperationException("Webex did not return a meeting ID and join link.");

        return new WebexMeetingResult(
            id,
            root.TryGetProperty("meetingNumber", out var numberValue) ? numberValue.GetString() : null,
            link,
            root.TryGetProperty("password", out var passwordValue) ? passwordValue.GetString() : null);
    }

    public async Task UpdateAsync(
        string meetingId,
        string title,
        string agenda,
        DateTimeOffset start,
        DateTimeOffset end,
        CancellationToken cancellationToken = default)
    {
        EnsureConfigured();
        using var request = CreateRequest(HttpMethod.Put, $"meetings/{Uri.EscapeDataString(meetingId)}");
        request.Content = JsonContent.Create(BuildPayload(title, agenda, start, end));

        using var response = await httpClientFactory.CreateClient(nameof(WebexMeetingService)).SendAsync(request, cancellationToken);
        if (!response.IsSuccessStatusCode)
            throw await IntegrationError(response, "Webex meeting update failed.", cancellationToken);
    }

    private HttpRequestMessage CreateRequest(HttpMethod method, string relativePath)
    {
        var request = new HttpRequestMessage(method, new Uri(new Uri(BaseUrl), relativePath));
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", options.WebexAccessToken);
        request.Headers.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));
        return request;
    }

    private object BuildPayload(string title, string agenda, DateTimeOffset start, DateTimeOffset end)
    {
        var payload = new Dictionary<string, object?>
        {
            ["title"] = title,
            ["agenda"] = string.IsNullOrWhiteSpace(agenda) ? title : agenda,
            ["start"] = start.ToString("O"),
            ["end"] = end.ToString("O"),
            ["timezone"] = options.WebexTimezone
        };
        if (!string.IsNullOrWhiteSpace(options.WebexHostEmail)) payload["hostEmail"] = options.WebexHostEmail;
        if (!string.IsNullOrWhiteSpace(options.WebexSiteUrl)) payload["siteUrl"] = options.WebexSiteUrl;
        return payload;
    }

    private void EnsureConfigured()
    {
        if (!IsConfigured)
            throw AppException.Conflict("Webex integration is not configured. Use a manual meeting link instead.");
    }

    private static async Task<Exception> IntegrationError(HttpResponseMessage response, string message, CancellationToken cancellationToken)
    {
        var body = await response.Content.ReadAsStringAsync(cancellationToken);
        var detail = body.Length > 500 ? body[..500] : body;
        return AppException.Conflict($"{message} {detail}".Trim());
    }
}
