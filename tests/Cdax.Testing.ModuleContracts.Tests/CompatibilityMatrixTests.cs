using Cdax.Testing.ModuleContracts;

namespace Cdax.Testing.ModuleContracts.Tests;

public sealed class CompatibilityMatrixTests
{
    private static readonly ModuleApiVersion _api1 = new(1, 0, 0);

    [Fact]
    public void OutputIsStableRegardlessOfInputOrder()
    {
        var pg = new Dictionary<string, string> { ["postgresql"] = "18.6.0", ["pgvector"] = "0.8.0" };
        var a = new MatrixEntry("Kodo", "1.0.0", "0.2.0+abc1234", _api1, pg, true);
        var b = new MatrixEntry("Backup", "1.0.0", "0.2.0+abc1234", _api1, new Dictionary<string, string>(), false);

        var forward = CompatibilityMatrix.Render([a, b]);
        var reverse = CompatibilityMatrix.Render([b, a]);

        Assert.Equal(forward, reverse);
    }

    [Fact]
    public void RowsAreSortedAndDependenciesAreListedById()
    {
        var entry = new MatrixEntry(
            "Kodo", "1.0.0", "0.2.0", _api1,
            new Dictionary<string, string> { ["pgvector"] = "0.8.0", ["postgresql"] = "18.6.0" },
            true);

        var text = CompatibilityMatrix.Render([entry]);

        Assert.Equal(
            CompatibilityMatrix.HeaderLine + "\n"
            + "| --- | --- | --- | --- | --- | --- |\n"
            + "| Kodo | 1.0.0 | 0.2.0 | 1.0.0 | pgvector=0.8.0; postgresql=18.6.0 | yes |\n",
            text);
    }

    [Fact]
    public void ModuleWithNoDependenciesShowsNone()
    {
        var entry = new MatrixEntry("Backup", "1.0.0", "0.2.0", _api1, new Dictionary<string, string>(), false);

        Assert.Contains("| none | no |", CompatibilityMatrix.Render([entry]), StringComparison.Ordinal);
    }
}
