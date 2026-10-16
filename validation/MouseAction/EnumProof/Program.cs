using System.Reflection;
using System.Reflection.Metadata;
using System.Reflection.PortableExecutable;
using System.Security.Cryptography;
using System.Text.Json;

if (args[0] == "pdb")
{
    var assemblyPath = Path.GetFullPath(args[1]);
    var pdbPath = Path.GetFullPath(args[2]);
    var sourcePath = Path.GetFullPath(args[3]);
    using var assemblyPe = new PEReader(File.OpenRead(assemblyPath));
    using var provider = MetadataReaderProvider.FromPortablePdbStream(File.OpenRead(pdbPath));
    var pdb = provider.GetMetadataReader();
    var codeView = assemblyPe.ReadCodeViewDebugDirectoryData(assemblyPe.ReadDebugDirectory().Single(entry => entry.Type == DebugDirectoryEntryType.CodeView));
    var pdbGuid = new Guid(pdb.DebugMetadataHeader!.Id.AsSpan()[..16]);
    var documents = pdb.Documents.Where(handle => pdb.GetString(pdb.GetDocument(handle).Name).EndsWith("/RPF.PresentationCore/MouseAction.cs", StringComparison.Ordinal)).ToHashSet();
    var checksumMatches = documents.All(handle => Convert.ToHexString(pdb.GetBlobBytes(pdb.GetDocument(handle).Hash)) == Convert.ToHexString(SHA256.HashData(File.ReadAllBytes(sourcePath))));
    var points = 0;
    foreach (var handle in pdb.MethodDebugInformation)
    {
        var information = pdb.GetMethodDebugInformation(handle);
        foreach (var point in information.GetSequencePoints())
        {
            if (!point.IsHidden && documents.Contains(point.Document.IsNil ? information.Document : point.Document)) points++;
        }
    }
    var r = assemblyPe.GetMetadataReader();
    var enumDefinition = r.TypeDefinitions.Select(r.GetTypeDefinition).Single(type => r.GetString(type.Namespace) == "System.Windows.Input" && r.GetString(type.Name) == "MouseAction");
    var declaredMethods = enumDefinition.GetMethods().Count;
    var passed = codeView.Guid == pdbGuid && checksumMatches && points == 0 && declaredMethods == 0;
    Console.WriteLine(JsonSerializer.Serialize(new { passed, assemblyPath, pdbPath, sourcePath, assemblySha256 = Convert.ToHexString(SHA256.HashData(File.ReadAllBytes(assemblyPath))), pdbSha256 = Convert.ToHexString(SHA256.HashData(File.ReadAllBytes(pdbPath))), codeViewGuid = codeView.Guid, pdbGuid, matchingSourceDocuments = documents.Count, sourceChecksumMatchesWhenDocumentPresent = checksumMatches, enumDeclaredMethodCount = declaredMethods, executableSequencePoints = points, percentage = (double?)null, coverage = "N/A: declaration-only enum, no executable method or sequence point; no artificial 100 percent claim" }, new JsonSerializerOptions { WriteIndented = true }));
    Environment.ExitCode = passed ? 0 : 1;
    return;
}

