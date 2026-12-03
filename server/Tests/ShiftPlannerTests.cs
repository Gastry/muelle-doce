using MuelleDoce.Shifts;
using Xunit;

namespace MuelleDoce.Tests;

[Trait("Category", "Domain")]
public sealed class ShiftPlannerTests
{
    [Fact]
    public void ThirtyMinutesExposeTheOperationalTradeoff()
    {
        var current = ShiftPlanner.Initial();
        var alternatives = ShiftPlanner.Preview(current, 30);
        var keep = alternatives.Plans[0];
        var balance = alternatives.Plans[1];
        Assert.Equal(("keep", 60, 0), (keep.Strategy, keep.WaitMinutes, keep.Moved));
        Assert.Equal(("balance", 0, 1), (balance.Strategy, balance.WaitMinutes, balance.Moved));
        var moved = balance.Loads.Single(x => x.Ref == "REC-043");
        Assert.Equal(("B", 60, 105), (moved.Dock, moved.Start, moved.End));
        Assert.Equal(current.Loads.Single(x => x.Ref == "REC-044"), balance.Loads.Single(x => x.Ref == "REC-044"));
    }

    [Theory]
    [InlineData(15)]
    [InlineData(30)]
    [InlineData(45)]
    [InlineData(60)]
    public void EveryPlanPreservesColdChainDurationsAndOccupiedIntervals(int delay)
    {
        var current = ShiftPlanner.Initial();
        foreach (var plan in ShiftPlanner.Preview(current, delay).Plans)
        {
            Assert.Equal(current.Loads.Select(x => x.Ref), plan.Loads.Select(x => x.Ref));
            Assert.Equal(current.Loads.Where(x => x.Dock != "A"), plan.Loads.Where(x => x.Ref is "REC-045" or "REC-046" or "REC-047" or "REC-048"));
            foreach (var (original, revised) in current.Loads.Zip(plan.Loads))
            {
                Assert.True(revised.Start >= original.Start);
                var extension = original.Ref == "REC-042" ? delay : 0;
                Assert.Equal(original.End - original.Start + extension, revised.End - revised.Start);
            }
            foreach (var group in plan.Loads.GroupBy(x => x.Dock))
            {
                var ordered = group.OrderBy(x => x.Start).ToArray();
                Assert.All(ordered.Zip(ordered.Skip(1)), pair => Assert.True(pair.First.End <= pair.Second.Start));
            }
        }
        Assert.Equal(60, current.Loads[0].End);
    }

    [Fact]
    public void EqualStartPrefersPreviousDockAndTouchingIntervalsFit()
    {
        var current = ShiftPlanner.Initial();
        var loads = current.Loads.Select(x => x.Ref == "REC-043" ? x with { Start = 90, End = 105 } : x).ToArray();
        var chosen = ShiftPlanner.Plan(loads, 30, "balance");
        Assert.Equal(loads[1], chosen.Loads[1]);
        Assert.Equal(0, chosen.WaitMinutes);
    }

    [Fact]
    public void SecondDelayUsesTheConfirmedStateAsItsBaseline()
    {
        var first = ShiftPlanner.Plan(ShiftPlanner.Initial().Loads, 30, "balance");
        var next = ShiftPlanner.Plan(first.Loads, 30, "keep");
        Assert.Equal(120, next.Loads[0].End);
        Assert.Equal(first.Loads[1], next.Loads[1]);
        Assert.Equal(120, next.Loads[2].Start);
        Assert.Equal(15, next.WaitMinutes);
    }

    [Fact]
    public void CumulativeLimitAllowsMinute300AndRejectsAnAdditionalDelay()
    {
        var loads = ShiftPlanner.Initial().Loads;
        for (var i = 0; i < 4; i++) loads = ShiftPlanner.Plan(loads, 60, "keep").Loads;
        Assert.Equal(300, loads[0].End);
        Assert.Equal(409, Assert.Throws<RuleException>(() => ShiftPlanner.Plan(loads, 15, "balance")).Status);
    }

    [Theory]
    [InlineData(-15, "keep")]
    [InlineData(0, "balance")]
    [InlineData(20, "keep")]
    [InlineData(30, "alternate")]
    [InlineData(30, null)]
    public void OnlySupportedScenariosAreAccepted(int delay, string? strategy) =>
        Assert.Equal(400, Assert.Throws<RuleException>(() => ShiftPlanner.Plan(ShiftPlanner.Initial().Loads, delay, strategy)).Status);

    [Theory]
    [InlineData(2, false)]
    [InlineData(3, true)]
    [InlineData(160, true)]
    [InlineData(161, false)]
    public void ReasonIsValidatedAfterTrimming(int length, bool valid)
    {
        var value = new string('a', length);
        if (valid) Assert.Equal(value, ShiftPlanner.DecisionReason(" " + value + " "));
        else Assert.Equal(400, Assert.Throws<RuleException>(() => ShiftPlanner.DecisionReason(" " + value + " ")).Status);
    }
}
