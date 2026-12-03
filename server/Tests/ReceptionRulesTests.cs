using MuelleDoce;
using Xunit;

namespace MuelleDoce.Tests;

[Trait("Category", "Domain")]
public sealed class ReceptionRulesTests
{
    private static readonly DateTimeOffset Stamp = new(2026, 1, 1, 10, 0, 0, TimeSpan.Zero);
    private static Session Example(string condition = "pending", bool closed = false, string note = "") =>
        new(Guid.NewGuid(), "REC-042", closed, "",
            [new("MD-011", condition, note, condition == "pending" ? null : Stamp)], []);

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("MD-099")]
    [InlineData("md-011")]
    public void UnknownLabelIsRejected(string? code) =>
        Assert.Equal(400, Assert.Throws<RuleException>(() =>
            ReceptionRules.Scan(Example(), new(code, "ok"), Stamp)).Status);

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("pending")]
    [InlineData("OK")]
    public void OnlyReceptionConditionsCanBeReported(string? condition) =>
        Assert.Equal(400, Assert.Throws<RuleException>(() =>
            ReceptionRules.Scan(Example(), new("MD-011", condition), Stamp)).Status);

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData(" \t ")]
    public void DamageNeedsAnExplanation(string? note) =>
        Assert.Equal(400, Assert.Throws<RuleException>(() =>
            ReceptionRules.Scan(Example(), new("MD-011", "damaged", note), Stamp)).Status);

    [Theory]
    [InlineData("ok", null, "")]
    [InlineData("ok", "  ", "")]
    [InlineData("damaged", "  Embalaje roto  ", "Embalaje roto")]
    public void ScanStoresCanonicalNoteAndTimestamp(string condition, string? note, string stored)
    {
        var result = ReceptionRules.Scan(Example(), new("MD-011", condition, note), Stamp);
        Assert.Equal(new Parcel("MD-011", condition, stored, Stamp), result);
    }

    [Fact]
    public void Exactly160CharactersAreAcceptedAfterTrimming()
    {
        var note = new string('ñ', 160);
        Assert.Equal(note, ReceptionRules.Scan(Example(), new("MD-011","damaged"," " + note + " "), Stamp)!.Note);
    }

    [Theory]
    [InlineData("ok")]
    [InlineData("damaged")]
    public void LongScanNotesFailEvenForUndamagedParcels(string condition) =>
        Assert.Equal(400, Assert.Throws<RuleException>(() =>
            ReceptionRules.Scan(Example(), new("MD-011", condition, new string('x', 161)), Stamp)).Status);

    [Theory]
    [InlineData(false, "ok", "")]
    [InlineData(true, "ok", "")]
    [InlineData(true, "damaged", "Esquina rota")]
    public void IdenticalDataDoesNotCreateAnotherMovement(bool closed, string condition, string note) =>
        Assert.Null(ReceptionRules.Scan(Example(condition, closed, note), new("MD-011", condition, note), Stamp.AddMinutes(1)));

    [Theory]
    [InlineData("ok", "", "damaged", "Roto")]
    [InlineData("damaged", "Roto", "damaged", "Otro")]
    [InlineData("damaged", "Roto", "ok", "")]
    public void ConflictingRetryCannotReplaceOriginalData(string before, string note, string after, string other) =>
        Assert.Equal(409, Assert.Throws<RuleException>(() =>
            ReceptionRules.Scan(Example(before, note: note), new("MD-011", after, other), Stamp)).Status);

    [Fact]
    public void ClosedReceptionRefusesFirstScan() =>
        Assert.Equal(409, Assert.Throws<RuleException>(() =>
            ReceptionRules.Scan(Example(closed: true), new("MD-011", "ok"), Stamp)).Status);

    [Theory]
    [InlineData(null)]
    [InlineData("   ")]
    public void IncompleteReceptionRequiresACloseReason(string? note) =>
        Assert.Equal(409, Assert.Throws<RuleException>(() => ReceptionRules.Close(Example(), new(note))).Status);

    [Fact]
    public void CompleteReceptionCanCloseWithoutReason() =>
        Assert.Equal("", ReceptionRules.Close(Example("ok"), new()));

    [Fact]
    public void ShortDeliveryCanCloseWithTrimmedReason() =>
        Assert.Equal("Falta un bulto", ReceptionRules.Close(Example(), new(" Falta un bulto ")));

    [Fact]
    public void CloseNoteHasTheSameMaximum() =>
        Assert.Equal(400, Assert.Throws<RuleException>(() =>
            ReceptionRules.Close(Example(), new(new string('x', 161)))).Status);

    [Fact]
    public void RepeatedClosePreservesOriginalDecision() =>
        Assert.Null(ReceptionRules.Close(Example(closed: true), new("Otro motivo")));
}
