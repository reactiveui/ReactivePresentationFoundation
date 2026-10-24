using System.Collections.Immutable;
using System.Reflection;
using System.Reflection.Metadata;
using System.Reflection.PortableExecutable;

var before = ReadSurface(args[0]);
var after = ReadSurface(args[1]);
Console.WriteLine($"before={before.Length}|after={after.Length}|equal={before.SequenceEqual(after)}");
foreach (var line in before.Except(after)) Console.WriteLine("removed|" + line);
foreach (var line in after.Except(before)) Console.WriteLine("added|" + line);
return before.SequenceEqual(after) ? 0 : 1;

static string[] ReadSurface(string path)
{
    using var file = File.OpenRead(path);
    using var pe = new PEReader(file);
    var reader = pe.GetMetadataReader();
    var provider = new Signatures();
    var output = new List<string>();
    foreach (var handle in reader.TypeDefinitions)
    {
        var type = reader.GetTypeDefinition(handle);
        var visibility = type.Attributes & TypeAttributes.VisibilityMask;
        if (visibility != TypeAttributes.Public && visibility != TypeAttributes.NestedPublic && visibility != TypeAttributes.NestedFamily && visibility != TypeAttributes.NestedFamORAssem) continue;
        if (!IsVisibleType(reader, handle)) continue;
        var name = provider.GetTypeFromDefinition(reader, handle, 0);
        output.Add($"type|{name}|{type.Attributes}");
        foreach (var methodHandle in type.GetMethods())
        {
            var method = reader.GetMethodDefinition(methodHandle);
            var access = method.Attributes & MethodAttributes.MemberAccessMask;
            if (access != MethodAttributes.Public && access != MethodAttributes.Family && access != MethodAttributes.FamORAssem) continue;
            var signature = method.DecodeSignature(provider, (object?)null);
            output.Add($"method|{name}|{reader.GetString(method.Name)}|{method.Attributes}|{signature.Header}|{signature.GenericParameterCount}|{signature.ReturnType}|{string.Join(",", signature.ParameterTypes)}");
        }
        foreach (var fieldHandle in type.GetFields())
        {
            var field = reader.GetFieldDefinition(fieldHandle);
            var access = field.Attributes & FieldAttributes.FieldAccessMask;
            if (access != FieldAttributes.Public && access != FieldAttributes.Family && access != FieldAttributes.FamORAssem) continue;
            output.Add($"field|{name}|{reader.GetString(field.Name)}|{field.Attributes}|{field.DecodeSignature(provider, (object?)null)}");
        }
    }
    return output.OrderBy(x => x, StringComparer.Ordinal).ToArray();
}

static bool IsVisibleType(MetadataReader reader, TypeDefinitionHandle handle)
{
    var type = reader.GetTypeDefinition(handle);
    var visibility = type.Attributes & TypeAttributes.VisibilityMask;
    var declaring = type.GetDeclaringType();
    return declaring.IsNil ? visibility == TypeAttributes.Public :
        (visibility == TypeAttributes.NestedPublic || visibility == TypeAttributes.NestedFamily || visibility == TypeAttributes.NestedFamORAssem) && IsVisibleType(reader, declaring);
}

sealed class Signatures : ISignatureTypeProvider<string, object?>
{
    public string GetArrayType(string element, ArrayShape shape) => element + "[" + new string(',', shape.Rank - 1) + "]";
    public string GetByReferenceType(string element) => element + "&";
    public string GetFunctionPointerType(MethodSignature<string> signature) => signature.ReturnType + "*(" + string.Join(",", signature.ParameterTypes) + ")";
    public string GetGenericInstantiation(string generic, ImmutableArray<string> arguments) => generic + "<" + string.Join(",", arguments) + ">";
    public string GetGenericMethodParameter(object? context, int index) => "!!" + index;
    public string GetGenericTypeParameter(object? context, int index) => "!" + index;
    public string GetModifiedType(string modifier, string type, bool required) => type + (required ? " modreq(" : " modopt(") + modifier + ")";
    public string GetPinnedType(string element) => element + " pinned";
    public string GetPointerType(string element) => element + "*";
    public string GetPrimitiveType(PrimitiveTypeCode code) => code.ToString();
    public string GetSZArrayType(string element) => element + "[]";
    public string GetTypeFromDefinition(MetadataReader reader, TypeDefinitionHandle handle, byte kind)
    {
        var type = reader.GetTypeDefinition(handle);
        var declaring = type.GetDeclaringType();
        return declaring.IsNil ? reader.GetString(type.Namespace) + "." + reader.GetString(type.Name) : GetTypeFromDefinition(reader, declaring, kind) + "+" + reader.GetString(type.Name);
    }
    public string GetTypeFromReference(MetadataReader reader, TypeReferenceHandle handle, byte kind)
    {
        var type = reader.GetTypeReference(handle);
        return type.ResolutionScope.Kind == HandleKind.TypeReference ? GetTypeFromReference(reader, (TypeReferenceHandle)type.ResolutionScope, kind) + "+" + reader.GetString(type.Name) : reader.GetString(type.Namespace) + "." + reader.GetString(type.Name);
    }
    public string GetTypeFromSpecification(MetadataReader reader, object? context, TypeSpecificationHandle handle, byte kind) => reader.GetTypeSpecification(handle).DecodeSignature(this, context);
}
