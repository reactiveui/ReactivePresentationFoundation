using System.Reflection.Metadata;
using System.Reflection.PortableExecutable;
using System.Text.Json;
using var peStream = File.OpenRead(args[0]);
using var pe = new PEReader(peStream);
var metadata = pe.GetMetadataReader();
var handle = metadata.TypeDefinitions.Single(h => { var t = metadata.GetTypeDefinition(h); return metadata.GetString(t.Namespace) == "System.Xaml" && metadata.GetString(t.Name) == "XamlNodeType"; });
var methods = metadata.GetTypeDefinition(handle).GetMethods().Count;
using var pdbStream = File.OpenRead(args[1]);
using var provider = MetadataReaderProvider.FromPortablePdbStream(pdbStream);
var pdb = provider.GetMetadataReader();
var sourceDocuments = pdb.Documents.Where(h => pdb.GetString(pdb.GetDocument(h).Name).Replace('\\', '/').EndsWith("/XamlNodeType.cs", StringComparison.Ordinal)).ToHashSet();
var points = 0;
foreach (var methodHandle in pdb.MethodDebugInformation)
{
    var info = pdb.GetMethodDebugInformation(methodHandle);
    foreach (var point in info.GetSequencePoints())
    {
        var document = point.Document.IsNil ? info.Document : point.Document;
        if (!point.IsHidden && sourceDocuments.Contains(document)) points++;
    }
}
if (methods != 0 || points != 0) throw new InvalidOperationException("Declaration-only enum unexpectedly has executable methods or source points.");
Console.WriteLine(JsonSerializer.Serialize(new { status = "not-applicable", declaredMethods = methods, sourceDocuments = sourceDocuments.Count, executableSourcePoints = points, percentage = (int?)null, reason = "Declaration-only enum has no declared executable methods and no non-hidden portable-PDB sequence points for its source.", parserFunctionalityClaim = false }, new JsonSerializerOptions { WriteIndented = true }));
