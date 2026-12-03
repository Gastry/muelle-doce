using System.Net;
using System.Text.Json;
using Xunit;

namespace MuelleDoce.Acceptance;

// All comparisons use public responses. The expected schedules below were calculated
// directly from the seven appointments in TURNO.md, independently of the server.
[Trait("Category", "HttpContract")]
public sealed class ShiftWebTests(ReceptionClient api) : IClassFixture<ReceptionClient>
{
    private sealed record Load(string Ref, string Dock, int Start, int End, string Kind, string Status);

    private static readonly Load[] Seed =
    [
        new("REC-042", "A", 0, 60, "ambient", "unloading"),
        new("REC-043", "A", 60, 105, "ambient", "planned"),
        new("REC-044", "A", 105, 135, "ambient", "planned"),
        new("REC-045", "B", 0, 60, "ambient", "unloading"),
        new("REC-046", "B", 120, 165, "ambient", "planned"),
        new("REC-047", "C", 0, 60, "cold", "unloading"),
        new("REC-048", "C", 75, 120, "cold", "planned")
    ];

    private async Task<string> NewSession() => (await api.Create()).GetProperty("id").GetString()!;
    private Task<Response> Get(string id) => api.Send(HttpMethod.Get, $"sessions/{id}/shift");
    private Task<Response> Preview(string id, int delay) =>
        api.Send(HttpMethod.Post, $"sessions/{id}/shift/preview", new { delay });
    private Task<Response> Choose(string id, string? tag, int delay, string strategy, string reason) =>
        api.Send(HttpMethod.Post, $"sessions/{id}/shift/decisions", new { delay, strategy, reason }, tag);

    private static int Int(JsonElement item, string key) => item.GetProperty(key).GetInt32();
    private static string Text(JsonElement item, string key) => item.GetProperty(key).GetString()!;
    private static JsonElement[] Array(JsonElement item, string key) => item.GetProperty(key).EnumerateArray().ToArray();
    private static JsonElement Option(JsonElement preview, string strategy) =>
        Assert.Single(Array(preview, "plans"), p => Text(p, "strategy") == strategy);
    private static Load[] Schedule(JsonElement item) => Array(item, "loads").Select(x => new Load(
        Text(x, "ref"), Text(x, "dock"), Int(x, "start"), Int(x, "end"), Text(x, "kind"), Text(x, "status"))).ToArray();

    private static JsonElement Success(Response response, int revision)
    {
        Assert.True(response.Status == HttpStatusCode.OK, $"HTTP {(int)response.Status}: {response.Body}");
        Assert.Equal($"\"{revision}\"", response.ETag);
        Assert.Equal(revision, Int(response.Body, "revision"));
        return response.Body;
    }

    private static void Problem(Response response, HttpStatusCode status)
    {
        Assert.Equal(status, response.Status);
        Assert.Equal("application/problem+json", response.MediaType);
        Assert.Equal((int)status, Int(response.Body, "status"));
        Assert.False(string.IsNullOrWhiteSpace(Text(response.Body, "title")));
        Assert.False(string.IsNullOrWhiteSpace(Text(response.Body, "detail")));
    }

    private static void Same(JsonElement expected, JsonElement actual) =>
        Assert.True(JsonElement.DeepEquals(expected, actual), $"Esperado {expected}\nRecibido {actual}");

    private static void ValidatePlan(Load[] previous, JsonElement plan, int delay)
    {
        var after = Schedule(plan);
        Assert.Equal(previous.Select(x => x.Ref), after.Select(x => x.Ref));
        int wait = 0, moved = 0;
        foreach (var (old, current) in previous.Zip(after))
        {
            Assert.Equal((old.Kind, old.Status), (current.Kind, current.Status));
            Assert.Contains(current.Dock, current.Kind == "cold" ? ["C"] : new[] { "A", "B" });
            Assert.True(current.End > current.Start);
            if (old.Ref == "REC-042") Assert.Equal(old with { End = old.End + delay }, current);
            else if (old.Dock != "A" || old.Status == "unloading") Assert.Equal(old, current);
            else
            {
                Assert.True(current.Start >= old.Start);
                Assert.Equal(old.End - old.Start, current.End - current.Start);
                wait += current.Start - old.Start;
                if (old.Dock != current.Dock) moved++;
            }
        }
        foreach (var dock in after.GroupBy(x => x.Dock))
        {
            var appointments = dock.OrderBy(x => x.Start).ToArray();
            for (int i = 1; i < appointments.Length; i++)
                Assert.True(appointments[i - 1].End <= appointments[i].Start, $"Solape en {dock.Key}");
        }
        Assert.Equal(wait, Int(plan, "waitMinutes"));
        Assert.Equal(moved, Int(plan, "moved"));
    }

    [Fact]
    public async Task SieteCitasEnTresMuellesConETagFuerte()
    {
        var snapshot = Success(await Get(await NewSession()), 1);
        Assert.Equal(Seed, Schedule(snapshot));
        Assert.Empty(Array(snapshot, "history"));
    }

