using System.Reflection;
using System.Runtime.Loader;
using System.Security.Cryptography;

internal sealed class ClosureGuard
{
    private static readonly string[] Names =
    [
        "PresentationFramework", "PresentationCore", "WindowsBase", "RPF.WindowsBase",
        "RPF.Core", "System.Xaml", "ReactiveUI.Primitives", "AngleSharp",
    ];
    private readonly Dictionary<string, Entry> entries;
    private readonly string manifest;
    internal string ManifestSha256 { get; }
    internal IEnumerable<Entry> Entries => Names.Select(name => entries[name]);

    private ClosureGuard(string manifest, string manifestSha256, Dictionary<string, Entry> entries)
    {
        this.manifest = manifest;
        ManifestSha256 = manifestSha256;
        this.entries = entries;
    }

    internal static ClosureGuard Seal(string candidate)
    {
        var manifest = Path.Combine(candidate, "CANDIDATE-SHA256SUMS");
        var manifestHash = Hash(manifest);
        var lines = File.ReadAllLines(manifest);
        if (lines.Length != Names.Length)
            throw new InvalidDataException("Expected exactly eight manifest lines.");
        var hashes = new Dictionary<string, string>(StringComparer.Ordinal);
        foreach (var line in lines)
        {
            var parts = line.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries);
            if (parts.Length != 2 || parts[0].Length != 64 || !parts[0].All(Uri.IsHexDigit))
                throw new InvalidDataException("Expected one SHA-256 and one bare candidate filename per line.");
            var file = parts[1].StartsWith('*') ? parts[1][1..] : parts[1];
            if (!Names.Any(name => file == name + ".dll") || !hashes.TryAdd(file, parts[0].ToLowerInvariant()))
                throw new InvalidDataException("Unexpected or duplicate manifest entry: " + file);
        }

        var entries = new Dictionary<string, Entry>(StringComparer.OrdinalIgnoreCase);
        foreach (var name in Names)
        {
            var file = name + ".dll";
            if (!hashes.TryGetValue(file, out var expected))
                throw new InvalidDataException("Missing candidate hash: " + file);
            var path = Path.GetFullPath(Path.Combine(candidate, file));
            if (Hash(path) != expected)
                throw new InvalidDataException("Candidate changed after sealing: " + file);
            var identity = AssemblyName.GetAssemblyName(path);
            if (identity.Name != name)
                throw new InvalidDataException("Candidate identity mismatch: " + path);
            if (name is "PresentationFramework" or "PresentationCore" or "WindowsBase" or "System.Xaml")
            {
                var token = Convert.ToHexStringLower(identity.GetPublicKeyToken() ?? []);
                var expectedToken = name == "System.Xaml" ? "b77a5c561934e089" : "31bf3856ad364e35";
                var expectedIdentity = name + ", Version=10.0.0.0, Culture=neutral, PublicKeyToken=" + expectedToken;
                if (identity.Version != new Version(10, 0, 0, 0) || token != expectedToken || !string.IsNullOrEmpty(identity.CultureName) || identity.FullName != expectedIdentity)
                    throw new InvalidDataException("Candidate WPF identity differs from canonical reference: " + identity);
            }
            entries.Add(name, new Entry(name, path, expected, identity.FullName));
        }
        if (Hash(manifest) != manifestHash)
            throw new InvalidDataException("Manifest changed during sealing.");
        return new ClosureGuard(manifest, manifestHash, entries);
    }

    internal Entry Get(string name) => entries[name];
    internal bool TryGet(string? name, out Entry? entry)
    {
        entry = null;
        return name is not null && entries.TryGetValue(name, out entry);
    }

    internal void VerifyDisk(Entry entry)
    {
        if (Hash(entry.Path) != entry.Sha256 || AssemblyName.GetAssemblyName(entry.Path).FullName != entry.Identity)
            throw new InvalidDataException("Pinned candidate changed: " + entry.Path);
    }

    internal void VerifyLoaded(Entry entry, System.Reflection.Assembly loaded, AssemblyLoadContext context)
    {
        VerifyDisk(entry);
        if (AssemblyLoadContext.GetLoadContext(loaded) != context ||
            Path.GetFullPath(loaded.Location) != entry.Path || loaded.FullName != entry.Identity ||
            Hash(loaded.Location) != entry.Sha256)
            throw new InvalidOperationException("Fallback or mismatched candidate loaded: " + entry.Name);
    }

    internal Receipt[] VerifyAll(AssemblyLoadContext context)
    {
        if (Hash(manifest) != ManifestSha256)
            throw new InvalidDataException("Pinned manifest changed.");
        return Entries.Select(entry => {
            var matches = context.Assemblies.Where(a => string.Equals(a.GetName().Name, entry.Name, StringComparison.OrdinalIgnoreCase)).ToArray();
            if (matches.Length != 1)
                throw new InvalidOperationException("Expected exactly one loaded baseline assembly: " + entry.Name);
            VerifyLoaded(entry, matches[0], context);
            return new Receipt(entry.Name, entry.Path, entry.Sha256, entry.Identity, matches[0].ManifestModule.ModuleVersionId);
        }).ToArray();
    }

    private static string Hash(string path) => Convert.ToHexStringLower(SHA256.HashData(File.ReadAllBytes(path)));
    internal sealed record Entry(string Name, string Path, string Sha256, string Identity);
    internal sealed record Receipt(string Name, string Path, string Sha256, string Identity, Guid Mvid);
}
