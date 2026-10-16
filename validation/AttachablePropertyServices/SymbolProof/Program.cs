using System.Reflection.Metadata;
using System.Reflection.PortableExecutable;
using System.Security.Cryptography;
using System.Text.Json;

var assemblyPath = Path.GetFullPath(args[0]);
var pdbPath = Path.ChangeExtension(assemblyPath, ".pdb");
using var pe = new PEReader(File.OpenRead(assemblyPath));
var metadata = pe.GetMetadataReader();
var contract = metadata.TypeDefinitions.Select(h => metadata.GetTypeDefinition(h)).Single(t => metadata.GetString(t.Namespace) == "System.Xaml" && metadata.GetString(t.Name) == "IAttachedPropertyStore");
var methods = contract.GetMethods().Select(h => metadata.GetMethodDefinition(h)).Select(m => new { name = metadata.GetString(m.Name), rva = m.RelativeVirtualAddress, flags = m.Attributes.ToString() }).ToArray();
if (methods.Length != 5 || methods.Any(m => m.rva != 0)) throw new InvalidDataException("Interface has unexpected executable methods.");
using var pdb = MetadataReaderProvider.FromPortablePdbStream(File.OpenRead(pdbPath));
var symbols = pdb.GetMetadataReader();
var documents = symbols.Documents.ToDictionary(h => h, h => symbols.GetString(symbols.GetDocument(h).Name));
var points = new List<object>();
foreach (var handle in symbols.MethodDebugInformation)
{
    var information = symbols.GetMethodDebugInformation(handle);
    foreach (var point in information.GetSequencePoints())
    {
        var document = point.Document.IsNil ? information.Document : point.Document;
        if (!point.IsHidden && !document.IsNil && documents[document].EndsWith("/IAttachedPropertyStore.cs", StringComparison.Ordinal))
            points.Add(new { file = documents[document], point.StartLine });
    }
}
if (points.Count != 0) throw new InvalidDataException("Declaration-only interface has unexpected sequence points.");
File.WriteAllText(args[1], JsonSerializer.Serialize(new { assemblyPath, assemblySha256 = Convert.ToHexStringLower(SHA256.HashData(File.ReadAllBytes(assemblyPath))), pdbPath, pdbSha256 = Convert.ToHexStringLower(SHA256.HashData(File.ReadAllBytes(pdbPath))), type = "System.Xaml.IAttachedPropertyStore", methods, executableSequencePoints = points.Count, coverage = "N/A: declaration-only interface; zero executable method bodies and portable-PDB sequence points." }, new JsonSerializerOptions { WriteIndented = true }));
