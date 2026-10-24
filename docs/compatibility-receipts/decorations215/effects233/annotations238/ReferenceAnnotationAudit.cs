using System.IO;
using System.Reflection.Metadata;
using System.Reflection.PortableExecutable;
using System.Security.Cryptography;
using System.Text.Json;
using System.Text.Json.Nodes;
var path="/home/engineer/.nuget/packages/microsoft.windowsdesktop.app.ref/10.0.13/ref/net10.0/PresentationCore.dll";
using var stream=File.OpenRead(path);
using var image=new PEReader(stream);
var reader=image.GetMetadataReader();
string AttributeName(CustomAttributeHandle handle)
{
    var constructor=reader.GetCustomAttribute(handle).Constructor;
    var parent=constructor.Kind==HandleKind.MemberReference ? reader.GetMemberReference((MemberReferenceHandle)constructor).Parent : reader.GetMethodDefinition((MethodDefinitionHandle)constructor).GetDeclaringType();
    return parent.Kind switch
    {
        HandleKind.TypeReference => reader.GetString(reader.GetTypeReference((TypeReferenceHandle)parent).Namespace)+"."+reader.GetString(reader.GetTypeReference((TypeReferenceHandle)parent).Name),
        HandleKind.TypeDefinition => reader.GetString(reader.GetTypeDefinition((TypeDefinitionHandle)parent).Namespace)+"."+reader.GetString(reader.GetTypeDefinition((TypeDefinitionHandle)parent).Name),
        _ => parent.Kind.ToString(),
    };
}
JsonArray Attributes(CustomAttributeHandleCollection handles)=>new(handles.Select(handle=>(JsonNode)new JsonObject{["name"]=AttributeName(handle),["blob"]=Convert.ToHexString(reader.GetBlobBytes(reader.GetCustomAttribute(handle).Value))}).ToArray());
var type=reader.TypeDefinitions.Select(reader.GetTypeDefinition).Single(type=>reader.GetString(type.Namespace)=="System.Windows.Media"&&reader.GetString(type.Name)=="TextEffect");
var fields=new JsonArray(type.GetFields().Select(reader.GetFieldDefinition).Select(field=>(JsonNode)new JsonObject{["name"]=reader.GetString(field.Name),["attributes"]=Attributes(field.GetCustomAttributes())}).ToArray());
var properties=new JsonArray(type.GetProperties().Select(reader.GetPropertyDefinition).Select(property=>(JsonNode)new JsonObject{["name"]=reader.GetString(property.Name),["attributes"]=Attributes(property.GetCustomAttributes())}).ToArray());
var methods=new JsonArray(type.GetMethods().Select(reader.GetMethodDefinition).Where(method=>new[]{".ctor","get_Clip","set_Clip","get_Transform","set_Transform","get_Foreground","set_Foreground","Clone","CloneCurrentValue","CreateInstanceCore"}.Contains(reader.GetString(method.Name))).Select(method=>(JsonNode)new JsonObject{["name"]=reader.GetString(method.Name),["attributes"]=Attributes(method.GetCustomAttributes()),["parameters"]=new JsonArray(method.GetParameters().Select(reader.GetParameter).Select(parameter=>(JsonNode)new JsonObject{["sequence"]=parameter.SequenceNumber,["name"]=reader.GetString(parameter.Name),["attributes"]=Attributes(parameter.GetCustomAttributes())}).ToArray())}).ToArray());
Console.WriteLine(new JsonObject{["referenceVersion"]="10.0.13",["referenceSha256"]=Convert.ToHexStringLower(SHA256.HashData(File.ReadAllBytes(path))),["type"]="System.Windows.Media.TextEffect",["attributes"]=Attributes(type.GetCustomAttributes()),["fields"]=fields,["properties"]=properties,["methods"]=methods}.ToJsonString(new JsonSerializerOptions{WriteIndented=true}));
