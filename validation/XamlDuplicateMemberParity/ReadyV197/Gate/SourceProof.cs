using System.Reflection.Metadata;
using System.Reflection.PortableExecutable;
using System.Security.Cryptography;
using System.Text.Json;

internal static class SourceProof
{
    internal static void Run(string dll, string pdb, string source, string output)
    {
        static string Hash(string path) => Convert.ToHexStringLower(SHA256.HashData(File.ReadAllBytes(path)));
        using var pe = new PEReader(File.OpenRead(dll));
        using var provider = MetadataReaderProvider.FromPortablePdbStream(File.OpenRead(pdb));
        var reader = provider.GetMetadataReader();
        var pdbId = new BlobContentId(reader.DebugMetadataHeader!.Id);
        var entry = pe.ReadDebugDirectory().Single(d => d.Type == DebugDirectoryEntryType.CodeView);
        var cv = pe.ReadCodeViewDebugDirectoryData(entry);
        if (cv.Guid != pdbId.Guid || entry.Stamp != pdbId.Stamp || cv.Age != 1) throw new InvalidOperationException("DLL CodeView / portable PDB identity mismatch");
        var documents = reader.Documents.Select(h => { var d = reader.GetDocument(h); var path = reader.GetString(d.Name); var recorded = Convert.ToHexStringLower(reader.GetBlobBytes(d.Hash)); return new { Path = path, Algorithm = reader.GetGuid(d.HashAlgorithm), Recorded = recorded, Actual = File.Exists(path) ? Hash(path) : null }; }).ToArray();
        var target = documents.Single(d => Path.GetFullPath(d.Path) == Path.GetFullPath(source));
        if (target.Algorithm != new Guid("8829d00f-11b8-4213-878b-770e8597ac16") || target.Recorded != target.Actual) throw new InvalidOperationException("Target source SHA256 does not match PDB document");
        var metadata = pe.GetMetadataReader();
        using var file = new FileStream(output, FileMode.CreateNew);
        JsonSerializer.Serialize(file, new { Pass = true, Dll = new { Path = Path.GetFullPath(dll), Sha256 = Hash(dll), Mvid = metadata.GetGuid(metadata.GetModuleDefinition().Mvid) }, Pdb = new { Path = Path.GetFullPath(pdb), Sha256 = Hash(pdb), Id = Convert.ToHexStringLower(reader.DebugMetadataHeader.Id.ToArray()), CodeViewGuid = cv.Guid, entry.Stamp, cv.Age, CodeViewPath = cv.Path }, Source = target, Documents = documents }, new JsonSerializerOptions { WriteIndented = true });
    }
}
