using System.Reflection.Metadata;
using System.Reflection.PortableExecutable;
using System.Security.Cryptography;
using System.Text.Json;

internal static class Guard
{
    internal const string Runner = "ManipulatorFocusedV377";
    internal static readonly string[] Actors = ["System.Windows.Input.Manipulations"];
    internal static readonly string[] Owners = ["src/RPF.Input.Manipulations/Manipulator2D.cs"];

    internal static void Sources(string actor, string product)
    {
        string dll = Path.Combine(actor, "System.Windows.Input.Manipulations.dll"), pdb = Path.Combine(actor, "System.Windows.Input.Manipulations.pdb");
        Pair(dll, pdb);
        using var pe = new PEReader(File.OpenRead(dll));
        var assemblyMetadata = pe.GetMetadataReader(); var definition = assemblyMetadata.GetAssemblyDefinition();
        Require(assemblyMetadata.GetString(definition.Name) == Actors[0] && definition.Version == new Version(10, 0, 0, 0)
            && Convert.ToHexStringLower(assemblyMetadata.GetBlobBytes(definition.PublicKey)) == "00000000000000000400000000000000", "Actual canonical Manipulations name/version/ECMA public key required.");
        using var provider = MetadataReaderProvider.FromPortablePdbStream(File.OpenRead(pdb));
        var metadata = provider.GetMetadataReader();
        foreach (string owner in Owners)
        {
            var documents = metadata.Documents.Select(h => metadata.GetDocument(h)).Where(d => Matches(metadata.GetString(d.Name), owner)).ToArray();
            Require(documents.Length == 1, "Exactly one actual source/PDB document required: " + owner);
            var document = documents[0];
            Require(metadata.GetGuid(document.HashAlgorithm) == new Guid("8829d00f-11b8-4213-878b-770e8597ac16") && Hash(Path.Combine(product, owner)) == Convert.ToHexStringLower(metadata.GetBlobBytes(document.Hash)), "Actual source/PDB SHA256 disagreement: " + owner);
        }
    }
    internal static bool Matches(string document, string owner) => document.Replace('\\', '/') == owner || document.Replace('\\', '/').EndsWith("/" + owner, StringComparison.Ordinal);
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
        if (!Path.GetExtension(path).Equals(".dll", StringComparison.OrdinalIgnoreCase) && !Path.GetExtension(path).Equals(".exe", StringComparison.OrdinalIgnoreCase)) return null;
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
