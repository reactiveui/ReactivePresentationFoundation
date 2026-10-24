using System.IO;
using System.Linq;
using System.Reflection.Metadata;
using System.Reflection.PortableExecutable;
using System.Security.Cryptography;

var path = args[0];
using var stream = File.OpenRead(path);
using var image = new PEReader(stream);
var reader = image.GetMetadataReader();
string TypeName(EntityHandle handle) => handle.Kind switch
{
    HandleKind.TypeReference => reader.GetString(reader.GetTypeReference((TypeReferenceHandle)handle).Namespace) + "." + reader.GetString(reader.GetTypeReference((TypeReferenceHandle)handle).Name),
    HandleKind.TypeDefinition => reader.GetString(reader.GetTypeDefinition((TypeDefinitionHandle)handle).Namespace) + "." + reader.GetString(reader.GetTypeDefinition((TypeDefinitionHandle)handle).Name),
    _ => handle.Kind.ToString(),
};
string AttributeName(CustomAttributeHandle handle)
{
    var constructor = reader.GetCustomAttribute(handle).Constructor;
    var parent = constructor.Kind == HandleKind.MemberReference ? reader.GetMemberReference((MemberReferenceHandle)constructor).Parent : reader.GetMethodDefinition((MethodDefinitionHandle)constructor).GetDeclaringType();
    return TypeName(parent);
}
string Attributes(CustomAttributeHandleCollection handles) => string.Join("; ", handles.Where(handle => AttributeName(handle).Contains("Nullable", StringComparison.Ordinal)).Select(handle => AttributeName(handle) + "=" + Convert.ToHexString(reader.GetBlobBytes(reader.GetCustomAttribute(handle).Value))));
Console.WriteLine("FILE " + path);
Console.WriteLine("SHA256 " + Convert.ToHexStringLower(SHA256.HashData(File.ReadAllBytes(path))));
Console.WriteLine("ASSEMBLY NULLABLE ATTRS [" + Attributes(reader.GetAssemblyDefinition().GetCustomAttributes()) + "]");
Console.WriteLine("MODULE NULLABLE ATTRS [" + Attributes(reader.GetModuleDefinition().GetCustomAttributes()) + "]");
foreach (var type in reader.TypeDefinitions.Select(reader.GetTypeDefinition))
{
    var name = reader.GetString(type.Namespace) + "." + reader.GetString(type.Name);
    if (name is not "System.Windows.Documents.Span" and not "System.Windows.Documents.Bold" and not "System.Windows.Documents.Italic" and not "System.Windows.Documents.Underline" and not "System.Windows.Documents.Section") continue;
    Console.WriteLine("TYPE " + name + " NULLABLE ATTRS [" + Attributes(type.GetCustomAttributes()) + "]");
    foreach (var property in type.GetProperties().Select(reader.GetPropertyDefinition))
    {
        if (reader.GetString(property.Name) is "Inlines" or "Blocks") Console.WriteLine("PROPERTY " + reader.GetString(property.Name) + " NULLABLE ATTRS [" + Attributes(property.GetCustomAttributes()) + "]");
    }
    foreach (var method in type.GetMethods().Select(reader.GetMethodDefinition))
    {
        var methodName = reader.GetString(method.Name);
        var parameters = method.GetParameters().Select(reader.GetParameter).ToArray();
        if (!(methodName == ".ctor" && parameters.Count(p => p.SequenceNumber > 0) == 1) && methodName is not "get_Inlines" and not "get_Blocks") continue;
        Console.WriteLine("METHOD " + methodName + " SIGNATURE " + Convert.ToHexString(reader.GetBlobBytes(method.Signature)) + " NULLABLE ATTRS [" + Attributes(method.GetCustomAttributes()) + "]");
        foreach (var parameter in parameters) Console.WriteLine("PARAM " + parameter.SequenceNumber + " " + reader.GetString(parameter.Name) + " NULLABLE ATTRS [" + Attributes(parameter.GetCustomAttributes()) + "]");
    }
}
