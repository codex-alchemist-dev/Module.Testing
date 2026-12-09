using System.Reflection;
using Cdax.Testing.ModuleContracts;

namespace Cdax.Testing.ModuleContracts.Tests;

public sealed class ApiSurfaceReaderTests
{
    [Fact]
    public void ReadsPublicTypesAndMembersOfTheKitItself()
    {
        var snapshot = ApiSurfaceReader.Read(typeof(ApiSnapshot).Assembly, new ModuleApiVersion(0, 1, 0));

        Assert.Contains(snapshot.Members, m => m.Signature == "T:Cdax.Testing.ModuleContracts.ApiSnapshot");
        Assert.Contains(snapshot.Members, m => m.Signature.StartsWith("M:Cdax.Testing.ModuleContracts.SemVerGate.Check(", StringComparison.Ordinal));
    }

    [Fact]
    public void ReadingTwiceGivesIdenticalText()
    {
        var assembly = typeof(ApiSnapshot).Assembly;
        var version = new ModuleApiVersion(0, 1, 0);

        Assert.Equal(ApiSurfaceReader.Read(assembly, version).Render(), ApiSurfaceReader.Read(assembly, version).Render());
    }

    [Fact]
    public void CompilerGeneratedMembersAreExcluded()
    {
        var snapshot = ApiSurfaceReader.Read(typeof(ApiSnapshot).Assembly, new ModuleApiVersion(0, 1, 0));

        Assert.DoesNotContain(snapshot.Members, m => m.Signature.Contains('<', StringComparison.Ordinal));
    }
}
