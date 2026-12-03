using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Xunit;

namespace MuelleDoce.Acceptance;

public sealed record Response(HttpStatusCode Status, JsonElement Body, string? ETag, string? MediaType);

// This client exercises only the published HTTP and JSON contract.
public sealed class ReceptionClient : IDisposable
{
    private readonly HttpClient http = new() { Timeout = TimeSpan.FromSeconds(30) };

    public ReceptionClient()
    {
        var origin = Environment.GetEnvironmentVariable("MUELLE_BASE_URL") ?? "http://localhost:8080";
        http.BaseAddress = new Uri(origin.TrimEnd('/') + "/api/");
        http.DefaultRequestHeaders.Accept.ParseAdd("application/json");
        http.DefaultRequestHeaders.UserAgent.ParseAdd("MuelleDoce-Acceptance/1.0 (+https://github.com/Gastry/muelle-doce)");
    }

    public async Task<Response> Send(HttpMethod method, string path, object? body = null, string? ifMatch = null)
    {
        using var request = new HttpRequestMessage(method, path);
        if (body is not null) request.Content = JsonContent.Create(body);
        if (ifMatch is not null) request.Headers.TryAddWithoutValidation("If-Match", ifMatch);
        using var response = await http.SendAsync(request);
        var content = await response.Content.ReadAsStringAsync();
        try
        {
            using var json = JsonDocument.Parse(content);
            return new(response.StatusCode, json.RootElement.Clone(), response.Headers.ETag?.ToString(),
                response.Content.Headers.ContentType?.MediaType);
        }
        catch (JsonException cause)
        {
            throw new InvalidDataException($"{method} {path}: HTTP {(int)response.StatusCode} sin JSON.", cause);
        }
    }

    public async Task<JsonElement> Create()
    {
        var response = await Send(HttpMethod.Post, "sessions");
        Assert.Equal(HttpStatusCode.Created, response.Status);
        return response.Body;
    }

    public async Task<JsonElement> Snapshot(string id)
    {
        var response = await Send(HttpMethod.Get, $"sessions/{id}");
        Assert.Equal(HttpStatusCode.OK, response.Status);
        return response.Body;
    }

    public Task<Response> Scan(string id, string code = "MD-011", string condition = "ok", string? note = null)
    {
        var fields = new Dictionary<string, string> { ["code"] = code, ["condition"] = condition };
        if (note is not null) fields["note"] = note;
        return Send(HttpMethod.Post, $"sessions/{id}/scans", fields);
    }

    public Task<Response> Close(string id, string note = "") =>
        Send(HttpMethod.Post, $"sessions/{id}/close", new { note });

    public void Dispose() => http.Dispose();
}
