using Cdax.Testing.ModuleContracts;

namespace Cdax.Testing.ModuleContracts.Tests;

public sealed class SemVerGateTests
{
    private static ApiSnapshot Snap(string version, params ApiMember[] members) =>
        new(ModuleApiVersion.Parse(version), members);

    private static readonly ApiMember _kept = new("T:A._kept");

    [Fact]
    public void IdenticalSurfaceWithPatchBumpPasses()
    {
        var problems = SemVerGate.Check(Snap("1.0.0", _kept), Snap("1.0.1", _kept));

        Assert.Empty(problems);
    }

    [Fact]
    public void BreakingRemovalWithoutMajorBumpFails()
    {
        var previous = Snap("1.0.0", _kept, new ApiMember("M:A.Gone", Deprecated: true));
        var current = Snap("1.1.0", _kept);

        var problems = SemVerGate.Check(previous, current);

        Assert.Contains(problems, p => p.Contains("needs a major bump", StringComparison.Ordinal));
    }

    [Fact]
    public void BreakingRemovalWithMajorBumpPassesWhenDeprecatedFirst()
    {
        var previous = Snap("1.4.0", _kept, new ApiMember("M:A.Gone", Deprecated: true));
        var current = Snap("2.0.0", _kept);

        Assert.Empty(SemVerGate.Check(previous, current));
    }

    [Fact]
    public void RemovalWithoutPriorDeprecationFailsEvenWithMajorBump()
    {
        var previous = Snap("1.4.0", _kept, new ApiMember("M:A.Gone"));
        var current = Snap("2.0.0", _kept);

        var problems = SemVerGate.Check(previous, current);

        Assert.Contains(problems, p => p.Contains("without a prior deprecation mark", StringComparison.Ordinal));
    }

    [Fact]
    public void AdditionUnderAPatchBumpFails()
    {
        var problems = SemVerGate.Check(Snap("1.0.0", _kept), Snap("1.0.1", _kept, new ApiMember("T:A.New")));

        Assert.Contains(problems, p => p.Contains("at least a minor bump", StringComparison.Ordinal));
    }

    [Fact]
    public void AdditionUnderAMinorBumpPasses()
    {
        var problems = SemVerGate.Check(Snap("1.0.0", _kept), Snap("1.1.0", _kept, new ApiMember("T:A.New")));

        Assert.Empty(problems);
    }

    [Fact]
    public void ChangedSurfaceWithUnchangedVersionFails()
    {
        var problems = SemVerGate.Check(Snap("1.0.0", _kept), Snap("1.0.0", _kept, new ApiMember("T:A.New")));

        Assert.Contains(problems, p => p.Contains("stayed at", StringComparison.Ordinal));
    }

    [Fact]
    public void VersionGoingBackwardsFails()
    {
        var problems = SemVerGate.Check(Snap("1.2.0", _kept), Snap("1.1.0", _kept));

        Assert.Contains(problems, p => p.Contains("went backwards", StringComparison.Ordinal));
    }

    [Fact]
    public void DiffReportsNewlyDeprecatedMembers()
    {
        var diff = ApiDiff.Compare(Snap("1.0.0", _kept), Snap("1.1.0", new ApiMember("T:A._kept", Deprecated: true)));

        Assert.Single(diff.NewlyDeprecated);
        Assert.Empty(diff.Removed);
        Assert.Empty(diff.Added);
    }
}
