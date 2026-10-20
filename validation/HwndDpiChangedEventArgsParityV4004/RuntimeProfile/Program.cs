using System.Reflection.Metadata;
using System.Reflection.PortableExecutable;
using System.Security.Cryptography;
using System.Text.Json;

if (args.Length != 2)
{
    Console.Error.WriteLine("usage: RuntimeProfile <assembly> <type>");
    return 64;
}

var path = Path.GetFullPath(args[0]);
using var stream = File.OpenRead(path);
using var pe = new PEReader(stream);
var reader = pe.GetMetadataReader();
var requested = args[1];
var typeHandle = reader.TypeDefinitions.Single(handle => FullName(reader, handle) == requested);
var type = reader.GetTypeDefinition(typeHandle);
var module = reader.GetModuleDefinition();
var assembly = reader.GetAssemblyDefinition();

var result = new
{
    path,
    sha256 = Convert.ToHexStringLower(SHA256.HashData(File.ReadAllBytes(path))),
    mvid = reader.GetGuid(module.Mvid),
    assembly = new
    {
        name = reader.GetString(assembly.Name),
        version = assembly.Version.ToString(),
        culture = assembly.Culture.IsNil ? "neutral" : reader.GetString(assembly.Culture),
        publicKey = Convert.ToHexStringLower(reader.GetBlobBytes(assembly.PublicKey)),
    },
    type = new
    {
        name = requested,
        flags = type.Attributes.ToString(),
        fields = type.GetFields().Select(handle =>
        {
            var field = reader.GetFieldDefinition(handle);
            return new
            {
                name = reader.GetString(field.Name),
                flags = field.Attributes.ToString(),
                signature = Convert.ToHexString(reader.GetBlobBytes(field.Signature)),
                attributes = AttributeNames(reader, field.GetCustomAttributes()),
            };
        }).ToArray(),
        methods = type.GetMethods().Select(handle =>
        {
            var method = reader.GetMethodDefinition(handle);
            return new
            {
                name = reader.GetString(method.Name),
                flags = method.Attributes.ToString(),
                implementation = method.ImplAttributes.ToString(),
                signature = Convert.ToHexString(reader.GetBlobBytes(method.Signature)),
                parameters = method.GetParameters().Select(parameterHandle =>
                {
                    var parameter = reader.GetParameter(parameterHandle);
                    return new
                    {
                        sequence = parameter.SequenceNumber,
                        name = reader.GetString(parameter.Name),
                        flags = parameter.Attributes.ToString(),
                        attributes = AttributeNames(reader, parameter.GetCustomAttributes()),
                    };
                }).ToArray(),
                attributes = AttributeNames(reader, method.GetCustomAttributes()),
                rva = method.RelativeVirtualAddress,
                il = method.RelativeVirtualAddress == 0
                    ? null
                    : Convert.ToHexString(pe.GetMethodBody(method.RelativeVirtualAddress).GetILBytes()!),
            };
        }).ToArray(),
        properties = type.GetProperties().Select(handle =>
        {
            var property = reader.GetPropertyDefinition(handle);
            var accessors = property.GetAccessors();
            return new
            {
                name = reader.GetString(property.Name),
                flags = property.Attributes.ToString(),
                signature = Convert.ToHexString(reader.GetBlobBytes(property.Signature)),
                getter = MethodName(reader, accessors.Getter),
                setter = MethodName(reader, accessors.Setter),
                attributes = AttributeNames(reader, property.GetCustomAttributes()),
            };
        }).ToArray(),
    },
};

Console.WriteLine(JsonSerializer.Serialize(result, new JsonSerializerOptions { WriteIndented = true }));
return 0;

static string FullName(MetadataReader reader, TypeDefinitionHandle handle)
{
    var type = reader.GetTypeDefinition(handle);
    var name = reader.GetString(type.Name);
    var typeNamespace = reader.GetString(type.Namespace);
    return string.IsNullOrEmpty(typeNamespace) ? name : typeNamespace + "." + name;
}

static string? MethodName(MetadataReader reader, MethodDefinitionHandle handle) =>
    handle.IsNil ? null : reader.GetString(reader.GetMethodDefinition(handle).Name);

static string[] AttributeNames(MetadataReader reader, CustomAttributeHandleCollection handles) =>
    handles.Select(handle => AttributeName(reader, reader.GetCustomAttribute(handle).Constructor)).ToArray();

static string AttributeName(MetadataReader reader, EntityHandle constructor)
{
    EntityHandle parent = constructor.Kind switch
    {
        HandleKind.MethodDefinition => reader.GetMethodDefinition((MethodDefinitionHandle)constructor).GetDeclaringType(),
        HandleKind.MemberReference => reader.GetMemberReference((MemberReferenceHandle)constructor).Parent,
        _ => default,
    };

    return parent.Kind switch
    {
        HandleKind.TypeDefinition => FullName(reader, (TypeDefinitionHandle)parent),
        HandleKind.TypeReference => TypeReferenceName(reader, (TypeReferenceHandle)parent),
        _ => parent.Kind.ToString(),
    };
}

static string TypeReferenceName(MetadataReader reader, TypeReferenceHandle handle)
{
    var type = reader.GetTypeReference(handle);
    var name = reader.GetString(type.Name);
    var typeNamespace = reader.GetString(type.Namespace);
    return string.IsNullOrEmpty(typeNamespace) ? name : typeNamespace + "." + name;
}