    [Theory]
    [InlineData(15, 0)]
    [InlineData(30, 0)]
    [InlineData(45, 0)]
    [InlineData(60, 15)]
    public async Task SimularContrastaLasDosAsignacionesYConservaElPlan(int delay, int expectedWait)
    {
        var id = await NewSession();
        var initial = Success(await Get(id), 1);
        var preview = Success(await Preview(id, delay), 1);
        Assert.Equal(delay, Int(preview, "delay"));
        Assert.Equal(2, Array(preview, "plans").Length);
        var keep = Option(preview, "keep");
        var balance = Option(preview, "balance");
        ValidatePlan(Seed, keep, delay);
        ValidatePlan(Seed, balance, delay);
        Assert.Equal((2 * delay, 0), (Int(keep, "waitMinutes"), Int(keep, "moved")));
        Assert.Equal((expectedWait, 1), (Int(balance, "waitMinutes"), Int(balance, "moved")));
        Assert.Equal(Seed[1] with { Dock = "B" }, Schedule(balance)[1]);
        Assert.Equal(Seed[2] with { Start = 105 + expectedWait, End = 135 + expectedWait }, Schedule(balance)[2]);
        Same(preview, Success(await Preview(id, delay), 1));
        Same(initial, Success(await Get(id), 1));
    }

    [Fact]
    public async Task DosDecisionesRecalculanDesdeLaRevisionVigente()
    {
        var id = await NewSession();
        var before = Success(await Preview(id, 30), 1);
        var plan = Option(before, "balance");
        var first = Success(await Choose(id, "\"1\"", 30, "balance", "   Localizar espacio   "), 2);
        Assert.Equal(Schedule(plan), Schedule(first));
        var changed = Assert.Single(Array(first, "history"));
        CheckEvent(changed, 2, 30, "balance", "Localizar espacio", 0, 1);
        var next = Success(await Preview(id, 30), 2);
        var secondPlan = Option(next, "keep");
        ValidatePlan(Schedule(first), secondPlan, 30);
        Assert.Equal(15, Int(secondPlan, "waitMinutes"));
        var final = Success(await Choose(id, "\"2\"", 30, "keep", "Mantener el muelle"), 3);
        Assert.Equal(Schedule(secondPlan), Schedule(final));
        var history = Array(final, "history");
        Assert.Equal(2, history.Length);
        CheckEvent(history[0], 3, 30, "keep", "Mantener el muelle", 15, 0);
        Same(changed, history[1]);
        Same(final, Success(await Get(id), 3));
    }

    private static void CheckEvent(JsonElement ev, int revision, int delay, string strategy, string reason, int wait, int moved)
    {
        Assert.Equal((revision, delay, strategy, reason, wait, moved),
            (Int(ev, "revision"), Int(ev, "delay"), Text(ev, "strategy"), Text(ev, "reason"), Int(ev, "waitMinutes"), Int(ev, "moved")));
        Assert.True(DateTimeOffset.TryParse(Text(ev, "at"), out _));
    }

    [Fact]
    public async Task EnUnEmpateSeMantieneElMuelleYLaCitaSiguienteAprovechaElHueco()
    {
        var id = await NewSession();
        var first = Success(await Choose(id, "\"1\"", 60, "keep", "Mantener las citas"), 2);
        var balance = Option(Success(await Preview(id, 45), 2), "balance");
        ValidatePlan(Schedule(first), balance, 45);
        // A and B both become free for REC-043 at minute 165. Its former dock
        // wins the tie; REC-044 then fits in B exactly as REC-046 finishes.
        Assert.Equal(Seed[1] with { Start = 165, End = 210 }, Schedule(balance)[1]);
        Assert.Equal(Seed[2] with { Dock = "B", Start = 165, End = 195 }, Schedule(balance)[2]);
        Assert.Equal((45, 1), (Int(balance, "waitMinutes"), Int(balance, "moved")));
        Same(first, Success(await Get(id), 2));
    }

    [Fact]
    public async Task ElLimiteAcumuladoAdmiteElMinuto300YNoEscribeAlRebasarlo()
    {
        var id = await NewSession();
        var current = Success(await Get(id), 1);
        for (int revision = 1; revision <= 4; revision++)
        {
            var preview = Success(await Preview(id, 60), revision);
            var keep = Option(preview, "keep");
            ValidatePlan(Schedule(current), keep, 60);
            current = Success(await Choose(id, $"\"{revision}\"", 60, "keep", "Ampliar descarga"), revision + 1);
            Assert.Equal(Schedule(keep), Schedule(current));
            Assert.Equal(revision, Array(current, "history").Length);
        }
        Assert.Equal(300, Schedule(current)[0].End);
        Problem(await Preview(id, 15), HttpStatusCode.Conflict);
        Problem(await Choose(id, "\"5\"", 15, "keep", "Ampliar de nuevo"), HttpStatusCode.Conflict);
        Same(current, Success(await Get(id), 5));
    }

