using System.Reflection.Metadata;
using System.Reflection.PortableExecutable;
using System.Security.Cryptography;
using System.Text.Json;
var dll = Path.GetFullPath(args[0]);
var pdb = Path.ChangeExtension(dll, ".pdb");
using var pe = new PEReader(File.OpenRead(dll));
var metadata = pe.GetMetadataReader();
using var symbols = MetadataReaderProvider.FromPortablePdbStream(File.OpenRead(pdb));
var debug = symbols.GetMetadataReader();
var rows = new List<object>();
foreach (var name in new[] { "BamlLocalizerError", "BamlLocalizerErrorNotifyEventHandler" })
{
    var type = metadata.TypeDefinitions.Select(h => metadata.GetTypeDefinition(h)).Single(t => metadata.GetString(t.Name) == name);
    var methods = type.GetMethods().Select(h => { var m = metadata.GetMethodDefinition(h); var points = debug.GetMethodDebugInformation(h).GetSequencePoints().Count(); return new { name = metadata.GetString(m.Name), rva = m.RelativeVirtualAddress, implementationFlags = m.ImplAttributes.ToString(), sequencePoints = points }; }).ToArray();
    if (methods.Any(m => m.rva != 0 || m.sequencePoints != 0)) throw new InvalidDataException("Declaration-only proof failed.");
    rows.Add(new { name, scope = "N/A executable coverage: actual PE/PDB proves zero IL bodies and zero sequence points; delegate runtime methods retained", methods });
}
Console.WriteLine(JsonSerializer.Serialize(new { dll, pdb, sha256 = Convert.ToHexStringLower(SHA256.HashData(File.ReadAllBytes(dll))), pdbSha256 = Convert.ToHexStringLower(SHA256.HashData(File.ReadAllBytes(pdb))), mvid = metadata.GetGuid(metadata.GetModuleDefinition().Mvid), rows }, new JsonSerializerOptions { WriteIndented = true }));
