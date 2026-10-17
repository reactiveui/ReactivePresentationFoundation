using System.Text.Json;
using System.Reflection.Metadata;
using System.Reflection.PortableExecutable;
using System.Security.Cryptography;

internal static class Proof
{
    public const string Caller = "RibbonLoaderCallerV320";
    public static readonly string[] CompatibilitySources = ["src/RPF.Wpf.Compatibility/CompatibilityLoadContext.cs", "src/RPF.Wpf.Compatibility/ExtensionsOwnerPolicy.cs", "src/RPF.Wpf.Compatibility/WpfCompatibilityHost.cs"];
    public static readonly string[] RibbonSources = ["src/RPF.Ribbon/RibbonControlLength.cs", "src/RPF.Ribbon/RibbonControlLengthUnitType.cs", "src/RPF.Ribbon/RibbonControlLengthConverter.cs"];
    public static readonly string[] FocusedSources = ["validation/RibbonLoaderActualV320/Focused/LoaderCases.cs", "validation/RibbonLoaderActualV320/Shared/Proof.cs", "validation/SystemWindowsExtensionsActualV208/Shared/Guard.cs"];
    public static readonly string[] CallerSources = ["validation/RibbonLoaderActualV320/Caller/Entry.cs"];

    public static void FrozenSource(string source, string repository)
    {
        using var pin = JsonDocument.Parse(File.ReadAllText(Path.Combine(source, "SourceFreeze.json")));
        Guard.Require(Guard.Hash(Path.Combine(repository, pin.RootElement.GetProperty("loader").GetString()!)) == pin.RootElement.GetProperty("sha256").GetString(), "Loader changed from the source-only V320 freeze; review span and prepare a fresh freeze before collection.");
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
    }

    public static void Fixture(string fixture)
    {
        using var document = JsonDocument.Parse(File.ReadAllText(Path.Combine(fixture, "manifest.json")));
        var root = document.RootElement;
        var files = root.GetProperty("files");
        Guard.Require(Directory.GetFiles(fixture, "*", SearchOption.AllDirectories).Length == files.EnumerateObject().Count() + 1, "Fixture file set changed.");
        foreach (var row in files.EnumerateObject()) Guard.Require(Guard.Hash(Path.Combine(fixture, row.Name)) == row.Value.GetString(), "Frozen fixture changed: " + row.Name);
        foreach (var row in root.GetProperty("originals").EnumerateObject()) Guard.Require(Guard.Hash(row.Name) == row.Value.GetString(), "Original input changed: " + row.Name);
        const string ribbon = "System.Windows.Controls.Ribbon, Version=10.0.0.0, Culture=neutral, PublicKeyToken=b77a5c561934e089";
        Guard.Require(System.Reflection.AssemblyName.GetAssemblyName(Path.Combine(fixture, "runtime", "System.Windows.Controls.Ribbon.dll")).FullName == ribbon, "Canonical Ribbon owner required.");
        Guard.Require(Guard.Hash(Path.Combine(fixture, "runtime", "System.Windows.Extensions.dll")) == "54163AEF0B78412550C50FFE0826E53B6F39DD3CC718D1EB9D16B73C27FD75F9", "Original reviewed full net10 Extensions asset required.");
    }

    public static Dictionary<string, string> Sources(string source, string repository) => Directory.GetFiles(source, "*", SearchOption.AllDirectories)
        .Where(path => !path.Contains("/bin/", StringComparison.Ordinal) && !path.Contains("/obj/", StringComparison.Ordinal))
        .Concat(CompatibilitySources.Concat(RibbonSources).Select(relative => Path.Combine(repository, relative)))
        .Append(Path.Combine(repository, "validation/SystemWindowsExtensionsActualV208/Shared/Guard.cs"))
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
        var documents = points.Select(point => point.Document.IsNil ? debug.Document : point.Document).Distinct().Select(value => symbols.GetString(symbols.GetDocument(value).Name)).ToArray();
        Guard.Require(documents.Length == 1 && documents[0].Replace('\\', '/').EndsWith("/" + CompatibilitySources[0], StringComparison.Ordinal), "Changed predicate PDB has unexpected source ownership.");
        return new
        {
            assembly = dll, sha256 = Guard.Hash(dll), mvid = Guard.Mvid(dll),
            pdb, pdbSha256 = Guard.Hash(pdb), pdbId = Convert.ToHexString(symbols.DebugMetadataHeader!.Id.AsSpan()),
            sourceDocuments = documents,
            method = "RPF.Wpf.Compatibility.CompatibilityLoadContext.IsPortableRuntime",
            methodToken = System.Reflection.Metadata.Ecma335.MetadataTokens.GetToken(handle),
            ilSha256 = Convert.ToHexString(SHA256.HashData(pe.GetMethodBody(method.RelativeVirtualAddress).GetILBytes()!)),
            sequencePoints = points.Select(point => new { point.Offset, point.StartLine, point.StartColumn, point.EndLine, point.EndColumn }),
            selection = new { start = 55, end = 57 },
        };
    }
}