    [Theory]
    [InlineData(null, 428)]
    [InlineData("*", 412)]
    [InlineData("W/\"1\"", 412)]
    [InlineData("1", 412)]
    [InlineData("\"01\"", 412)]
    [InlineData("\"0\"", 412)]
    [InlineData("\"1\", \"2\"", 412)]
    public async Task ElClienteDebePresentarUnSoloETagFuerteEmitido(string? header, int status)
    {
        var id = await NewSession();
        var before = Success(await Get(id), 1);
        Problem(await Choose(id, header, 30, "keep", "Mantener citas"), (HttpStatusCode)status);
        Same(before, Success(await Get(id), 1));
    }

    [Theory]
    [InlineData(0, "keep", "Ajustar")]
    [InlineData(20, "balance", "Ajustar")]
    [InlineData(30, "other", "Ajustar")]
    [InlineData(30, "keep", " ab ")]
    public async Task DatosInvalidosDevuelvenProblemaSinModificarLaRevision(int delay, string strategy, string reason)
    {
        var id = await NewSession();
        var initial = Success(await Get(id), 1);
        Problem(await Choose(id, "\"1\"", delay, strategy, reason), HttpStatusCode.BadRequest);
        if (delay is 0 or 20) Problem(await Preview(id, delay), HttpStatusCode.BadRequest);
        Same(initial, Success(await Get(id), 1));
    }

    [Fact]
    public async Task LongitudDelMotivoSeMideDespuesDeRecortar()
    {
        var id = await NewSession();
        Problem(await Choose(id, "\"1\"", 30, "keep", new string('a', 161)), HttpStatusCode.BadRequest);
        string reason = new('a', 160);
        var final = Success(await Choose(id, "\"1\"", 30, "keep", "  " + reason + "  "), 2);
        Assert.Equal(reason, Text(Assert.Single(Array(final, "history")), "reason"));
    }

    [Fact]
    public async Task TurnosAisladosYRecepcionSinEfectosLaterales()
    {
        var first = await api.Create();
        var id = Text(first, "id");
        var other = await NewSession();
        var otherShift = Success(await Get(other), 1);
        Success(await Choose(id, "\"1\"", 45, "balance", "Cambiar muelle"), 2);
        Same(otherShift, Success(await Get(other), 1));
        Same(first, await api.Snapshot(id));
        var shift = Success(await Get(id), 2);
        Assert.Equal(HttpStatusCode.OK, (await api.Scan(id)).Status);
        Same(shift, Success(await Get(id), 2));
    }

    [Fact]
    public async Task DosSupervisoresCompitenYElHistorialSoloContieneElGanador()
    {
        var id = await NewSession();
        var preview = Success(await Preview(id, 30), 1);
        var gate = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var requests = new[] { "keep", "balance" }.Select(async strategy =>
        {
            await gate.Task;
            return (strategy, response: await Choose(id, "\"1\"", 30, strategy, "Elección " + strategy));
        }).ToArray();
        gate.SetResult();
        var results = await Task.WhenAll(requests);
        var winner = Assert.Single(results, x => x.response.Status == HttpStatusCode.OK);
        var loser = Assert.Single(results, x => x.response.Status == HttpStatusCode.PreconditionFailed);
        Problem(loser.response, HttpStatusCode.PreconditionFailed);
        var committed = Success(winner.response, 2);
        var plan = Option(preview, winner.strategy);
        Assert.Equal(Schedule(plan), Schedule(committed));
        CheckEvent(Assert.Single(Array(committed, "history")), 2, 30, winner.strategy,
            "Elección " + winner.strategy, Int(plan, "waitMinutes"), Int(plan, "moved"));
        Same(committed, Success(await Get(id), 2));
    }

    [Fact]
    public async Task TurnoInexistenteTieneErrorEstructurado()
    {
        string id = Guid.NewGuid().ToString();
        Problem(await Get(id), HttpStatusCode.NotFound);
        Problem(await Preview(id, 30), HttpStatusCode.NotFound);
        Problem(await Choose(id, "\"1\"", 30, "keep", "Probar turno"), HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task LaSimulacionYLasMetricasSeRecalculanEnElServidor()
    {
        var id = await NewSession();
        var preview = Success(await Preview(id, 30), 1);
        var proposed = new { delay = 30, strategy = "balance", reason = "Reubicar a tiempo",
            loads = System.Array.Empty<object>(), waitMinutes = 500, moved = 500 };
        var result = await api.Send(HttpMethod.Post, $"sessions/{id}/shift/decisions", proposed, "\"1\"");
        if (result.Status == HttpStatusCode.BadRequest)
        {
            Problem(result, HttpStatusCode.BadRequest);
            Assert.Equal(Seed, Schedule(Success(await Get(id), 1)));
            return;
        }
        var final = Success(result, 2);
        Assert.Equal(Schedule(Option(preview, "balance")), Schedule(final));
        CheckEvent(Assert.Single(Array(final, "history")), 2, 30, "balance", "Reubicar a tiempo", 0, 1);
    }
}
