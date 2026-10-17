using System.Reflection;
using System.Runtime.Loader;
using System.Security.Cryptography;
using System.Text.Json;

namespace SavedAmbientContextHarness;

public sealed class ActorBindings
{
    private static readonly string[] Critical = ["System.Xaml", "WindowsBase", "PresentationFramework", "PresentationCore"];
    private readonly bool genuine;
    public string Directory { get; }
    public ActorBindings(string directory, string origin)
    {
        Directory = Physical(directory);
        genuine = origin switch { "genuine" => true, "candidate" => false, _ => throw new ArgumentException("ORIGIN must be genuine or candidate.") };
        if (!System.IO.Directory.Exists(Directory)) throw new DirectoryNotFoundException(Directory);
        if (Environment.Version != new Version(10, 0, 13)) throw new InvalidOperationException("Requires actual .NET 10.0.13, got " + Environment.Version);
        foreach (var name in new[] { "System.Xaml", "WindowsBase" })
            if (!File.Exists(Path.Combine(Directory, name + ".dll"))) throw new FileNotFoundException("Required physical actor assembly", name);
    }
    public string? Resolve(AssemblyName requested)
    {
        var path = Path.Combine(Directory, requested.Name + ".dll");
        if (File.Exists(path))
        {
            path = Physical(path);
            if (!StringComparer.Ordinal.Equals(Path.GetDirectoryName(path), Directory)) throw new InvalidDataException("Actor symlink escapes closure: " + path);
            var actual = AssemblyName.GetAssemblyName(path);
            if (!AssemblyName.ReferenceMatchesDefinition(requested, actual)) throw new FileLoadException("Assembly identity mismatch: " + requested + " versus " + actual);
            return path;
        }
        if (Critical.Contains(requested.Name, StringComparer.OrdinalIgnoreCase)) throw new FileNotFoundException("No fallback permitted for actor assembly", path);
        return null;
    }
    public void Record(Assembly assembly)
    {
        if (assembly.IsDynamic) return;
        var path = Physical(assembly.Location);
        if (assembly.GetCustomAttributesData().Any(a => a.AttributeType.FullName == "System.Runtime.CompilerServices.ReferenceAssemblyAttribute")) throw new InvalidDataException("Reference assembly cannot execute: " + path);
        if (Critical.Contains(assembly.GetName().Name, StringComparer.OrdinalIgnoreCase))
        {
            var expected = Physical(Path.Combine(Directory, assembly.GetName().Name + ".dll"));
            if (!StringComparer.Ordinal.Equals(path, expected)) throw new InvalidDataException("Actor binding escaped closure: " + path + " expected " + expected);
        }
        if (genuine && (assembly.GetName().Name!.StartsWith("RPF", StringComparison.OrdinalIgnoreCase) || path.Contains("/RPF", StringComparison.OrdinalIgnoreCase))) throw new InvalidDataException("RPF assembly in genuine run: " + path);
        Console.WriteLine("BIND " + JsonSerializer.Serialize(new { identity = assembly.FullName, path, sha256 = Convert.ToHexString(SHA256.HashData(File.ReadAllBytes(path))), mvid = assembly.ManifestModule.ModuleVersionId, alc = AssemblyLoadContext.GetLoadContext(assembly)?.Name }));
    }
    public void Validate(IEnumerable<Assembly> assemblies)
    {
        var loaded = assemblies.ToArray();
        foreach (var name in new[] { "System.Xaml", "WindowsBase" })
            if (!loaded.Any(a => a.GetName().Name == name)) throw new InvalidDataException("Required actor assembly was not loaded: " + name);
        foreach (var assembly in loaded) Record(assembly);
        if (genuine)
            foreach (var assembly in AppDomain.CurrentDomain.GetAssemblies())
                if (assembly.GetName().Name!.StartsWith("RPF", StringComparison.OrdinalIgnoreCase)) throw new InvalidDataException("RPF loaded in genuine process: " + assembly.FullName);
    }
    private static string Physical(string path)
    {
        path = Path.GetFullPath(path);
        FileSystemInfo info = System.IO.Directory.Exists(path) ? new DirectoryInfo(path) : new FileInfo(path);
        var target = info.ResolveLinkTarget(true);
        if (target is not null) return Physical(target.FullName);
        var parent = Path.GetDirectoryName(path);
        return parent is null ? path : Path.Combine(Physical(parent), Path.GetFileName(path));
    }
}
