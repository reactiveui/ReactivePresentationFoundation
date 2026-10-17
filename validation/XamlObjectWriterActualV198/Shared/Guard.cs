using System.Reflection.Metadata;
using System.Reflection.PortableExecutable;
using System.Security.Cryptography;
using System.Text.Json;

internal static class Guard
{
    internal static void Require(bool condition, string message) { if (!condition) throw new InvalidOperationException(message); }
    internal static string Hash(string path) => Convert.ToHexStringLower(SHA256.HashData(File.ReadAllBytes(path)));
    internal static string Mvid(string path)
    {
        using var pe = new PEReader(File.OpenRead(path));
        var metadata = pe.GetMetadataReader();
        return metadata.GetGuid(metadata.GetModuleDefinition().Mvid).ToString();
    }
    internal static string? ManagedMvid(string path)
    {
        if (!Path.GetExtension(path).Equals(".dll", StringComparison.OrdinalIgnoreCase)) return null;
        try { using var pe = new PEReader(File.OpenRead(path)); return pe.HasMetadata ? Mvid(path) : null; }
        catch (BadImageFormatException) { return null; }
    }
    internal static void Pair(string dll, string pdb)
    {
        using var pe = new PEReader(File.OpenRead(dll));
        using var symbols = MetadataReaderProvider.FromPortablePdbStream(File.OpenRead(pdb));
        var id = symbols.GetMetadataReader().DebugMetadataHeader!.Id;
        var entry = pe.ReadDebugDirectory().Single(e => e.Type == DebugDirectoryEntryType.CodeView);
        var cv = pe.ReadCodeViewDebugDirectoryData(entry);
        Require(cv.Age == 1 && cv.Guid == new Guid(id.AsSpan(0, 16)) && entry.Stamp == System.Buffers.Binary.BinaryPrimitives.ReadUInt32LittleEndian(id.AsSpan(16, 4)), "Actual product DLL/PDB pairing mismatch.");
    }
    internal static bool Under(string path, string root) => path == root || path.StartsWith(root + Path.DirectorySeparatorChar, StringComparison.Ordinal);
    internal static Dictionary<string, string> Inventory(IEnumerable<string> roots) => roots.Where(Directory.Exists).SelectMany(r => Directory.GetFiles(r, "*", SearchOption.AllDirectories)).Select(Path.GetFullPath).Distinct().Order(StringComparer.Ordinal).ToDictionary(p => p, Hash);
    internal static bool Same(Dictionary<string, string> before, Dictionary<string, string> after) => before.Count == after.Count && before.All(p => after.TryGetValue(p.Key, out string? value) && p.Value == value);
    internal static void Save(string path, object value)
    {
        using var stream = new FileStream(path, FileMode.CreateNew);
        JsonSerializer.Serialize(stream, value, new JsonSerializerOptions { WriteIndented = true });
    }
}
