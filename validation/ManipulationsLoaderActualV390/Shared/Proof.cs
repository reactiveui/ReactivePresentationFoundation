using System.Text.Json;
using System.Reflection.Metadata;
using System.Reflection.PortableExecutable;
using System.Security.Cryptography;

internal static class Proof
{
    public const string Caller = "ManipulationsLoaderCallerV390";
    public const string Owner = "System.Windows.Input.Manipulations";
    public const string Identity = Owner + ", Version=10.0.0.0, Culture=neutral, PublicKeyToken=b77a5c561934e089";
    public static readonly string[] CompatibilitySources = ["src/RPF.Wpf.Compatibility/CompatibilityLoadContext.cs", "src/RPF.Wpf.Compatibility/ExtensionsOwnerPolicy.cs", "src/RPF.Wpf.Compatibility/WpfCompatibilityHost.cs"];
    public static readonly string[] OwnerSources = ["src/RPF.Input.Manipulations/Manipulator2D.cs"];
    public static readonly string[] FocusedSources = ["validation/ManipulationsLoaderActualV390/Focused/LoaderCases.cs", "validation/ManipulationsLoaderActualV390/Shared/Proof.cs", "validation/ManipulationsLoaderActualV390/Shared/Guard.cs", "validation/ManipulationsLoaderActualV390/Shared/ProcessLineage.cs"];
    public static readonly string[] CallerSources = ["validation/ManipulationsLoaderActualV390/Caller/Entry.cs"];

    public static void FrozenSource(string source, string repository)
    {
        using var pin = JsonDocument.Parse(File.ReadAllText(Path.Combine(source, "SourceFreeze.json")));
        Guard.Require(Guard.Hash(Path.Combine(repository, pin.RootElement.GetProperty("loader").GetString()!)) == pin.RootElement.GetProperty("sha256").GetString(), "Loader differs from root's complete changed-source freeze.");
        var frozen = pin.RootElement.GetProperty("executableSources");
        var actual = Directory.GetFiles(source, "*", SearchOption.AllDirectories).Where(IsExecutableSource).Select(path => Path.GetRelativePath(source, path).Replace('\\', '/')).Order(StringComparer.Ordinal).ToArray();
        Guard.Require(actual.SequenceEqual(frozen.EnumerateObject().Select(row => row.Name).Order(StringComparer.Ordinal)), "Executable harness source scope differs from freeze.");
        foreach (var row in frozen.EnumerateObject()) Guard.Require(Guard.Hash(Path.Combine(source, row.Name)) == row.Value.GetString(), "Executable harness source differs from freeze: " + row.Name);
    }

    public static void PairSources(string dll, string pdb, string repository, IEnumerable<string> sources)
    {
        Guard.PairSources(dll, pdb, repository, sources);
        using var pe = new PEReader(File.OpenRead(dll));
        using var provider = MetadataReaderProvider.FromPortablePdbStream(File.OpenRead(pdb));
        var id = new BlobContentId(provider.GetMetadataReader().DebugMetadataHeader!.Id);
        var entry = pe.ReadDebugDirectory().Single(value => value.Type == DebugDirectoryEntryType.CodeView);
        var view = pe.ReadCodeViewDebugDirectoryData(entry);
        Guard.Require(view.Age == 1 && view.Guid == id.Guid && entry.Stamp == id.Stamp, "Complete PE/portable-PDB GUID/stamp/age pairing failed: " + dll);
        _ = DocumentScope(pdb);
    }

    public static object[] DocumentScope(string pdb)
    {
        using var provider = MetadataReaderProvider.FromPortablePdbStream(File.OpenRead(pdb));
        var symbols = provider.GetMetadataReader();
        return symbols.Documents.Select(handle =>
        {
            var document = symbols.GetDocument(handle);
            string path = symbols.GetString(document.Name);
            byte[] bytes;
            bool embedded = !File.Exists(path);
            if (!embedded) bytes = File.ReadAllBytes(path);
            else
            {
                var records = symbols.GetCustomDebugInformation(handle).Select(value => symbols.GetCustomDebugInformation(value)).Where(value => symbols.GetGuid(value.Kind) == new Guid("0e8a571b-6926-466e-b4ad-8ab04611f5fe")).ToArray();
                Guard.Require(records.Length == 1, "PDB document has neither current source bytes nor exactly one embedded source: " + path);
                byte[] blob = symbols.GetBlobBytes(records[0].Value);
                Guard.Require(blob.Length >= 4, "Invalid embedded source header.");
                int length = System.Buffers.Binary.BinaryPrimitives.ReadInt32LittleEndian(blob);
                if (length == 0) bytes = blob[4..];
                else
                {
                    Guard.Require(length > 0, "Invalid embedded source length.");
                    using var input = new MemoryStream(blob, 4, blob.Length - 4);
                    using var compressed = new System.IO.Compression.DeflateStream(input, System.IO.Compression.CompressionMode.Decompress);
                    using var output = new MemoryStream();
                    compressed.CopyTo(output);
                    bytes = output.ToArray();
                    Guard.Require(bytes.Length == length, "Embedded source length differs.");
                }
            }
            string hash = Convert.ToHexString(SHA256.HashData(bytes));
            Guard.Require(symbols.GetGuid(document.HashAlgorithm).ToString() == "8829d00f-11b8-4213-878b-770e8597ac16" && Convert.ToHexString(symbols.GetBlobBytes(document.Hash)) == hash, "Complete PDB source document hash differs: " + path);
            return (object)new { path, sha256 = hash, embedded };
        }).ToArray();
    }

