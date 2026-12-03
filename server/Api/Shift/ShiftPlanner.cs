using System.Text.Json.Serialization;

namespace MuelleDoce.Shifts;

public sealed record DockLoad(string Ref, string Dock, int Start, int End, string Kind, string Status);
public sealed record ShiftDecision(int Revision, DateTimeOffset At, int Delay, string Strategy,
    string Reason, int WaitMinutes, int Moved);
public sealed record ShiftState(int Revision, IReadOnlyList<DockLoad> Loads, IReadOnlyList<ShiftDecision> History);
public sealed record DockPlan(string Strategy, int WaitMinutes, int Moved, IReadOnlyList<DockLoad> Loads);
public sealed record Alternatives(int Revision, int Delay, IReadOnlyList<DockPlan> Plans);
public sealed record PreviewRequest([property: JsonNumberHandling(JsonNumberHandling.Strict)] int Delay);
public sealed record DecisionRequest([property: JsonNumberHandling(JsonNumberHandling.Strict)] int Delay, string? Strategy, string? Reason);

public static class ShiftPlanner
{
    public static ShiftState Initial() => new(1, [
        new("REC-042","A",0,60,"ambient","unloading"),
        new("REC-043","A",60,105,"ambient","planned"),
        new("REC-044","A",105,135,"ambient","planned"),
        new("REC-045","B",0,60,"ambient","unloading"),
        new("REC-046","B",120,165,"ambient","planned"),
        new("REC-047","C",0,60,"cold","unloading"),
        new("REC-048","C",75,120,"cold","planned")
    ], []);

    public static Alternatives Preview(ShiftState current, int delay) =>
        new(current.Revision, delay, [Plan(current.Loads, delay, "keep"), Plan(current.Loads, delay, "balance")]);

    public static DockPlan Plan(IReadOnlyList<DockLoad> loads, int delay, string? strategy)
    {
        if (delay is not (15 or 30 or 45 or 60))
            throw new RuleException(400, "El retraso debe ser de 15, 30, 45 o 60 minutos.");
        if (strategy is not ("keep" or "balance"))
            throw new RuleException(400, "Indica una estrategia keep o balance.");

        var unloading = loads.Single(load => load.Ref == "REC-042");
        var extended = unloading with { End = unloading.End + delay };
        if (extended.End > 300)
            throw new RuleException(409, "La descarga supera el minuto 300 del turno.");

        var assigned = loads.Where(load => load.Ref != unloading.Ref &&
            (load.Dock != unloading.Dock || load.Status != "planned")).ToList();
        assigned.Add(extended);
        var queue = loads.Where(load => load.Dock == unloading.Dock && load.Status == "planned")
            .OrderBy(load => load.Start).ThenBy(load => load.Ref, StringComparer.Ordinal);
        int wait = 0, moved = 0;
        foreach (var load in queue)
        {
            string[] compatible = strategy == "keep" ? [load.Dock] : load.Kind == "cold" ? ["C"] : ["A", "B"];
            var duration = load.End - load.Start;
            var choice = compatible.Select(dock => (Dock: dock, Start: FirstSlot(assigned, dock, load.Start, duration)))
                .OrderBy(slot => slot.Start)
                .ThenBy(slot => slot.Dock != load.Dock)
                .ThenBy(slot => slot.Dock, StringComparer.Ordinal)
                .First();
            assigned.Add(load with { Dock = choice.Dock, Start = choice.Start, End = choice.Start + duration });
            wait += choice.Start - load.Start;
            if (choice.Dock != load.Dock) moved++;
        }
        return new DockPlan(strategy, wait, moved, assigned.OrderBy(load => load.Ref, StringComparer.Ordinal).ToArray());
    }

    private static int FirstSlot(List<DockLoad> assigned, string dock, int start, int duration)
    {
        foreach (var occupied in assigned.Where(load => load.Dock == dock).OrderBy(load => load.Start))
        {
            if (start + duration <= occupied.Start) break;
            start = Math.Max(start, occupied.End);
        }
        return start;
    }

    public static string DecisionReason(string? reason)
    {
        var trimmed = reason?.Trim() ?? "";
        if (trimmed.Length is < 3 or > 160)
            throw new RuleException(400, "Describe la decisión con entre 3 y 160 caracteres.");
        return trimmed;
    }
}
