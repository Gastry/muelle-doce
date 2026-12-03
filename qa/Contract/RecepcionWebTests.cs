using System.Net;
using System.Text.Json;
using Xunit;

namespace MuelleDoce.Acceptance;

[Trait("Category", "HttpContract")]
public sealed class RecepcionWebTests(ReceptionClient api) : IClassFixture<ReceptionClient>
{
    [Fact]
    public async Task InstantaneaInicial()
    {
        var initial = await api.Create();
        EqualSnapshot(initial, await api.Snapshot(Text(initial, "id")));
        Assert.Equal("REC-042", Text(initial, "reference"));
        Assert.Equal(12, Count(initial, "expected"));
        Assert.Equal(10, Count(initial, "received"));
        Assert.Equal(0, Count(initial, "damaged"));
        Assert.False(initial.GetProperty("closed").GetBoolean());
        Assert.Equal("", Text(initial, "closeNote"));
        var parcels = initial.GetProperty("parcels").EnumerateArray().ToArray();
        Assert.Equal(Enumerable.Range(1, 12).Select(i => $"MD-{i:D3}"), parcels.Select(p => Text(p, "code")));
        for (var i = 0; i < parcels.Length; i++)
        {
            Assert.Equal("", Text(parcels[i], "note"));
            Assert.Equal(i < 10 ? "ok" : "pending", Text(parcels[i], "condition"));
            if (i < 10) Utc(parcels[i]);
            else Assert.Equal(JsonValueKind.Null, parcels[i].GetProperty("at").ValueKind);
        }
        var events = initial.GetProperty("events").EnumerateArray().ToArray();
        var times = events.Select(Utc).ToArray();
        Assert.Equal(times.OrderDescending(), times);
        Assert.Contains(events, e => Text(e, "kind") == "opened");
    }

    [Fact]
    public async Task Aislamiento()
    {
        var first = await api.Create();
        var other = await api.Create();
        Assert.NotEqual(Text(first, "id"), Text(other, "id"));
        Accepted(await api.Scan(Text(first, "id")), "registered");
        EqualSnapshot(other, await api.Snapshot(Text(other, "id")));
    }

    [Fact]
    public async Task HistorialDeLaCargaInicial()
    {
        var initial = await api.Create();
        var events = initial.GetProperty("events").EnumerateArray().ToArray();
        Assert.Equal(11, events.Length);
        Assert.Equal("opened", Text(events[^1], "kind"));
        var scans = events.Where(e => Text(e, "kind") == "scan").ToArray();
        Assert.Equal(Enumerable.Range(1, 10).Select(i => $"MD-{i:D3}"), scans.Select(e => Text(e, "code")).Order());
        var parcels = initial.GetProperty("parcels").EnumerateArray().ToDictionary(p => Text(p, "code"));
        foreach (var scan in scans)
            Assert.Equal(Utc(parcels[Text(scan, "code")]), Utc(scan));
        var times = events.Select(Utc).ToArray();
        Assert.Equal(times.OrderDescending(), times);
    }

    [Fact]
    public async Task AltaEHistorial()
    {
        var first = await api.Create();
        var id = Text(first, "id");
        var snapshot = Accepted(await api.Scan(id), "registered");
        EqualSnapshot(snapshot, await api.Snapshot(id));
        Assert.Equal(11, Count(snapshot, "received"));
        Assert.Equal("ok", Text(snapshot.GetProperty("parcels")[10], "condition"));
        var events = snapshot.GetProperty("events");
        Assert.Equal(first.GetProperty("events").GetArrayLength() + 1, events.GetArrayLength());
        Assert.Equal("scan", Text(events[0], "kind"));
        Assert.Equal("MD-011", Text(events[0], "code"));
        Utc(events[0]);
    }

    [Fact]
    public async Task Reintento()
    {
        var id = Text(await api.Create(), "id");
        var first = Accepted(await api.Scan(id), "registered");
        var again = Accepted(await api.Scan(id), "duplicate");
        EqualSnapshot(first, again);
        EqualSnapshot(first, await api.Snapshot(id));
    }

    [Fact]
    public async Task Dano()
    {
        var id = Text(await api.Create(), "id");
        var snapshot = Accepted(await api.Scan(id, condition: "damaged", note: "Caja mojada"), "registered");
        Assert.Equal(11, Count(snapshot, "received"));
        Assert.Equal(1, Count(snapshot, "damaged"));
        var parcel = snapshot.GetProperty("parcels")[10];
        Assert.Equal("damaged", Text(parcel, "condition"));
        Assert.Equal("Caja mojada", Text(parcel, "note"));
        EqualSnapshot(snapshot, await api.Snapshot(id));
    }

    [Fact]
    public async Task ReintentoConOtrosDatos()
    {
        var id = Text(await api.Create(), "id");
        var before = Accepted(await api.Scan(id, condition: "damaged", note: "Mojada"), "registered");
        Error(await api.Scan(id, condition: "damaged", note: "Abierta"), HttpStatusCode.Conflict);
        Error(await api.Scan(id), HttpStatusCode.Conflict);
        EqualSnapshot(before, await api.Snapshot(id));
    }

