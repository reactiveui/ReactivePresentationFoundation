using System.Reflection;
using System.Text.Json;
using System.Windows;
using System.Windows.Controls;
using BooleanVisibility.Genuine;

namespace BooleanVisibility.Contracts;

public sealed class RuntimeGuard
{
    [Test]
    public void LoadedProductAndUnchangedCallerHaveExpectedPathsAndMvids()
    {
        var manifestPath = Environment.GetEnvironmentVariable("BOOLEAN_VISIBILITY_MANIFEST") ?? throw new InvalidOperationException("Independent prelaunch manifest required.");
        using var manifest = JsonDocument.Parse(File.ReadAllText(manifestPath));
        var rows = manifest.RootElement.GetProperty("rows").EnumerateArray().ToArray();
        var filenames = rows.Select(r => Path.GetFileName(r.GetProperty("runtime").GetString())).ToHashSet(StringComparer.Ordinal);
        var assemblies = new[] { typeof(BooleanToVisibilityConverter).Assembly, typeof(Calls).Assembly, typeof(Visibility).Assembly, typeof(DependencyObject).Assembly }
            .Concat(AppDomain.CurrentDomain.GetAssemblies().Where(a => !a.IsDynamic && filenames.Contains(Path.GetFileName(a.Location)))).Distinct();
        foreach (var assembly in assemblies)
        {
            var row = rows.Single(r => Path.GetFileName(r.GetProperty("runtime").GetString()) == Path.GetFileName(assembly.Location));
            if (Path.GetFullPath(row.GetProperty("runtime").GetString()!) != Path.GetFullPath(assembly.Location)) throw new InvalidOperationException("Loaded path differs from guarded runtime copy.");
            if (row.GetProperty("mvid").GetString() != assembly.ManifestModule.ModuleVersionId.ToString()) throw new InvalidOperationException("Loaded MVID differs from actor.");
        }
        // The collector is allowed to instrument runtime DLL/PDB bytes. Exact hashes
        // are checked before launch and after restoration by the independent actor.
    }
}
