using Cdax.Testing;

namespace Cdax.Testing.Tests;

public sealed class SeedAndIdTests
{
    [Fact]
    public void SameSeedGivesSameIdsInSameOrder()
    {
        var a = new DeterministicIds(new TestSeed(7));
        var b = new DeterministicIds(new TestSeed(7));

        var left = Enumerable.Range(0, 5).Select(_ => a.NextId("job")).ToList();
        var right = Enumerable.Range(0, 5).Select(_ => b.NextId("job")).ToList();

        Assert.Equal(left, right);
    }

    [Fact]
    public void DifferentSeedsGiveDifferentSequences()
    {
        var a = new DeterministicIds(new TestSeed(1)).NextUInt64();
        var b = new DeterministicIds(new TestSeed(2)).NextUInt64();
        Assert.NotEqual(a, b);
    }

    [Fact]
    public void NextIdHasPrefixUnderscoreAndThirtyTwoHexDigits()
    {
        var id = new DeterministicIds(new TestSeed(3)).NextId("item");
        Assert.Matches("^item_[0-9a-f]{32}$", id);
    }

    [Fact]
    public void NextIntStaysInRange()
    {
        var ids = new DeterministicIds(new TestSeed(99));
        for (var i = 0; i < 1000; i++)
        {
            var value = ids.NextInt(7);
            Assert.InRange(value, 0, 6);
        }
    }

    [Fact]
    public void NextIntRejectsNonPositiveBound()
    {
        var ids = new DeterministicIds(new TestSeed(1));
        Assert.Throws<ArgumentOutOfRangeException>(() => ids.NextInt(0));
    }

    [Fact]
    public void ResolveBlankMeansRandomAndNumbersAreParsedExactly()
    {
        Assert.Equal(new TestSeed(12345), TestSeed.Resolve(" 12345 "));
    }

    [Fact]
    public void BlankSeedResolvesToARandomSeedWithoutThrowing()
    {
        _ = TestSeed.Resolve(null);
        _ = TestSeed.Resolve("   ");
        _ = TestSeed.NewRandom();
    }

    [Fact]
    public void ResolveRejectsTypos()
    {
        Assert.Throws<FormatException>(() => TestSeed.Resolve("12x"));
        Assert.Throws<FormatException>(() => TestSeed.Resolve("-1"));
    }

    [Fact]
    public void EnvironmentVariableNameIsNeutral()
    {
        Assert.Equal("CDAX_TEST_SEED", TestSeed.EnvironmentVariable);
    }

    [Fact]
    public void FailingSeededRunLogsSeedAndRethrowsTheSameException()
    {
        var log = new StringWriter();
        var original = new InvalidOperationException("boom");

        var thrown = Assert.Throws<InvalidOperationException>(() =>
            SeededRun.Execute(new TestSeed(42), _ => throw original, new FakeClock(), log));

        Assert.Same(original, thrown);
        Assert.Equal(42UL, thrown.Data[SeededRun.SeedDataKey]);
        Assert.Contains("Cdax test failed: seed=42", log.ToString(), StringComparison.Ordinal);
        Assert.Contains("CDAX_TEST_SEED=42", log.ToString(), StringComparison.Ordinal);
    }

    [Fact]
    public void SeededRunReturnsTheBodyResultWhenItPasses()
    {
        var result = SeededRun.Execute(new TestSeed(5), s => s.Value * 2);
        Assert.Equal(10UL, result);
    }
}
