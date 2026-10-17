using System.Reflection.Metadata;
using System.Reflection.PortableExecutable;
using System.Security.Cryptography;
using System.Text.Json;

internal static class Guard
{
    internal static void Require(bool condition, string message) { if (!condition) throw new InvalidOperationException(message); }
    internal static string Hash(string path) => Convert.ToHexStringLower(SHA256.HashData(File.ReadAllBytes(path)));
    internal static string? ManagedMvid(string path)
    {
        if (!Path.GetExtension(path).Equals(".dll", StringComparison.OrdinalIgnoreCase)) return null;
        try
        {
            using var pe = new PEReader(File.OpenRead(path));
            if (!pe.HasMetadata) return null;
            var metadata = pe.GetMetadataReader();
            return metadata.GetGuid(metadata.GetModuleDefinition().Mvid).ToString();
        }
        catch (BadImageFormatException) { return null; }
    }
    internal static bool Under(string path, string root) => path == root || path.StartsWith(root + Path.DirectorySeparatorChar, StringComparison.Ordinal);
    internal static Dictionary<string, string> Inventory(IEnumerable<string> roots) => roots.SelectMany(root => Directory.GetFiles(root, "*", SearchOption.AllDirectories)).Select(Path.GetFullPath).Distinct().Order(StringComparer.Ordinal).ToDictionary(path => path, Hash);
    internal static bool Same(Dictionary<string, string> before, Dictionary<string, string> after) => before.Count == after.Count && before.All(row => after.TryGetValue(row.Key, out var hash) && hash == row.Value);
    internal static void Save(string path, object value)
    {
        using var stream = new FileStream(path, FileMode.CreateNew);
        JsonSerializer.Serialize(stream, value, new JsonSerializerOptions { WriteIndented = true });
    }
    internal static void PairSources(string dll, string pdb, string repository, params string[] sources)
    {
        using var pe = new PEReader(File.OpenRead(dll));
        using var provider = MetadataReaderProvider.FromPortablePdbStream(File.OpenRead(pdb));
        var symbols = provider.GetMetadataReader();
        var id = new BlobContentId(symbols.DebugMetadataHeader!.Id);
        var entry = pe.ReadDebugDirectory().Single(e => e.Type == DebugDirectoryEntryType.CodeView);
        var codeView = pe.ReadCodeViewDebugDirectoryData(entry);
        Require(codeView.Age == 1 && codeView.Guid == id.Guid && entry.Stamp == id.Stamp, "Actual DLL/portable-PDB GUID, stamp and age mismatch: " + dll);
        foreach (string source in sources)
        {
            var document = symbols.Documents.Select(symbols.GetDocument).Single(d => symbols.GetString(d.Name).Replace('\\', '/').EndsWith("/" + source, StringComparison.Ordinal));
            Require(symbols.GetGuid(document.HashAlgorithm).ToString() == "8829d00f-11b8-4213-878b-770e8597ac16" && Convert.ToHexStringLower(symbols.GetBlobBytes(document.Hash)) == Hash(Path.Combine(repository, source)), "Current source/PDB SHA256 mismatch: " + source);
        }
    }
}
