using System.IO;
using System.Reflection.Metadata;
using System.Reflection.PortableExecutable;
using System.Security.Cryptography;

var path=args[0];
using var stream=File.OpenRead(path);
using var image=new PEReader(stream);
var reader=image.GetMetadataReader();
string TypeName(EntityHandle handle) => handle.Kind switch
{
    HandleKind.TypeReference => reader.GetString(reader.GetTypeReference((TypeReferenceHandle)handle).Namespace)+"."+reader.GetString(reader.GetTypeReference((TypeReferenceHandle)handle).Name),
    HandleKind.TypeDefinition => reader.GetString(reader.GetTypeDefinition((TypeDefinitionHandle)handle).Namespace)+"."+reader.GetString(reader.GetTypeDefinition((TypeDefinitionHandle)handle).Name),
    _ => handle.Kind.ToString(),
};
string AttributeName(CustomAttributeHandle handle)
{
    var constructor=reader.GetCustomAttribute(handle).Constructor;
    var parent=constructor.Kind==HandleKind.MemberReference ? reader.GetMemberReference((MemberReferenceHandle)constructor).Parent : reader.GetMethodDefinition((MethodDefinitionHandle)constructor).GetDeclaringType();
    return TypeName(parent);
}
string Attributes(IEnumerable<CustomAttributeHandle> handles) => string.Join("; ", handles.Select(handle=>AttributeName(handle)+"="+Convert.ToHexString(reader.GetBlobBytes(reader.GetCustomAttribute(handle).Value))));
Console.WriteLine("FILE "+path);
Console.WriteLine("SHA256 "+Convert.ToHexStringLower(SHA256.HashData(File.ReadAllBytes(path))));
Console.WriteLine("ASSEMBLY NULLABLE ATTRS "+Attributes(reader.GetAssemblyDefinition().GetCustomAttributes().Where(handle=>AttributeName(handle).Contains("Nullable",StringComparison.Ordinal))));
foreach(var type in reader.TypeDefinitions.Select(reader.GetTypeDefinition))
{
    var name=reader.GetString(type.Namespace)+"."+reader.GetString(type.Name);
    if(name is not "System.Windows.Documents.TextEffectResolver" and not "System.Windows.Documents.TextEffectTarget") continue;
    Console.WriteLine("TYPE "+name+" ATTRS "+Attributes(type.GetCustomAttributes()));
    foreach(var property in type.GetProperties().Select(reader.GetPropertyDefinition)) Console.WriteLine("PROPERTY "+reader.GetString(property.Name)+" ATTRS "+Attributes(property.GetCustomAttributes()));
    foreach(var method in type.GetMethods().Select(reader.GetMethodDefinition))
    {
        Console.WriteLine("METHOD "+reader.GetString(method.Name)+" ATTRS "+Attributes(method.GetCustomAttributes()));
        foreach(var parameter in method.GetParameters().Select(reader.GetParameter)) Console.WriteLine("PARAM "+parameter.SequenceNumber+" "+reader.GetString(parameter.Name)+" ATTRS "+Attributes(parameter.GetCustomAttributes()));
    }
}
