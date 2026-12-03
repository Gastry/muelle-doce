using System.Net;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using Microsoft.AspNetCore.SignalR.Client;
using Xunit;

namespace MuelleDoce.Tests;

[Trait("Category", "SqlServer")]
public sealed class ReceptionHttpTests(SqlApiFixture api) : IClassFixture<SqlApiFixture>
{
    [Fact]
    public async Task LocationReturnsTheCreatedSnapshot()
    {
        using var created = await api.Http.PostAsync("/api/sessions", null);
        Assert.Equal(HttpStatusCode.Created, created.StatusCode);
        var posted = await created.Content.ReadAsStringAsync();
        Assert.Equal(posted, await api.Http.GetStringAsync(created.Headers.Location));
    }

    [Fact]
    public async Task InitialManifestContainsTwelveOrderedParcels()
    {
        var session = await api.New();
        Assert.Equal("REC-042", session.Reference);
        Assert.False(session.Closed);
        Assert.Equal("", session.CloseNote);
        Assert.Equal(12, session.Expected);
        Assert.Equal(10, session.Received);
        Assert.Equal(0, session.Damaged);
        Assert.Equal(Enumerable.Range(1,12).Select(i => $"MD-{i:D3}"), session.Parcels.Select(p => p.Code));
        Assert.All(session.Parcels.Take(10), p => Assert.NotNull(p.At));
        Assert.All(session.Parcels.Skip(10), p => Assert.Null(p.At));
    }

    [Fact]
    public async Task ParallelOpeningsPersistIndependentInitialHistories()
    {
        const int terminals = 12;
        var start = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var openings = Enumerable.Range(0, terminals).Select(async _ =>
        {
            await start.Task;
            return await api.New();
        }).ToArray();
        start.SetResult();
        var sessions = await Task.WhenAll(openings);
        Assert.Equal(terminals, sessions.Select(s => s.Id).Distinct().Count());
        var persisted = await Task.WhenAll(sessions.Select(s => api.Read(s.Id)));
        foreach (var (opened, stored) in sessions.Zip(persisted))
        {
            Assert.Equal(opened.Id, stored.Id);
            Assert.Equal(10, stored.Received);
            Assert.Equal(11, stored.Events.Count);
            Assert.Equal("opened", stored.Events[^1].Kind);
            Assert.Equal(Enumerable.Range(1,10).Reverse().Select(i => $"MD-{i:D3}"),
                stored.Events.Where(e => e.Kind == "scan").Select(e => e.Code));
            Assert.Equal(opened.Events, stored.Events);
            Assert.Equal(opened.Parcels, stored.Parcels);
        }
    }

    [Fact]
    public async Task ConcurrentIndependentSessionsCanOpenScanAndReadTheirOwnHistory()
    {
        var start = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var work = Enumerable.Range(0, 8).Select(async terminal =>
        {
            await start.Task;
            var session = await api.New();
            var note = $"Incidencia del terminal {terminal}";
            var writes = await Task.WhenAll(api.Scan(session.Id, condition: "damaged", note: note),
                api.Scan(session.Id, condition: "damaged", note: note));
            var outcomes = new List<string>();
            foreach (var response in writes)
            {
                using (response)
                {
                    response.EnsureSuccessStatusCode();
                    outcomes.Add((await response.Content.ReadFromJsonAsync<ScanResult>())!.Outcome);
                }
            }
            Assert.Equal(new[] { "duplicate", "registered" }, outcomes.Order());
            var stored = await api.Read(session.Id);
            Assert.Equal(11, stored.Received);
            Assert.Equal(1, stored.Damaged);
            Assert.Equal(note, Assert.Single(stored.Events, e => e.Code == "MD-011").Note);
            Assert.Equal(session.Events.Count + 1, stored.Events.Count);
            return stored.Id;
        }).ToArray();
        start.SetResult();
        var ids = await Task.WhenAll(work);
        Assert.Equal(8, ids.Distinct().Count());
    }

    [Fact]
    public async Task HistorialInicialTrazaCadaBultoRecibido()
    {
        var session = await api.New();
        var scans = session.Events.Where(e => e.Kind == "scan").ToArray();
        var received = session.Parcels.Where(p => p.At.HasValue).Reverse().ToArray();
        Assert.Equal(10, scans.Length);
        Assert.Equal(received.Select(p => p.Code), scans.Select(e => e.Code));
        Assert.Equal(received.Select(p => p.At!.Value), scans.Select(e => e.At));
        Assert.Equal("opened", session.Events[^1].Kind);
        Assert.Equal(11, session.Events.Count);
        Assert.Equal(session.Events.OrderByDescending(e => e.At), session.Events);
    }

    [Fact]
    public async Task SessionsDoNotShareMovements()
    {
        var first = await api.New();
        var second = await api.New();
        Assert.NotEqual(first.Id, second.Id);
        (await api.Scan(first.Id)).EnsureSuccessStatusCode();
        Assert.Equal(10, (await api.Read(second.Id)).Received);
    }

