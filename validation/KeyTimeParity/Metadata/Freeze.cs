using System.IO.Compression;
using System.Reflection.Metadata;
using System.Reflection.PortableExecutable;
using System.Security.Cryptography;
using System.Text.Json;

internal static class Freeze
{
    internal static int Run(string[] args)
    {
        string root = Path.GetFullPath(args[0]);
        string caller = Path.Combine(root,"Caller/bin/Debug/net10.0/KeyTimeParity.CanonicalCaller.v134.dll");
        string pdb = Path.ChangeExtension(caller,".pdb");
        string source = Path.Combine(root,"Caller/Program.cs");
        using var pe = new PEReader(File.OpenRead(caller));
        var r = pe.GetMetadataReader();
        using var provider = MetadataReaderProvider.FromPortablePdbStream(File.OpenRead(pdb));
        var symbols = provider.GetMetadataReader();
        var entry = pe.ReadDebugDirectory().Single(e => e.Type == DebugDirectoryEntryType.CodeView);
        var cv = pe.ReadCodeViewDebugDirectoryData(entry);
        var id = symbols.DebugMetadataHeader!.Id;
        bool pdbMatches = cv.Guid == new Guid(id.AsSpan(0,16)) && entry.Stamp == BitConverter.ToUInt32(id.AsSpan(16,4));
        var documents = symbols.Documents.Select(h => { var d = symbols.GetDocument(h); string path = symbols.GetString(d.Name); string expected = Convert.ToHexStringLower(symbols.GetBlobBytes(d.Hash)); Guid algorithm = symbols.GetGuid(d.HashAlgorithm); string? actual = File.Exists(path) ? Convert.ToHexStringLower(algorithm == new Guid("8829d00f-11b8-4213-878b-770e8597ac16") ? SHA256.HashData(File.ReadAllBytes(path)) : throw new InvalidDataException("Only SHA256 portable PDB checksums accepted")) : null; return new { path, algorithm, expected, actual, matches = expected == actual }; }).ToArray();
        bool sourceMatches = documents.Any(d => d.path == source && d.matches) && documents.All(d => d.matches);
        var copies = new[] { source, caller, pdb, Path.Combine(root,"Caller/Caller.csproj") }.Select(path => { string target = Path.Combine(root,"frozen",Path.GetFileName(path) + ".gz"); if (!File.Exists(target)) { using var output = new GZipStream(File.Create(target),CompressionLevel.SmallestSize); using var input = File.OpenRead(path); input.CopyTo(output); } using var gzip = new GZipStream(File.OpenRead(target),CompressionMode.Decompress); using var memory = new MemoryStream(); gzip.CopyTo(memory); string restored = Convert.ToHexStringLower(SHA256.HashData(memory.ToArray())); return new { source = path, gzip = target, gzipSha256 = Hash(target), sourceSha256 = Hash(path), restoredSha256 = restored, matches = restored == Hash(path) }; }).ToArray();
        string[] executionPaths = Directory.GetFiles(Path.Combine(root,"runtime")).Where(p => Path.GetExtension(p) is ".dll" or ".pdb" || p.EndsWith(".json",StringComparison.Ordinal)).Order(StringComparer.Ordinal).ToArray();
        var records = executionPaths.Concat(new[] { source, "/workspace/toolchains/dotnet/dotnet", "/workspace/toolchains/dotnet/shared/Microsoft.NETCore.App/10.0.12/System.Private.CoreLib.dll" }).Select(Pin).ToArray();
        bool runtimeCopiesMatch = new[] { "PresentationCore.dll", "WindowsBase.dll", "System.Xaml.dll" }.All(name => Hash(Path.Combine(root,"runtime",name)) == Hash(Path.Combine("/workspace/ReactivePresentationFoundation/artifacts/resource-reference-exception/oracle",name)));
        bool callerCopyMatches = Hash(caller) == Hash(Path.Combine(root,"runtime",Path.GetFileName(caller))) && Hash(pdb) == Hash(Path.Combine(root,"runtime",Path.GetFileName(pdb)));
        bool passed = pdbMatches && sourceMatches && copies.All(c => c.matches) && runtimeCopiesMatch && callerCopyMatches;
        Console.WriteLine(JsonSerializer.Serialize(new { passed, pdbMatches, sourceMatches, runtimeCopiesMatch, callerCopyMatches, callerMvid = r.GetGuid(r.GetModuleDefinition().Mvid), codeView = new { cv.Guid, cv.Age, cv.Path, entry.Stamp }, pdbId = Convert.ToHexStringLower(id.AsSpan()), documents, copies, records },new JsonSerializerOptions { WriteIndented = true }));
        return passed ? 0 : 1;
    }
    static object Pin(string path)
    {
        Guid? mvid = null;
        string? assembly = null;
        if (Path.GetExtension(path) == ".dll")
        {
            using var pe = new PEReader(File.OpenRead(path));
            if (pe.HasMetadata) { var r = pe.GetMetadataReader(); mvid = r.GetGuid(r.GetModuleDefinition().Mvid); var a = r.GetAssemblyDefinition(); assembly = r.GetString(a.Name) + ", Version=" + a.Version; }
        }
        return new { path = Path.GetFullPath(path), sha256 = Hash(path), mvid, assembly };
    }
    static string Hash(string path) => Convert.ToHexStringLower(SHA256.HashData(File.ReadAllBytes(path)));
}
