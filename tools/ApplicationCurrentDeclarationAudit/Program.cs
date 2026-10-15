// Independently authored declaration-only check. Reads metadata, never method bodies or WPF implementation.
using System.Collections.Immutable;
using System.Reflection;
using System.Reflection.Metadata;
using System.Reflection.PortableExecutable;
using System.Security.Cryptography;
using System.Text.Json;

if (args.Length > 0 && args[0] == "--capture-evidence")
{
    return EvidenceCapture.Run(args[1..]);
}

if (args.Length != 3)
{
    throw new ArgumentException("Supply exact WPF reference, original RPF and proposed RPF PresentationFramework paths.");
}

var descriptions = args.Select(Describe).ToArray();
var shapeMatches = descriptions[0].ReferenceAssembly && descriptions.All(description => description.Constructor == descriptions[0].Constructor && description.CurrentGetter == descriptions[0].CurrentGetter);
Console.WriteLine(JsonSerializer.Serialize(new { scope = "Declaration metadata only: public parameterless constructor and public static Current getter; no method bodies, runtime WPF execution or full Application parity", shapeMatches, descriptions }, new JsonSerializerOptions { WriteIndented = true }));
return shapeMatches ? 0 : 1;

static Description Describe(string path)
{
    using var stream = File.OpenRead(path);
    using var pe = new PEReader(stream);
    var reader = pe.GetMetadataReader();
    var application = reader.TypeDefinitions.Single(handle => Name(reader, handle) == "System.Windows.Application");
    var type = reader.GetTypeDefinition(application);
    var names = new SignatureNames();
    var selected = type.GetMethods().Select(reader.GetMethodDefinition).Where(method => reader.GetString(method.Name) is ".ctor" or "get_Current").ToArray();
    var constructor = selected.Single(method => reader.GetString(method.Name) == ".ctor" && method.DecodeSignature(names, (object?)null).ParameterTypes.Length == 0);
    var getter = selected.Single(method => reader.GetString(method.Name) == "get_Current");
    return new(Path.GetFullPath(path), Convert.ToHexStringLower(SHA256.HashData(File.ReadAllBytes(path))),
        Shape(reader, names, constructor), Shape(reader, names, getter),
        type.BaseType.Kind == HandleKind.TypeReference ? names.GetTypeFromReference(reader, (TypeReferenceHandle)type.BaseType, 0) : type.BaseType.Kind.ToString(),
        reader.CustomAttributes.Select(reader.GetCustomAttribute).Any(attribute => AttributeName(reader, attribute) == "System.Runtime.CompilerServices.ReferenceAssemblyAttribute"));
}

static string Name(MetadataReader reader, TypeDefinitionHandle handle)
{
    var type = reader.GetTypeDefinition(handle);
    return reader.GetString(type.Namespace) + "." + reader.GetString(type.Name);
}

static string AttributeName(MetadataReader reader, CustomAttribute attribute)
{
    if (attribute.Constructor.Kind != HandleKind.MemberReference)
    {
        return string.Empty;
    }

    var parent = reader.GetMemberReference((MemberReferenceHandle)attribute.Constructor).Parent;
    return parent.Kind == HandleKind.TypeReference ? new SignatureNames().GetTypeFromReference(reader, (TypeReferenceHandle)parent, 0) : string.Empty;
}

static string Shape(MetadataReader reader, SignatureNames names, MethodDefinition method)
{
    var signature = method.DecodeSignature(names, (object?)null);
    return $"{method.Attributes & MethodAttributes.MemberAccessMask} {(method.Attributes.HasFlag(MethodAttributes.Static) ? "static" : "instance")} {signature.ReturnType} {reader.GetString(method.Name)}({string.Join(",", signature.ParameterTypes)})";
}

internal sealed record Description(string Path, string Sha256, string Constructor, string CurrentGetter, string BaseType, bool ReferenceAssembly);

internal sealed class SignatureNames : ISignatureTypeProvider<string, object?>
{
    public string GetArrayType(string elementType, ArrayShape shape) => elementType + "[" + new string(',', shape.Rank - 1) + "]";
    public string GetByReferenceType(string elementType) => elementType + "&";
    public string GetFunctionPointerType(MethodSignature<string> signature) => "function-pointer";
    public string GetGenericInstantiation(string genericType, ImmutableArray<string> typeArguments) => genericType + "<" + string.Join(",", typeArguments) + ">";
    public string GetGenericMethodParameter(object? genericContext, int index) => "!!" + index;
    public string GetGenericTypeParameter(object? genericContext, int index) => "!" + index;
    public string GetModifiedType(string modifier, string unmodifiedType, bool isRequired) => unmodifiedType + " " + (isRequired ? "modreq" : "modopt") + "(" + modifier + ")";
    public string GetPinnedType(string elementType) => elementType + " pinned";
    public string GetPointerType(string elementType) => elementType + "*";
    public string GetPrimitiveType(PrimitiveTypeCode typeCode) => typeCode.ToString();
    public string GetSZArrayType(string elementType) => elementType + "[]";
    public string GetTypeFromDefinition(MetadataReader reader, TypeDefinitionHandle handle, byte rawTypeKind)
    {
        var type = reader.GetTypeDefinition(handle);
        return reader.GetString(type.Namespace) + "." + reader.GetString(type.Name);
    }
    public string GetTypeFromReference(MetadataReader reader, TypeReferenceHandle handle, byte rawTypeKind)
    {
        var type = reader.GetTypeReference(handle);
        return reader.GetString(type.Namespace) + "." + reader.GetString(type.Name);
    }
    public string GetTypeFromSpecification(MetadataReader reader, object? genericContext, TypeSpecificationHandle handle, byte rawTypeKind) => reader.GetTypeSpecification(handle).DecodeSignature(this, genericContext);
}