    [Theory]
    [InlineData("get")]
    [InlineData("scan")]
    [InlineData("close")]
    public async Task MissingSessionReturnsReadableNotFound(string operation)
    {
        var id = Guid.NewGuid();
        using var result = operation switch {
            "scan" => await api.Scan(id), "close" => await api.Close(id),
            _ => await api.Http.GetAsync($"/api/sessions/{id}")
        };
        await ExpectError(result, HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task TwentyConcurrentScansProduceOneMovement()
    {
        var session = await api.New();
        var responses = await Task.WhenAll(Enumerable.Range(0, 20).Select(_ => api.Scan(session.Id)));
        var reports = new List<ScanResult>();
        foreach (var response in responses)
        {
            using (response)
            {
                response.EnsureSuccessStatusCode();
                reports.Add((await response.Content.ReadFromJsonAsync<ScanResult>())!);
            }
        }
        Assert.Single(reports, result => result.Outcome == "registered");
        Assert.Equal(19, reports.Count(result => result.Outcome == "duplicate"));
        var saved = await api.Read(session.Id);
        Assert.Equal(11, saved.Received);
        Assert.Single(saved.Events, movement => movement.Code == "MD-011" && movement.Kind == "scan");
    }

    [Fact]
    public async Task ConflictingConcurrentScansProduceOneWinner()
    {
        var id = (await api.New()).Id;
        var responses = await Task.WhenAll(api.Scan(id), api.Scan(id, condition: "damaged", note: "Roto"));
        Assert.Single(responses, r => r.StatusCode == HttpStatusCode.OK);
        Assert.Single(responses, r => r.StatusCode == HttpStatusCode.Conflict);
        var saved = await api.Read(id);
        Assert.Equal(11, saved.Received);
        Assert.Single(saved.Events, x => x.Code == "MD-011");
    }

    [Fact]
    public async Task TwoDifferentConcurrentLabelsAreBothPersisted()
    {
        var id = (await api.New()).Id;
        var responses = await Task.WhenAll(api.Scan(id), api.Scan(id, "MD-012"));
        Assert.All(responses, r => Assert.Equal(HttpStatusCode.OK, r.StatusCode));
        Assert.Equal(12, (await api.Read(id)).Received);
    }

    [Fact]
    public async Task RetryAfterLostResponseRecoversFirstTimestamp()
    {
        var id = (await api.New()).Id;
        using var first = await api.Scan(id);
        using var second = await api.Scan(id);
        var saved = await first.Content.ReadFromJsonAsync<ScanResult>();
        var retry = await second.Content.ReadFromJsonAsync<ScanResult>();
        Assert.Equal("duplicate", retry!.Outcome);
        Assert.Equal(saved!.Session.Parcels, retry.Session.Parcels);
        Assert.Equal(saved.Session.Events, retry.Session.Events);
    }

    [Fact]
    public async Task DamageAndNoteAppearInSnapshotAndTimeline()
    {
        var id = (await api.New()).Id;
        (await api.Scan(id, condition: "damaged", note: "  Caja húmeda  ")).EnsureSuccessStatusCode();
        var saved = await api.Read(id);
        Assert.Equal(1, saved.Damaged);
        var damaged = Assert.Single(saved.Parcels, p => p.Condition == "damaged");
        var movement = saved.Events[0];
        Assert.Equal("Caja húmeda", damaged.Note);
        Assert.Equal(new ReceptionEvent("scan", damaged.Code, damaged.Note, damaged.At!.Value), movement);
        Assert.Equal(TimeSpan.Zero, movement.At.Offset);
    }

    [Fact]
    public async Task ConflictingRetryKeepsOriginalData()
    {
        var id = (await api.New()).Id;
        (await api.Scan(id)).EnsureSuccessStatusCode();
        using var conflict = await api.Scan(id, condition: "damaged", note: "Rotura");
        await ExpectError(conflict, HttpStatusCode.Conflict);
        Assert.Equal(0, (await api.Read(id)).Damaged);
    }

    [Theory]
    [InlineData("MD-099", "ok", "")]
    [InlineData("MD-011", "pending", "")]
    [InlineData("MD-011", "damaged", " ")]
    public async Task RejectedScanDoesNotChangeTheSnapshot(string code, string condition, string note)
    {
        var session = await api.New();
        var before = await api.Http.GetStringAsync($"/api/sessions/{session.Id}");
        using var result = await api.Scan(session.Id, code, condition, note);
        await ExpectError(result, HttpStatusCode.BadRequest);
        Assert.Equal(before, await api.Http.GetStringAsync($"/api/sessions/{session.Id}"));
    }

    [Fact]
    public async Task MalformedPayloadHasJsonErrorBody()
    {
        var id = (await api.New()).Id;
        using var invalid = await api.Http.PostAsync($"/api/sessions/{id}/scans", new StringContent("{", Encoding.UTF8, "application/json"));
        await ExpectError(invalid, HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task ShortDeliveryNeedsDocumentedReason()
    {
        var id = (await api.New()).Id;
        using var rejected = await api.Close(id);
        await ExpectError(rejected, HttpStatusCode.Conflict);
        Assert.False((await api.Read(id)).Closed);
        (await api.Close(id, "Faltan dos bultos")).EnsureSuccessStatusCode();
        var closed = await api.Read(id);
        Assert.True(closed.Closed);
        Assert.Equal("Faltan dos bultos", closed.CloseNote);
    }

    [Fact]
    public async Task CompleteDeliveryClosesWithoutExplanation()
    {
        var id = (await api.New()).Id;
        (await api.Scan(id)).EnsureSuccessStatusCode();
        (await api.Scan(id,"MD-012")).EnsureSuccessStatusCode();
        (await api.Close(id)).EnsureSuccessStatusCode();
        Assert.True((await api.Read(id)).Closed);
    }

    [Fact]
    public async Task RepeatedCloseCreatesOneEvent()
    {
        var id = (await api.New()).Id;
        (await api.Close(id, "Turno terminado")).EnsureSuccessStatusCode();
        (await api.Close(id, "Turno terminado")).EnsureSuccessStatusCode();
        var saved = await api.Read(id);
        Assert.Single(saved.Events, x => x.Kind == "close");
        Assert.Equal("close", saved.Events[0].Kind);
    }

    [Fact]
    public async Task ClosedReceptionDistinguishesRetryFromNewScan()
    {
        var id = (await api.New()).Id;
        (await api.Scan(id)).EnsureSuccessStatusCode();
        (await api.Close(id, "Cierre parcial")).EnsureSuccessStatusCode();
        using var retry = await api.Scan(id);
        Assert.Equal("duplicate", (await retry.Content.ReadFromJsonAsync<ScanResult>())!.Outcome);
        using var blocked = await api.Scan(id, "MD-012");
        await ExpectError(blocked, HttpStatusCode.Conflict);
        Assert.Equal(11, (await api.Read(id)).Received);
    }

    [Fact]
    public async Task CloseRacingWithScanProducesAnOrderedHistory()
    {
        var id = (await api.New()).Id;
        var close = api.Close(id, "Fin de turno");
        var scan = api.Scan(id);
        await Task.WhenAll(close, scan);
        (await close).EnsureSuccessStatusCode();
        var saved = await api.Read(id);
        Assert.True(saved.Closed);
        Assert.Equal("close", saved.Events[0].Kind);
        var accepted = (await scan).IsSuccessStatusCode;
        Assert.Equal(accepted ? 11 : 10, saved.Received);
        Assert.Equal(accepted ? 1 : 0, saved.Events.Count(e => e.Code == "MD-011"));
    }

    [Fact]
    public async Task RegisteredScanNotifiesPairedSupervisorAfterCommit()
    {
        var id = (await api.New()).Id;
        await using var hub = new HubConnectionBuilder()
            .WithUrl(new Uri(api.Http.BaseAddress!, "/hubs/recepciones")).Build();
        var notice = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        using var listen = hub.On("changed", () => { notice.TrySetResult(); });
        await hub.StartAsync();
        await hub.InvokeAsync("Join", id);
        (await api.Scan(id)).EnsureSuccessStatusCode();
        await notice.Task.WaitAsync(TimeSpan.FromSeconds(8));
        Assert.Equal(11, (await api.Read(id)).Received);
    }

    [Fact]
    public async Task OpenApiDescribesWriteEndpointsAndErrors()
    {
        using var document = JsonDocument.Parse(await api.Http.GetStringAsync("/openapi/v1.json"));
        var paths = document.RootElement.GetProperty("paths");
        var scanResponses = paths.GetProperty("/api/sessions/{id}/scans").GetProperty("post").GetProperty("responses");
        Assert.True(scanResponses.TryGetProperty("409", out _));
        Assert.True(paths.TryGetProperty("/api/sessions/{id}/close", out _));
    }

    [Fact]
    public async Task CapabilitiesNameTheActiveStorage()
    {
        using var doc = JsonDocument.Parse(await api.Http.GetStringAsync("/api/capabilities"));
        Assert.True(doc.RootElement.GetProperty("signalR").GetBoolean());
        Assert.Equal("SQL Server", doc.RootElement.GetProperty("storage").GetString());
    }

    private static async Task ExpectError(HttpResponseMessage response, HttpStatusCode expected)
    {
        Assert.Equal(expected, response.StatusCode);
        var error = await response.Content.ReadFromJsonAsync<ApiError>();
        Assert.False(string.IsNullOrWhiteSpace(error?.Message));
    }
}
