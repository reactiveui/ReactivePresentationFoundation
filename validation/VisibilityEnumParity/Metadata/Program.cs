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
    var documents = pdb.Documents.Where(handle => pdb.GetString(pdb.GetDocument(handle).Name).EndsWith("/RPF.PresentationCore/Visibility.cs", StringComparison.Ordinal)).ToHashSet();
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
    var enumDefinition = r.TypeDefinitions.Select(r.GetTypeDefinition).Single(type => r.GetString(type.Namespace) == "System.Windows" && r.GetString(type.Name) == "Visibility");
    var declaredMethods = enumDefinition.GetMethods().Count;
    var passed = codeView.Guid == pdbGuid && checksumMatches && points == 0 && declaredMethods == 0;
    Console.WriteLine(JsonSerializer.Serialize(new { passed, assemblyPath, pdbPath, sourcePath, assemblySha256 = Convert.ToHexString(SHA256.HashData(File.ReadAllBytes(assemblyPath))), pdbSha256 = Convert.ToHexString(SHA256.HashData(File.ReadAllBytes(pdbPath))), codeViewGuid = codeView.Guid, pdbGuid, matchingSourceDocuments = documents.Count, sourceChecksumMatchesWhenDocumentPresent = checksumMatches, enumDeclaredMethodCount = declaredMethods, executableSequencePoints = points, percentage = (double?)null, coverage = "N/A: declaration-only enum, no executable method or sequence point; no artificial 100 percent claim" }, new JsonSerializerOptions { WriteIndented = true }));
    Environment.ExitCode = passed ? 0 : 1;
    return;
}

if (args[0] == "compare")
{
    using var canonical = JsonDocument.Parse(File.ReadAllText(args[1]));
    using var candidate = JsonDocument.Parse(File.ReadAllText(args[2]));
    var equal = canonical.RootElement.GetProperty("contract").GetRawText() == candidate.RootElement.GetProperty("contract").GetRawText();
    Console.WriteLine(JsonSerializer.Serialize(new { passed = equal, scope = "Enum type and every public field, including value__, exact flags/signatures/constants/custom attributes, public declared method/property/event counts" }));
    Environment.ExitCode = equal ? 0 : 1;
    return;
}

var path = Path.GetFullPath(args[0]);
using var pe = new PEReader(File.OpenRead(path));
var reader = pe.GetMetadataReader();
string TypeName(EntityHandle handle) => handle.Kind switch
{
    HandleKind.TypeReference => reader.GetString(reader.GetTypeReference((TypeReferenceHandle)handle).Namespace) + "." + reader.GetString(reader.GetTypeReference((TypeReferenceHandle)handle).Name),
    HandleKind.TypeDefinition => reader.GetString(reader.GetTypeDefinition((TypeDefinitionHandle)handle).Namespace) + "." + reader.GetString(reader.GetTypeDefinition((TypeDefinitionHandle)handle).Name),
    _ => handle.Kind.ToString(),
};
object[] Attributes(CustomAttributeHandleCollection attrs) => attrs.Select(reader.GetCustomAttribute).Select(attr => new { type = attr.Constructor.Kind == HandleKind.MemberReference ? TypeName(reader.GetMemberReference((MemberReferenceHandle)attr.Constructor).Parent) : TypeName(reader.GetMethodDefinition((MethodDefinitionHandle)attr.Constructor).GetDeclaringType()), blob = Convert.ToHexString(reader.GetBlobBytes(attr.Value)) }).Cast<object>().ToArray();
object FieldSignature(FieldDefinition field)
{
    var blob = reader.GetBlobReader(field.Signature);
    var header = blob.ReadSignatureHeader();
    var typeCode = blob.ReadSignatureTypeCode();
    var type = typeCode == SignatureTypeCode.TypeHandle ? TypeName(blob.ReadTypeHandle()) : "System." + typeCode;
    if (header.Kind != SignatureKind.Field || blob.RemainingBytes != 0) throw new InvalidOperationException("Unexpected field signature.");
    return new { kind = header.Kind.ToString(), type };
}
var definition = reader.TypeDefinitions.Select(reader.GetTypeDefinition).Single(type => reader.GetString(type.Namespace) == "System.Windows" && reader.GetString(type.Name) == "Visibility");
var contract = new
{
    name = "System.Windows.Visibility",
    flags = definition.Attributes.ToString(),
    baseType = TypeName(definition.BaseType),
    customAttributes = Attributes(definition.GetCustomAttributes()),
    fields = definition.GetFields().Select(reader.GetFieldDefinition).Where(field => (field.Attributes & FieldAttributes.FieldAccessMask) == FieldAttributes.Public).Select(field => new
    {
        name = reader.GetString(field.Name),
        flags = field.Attributes.ToString(),
        signature = FieldSignature(field),
        customAttributes = Attributes(field.GetCustomAttributes()),
        constant = field.GetDefaultValue().IsNil ? null : new { type = reader.GetConstant(field.GetDefaultValue()).TypeCode.ToString(), blob = Convert.ToHexString(reader.GetBlobBytes(reader.GetConstant(field.GetDefaultValue()).Value)) },
    }),
    interfaces = definition.GetInterfaceImplementations().Select(handle => TypeName(reader.GetInterfaceImplementation(handle).Interface)),
    publicDeclaredMethodCount = definition.GetMethods().Select(reader.GetMethodDefinition).Count(method => (method.Attributes & MethodAttributes.MemberAccessMask) == MethodAttributes.Public),
    declaredPropertyCount = definition.GetProperties().Count,
    declaredEventCount = definition.GetEvents().Count,
};
Console.WriteLine(JsonSerializer.Serialize(new { source = path, sha256 = Convert.ToHexString(SHA256.HashData(File.ReadAllBytes(path))), contract }, new JsonSerializerOptions { WriteIndented = true }));
