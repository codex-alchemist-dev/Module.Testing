using Cdax.Testing.ModuleContracts;

namespace Cdax.Testing.ModuleContracts.Tests;

public sealed class ApiSnapshotTests
{
    [Fact]
    public void RenderSortsMembersAndMarksDeprecated()
    {
        var snapshot = new ApiSnapshot(
            new ModuleApiVersion(1, 2, 0),
            [new ApiMember("T:Z.Last"), new ApiMember("M:A.Old", Deprecated: true), new ApiMember("T:A.First")]);

        Assert.Equal("api-version: 1.2.0\nM:A.Old [deprecated]\nT:A.First\nT:Z.Last\n", snapshot.Render());
    }

    [Fact]
    public void ParseRoundTripsTheRenderedText()
    {
        const string text = "api-version: 2.0.1\nM:A.Old [deprecated]\nT:A.First\n";

        Assert.Equal(text, ApiSnapshot.Parse(text).Render());
    }

    [Fact]
    public void ParseRejectsAMissingHeader()
    {
        Assert.Throws<FormatException>(() => ApiSnapshot.Parse("T:A.First\n"));
    }

    [Fact]
    public void DuplicateMembersAreRejected()
    {
        Assert.Throws<ArgumentException>(() =>
            new ApiSnapshot(new ModuleApiVersion(1, 0, 0), [new ApiMember("T:A"), new ApiMember("T:A")]));
    }

    [Theory]
    [InlineData("1.2")]
    [InlineData("1.2.3-beta")]
    [InlineData("a.b.c")]
    public void VersionParseRejectsNonSemver(string text)
    {
        Assert.Throws<FormatException>(() => ModuleApiVersion.Parse(text));
    }

    [Fact]
    public void VersionsOrderByMajorThenMinorThenPatch()
    {
        Assert.True(ModuleApiVersion.Parse("1.10.0").CompareTo(ModuleApiVersion.Parse("1.9.9")) > 0);
        Assert.True(ModuleApiVersion.Parse("2.0.0").CompareTo(ModuleApiVersion.Parse("1.99.99")) > 0);
    }
}