    [Fact]
    public async Task DatosInvalidos()
    {
        var first = await api.Create();
        var id = Text(first, "id");
        Error(await api.Scan(id, code: "MD-013"), HttpStatusCode.BadRequest);
        Error(await api.Scan(id, condition: "otro"), HttpStatusCode.BadRequest);
        Error(await api.Scan(id, condition: "damaged"), HttpStatusCode.BadRequest);
        Error(await api.Scan(id, condition: "damaged", note: "   "), HttpStatusCode.BadRequest);
        Error(await api.Scan(id, condition: "damaged", note: new string('a', 161)), HttpStatusCode.BadRequest);
        EqualSnapshot(first, await api.Snapshot(id));
    }

    [Fact]
    public async Task TrimYLimite()
    {
        var id = Text(await api.Create(), "id");
        var note = new string('a', 160);
        var snapshot = Accepted(await api.Scan(id, condition: "damaged", note: $"  {note}  "), "registered");
        Assert.Equal(note, Text(snapshot.GetProperty("parcels")[10], "note"));
    }

    [Fact]
    public async Task IncompletaSinJustificacion()
    {
        var first = await api.Create();
        var id = Text(first, "id");
        Error(await api.Close(id, "  "), HttpStatusCode.Conflict);
        EqualSnapshot(first, await api.Snapshot(id));
    }

    [Fact]
    public async Task CierreParcial()
    {
        var id = Text(await api.Create(), "id");
        Assert.Equal(HttpStatusCode.OK, (await api.Close(id, "Faltan dos cajas")).Status);
        var closed = await api.Snapshot(id);
        Assert.True(closed.GetProperty("closed").GetBoolean());
        Assert.Equal("Faltan dos cajas", Text(closed, "closeNote"));
        Assert.Equal("close", Text(closed.GetProperty("events")[0], "kind"));
        Assert.Equal(HttpStatusCode.OK, (await api.Close(id, "Faltan dos cajas")).Status);
        Error(await api.Scan(id), HttpStatusCode.Conflict);
        EqualSnapshot(closed, await api.Snapshot(id));
    }

    [Fact]
    public async Task CierreCompleto()
    {
        var id = Text(await api.Create(), "id");
        Accepted(await api.Scan(id), "registered");
        Accepted(await api.Scan(id, code: "MD-012"), "registered");
        Assert.Equal(HttpStatusCode.OK, (await api.Close(id)).Status);
        var closed = await api.Snapshot(id);
        Assert.True(closed.GetProperty("closed").GetBoolean());
        Assert.Equal(12, Count(closed, "received"));
        EqualSnapshot(closed, Accepted(await api.Scan(id), "duplicate"));
    }

    [Fact]
    public async Task LecturasSimultaneas()
    {
        var initial = await api.Create();
        var id = Text(initial, "id");
        const int clients = 8;
        var start = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var pending = Enumerable.Range(0, clients).Select(async _ =>
        {
            await start.Task;
            return await api.Scan(id);
        }).ToArray();
        start.SetResult();
        var responses = await Task.WhenAll(pending);
        Assert.All(responses, response => Assert.Equal(HttpStatusCode.OK, response.Status));
        var outcomes = responses.Select(r => Text(r.Body, "outcome")).ToArray();
        Assert.Single(outcomes, outcome => outcome == "registered");
        Assert.Equal(clients - 1, outcomes.Count(outcome => outcome == "duplicate"));
        var final = await api.Snapshot(id);
        Assert.Equal(11, Count(final, "received"));
        Assert.Equal(initial.GetProperty("events").GetArrayLength() + 1, final.GetProperty("events").GetArrayLength());
    }

    [Fact]
    public async Task SesionInexistente()
    {
        var id = Guid.NewGuid().ToString();
        Error(await api.Send(HttpMethod.Get, $"sessions/{id}"), HttpStatusCode.NotFound);
        Error(await api.Scan(id), HttpStatusCode.NotFound);
        Error(await api.Close(id, "Prueba"), HttpStatusCode.NotFound);
    }

    private static string Text(JsonElement json, string key) => json.GetProperty(key).GetString()!;
    private static int Count(JsonElement json, string key) => json.GetProperty(key).GetInt32();

    private static JsonElement Accepted(Response response, string outcome)
    {
        Assert.Equal(HttpStatusCode.OK, response.Status);
        Assert.Equal(outcome, Text(response.Body, "outcome"));
        return response.Body.GetProperty("session");
    }

    private static void Error(Response response, HttpStatusCode expected)
    {
        Assert.Equal(expected, response.Status);
        Assert.False(string.IsNullOrWhiteSpace(Text(response.Body, "message")));
    }

    private static DateTimeOffset Utc(JsonElement item)
    {
        var raw = Text(item, "at");
        Assert.True(raw.EndsWith('Z') || raw.EndsWith("+00:00", StringComparison.Ordinal)
            || raw.EndsWith("-00:00", StringComparison.Ordinal), $"Se esperaba una fecha UTC con zona explícita: {raw}");
        var instant = item.GetProperty("at").GetDateTimeOffset();
        Assert.Equal(TimeSpan.Zero, instant.Offset);
        return instant;
    }

    private static void EqualSnapshot(JsonElement expected, JsonElement actual) =>
        Assert.True(JsonElement.DeepEquals(expected, actual), $"Esperado: {expected}\nRecibido: {actual}");
}
