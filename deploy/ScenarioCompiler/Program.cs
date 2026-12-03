using System.Text.Json;
using MuelleDoce;
using MuelleDoce.Shifts;

if (args.Length != 1)
{
    Console.Error.WriteLine("Uso: ScenarioCompiler <fichero JSON de salida>");
    return 2;
}

int[] delays = [15, 30, 45, 60];
string[] strategies = ["keep", "balance"];
var initial = ShiftPlanner.Initial().Loads;
var states = new SortedDictionary<string, Node>(StringComparer.Ordinal);
var queue = new Queue<Node>();
var transitions = 0;
var initialKey = Remember(initial);

while (queue.TryDequeue(out var state))
{
    foreach (var delay in delays)
    {
        var alternatives = new List<Edge>();
        foreach (var strategy in strategies)
        {
            var exceedsHorizon = state.Loads.Single(load => load.Ref == "REC-042").End + delay > 300;
            try
            {
                var plan = ShiftPlanner.Plan(state.Loads, delay, strategy);
                if (exceedsHorizon)
                    throw new InvalidOperationException("The planner admitted a decision beyond the horizon.");
                VerifyTransition(state.Loads, plan, delay);
                alternatives.Add(new(strategy, Remember(plan.Loads), plan.WaitMinutes, plan.Moved));
                transitions++;
            }
            catch (RuleException exception) when (exception.Status == 409 && exceedsHorizon)
            {
                // This delay is outside the contracted planning horizon.
            }
        }
        if (alternatives.Count == strategies.Length)
            state.Next.Add(delay, alternatives);
        else if (alternatives.Count != 0)
            throw new InvalidOperationException("The planning boundary differs between strategies.");
    }
}

var destination = Path.GetFullPath(args[0]);
Directory.CreateDirectory(Path.GetDirectoryName(destination)!);
var catalog = new { version = 1, initial = initialKey, delays, transitions, states };
await using (var file = File.Create(destination))
    await JsonSerializer.SerializeAsync(file, catalog, new JsonSerializerOptions(JsonSerializerDefaults.Web));
Console.WriteLine($"{states.Count} estados y {transitions} transiciones verificadas con el motor C#.");
return 0;

string Remember(IReadOnlyList<DockLoad> loads)
{
    // Stable across builds; the chronological audit log is stored separately.
    var key = string.Join("/", loads.OrderBy(l => l.Ref, StringComparer.Ordinal)
        .Select(l => FormattableString.Invariant($"{l.Ref}:{l.Dock}:{l.Start}-{l.End}")));
    if (!states.ContainsKey(key))
    {
        var node = new Node(loads, []);
        states.Add(key, node);
        queue.Enqueue(node);
    }
    return key;
}

static void VerifyTransition(IReadOnlyList<DockLoad> before, DockPlan plan, int delay)
{
    var old = before.ToDictionary(l => l.Ref);
    if (!old.Keys.ToHashSet().SetEquals(plan.Loads.Select(l => l.Ref)) || old.Count != plan.Loads.Count)
        throw new InvalidOperationException("Loads were lost or duplicated.");
    int wait = 0, moved = 0;
    var delayedDock = old["REC-042"].Dock;
    foreach (var load in plan.Loads)
    {
        var previous = old[load.Ref];
        var extension = load.Ref == "REC-042" ? delay : 0;
        if (load.Ref != "REC-042" && (previous.Status != "planned" || previous.Dock != delayedDock) && load != previous)
            throw new InvalidOperationException($"A fixed appointment changed for {load.Ref}.");
        if (load.Start < previous.Start || load.End - load.Start != previous.End - previous.Start + extension ||
            load.Kind != previous.Kind || load.Status != previous.Status ||
            load.Dock is not ("A" or "B" or "C") || (load.Kind == "cold") != (load.Dock == "C") ||
            (previous.Status == "unloading" && (load.Dock != previous.Dock || load.Start != previous.Start)))
            throw new InvalidOperationException($"Illegal transition for {load.Ref}.");
        wait += load.Start - previous.Start;
        if (load.Dock != previous.Dock) moved++;
    }
    foreach (var group in plan.Loads.GroupBy(l => l.Dock))
    {
        var ordered = group.OrderBy(l => l.Start).ToArray();
        for (var index = 1; index < ordered.Length; index++)
            if (ordered[index - 1].End > ordered[index].Start)
                throw new InvalidOperationException($"Overlapping loads at {group.Key}.");
    }
    if (wait != plan.WaitMinutes || moved != plan.Moved || (plan.Strategy == "keep" && moved != 0))
        throw new InvalidOperationException("Reported metrics disagree with the schedule.");
}

internal sealed record Node(IReadOnlyList<DockLoad> Loads, SortedDictionary<int, List<Edge>> Next);
internal sealed record Edge(string Strategy, string To, int WaitMinutes, int Moved);
