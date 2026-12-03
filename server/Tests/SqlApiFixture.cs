using System.Net.Http.Json;
using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace MuelleDoce.Tests;

// The integration suite always exercises SQL Server over Kestrel HTTP.
// Each example gets a fresh session; CI supplies a disposable SQL Server database.
public sealed class SqlApiFixture : IAsyncLifetime
{
    private WebApplication app = null!;
    public HttpClient Http { get; private set; } = null!;
    public async Task InitializeAsync()
    {
        app = ReceptionApi.Build(["--urls", "http://127.0.0.1:0", "--Logging:LogLevel:Default", "Warning"]);
        await app.Services.GetRequiredService<ReceptionStore>().Initialize();
        await app.Services.GetRequiredService<Shifts.ShiftStore>().Initialize(CancellationToken.None);
        await app.StartAsync();
        Http = new HttpClient { BaseAddress = new Uri(app.Urls.Single()) };
    }

    public async Task<Session> New()
    {
        using var created = await Http.PostAsync("/api/sessions", null);
        created.EnsureSuccessStatusCode();
        return (await created.Content.ReadFromJsonAsync<Session>())!;
    }

    public Task<HttpResponseMessage> Scan(Guid id, string code = "MD-011", string condition = "ok", string? note = null) =>
        Http.PostAsJsonAsync($"/api/sessions/{id}/scans", new ScanRequest(code, condition, note));

    public Task<HttpResponseMessage> Close(Guid id, string? note = "") =>
        Http.PostAsJsonAsync($"/api/sessions/{id}/close", new CloseRequest(note));

    public async Task<Session> Read(Guid id) =>
        (await Http.GetFromJsonAsync<Session>($"/api/sessions/{id}"))!;

    public async Task DisposeAsync()
    {
        Http?.Dispose();
        if (app is not null) await app.DisposeAsync();
    }
}
