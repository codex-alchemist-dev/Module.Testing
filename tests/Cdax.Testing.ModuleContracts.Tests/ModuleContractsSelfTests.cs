using Cdax.Testing.ModuleContracts;

namespace Cdax.Testing.ModuleContracts.Tests;

/// <summary>The base contract classes run against a conforming sample module, so they are exercised by this project.</summary>
public sealed class SampleModuleHealthContract : ModuleHealthContractTests
{
    protected override IReadOnlyCollection<string> DeclaredHealthProbes => ["liveness", "readiness", "dependencies", "selfTest"];
}

public sealed class SampleModuleSurfaceContract : ModuleApiSurfaceContractTests
{
    protected override System.Reflection.Assembly ModuleAssembly => typeof(ApiSnapshot).Assembly;

    protected override ModuleApiVersion ApiVersion => new(0, 1, 0);

    protected override string SnapshotPath => System.IO.Path.Combine(ModuleContractPaths.RepositoryRoot(), "tests", "Cdax.Testing.ModuleContracts.Tests", "api", "sample.api.txt");
}
