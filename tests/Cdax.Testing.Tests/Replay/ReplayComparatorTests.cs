using Cdax.Testing.Replay;

namespace Cdax.Testing.Tests.Replay;

public sealed class ReplayComparatorTests
{
    private static ReplayRecord Message(long seq, string speaker, string? text = null, string? id = null) =>
        new(seq, ReplayKind.Message, new Dictionary<string, string> { ["speaker"] = speaker }, id, null, text);

    private static ReplayFixture Fixture(params ReplayRecord[] records) =>
        new(ReplayFixture.CurrentFormat, "t", records);

    [Fact]
    public void IdenticalStructureMatches()
    {
        var expected = Fixture(Message(1, "a"), Message(2, "b"));
        Assert.True(ReplayComparator.Compare(expected, expected).Matches);
    }

    [Fact]
    public void IdsAndTextAreNotCompared()
    {
        var expected = Fixture(Message(1, "a", "first wording", id: "m-1"));
        var actual = Fixture(Message(1, "a", "different wording", id: "m-99"));
        Assert.True(ReplayComparator.Compare(expected, actual).Matches);
    }

    [Fact]
    public void AStructuralKeyChangeIsAKeyMismatch()
    {
        var comparison = ReplayComparator.Compare(Fixture(Message(1, "a")), Fixture(Message(1, "b")));

        Assert.False(comparison.Matches);
        Assert.Equal(ReplayMismatchReason.Key, comparison.Mismatch!.Reason);
        Assert.Equal(0, comparison.Mismatch.Index);
    }

    [Fact]
    public void AKindChangeIsAKindMismatch()
    {
        var trigger = new ReplayRecord(1, ReplayKind.Trigger, new Dictionary<string, string> { ["actor"] = "a" });
        var comparison = ReplayComparator.Compare(Fixture(Message(1, "a")), Fixture(trigger));

        Assert.Equal(ReplayMismatchReason.Kind, comparison.Mismatch!.Reason);
    }

    [Fact]
    public void MissingAndExtraRecordsAreReported()
    {
        var two = Fixture(Message(1, "a"), Message(2, "a"));
        var one = Fixture(Message(1, "a"));

        Assert.Equal(ReplayMismatchReason.MissingRecord, ReplayComparator.Compare(two, one).Mismatch!.Reason);
        Assert.Equal(ReplayMismatchReason.ExtraRecord, ReplayComparator.Compare(one, two).Mismatch!.Reason);
    }
}