    public static Dictionary<string, string> PdbSourceFiles(IEnumerable<string> pdbs) => pdbs.SelectMany(pdb =>
    {
        using var provider = MetadataReaderProvider.FromPortablePdbStream(File.OpenRead(pdb));
        var metadata = provider.GetMetadataReader();
        return metadata.Documents.Select(handle => metadata.GetString(metadata.GetDocument(handle).Name)).Where(File.Exists).ToArray();
    }).Distinct(StringComparer.Ordinal).ToDictionary(Path.GetFullPath, Guard.Hash, StringComparer.Ordinal);

    public static void Fixture(string fixture)
    {
        using var document = JsonDocument.Parse(File.ReadAllText(Path.Combine(fixture, "manifest.json")));
        var root = document.RootElement;
        var files = root.GetProperty("files");
        Guard.Require(Directory.GetFiles(fixture, "*", SearchOption.AllDirectories).Length == files.EnumerateObject().Count() + 1, "Fixture file set changed.");
        foreach (var row in files.EnumerateObject()) Guard.Require(Guard.Hash(Path.Combine(fixture, row.Name)) == row.Value.GetString(), "Frozen fixture changed: " + row.Name);
        foreach (var row in root.GetProperty("originals").EnumerateObject()) Guard.Require(Guard.Hash(row.Name) == row.Value.GetString(), "Original input changed: " + row.Name);
        Guard.Require(System.Reflection.AssemblyName.GetAssemblyName(Path.Combine(fixture, "runtime", Owner + ".dll")).FullName == Identity, "Canonical Manipulations owner required.");
        Guard.Require(Guard.Hash(Path.Combine(fixture, "runtime", "System.Windows.Extensions.dll")) == "54163AEF0B78412550C50FFE0826E53B6F39DD3CC718D1EB9D16B73C27FD75F9", "Original reviewed full net10 Extensions asset required.");
    }

    private static bool IsExecutableSource(string path) => !path.Contains("/bin/", StringComparison.Ordinal) && !path.Contains("/obj/", StringComparison.Ordinal) && Path.GetExtension(path) is ".cs" or ".csproj" or ".props" or ".targets";

    public static Dictionary<string, string> Sources(string source, string repository) => Directory.GetFiles(source, "*", SearchOption.AllDirectories)
        .Where(path => !path.Contains("/bin/", StringComparison.Ordinal) && !path.Contains("/obj/", StringComparison.Ordinal))
        .Concat(CompatibilitySources.Concat(OwnerSources).Select(relative => Path.Combine(repository, relative)))
        .Order(StringComparer.Ordinal).ToDictionary(path => path, Guard.Hash, StringComparer.Ordinal);

    // Read metadata only. This neither invokes nor substitutes the private
    // predicate; all execution reaches it through the real public host.
    public static object PredicateScope(string dll, string pdb)
    {
        using var pe = new PEReader(File.OpenRead(dll));
        using var provider = MetadataReaderProvider.FromPortablePdbStream(File.OpenRead(pdb));
        var metadata = pe.GetMetadataReader();
        var symbols = provider.GetMetadataReader();
        var type = metadata.TypeDefinitions.Select(handle => metadata.GetTypeDefinition(handle)).Single(value => metadata.GetString(value.Name) == "CompatibilityLoadContext");
        var handle = type.GetMethods().Single(value => metadata.GetString(metadata.GetMethodDefinition(value).Name) == "IsPortableRuntime");
        var method = metadata.GetMethodDefinition(handle);
        var debug = symbols.GetMethodDebugInformation(System.Reflection.Metadata.Ecma335.MetadataTokens.MethodDebugInformationHandle(System.Reflection.Metadata.Ecma335.MetadataTokens.GetRowNumber(handle)));
        var points = debug.GetSequencePoints().Where(point => !point.IsHidden).ToArray();
        Guard.Require(points.Length > 0 && points.All(point => point.StartLine >= 55 && point.EndLine <= 57), "Changed predicate PDB expression span differs from pinned coverage selection.");
        Guard.Require(Enumerable.Range(55, 3).All(line => points.Any(point => point.StartLine <= line && point.EndLine >= line)), "Every selected expression line must be represented by the paired PDB.");
        var documents = points.Select(point => point.Document.IsNil ? debug.Document : point.Document).Distinct().Select(value => symbols.GetString(symbols.GetDocument(value).Name)).ToArray();
        Guard.Require(documents.Length == 1 && documents[0].Replace('\\', '/').EndsWith("/" + CompatibilitySources[0], StringComparison.Ordinal), "Changed predicate PDB has unexpected source ownership.");
        return new
        {
            assembly = dll, sha256 = Guard.Hash(dll), mvid = Guard.Mvid(dll),
            pdb, pdbSha256 = Guard.Hash(pdb), pdbId = Convert.ToHexString(symbols.DebugMetadataHeader!.Id.AsSpan()),
            sourceDocuments = documents,
            completeDocumentScope = DocumentScope(pdb),
            method = "RPF.Wpf.Compatibility.CompatibilityLoadContext.IsPortableRuntime",
            methodToken = System.Reflection.Metadata.Ecma335.MetadataTokens.GetToken(handle),
            ilSha256 = Convert.ToHexString(SHA256.HashData(pe.GetMethodBody(method.RelativeVirtualAddress).GetILBytes()!)),
            sequencePoints = points.Select(point => new { point.Offset, point.StartLine, point.StartColumn, point.EndLine, point.EndColumn }),
            selection = new { start = 55, end = 57 },
        };
    }
}
