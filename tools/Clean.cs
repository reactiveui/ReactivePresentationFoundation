// Clears repository-local managed outputs before a fresh verification run.
var root = Path.GetFullPath(Environment.CurrentDirectory);
if (!File.Exists(Path.Combine(root, "RPF.slnx"))) throw new InvalidOperationException("Run from the RPF repository root.");
foreach (var group in new[] { "src", "tests", "samples" })
{
    foreach (var project in Directory.EnumerateDirectories(Path.Combine(root, group)))
    {
        foreach (var name in new[] { "bin", "obj" })
        {
            var path = Path.GetFullPath(Path.Combine(project, name));
            if (!path.StartsWith(root + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase)) throw new InvalidOperationException("Cleanup target escaped the repository.");
            if (Directory.Exists(path)) Directory.Delete(path, recursive: true);
        }
    }
}

foreach (var group in new[] { "artifacts/smoke-app", "artifacts/smoke-windows", "artifacts/xaml-probe" })
{
    var path = Path.Combine(root, group);
    if (Directory.Exists(path)) Directory.Delete(path, recursive: true);
}

Console.WriteLine("Managed outputs cleared. Native Rust assets and verification reports retained.");
