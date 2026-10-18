using System.Reflection;
using System.Security.Cryptography;

internal static class ClosureGuard
{
    private static readonly string[] Names =
    [
        "PresentationFramework", "PresentationCore", "WindowsBase", "RPF.WindowsBase",
        "RPF.Core", "System.Xaml", "ReactiveUI.Primitives", "AngleSharp",
    ];

    internal static void Verify()
    {
        var manifest = Path.Combine(AppContext.BaseDirectory, "CANDIDATE-SHA256SUMS");
        var entries = File.ReadAllLines(manifest)
            .Where(line => !string.IsNullOrWhiteSpace(line))
            .Select(line => line.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries))
            .ToArray();
        if (entries.Length != Names.Length || entries.Any(parts => parts.Length != 2))
            throw new InvalidDataException("Expected exactly eight physical assembly hash entries.");
        var hashes = new Dictionary<string, string>(StringComparer.Ordinal);
        foreach (var parts in entries)
        {
            var file = parts[1].TrimStart('*');
            if (!Names.Any(name => file == name + ".dll") || !hashes.TryAdd(file, parts[0])
                || parts[0].Length != 64 || !parts[0].All(Uri.IsHexDigit))
                throw new InvalidDataException("Unknown, duplicate or malformed candidate hash entry: " + file);
        }
        foreach (var name in Names)
        {
            var file = name + ".dll";
            if (!hashes.TryGetValue(file, out var expected) || expected.Length != 64)
                throw new InvalidDataException("Missing candidate hash: " + file);
            var path = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, file));
            if (!File.Exists(path)) throw new FileNotFoundException("Physical candidate closure incomplete", path);
            var hash = Convert.ToHexStringLower(SHA256.HashData(File.ReadAllBytes(path)));
            if (!hash.Equals(expected, StringComparison.OrdinalIgnoreCase))
                throw new InvalidDataException("Candidate changed after sealing: " + file);
            var diskIdentity = AssemblyName.GetAssemblyName(path);
            if (diskIdentity.Name != name) throw new InvalidDataException("Candidate identity mismatch: " + path);
            if (name is "PresentationFramework" or "PresentationCore" or "WindowsBase" or "System.Xaml")
            {
                var token = Convert.ToHexStringLower(diskIdentity.GetPublicKeyToken()!);
                var expectedToken = name == "System.Xaml" ? "b77a5c561934e089" : "31bf3856ad364e35";
                if (diskIdentity.Version != new Version(10, 0, 0, 0) || token != expectedToken)
                    throw new InvalidDataException("Candidate WPF identity differs from the canonical reference: " + diskIdentity);
            }

            var loaded = System.Reflection.Assembly.Load(diskIdentity);
            if (Path.GetFullPath(loaded.Location) != path || loaded.FullName != diskIdentity.FullName)
                throw new InvalidOperationException("Fallback assembly loaded: " + loaded.Location);
            var loadedHash = Convert.ToHexStringLower(SHA256.HashData(File.ReadAllBytes(loaded.Location)));
            if (loadedHash != hash) throw new InvalidDataException("Loaded candidate hash mismatch: " + name);
            Console.WriteLine(name + " " + hash + " " + loaded.FullName + " " + path);
        }
    }
}
