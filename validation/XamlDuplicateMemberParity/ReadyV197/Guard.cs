using System.Reflection.Metadata;
using System.Reflection.PortableExecutable;
using System.Security.Cryptography;
using System.Text.Json;

internal static class Guard
{
    internal const string Caller = "XamlDuplicateMemberParity.CanonicalV196";
    internal const string CallerHash = "702572e2560fa8865dd3e08892955221af6c4d30853974a5634a4db15ef76a94";
    internal const string CallerPdbHash = "74d1cf0f03c310541ea439c7da4152cffb17ac891a7c92491f485c77d1d43f7f";
    internal const string ExpectedHash = "058687be657b2db5b4561941c549ef1fc77e7d855c497ae15eb328e91e73f3ec";
    internal const string IdentityHash = "75947b9a7c5e3ddd994b58b7ce5a6800bd5a5f62622168a0ddacf846d5f2e576";
    internal static void Require(bool condition, string message) { if (!condition) throw new InvalidOperationException(message); }
    internal static string Hash(string path) => Convert.ToHexStringLower(SHA256.HashData(File.ReadAllBytes(path)));
    internal static string Mvid(string path) => ManagedMvid(path) ?? throw new InvalidOperationException("Managed metadata required: " + path);
    internal static string? ManagedMvid(string path)
    {
        using var pe = new PEReader(File.OpenRead(path));
        if (!pe.HasMetadata) return null;
        var reader = pe.GetMetadataReader();
        return reader.GetGuid(reader.GetModuleDefinition().Mvid).ToString();
    }
    internal static bool Under(string path, string root) => path == root || path.StartsWith(root + Path.DirectorySeparatorChar, StringComparison.Ordinal);
    internal static Dictionary<string, string> Inventory(IEnumerable<string> roots) => roots.SelectMany(r => Directory.GetFiles(r, "*", SearchOption.AllDirectories)).Select(Path.GetFullPath).Distinct(StringComparer.Ordinal).Order(StringComparer.Ordinal).ToDictionary(p => p, Hash, StringComparer.Ordinal);
    internal static bool Same(Dictionary<string, string> before, Dictionary<string, string> after) => before.Count == after.Count && before.All(p => after.TryGetValue(p.Key, out var hash) && hash == p.Value);
    internal static void Save(string path, object value)
    {
        using var file = new FileStream(path, FileMode.CreateNew);
        JsonSerializer.Serialize(file, value, new JsonSerializerOptions { WriteIndented = true });
    }
    internal static Dictionary<string, string> Sources(string harness, string product)
    {
        string baseline = Path.GetDirectoryName(harness)!;
        string identity = Path.Combine(baseline, "records/frozen-caller-identity.json");
        Require(Hash(identity) == IdentityHash, "Original frozen identity bytes changed.");
        using var document = JsonDocument.Parse(File.ReadAllText(identity));
        var originals = document.RootElement.GetProperty("Files").EnumerateArray().Select(f => (path: f.GetProperty("Path").GetString()!, sha: f.GetProperty("Sha256").GetString()!)).ToArray();
        foreach (var original in originals) Require(Hash(original.path) == original.sha, "Original frozen source/build bytes changed: " + original.path);
        var sources = Directory.GetFiles(harness, "*", SearchOption.AllDirectories).Where(p => !Path.GetRelativePath(harness, p).Split(Path.DirectorySeparatorChar).Any(s => s is "bin" or "obj"));
        string[] actual = [Path.Combine(product, "src/RPF.System.Xaml/XamlDuplicateMemberException.cs"), Path.Combine(product, "src/RPF.System.Xaml/RPF.System.Xaml.csproj")];
        string[] inputs = [identity, Path.Combine(baseline, "records/genuine.json"), Path.Combine(baseline, "Directory.Build.props"), Path.Combine(baseline, "Directory.Build.targets"), Path.Combine(baseline, "HANDOFF.md")];
        var buildInputs = new[] { "Directory.Build.props", "Directory.Build.targets", "Directory.Packages.props", "global.json" }.Select(p => Path.Combine(product, p)).Where(File.Exists);
        Require(Hash(Path.Combine(baseline, "records/genuine.json")) == ExpectedHash, "Original 45-case expected bytes changed.");
        return sources.Concat(originals.Select(o => o.path)).Concat(actual).Concat(inputs).Concat(buildInputs).Select(Path.GetFullPath).Distinct(StringComparer.Ordinal).Order(StringComparer.Ordinal).ToDictionary(p => p, Hash, StringComparer.Ordinal);
    }
    internal static void Frozen(string fixtures)
    {
        string dll = Path.Combine(fixtures, Caller + ".dll"), pdb = Path.Combine(fixtures, Caller + ".pdb");
        Require(Hash(dll) == CallerHash && Hash(pdb) == CallerPdbHash && Mvid(dll) == "a3cb0d99-ba4c-4f65-b607-2f5be982f2cf", "Unchanged frozen caller DLL/PDB/MVID required.");
    }
}
internal sealed record Binding(string source, string runtime, string sha256, string? mvid);
