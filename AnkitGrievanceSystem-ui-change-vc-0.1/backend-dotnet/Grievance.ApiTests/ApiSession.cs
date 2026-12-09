using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;

namespace Grievance.ApiTests;

public sealed class ApiSession : IDisposable
{
    private readonly HttpClient _client;
    private readonly EndpointCoverage _coverage;
    private readonly Dictionary<string, string> _cookies = new(StringComparer.Ordinal);

    public ApiSession(Uri baseUri, EndpointCoverage coverage, string name)
    {
        Name = name;
        _coverage = coverage;
        _client = new HttpClient(new HttpClientHandler { UseCookies = false, AllowAutoRedirect = true })
        {
            BaseAddress = baseUri,
            Timeout = TimeSpan.FromSeconds(30)
        };
        _client.DefaultRequestHeaders.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));
    }

    public string Name { get; }
    public IReadOnlyDictionary<string, string> Cookies => _cookies;

    public async Task<JsonElement> JsonAsync(HttpMethod method, string path, string pattern, object? body = null, CancellationToken cancellationToken = default)
    {
        using var request = CreateRequest(method, path);
        if (body is not null) request.Content = JsonContent.Create(body);
        using var response = await SendAsync(request, pattern, cancellationToken);
        var text = await response.Content.ReadAsStringAsync(cancellationToken);
        if (!response.IsSuccessStatusCode)
            throw new InvalidOperationException($"[{Name}] {method} {path} returned {(int)response.StatusCode} {response.ReasonPhrase}.\n{text}");
        try
        {
            using var document = JsonDocument.Parse(text);
            var root = document.RootElement.Clone();
            if (path.StartsWith("/api/", StringComparison.Ordinal) && root.ValueKind == JsonValueKind.Object && root.TryGetProperty("success", out var success) && success.ValueKind == JsonValueKind.False)
                throw new InvalidOperationException($"[{Name}] {method} {path} returned a failure envelope.\n{text}");
            return root;
        }
        catch (JsonException exception)
        {
            throw new InvalidOperationException($"[{Name}] {method} {path} did not return valid JSON.\n{text}", exception);
        }
    }

    public async Task<string> TextAsync(HttpMethod method, string path, string pattern, CancellationToken cancellationToken = default)
    {
        using var request = CreateRequest(method, path);
        using var response = await SendAsync(request, pattern, cancellationToken);
        var text = await response.Content.ReadAsStringAsync(cancellationToken);
        if (!response.IsSuccessStatusCode)
            throw new InvalidOperationException($"[{Name}] {method} {path} returned {(int)response.StatusCode}.\n{text}");
        return text;
    }

    /// <summary>
    /// Issues a request and returns the raw status code instead of throwing, so that
    /// negative access-control expectations (for example a 403 for an out-of-scope
    /// record) can be asserted directly.
    /// </summary>
    public async Task<int> StatusAsync(HttpMethod method, string path, string pattern, object? body = null, CancellationToken cancellationToken = default)
    {
        using var request = CreateRequest(method, path);
        if (body is not null) request.Content = JsonContent.Create(body);
        using var response = await SendAsync(request, pattern, cancellationToken);
        await response.Content.ReadAsStringAsync(cancellationToken);
        return (int)response.StatusCode;
    }

    public async Task<JsonElement> UploadPdfAsync(string path, string pattern, string fileName, string visibility = "PUBLIC", CancellationToken cancellationToken = default)
    {
        var bytes = Encoding.ASCII.GetBytes("%PDF-1.4\n1 0 obj<</Type/Catalog>>endobj\ntrailer<</Root 1 0 R>>\n%%EOF");
        using var content = new MultipartFormDataContent();
        using var file = new ByteArrayContent(bytes);
        file.Headers.ContentType = new MediaTypeHeaderValue("application/pdf");
        content.Add(file, "file", fileName);
        content.Add(new StringContent("SUPPORTING"), "documentType");
        content.Add(new StringContent(visibility), "visibility");
        using var request = CreateRequest(HttpMethod.Post, path);
        request.Content = content;
        using var response = await SendAsync(request, pattern, cancellationToken);
        var text = await response.Content.ReadAsStringAsync(cancellationToken);
        if (!response.IsSuccessStatusCode)
            throw new InvalidOperationException($"[{Name}] POST {path} returned {(int)response.StatusCode}.\n{text}");
        using var document = JsonDocument.Parse(text);
        return document.RootElement.Clone();
    }

    public async Task<JsonElement> UploadMultipartAsync(
        string path,
        string pattern,
        string fileName,
        string contentType,
        IReadOnlyDictionary<string, string> fields,
        CancellationToken cancellationToken = default)
    {
        var bytes = Encoding.ASCII.GetBytes("%PDF-1.4\n1 0 obj<</Type/Catalog>>endobj\ntrailer<</Root 1 0 R>>\n%%EOF");
        using var content = new MultipartFormDataContent();
        using var file = new ByteArrayContent(bytes);
        file.Headers.ContentType = new MediaTypeHeaderValue(contentType);
        content.Add(file, "file", fileName);
        foreach (var field in fields)
            content.Add(new StringContent(field.Value), field.Key);

        using var request = CreateRequest(HttpMethod.Post, path);
        request.Content = content;
        using var response = await SendAsync(request, pattern, cancellationToken);
        var text = await response.Content.ReadAsStringAsync(cancellationToken);
        if (!response.IsSuccessStatusCode)
            throw new InvalidOperationException($"[{Name}] POST {path} returned {(int)response.StatusCode}.\n{text}");
        using var document = JsonDocument.Parse(text);
        return document.RootElement.Clone();
    }

    public async Task<byte[]> DownloadAsync(string path, string pattern, CancellationToken cancellationToken = default)
    {
        using var request = CreateRequest(HttpMethod.Get, path);
        using var response = await SendAsync(request, pattern, cancellationToken);
        var bytes = await response.Content.ReadAsByteArrayAsync(cancellationToken);
        if (!response.IsSuccessStatusCode || bytes.Length == 0)
            throw new InvalidOperationException($"[{Name}] GET {path} failed or returned an empty file with status {(int)response.StatusCode}.");
        return bytes;
    }

    public void SaveMaskedSession(string directory)
    {
        Directory.CreateDirectory(directory);
        var state = _cookies.ToDictionary(
            item => item.Key,
            item => item.Value.Length <= 8 ? "********" : item.Value[..4] + "..." + item.Value[^4..],
            StringComparer.Ordinal);
        File.WriteAllText(Path.Combine(directory, Name + "-session.json"), JsonSerializer.Serialize(state, new JsonSerializerOptions { WriteIndented = true }));
    }

    private HttpRequestMessage CreateRequest(HttpMethod method, string path)
    {
        var request = new HttpRequestMessage(method, path);
        if (_cookies.Count > 0)
            request.Headers.TryAddWithoutValidation("Cookie", string.Join("; ", _cookies.Select(item => $"{item.Key}={item.Value}")));
        if (method != HttpMethod.Get && method != HttpMethod.Head && method != HttpMethod.Options && _cookies.TryGetValue("csrf_token", out var csrf))
            request.Headers.TryAddWithoutValidation("X-CSRF-Token", csrf);
        request.Headers.TryAddWithoutValidation("X-Correlation-ID", $"e2e-{Name}-{Guid.NewGuid():N}");
        return request;
    }

    private async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, string pattern, CancellationToken cancellationToken)
    {
        _coverage.Hit(request.Method.Method, pattern);
        var response = await _client.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, cancellationToken);
        CaptureCookies(response);
        return response;
    }

    private void CaptureCookies(HttpResponseMessage response)
    {
        if (!response.Headers.TryGetValues("Set-Cookie", out var values)) return;
        foreach (var header in values)
        {
            var pair = header.Split(';', 2)[0];
            var separator = pair.IndexOf('=');
            if (separator <= 0) continue;
            var name = pair[..separator].Trim();
            var value = pair[(separator + 1)..].Trim();
            if (string.IsNullOrEmpty(value) || header.Contains("Max-Age=0", StringComparison.OrdinalIgnoreCase)) _cookies.Remove(name);
            else _cookies[name] = value;
        }
    }

    public void Dispose() => _client.Dispose();

    public static JsonElement Data(JsonElement envelope)
        => envelope.ValueKind == JsonValueKind.Object && envelope.TryGetProperty("data", out var data) ? data : envelope;

    public static string RequiredString(JsonElement element, params string[] names)
    {
        foreach (var name in names)
            if (element.ValueKind == JsonValueKind.Object && element.TryGetProperty(name, out var value) && value.ValueKind == JsonValueKind.String && !string.IsNullOrWhiteSpace(value.GetString()))
                return value.GetString()!;
        throw new InvalidOperationException($"Expected one of the properties [{string.Join(", ", names)}] in: {element.GetRawText()}");
    }

    public static JsonElement? FirstItem(JsonElement envelope)
    {
        var data = Data(envelope);
        if (data.ValueKind == JsonValueKind.Array) return data.GetArrayLength() > 0 ? data[0] : null;
        if (data.ValueKind == JsonValueKind.Object && data.TryGetProperty("items", out var items) && items.ValueKind == JsonValueKind.Array && items.GetArrayLength() > 0) return items[0];
        return null;
    }
}
