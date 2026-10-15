using System.Reflection;
using System.Reflection.Metadata;
using System.Reflection.PortableExecutable;
using System.Security.Cryptography;
using System.Text.Json;
var path = args[0];
var sha = Convert.ToHexStringLower(SHA256.HashData(File.ReadAllBytes(path)));
if (sha != "bc08e2cdc2396a5ba481c77184c529c201e6d234de4d7b5773241a61cf1a02a8") throw new InvalidDataException("Pinned reference hash mismatch.");
using var stream = File.OpenRead(path);
using var pe = new PEReader(stream);
var reader = pe.GetMetadataReader();
if (!reader.GetAssemblyDefinition().GetCustomAttributes().Select(AttributeName).Contains("System.Runtime.CompilerServices.ReferenceAssemblyAttribute")) throw new InvalidDataException("Reference assembly required.");
var records = new List<object>();
foreach (var handle in reader.TypeDefinitions)
{
    var type = reader.GetTypeDefinition(handle);
    var name = reader.GetString(type.Namespace) + "." + reader.GetString(type.Name);
    if (name is not ("System.Windows.Thickness" or "System.Windows.CornerRadius")) continue;
    foreach (var methodHandle in type.GetMethods())
    {
        var method = reader.GetMethodDefinition(methodHandle);
        if ((method.Attributes & MethodAttributes.MemberAccessMask) != MethodAttributes.Public) continue;
        records.Add(new { type = name, method = reader.GetString(method.Name), flags = method.Attributes.ToString(), attributes = method.GetCustomAttributes().Select(AttributeName).ToArray() });
    }
}
File.WriteAllText(args[1], JsonSerializer.Serialize(new { path, sha256 = sha, referenceAssemblyOnly = true, implementationBodiesRead = false, publicMethods = records }, new JsonSerializerOptions { WriteIndented = true }));
string AttributeName(CustomAttributeHandle handle)
{
    var attribute = reader.GetCustomAttribute(handle);
    var owner = attribute.Constructor.Kind == HandleKind.MemberReference ? reader.GetMemberReference((MemberReferenceHandle)attribute.Constructor).Parent : reader.GetMethodDefinition((MethodDefinitionHandle)attribute.Constructor).GetDeclaringType();
    if (owner.Kind == HandleKind.TypeReference)
    {
        var type = reader.GetTypeReference((TypeReferenceHandle)owner);
        return reader.GetString(type.Namespace) + "." + reader.GetString(type.Name);
    }
    var definition = reader.GetTypeDefinition((TypeDefinitionHandle)owner);
    return reader.GetString(definition.Namespace) + "." + reader.GetString(definition.Name);
}
