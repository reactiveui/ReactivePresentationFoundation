using System.Reflection;
using System.Reflection.Metadata;
using System.Reflection.PortableExecutable;
using System.Security.Cryptography;
using System.Text.Json;

internal static class AttributeConstructorProbe
{
private static void Main(string[] args)
{
if (args.Length != 2 || File.Exists(args[1])) throw new ArgumentException("Pass pinned reference path and new JSON output path.");
using var stream = File.OpenRead(args[0]);
var sha256 = Convert.ToHexStringLower(SHA256.HashData(stream));
if (sha256 != "bc08e2cdc2396a5ba481c77184c529c201e6d234de4d7b5773241a61cf1a02a8") throw new InvalidDataException("Pinned WPF reference required.");
stream.Position = 0;
using var pe = new PEReader(stream);
var reader = pe.GetMetadataReader();
if (!reader.GetAssemblyDefinition().GetCustomAttributes().Any(h => AttributeType(reader.GetCustomAttribute(h)) == "System.Runtime.CompilerServices.ReferenceAssemblyAttribute")) throw new InvalidDataException("Reference assembly required.");
var provider = new SignatureNames();
var rows = new List<object>();
foreach (var handle in reader.TypeDefinitions)
{
    var type = reader.GetTypeDefinition(handle);
    var name = Names.DefinitionName(reader, handle);
    if (name is not ("System.Windows.Thickness" or "System.Windows.CornerRadius")) continue;
    if ((type.Attributes & TypeAttributes.VisibilityMask) != TypeAttributes.Public) throw new InvalidDataException("Public geometry declaration required.");
    foreach (var attributeHandle in type.GetCustomAttributes())
    {
        var attribute = reader.GetCustomAttribute(attributeHandle);
        if (AttributeType(attribute) != "System.ComponentModel.TypeConverterAttribute") continue;
        if (attribute.Constructor.Kind != HandleKind.MemberReference) throw new InvalidDataException("Expected public attribute constructor MemberRef.");
        var constructor = reader.GetMemberReference((MemberReferenceHandle)attribute.Constructor);
        var signature = constructor.DecodeMethodSignature(provider, (object?)null);
        var blob = reader.GetBlobReader(attribute.Value);
        if (blob.ReadUInt16() != 1) throw new InvalidDataException("Attribute prolog mismatch.");
        rows.Add(new
        {
            owner = name, attributeType = AttributeType(attribute), constructor = reader.GetString(constructor.Name),
            constructorReturnType = signature.ReturnType, constructorParameterTypes = signature.ParameterTypes.ToArray(),
            serializedFixedArgument = blob.ReadSerializedString(), rawBlobHex = Convert.ToHexString(reader.GetBlobBytes(attribute.Value)),
        });
    }
}
if (rows.Count != 2) throw new InvalidDataException("Expected both geometry converter attributes.");
File.WriteAllText(args[1], JsonSerializer.Serialize(new { path = args[0], sha256, implementationBodiesRead = false, runtimeAttributePropertyNotExecuted = true, rows }, new JsonSerializerOptions { WriteIndented = true }));

string AttributeType(CustomAttribute attribute)
{
    var owner = attribute.Constructor.Kind == HandleKind.MemberReference
        ? reader.GetMemberReference((MemberReferenceHandle)attribute.Constructor).Parent
        : reader.GetMethodDefinition((MethodDefinitionHandle)attribute.Constructor).GetDeclaringType();
    return owner.Kind switch
    {
        HandleKind.TypeReference => Names.ReferenceName(reader, (TypeReferenceHandle)owner),
        HandleKind.TypeDefinition => Names.DefinitionName(reader, (TypeDefinitionHandle)owner),
        _ => throw new InvalidDataException("Unexpected attribute constructor owner."),
    };
}
}
}
