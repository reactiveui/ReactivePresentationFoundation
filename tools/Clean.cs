namespace ReactivePresentationFoundation.Tools;

internal sealed class Clean
{
    private static void Main()
    {
        // Clears repository-local managed outputs before a fresh verification run.
        var root = Path.GetFullPath(Environment.CurrentDirectory);
        if (!File.Exists(Path.Combine(root, "RPF.slnx"))) throw new InvalidOperationException("Run from the RPF repository root.");

        foreach (var group in new[] { "src", "tests", "samples" })
        {
            var groupPath = Path.Combine(root, group);
            EnsureSafeDirectory(root, groupPath);
            foreach (var project in Directory.EnumerateDirectories(groupPath))
            {
                EnsureSafeDirectory(root, project);
                foreach (var name in new[] { "bin", "obj" })
                {
                    var path = Path.GetFullPath(Path.Combine(project, name));
                    EnsureSafeDirectory(root, path);
                    if (Directory.Exists(path)) Directory.Delete(path, recursive: true);
                }
            }
        }

        foreach (var group in new[] { "artifacts/smoke-app", "artifacts/smoke-windows", "artifacts/xaml-probe" })
        {
            var path = Path.GetFullPath(Path.Combine(root, group));
            EnsureSafeDirectory(root, path);
            if (Directory.Exists(path)) Directory.Delete(path, recursive: true);
        }

        Console.WriteLine("Managed outputs cleared. Native Rust assets and verification reports retained.");
    }

    private static void EnsureSafeDirectory(string root, string path)
    {
        var fullPath = Path.GetFullPath(path);
        var relativePath = Path.GetRelativePath(root, fullPath);
        if (Path.IsPathRooted(relativePath) || relativePath == ".." || relativePath.StartsWith($"..{Path.DirectorySeparatorChar}", StringComparison.Ordinal))
        {
            throw new InvalidOperationException("Cleanup target escaped the repository.");
        }

        if (Directory.Exists(fullPath) && (File.GetAttributes(fullPath) & FileAttributes.ReparsePoint) != 0)
        {
            throw new InvalidOperationException($"Cleanup target is a symbolic link or junction: {fullPath}");
        }
    }
}
