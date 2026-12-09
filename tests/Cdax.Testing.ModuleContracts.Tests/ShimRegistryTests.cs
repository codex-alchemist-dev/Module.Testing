using Cdax.Testing.ModuleContracts;

namespace Cdax.Testing.ModuleContracts.Tests;

public sealed class ShimRegistryTests
{
    private static readonly ApiSnapshot _v2 = new(
        new ModuleApiVersion(2, 0, 0),
        [new ApiMember("M:A.NewName")]);

    private static ShimRegistry Registry()
    {
        var registry = new ShimRegistry();
        registry.Register(new ShimEntry("M:A.OldName", "M:A.NewName", ProvidedInMajor: 2, RemovedInMajor: 3));
        return registry;
    }

    [Fact]
    public void ShimKeepsTheOldMemberWorkingDuringItsMajorCycle()
    {
        var registry = Registry();

        Assert.Equal("M:A.NewName", registry.Resolve("M:A.OldName", apiMajor: 2));
    }

    [Fact]
    public void ShimStopsResolvingOnceItsRemovalMajorIsReached()
    {
        Assert.Null(Registry().Resolve("M:A.OldName", apiMajor: 3));
    }

    [Fact]
    public void UnknownMemberDoesNotResolve()
    {
        Assert.Null(Registry().Resolve("M:A.Other", apiMajor: 2));
    }

    [Fact]
    public void ValidatePassesWhenReplacementExistsAndShimIsLive()
    {
        Assert.Empty(Registry().Validate(_v2));
    }

    [Fact]
    public void ValidateFailsWhenTheReplacementIsMissing()
    {
        var registry = new ShimRegistry();
        registry.Register(new ShimEntry("M:A.OldName", "M:A.Missing", ProvidedInMajor: 2, RemovedInMajor: 3));

        var problems = registry.Validate(_v2);

        Assert.Contains(problems, p => p.Contains("M:A.Missing", StringComparison.Ordinal));
    }

    [Fact]
    public void ValidateFailsWhenAShimOutlivesItsRemovalMajor()
    {
        var registry = new ShimRegistry();
        registry.Register(new ShimEntry("M:A.OldName", "M:A.NewName", ProvidedInMajor: 1, RemovedInMajor: 2));

        var problems = registry.Validate(_v2);

        Assert.Contains(problems, p => p.Contains("should have been removed", StringComparison.Ordinal));
    }

    [Fact]
    public void RegisterRejectsRemovalNotAfterProvision()
    {
        var registry = new ShimRegistry();

        Assert.Throws<ArgumentException>(() =>
            registry.Register(new ShimEntry("M:A.OldName", "M:A.NewName", ProvidedInMajor: 2, RemovedInMajor: 2)));
    }
}
