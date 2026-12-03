using System.Net;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using Microsoft.AspNetCore.SignalR.Client;
using MuelleDoce.Shifts;
using Xunit;

namespace MuelleDoce.Tests;

[Trait("Category", "SqlServer")]
public sealed class ShiftHttpTests(SqlApiFixture api) : IClassFixture<SqlApiFixture>
{
    private static string Shift(Guid id) => $"/api/sessions/{id}/shift";
    private Task<HttpResponseMessage> Decide(Guid id, string? etag, object body)
    {
        var request = new HttpRequestMessage(HttpMethod.Post, Shift(id) + "/decisions") { Content = JsonContent.Create(body) };
        if (etag is not null) request.Headers.TryAddWithoutValidation("If-Match", etag);
        return Send(request);
    }

    private async Task<HttpResponseMessage> Send(HttpRequestMessage request)
    {
        using (request) return await api.Http.SendAsync(request);
    }

    private static async Task AssertProblem(HttpResponseMessage response, int status)
    {
        Assert.Equal(status, (int)response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
        using var problem = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        var root = problem.RootElement;
        Assert.Equal(status, root.GetProperty("status").GetInt32());
        foreach (var prop in new[] { "title", "detail", "traceId" })
            Assert.False(string.IsNullOrWhiteSpace(root.GetProperty(prop).GetString()));
    }

    [Fact]
    public async Task InitialPlanExistsForAnOrdinaryV1SessionAndPreviewDoesNotPersist()
    {
        var id = (await api.New()).Id;
        using var before = await api.Http.GetAsync(Shift(id));
        Assert.Equal("\"1\"", before.Headers.ETag?.ToString());
        var current = await before.Content.ReadFromJsonAsync<ShiftState>();
        Assert.Equal(ShiftPlanner.Initial().Loads, current!.Loads);
        Assert.Empty(current.History);
        using var preview = await api.Http.PostAsJsonAsync(Shift(id) + "/preview", new { delay = 30 });
        preview.EnsureSuccessStatusCode();
        Assert.Equal(before.Headers.ETag, preview.Headers.ETag);
        var forecast = await preview.Content.ReadFromJsonAsync<Alternatives>();
        Assert.Equal(1, forecast!.Revision);
        Assert.Equal(30, forecast.Delay);
        Assert.Equal(60, forecast.Plans[0].WaitMinutes);
        Assert.Equal(0, forecast.Plans[1].WaitMinutes);
        Assert.Equal(await before.Content.ReadAsStringAsync(), await api.Http.GetStringAsync(Shift(id)));
    }

    [Fact]
    public async Task DecisionRecomputesPersistsAndIsolatesSessions()
    {
        var id = (await api.New()).Id;
        var other = (await api.New()).Id;
        var original = await api.Http.GetStringAsync($"/api/sessions/{id}");
        using var decision = await Decide(id, "\"1\"", new
        {
            delay = 30, strategy = "balance", reason = "  Liberar pasillo  ",
            loads = new[] { new { @ref = "REC-042", dock = "C" } }, moved = 999
        });
        decision.EnsureSuccessStatusCode();
        Assert.Equal("\"2\"", decision.Headers.ETag?.ToString());
        var state = await decision.Content.ReadFromJsonAsync<ShiftState>();
        var entry = Assert.Single(state!.History);
        Assert.Equal((2, 30, "balance", "Liberar pasillo", 0, 1),
            (entry.Revision, entry.Delay, entry.Strategy, entry.Reason, entry.WaitMinutes, entry.Moved));
        Assert.Equal(TimeSpan.Zero, entry.At.Offset);
        Assert.Equal(("A", 90), (state.Loads[0].Dock, state.Loads[0].End));
        Assert.Equal(await decision.Content.ReadAsStringAsync(), await api.Http.GetStringAsync(Shift(id)));
        Assert.Equal(original, await api.Http.GetStringAsync($"/api/sessions/{id}"));
        Assert.Equal(1, (await api.Http.GetFromJsonAsync<ShiftState>(Shift(other)))!.Revision);
    }

    [Theory]
    [InlineData(null, 428)]
    [InlineData("*", 412)]
    [InlineData("W/\"1\"", 412)]
    [InlineData("\"00\"", 412)]
    [InlineData("1", 412)]
    [InlineData("\"0\"", 412)]
    [InlineData("\"1\", \"2\"", 412)]
    public async Task OnlyTheIssuedStrongEtagCanWrite(string? etag, int status)
    {
        var id = (await api.New()).Id;
        using var result = await Decide(id, etag, new { delay = 15, strategy = "keep", reason = "Cambio de turno" });
        await AssertProblem(result, status);
        Assert.Empty((await api.Http.GetFromJsonAsync<ShiftState>(Shift(id)))!.History);
    }

    [Fact]
    public async Task ConcurrentDecisionsGiveOneWinnerAndOnePreconditionFailure()
    {
        var id = (await api.New()).Id;
        var gate = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        async Task<HttpResponseMessage> Commit(string strategy)
        {
            await gate.Task;
            return await Decide(id, "\"1\"", new { delay = 30, strategy, reason = "Misma revisión base" });
        }
        var first = Commit("keep");
        var second = Commit("balance");
        gate.SetResult();
        var responses = await Task.WhenAll(first, second);
        using var winner = Assert.Single(responses, r => r.StatusCode == HttpStatusCode.OK);
        using var rejected = Assert.Single(responses, r => r.StatusCode == HttpStatusCode.PreconditionFailed);
        await AssertProblem(rejected, 412);
        var final = await api.Http.GetFromJsonAsync<ShiftState>(Shift(id));
        Assert.Equal(2, final!.Revision);
        Assert.Single(final.History);
        Assert.Equal(await winner.Content.ReadAsStringAsync(), await api.Http.GetStringAsync(Shift(id)));
    }

    [Fact]
    public async Task MultipleDecisionsReachLimitWithoutPartialWrites()
    {
        var id = (await api.New()).Id;
        for (var revision = 1; revision <= 4; revision++)
        {
            using var accepted = await Decide(id, $"\"{revision}\"", new { delay = 60, strategy = "keep", reason = "Retraso adicional" });
            accepted.EnsureSuccessStatusCode();
        }
        var before = await api.Http.GetStringAsync(Shift(id));
        var state = await api.Http.GetFromJsonAsync<ShiftState>(Shift(id));
        Assert.Equal(300, state!.Loads[0].End);
        Assert.Equal(new[]{5,4,3,2}, state.History.Select(x => x.Revision));
        using var preview = await api.Http.PostAsJsonAsync(Shift(id) + "/preview", new { delay = 15 });
        await AssertProblem(preview, 409);
        using var blocked = await Decide(id, "\"5\"", new { delay = 15, strategy = "balance", reason = "Fuera del turno" });
        await AssertProblem(blocked, 409);
        Assert.Equal(before, await api.Http.GetStringAsync(Shift(id)));
    }

    [Theory]
    [InlineData("{")]
    [InlineData("{\"delay\":\"30\"}")]
    [InlineData("{\"delay\":20}")]
    [InlineData("{}")]
    public async Task InvalidPreviewBodyReturnsProblemDetails(string json)
    {
        var id = (await api.New()).Id;
        using var response = await api.Http.PostAsync(Shift(id) + "/preview", new StringContent(json, Encoding.UTF8, "application/json"));
        await AssertProblem(response, 400);
    }

    [Theory]
    [InlineData("keep", " x ")]
    [InlineData("unknown", "Cambiar la carga")]
    public async Task InvalidDecisionDoesNotConsumeTheEtag(string strategy, string reason)
    {
        var id = (await api.New()).Id;
        using var response = await Decide(id, "\"1\"", new { delay = 30, strategy, reason });
        await AssertProblem(response, 400);
        using var current = await api.Http.GetAsync(Shift(id));
        Assert.Equal("\"1\"", current.Headers.ETag?.ToString());
    }

    [Fact]
    public async Task MissingSessionUsesProblemDetailsForAllOperations()
    {
        var id = Guid.NewGuid();
        using var get = await api.Http.GetAsync(Shift(id));
        using var preview = await api.Http.PostAsJsonAsync(Shift(id) + "/preview", new { delay = 30 });
        using var write = await Decide(id, "\"1\"", new { delay = 30, strategy = "keep", reason = "Falta la sesión" });
        await AssertProblem(get, 404);
        await AssertProblem(preview, 404);
        await AssertProblem(write, 404);
    }

    [Fact]
    public async Task ConfirmedDecisionNotifiesTheGroupAfterItBecomesReadable()
    {
        var id = (await api.New()).Id;
        await using var hub = new HubConnectionBuilder().WithUrl(new Uri(api.Http.BaseAddress!, "/hubs/recepciones")).Build();
        var notice = new TaskCompletionSource<int>(TaskCreationOptions.RunContinuationsAsynchronously);
        using var listen = hub.On("changed", async () =>
        {
            var state = await api.Http.GetFromJsonAsync<ShiftState>(Shift(id));
            notice.TrySetResult(state!.Revision);
        });
        await hub.StartAsync();
        await hub.InvokeAsync("Join", id);
        using var result = await Decide(id, "\"1\"", new { delay = 15, strategy = "balance", reason = "Recepción preferente" });
        result.EnsureSuccessStatusCode();
        Assert.Equal(2, await notice.Task.WaitAsync(TimeSpan.FromSeconds(8)));
    }

    [Fact]
    public async Task OpenApiDescribesEtagPreconditionsAndProblems()
    {
        using var json = JsonDocument.Parse(await api.Http.GetStringAsync("/openapi/v1.json"));
        var post = json.RootElement.GetProperty("paths").GetProperty("/api/sessions/{id}/shift/decisions").GetProperty("post");
        var header = post.GetProperty("parameters").EnumerateArray().Single(x => x.GetProperty("name").GetString() == "If-Match");
        Assert.True(header.GetProperty("required").GetBoolean());
        var responses = post.GetProperty("responses");
        Assert.True(responses.GetProperty("200").GetProperty("headers").TryGetProperty("ETag", out _));
        Assert.True(responses.GetProperty("412").GetProperty("content").TryGetProperty("application/problem+json", out _));
        Assert.True(responses.TryGetProperty("428", out _));
    }
}
