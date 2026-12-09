using Xunit;

namespace Cdax.Testing.ModuleContracts;

/// <summary>The four health probes every module must declare (doc 42 section 11, doc 46 D10).</summary>
public static class ModuleHealthProbes
{
    /// <summary>The probe names a module's health declaration must contain.</summary>
    public static readonly IReadOnlyList<string> Required = ["liveness", "readiness", "dependencies", "selfTest"];

    /// <summary>The required probes missing from <paramref name="declared"/>, in <see cref="Required"/> order.</summary>
    public static IReadOnlyList<string> Missing(IEnumerable<string>? declared)
    {
        var have = declared is null ? new HashSet<string>(StringComparer.Ordinal) : new HashSet<string>(declared, StringComparer.Ordinal);
        return Required.Where(p => !have.Contains(p)).ToList();
    }
}

/// <summary>
/// Base contract test every module inherits (doc 49 section 8). The module names the probes its health declaration lists.
/// Each test is a fact, so a module that breaks the contract fails its own build.
/// </summary>
public abstract class ModuleHealthContractTests
{
    /// <summary>The probe names the module's health declaration lists.</summary>
    protected abstract IReadOnlyCollection<string>? DeclaredHealthProbes { get; }

    [Fact]
    public void DeclaresAllFourHealthProbes()
    {
        var missing = ModuleHealthProbes.Missing(DeclaredHealthProbes);

        Assert.True(missing.Count == 0, "Missing health probes: " + string.Join(", ", missing));
    }
}

/// <summary>
/// Base API-surface contract. The module names its assembly, its API version and its committed snapshot. The committed
/// file is the baseline. The tests check the snapshot text round-trips, that the live surface matches the baseline,
/// that the SemVer gate passes against it, and that shims point at live members. Set <c>BAZAAR_UPDATE_API=1</c> (or
/// <c>CDAX_UPDATE_API=1</c>) to rewrite the snapshot after a deliberate, version-bumped change.
/// </summary>
public abstract class ModuleApiSurfaceContractTests
{
    /// <summary>The module's compiled assembly, whose public surface is under contract.</summary>
    protected abstract System.Reflection.Assembly ModuleAssembly { get; }

    /// <summary>The module API version this build targets.</summary>
    protected abstract ModuleApiVersion ApiVersion { get; }

    /// <summary>Path of the committed snapshot file, by convention <c>api/&lt;ProjectName&gt;.api.txt</c> beside the csproj.</summary>
    protected abstract string SnapshotPath { get; }

    /// <summary>Shims registered by the module for members it removed.</summary>
    protected virtual ShimRegistry Shims => new();

    /// <summary>The surface as it is in this build.</summary>
    protected ApiSnapshot Current => ApiSurfaceReader.Read(ModuleAssembly, ApiVersion);

    [Fact]
    public void SurfaceSnapshotRoundTripsThroughItsTextForm()
    {
        var parsed = ApiSnapshot.Parse(Current.Render());

        Assert.Equal(Current.Render(), parsed.Render());
    }

    [Fact]
    public void CommittedSnapshotMatchesTheLiveSurface()
    {
        if (Environment.GetEnvironmentVariable("BAZAAR_UPDATE_API") == "1" || Environment.GetEnvironmentVariable("CDAX_UPDATE_API") == "1")
        {
            Directory.CreateDirectory(Path.GetDirectoryName(SnapshotPath)!);
            File.WriteAllText(SnapshotPath, Current.Render());
            return;
        }

        Assert.True(File.Exists(SnapshotPath), $"Missing snapshot {SnapshotPath}. Run with CDAX_UPDATE_API=1 to create it.");
        Assert.Equal(File.ReadAllText(SnapshotPath), Current.Render());
    }

    [Fact]
    public void VersionBumpMatchesSurfaceChange()
    {
        if (!File.Exists(SnapshotPath))
        {
            return;
        }

        var problems = SemVerGate.Check(ApiSnapshot.Parse(File.ReadAllText(SnapshotPath)), Current);

        Assert.True(problems.Count == 0, string.Join(Environment.NewLine, problems));
    }

    [Fact]
    public void ShimsResolveToMembersThatExist()
    {
        var problems = Shims.Validate(Current);

        Assert.True(problems.Count == 0, string.Join(Environment.NewLine, problems));
    }
}
