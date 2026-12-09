namespace Cdax.Testing.ModuleContracts;

/// <summary>Locates committed module contract files from the repository root, so tests work from any build output.</summary>
public static class ModuleContractPaths
{
    /// <summary>The committed API baseline for a project: <c>src/&lt;project&gt;/api/&lt;project&gt;.api.txt</c>.</summary>
    public static string ApiSnapshot(string projectName) =>
        Path.Combine(RepositoryRoot(), "src", projectName, "api", projectName + ".api.txt");

    /// <summary>
    /// Walks up from the test binaries to the first directory holding a solution file (<c>*.sln</c> or <c>*.slnx</c>).
    /// The walk stops at the first git root (a directory holding <c>.git</c>), so a module checked out as a submodule of a
    /// larger solution resolves to its own root, not the parent's.
    /// </summary>
    public static string RepositoryRoot()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null)
        {
            if (Directory.GetFiles(dir.FullName, "*.sln").Length > 0 || Directory.GetFiles(dir.FullName, "*.slnx").Length > 0)
            {
                return dir.FullName;
            }

            if (Directory.Exists(Path.Combine(dir.FullName, ".git")) || File.Exists(Path.Combine(dir.FullName, ".git")))
            {
                break;
            }

            dir = dir.Parent;
        }

        throw new DirectoryNotFoundException($"No solution file at or above the git root for {AppContext.BaseDirectory}.");
    }
}
