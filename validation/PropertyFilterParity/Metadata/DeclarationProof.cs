using System.Reflection.Metadata;
using System.Reflection.PortableExecutable;
using System.Security.Cryptography;
using System.Text.Json;

internal static class DeclarationProof
{
    public static int Run(string dll, string pdb)
    {
        using var pe = new PEReader(File.OpenRead(dll));
        var metadata = pe.GetMetadataReader();
        var definition = metadata.TypeDefinitions.Select(metadata.GetTypeDefinition).Single(type => metadata.GetString(type.Namespace) == "System.ComponentModel" && metadata.GetString(type.Name) == "PropertyFilterOptions");
        using var provider = MetadataReaderProvider.FromPortablePdbStream(File.OpenRead(pdb));
        var symbols = provider.GetMetadataReader();
        var codeView = pe.ReadCodeViewDebugDirectoryData(pe.ReadDebugDirectory().Single(entry => entry.Type == DebugDirectoryEntryType.CodeView));
        var symbolId = symbols.DebugMetadataHeader!.Id;
        bool matchingPdb = codeView.Guid == new Guid(symbolId.AsSpan(0, 16));
        var documents = symbols.Documents.Select(handle => new { handle, name = symbols.GetString(symbols.GetDocument(handle).Name) }).Where(document => document.name.EndsWith("/PropertyFilterOptions.cs", StringComparison.Ordinal)).ToArray();
        int sourceSequencePoints = symbols.MethodDebugInformation.SelectMany(handle => { var information = symbols.GetMethodDebugInformation(handle); return information.GetSequencePoints().Where(point => !point.IsHidden && documents.Any(document => document.handle == (point.Document.IsNil ? information.Document : point.Document))); }).Count();
        bool passed = definition.GetMethods().Count == 0 && sourceSequencePoints == 0 && matchingPdb;
        Console.WriteLine(JsonSerializer.Serialize(new { passed, scope = "Declaration-only enum; coverage N/A, no executable methods or sequence points. Actual PE plus matching portable PDB proof.", dll = Path.GetFullPath(dll), pdb = Path.GetFullPath(pdb), dllSha256 = Hash(dll), pdbSha256 = Hash(pdb), mvid = metadata.GetGuid(metadata.GetModuleDefinition().Mvid), matchingPdb, enumMethodDefinitions = definition.GetMethods().Count, enumSourceDocuments = documents.Select(document => document.name).ToArray(), enumSourceSequencePoints = sourceSequencePoints }, new JsonSerializerOptions { WriteIndented = true }));
        return passed ? 0 : 1;
    }
    private static string Hash(string path) => Convert.ToHexStringLower(SHA256.HashData(File.ReadAllBytes(path)));
}
