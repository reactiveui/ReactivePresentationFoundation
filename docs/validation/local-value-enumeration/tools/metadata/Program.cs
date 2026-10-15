using System.Reflection;
using System.Reflection.Metadata;
using System.Reflection.PortableExecutable;
using System.Collections.Immutable;
using System.Text.Json;
using var stream = File.OpenRead(args[0]);
using var pe = new PEReader(stream);
var reader = pe.GetMetadataReader();
var provider = new Types();
var types = new List<object>();
foreach (var handle in reader.TypeDefinitions)
{
    var type = reader.GetTypeDefinition(handle);
    var name = provider.GetTypeFromDefinition(reader, handle, 0);
    if (name is not ("System.Windows.LocalValueEntry" or "System.Windows.LocalValueEnumerator" or "System.Windows.DependencyObject")) continue;
    var methods = new List<object>();
    foreach (var methodHandle in type.GetMethods())
    {
        var method = reader.GetMethodDefinition(methodHandle);
        var methodName = reader.GetString(method.Name);
        if (name == "System.Windows.DependencyObject" && methodName != "GetLocalValueEnumerator") continue;
        if ((method.Attributes & MethodAttributes.MemberAccessMask) != MethodAttributes.Public && methodName != "System.Collections.IEnumerator.get_Current") continue;
        var signature = method.DecodeSignature(provider, (object?)null);
        methods.Add(new { name = methodName, isPublic = (method.Attributes & MethodAttributes.MemberAccessMask) == MethodAttributes.Public, isStatic = method.Attributes.HasFlag(MethodAttributes.Static), result = signature.ReturnType, parameters = signature.ParameterTypes });
    }
    var interfaces = type.GetInterfaceImplementations().Select(h => provider.Name(reader, reader.GetInterfaceImplementation(h).Interface)).ToArray();
    types.Add(new { name, isPublic = type.Attributes.HasFlag(TypeAttributes.Public), baseType = provider.Name(reader, type.BaseType), interfaces, methods });
}
File.WriteAllText(args[1], JsonSerializer.Serialize(types, new JsonSerializerOptions { WriteIndented = true }));
sealed class Types : ISignatureTypeProvider<string, object?>
{
    public string Name(MetadataReader r, EntityHandle h) => h.Kind switch { HandleKind.TypeDefinition => GetTypeFromDefinition(r, (TypeDefinitionHandle)h, 0), HandleKind.TypeReference => GetTypeFromReference(r, (TypeReferenceHandle)h, 0), HandleKind.TypeSpecification => GetTypeFromSpecification(r, null, (TypeSpecificationHandle)h, 0), _ => h.Kind.ToString() };
    public string GetTypeFromDefinition(MetadataReader r, TypeDefinitionHandle h, byte rawTypeKind) { var t=r.GetTypeDefinition(h); return r.GetString(t.Namespace)+"."+r.GetString(t.Name); }
    public string GetTypeFromReference(MetadataReader r, TypeReferenceHandle h, byte rawTypeKind) { var t=r.GetTypeReference(h); return r.GetString(t.Namespace)+"."+r.GetString(t.Name); }
    public string GetTypeFromSpecification(MetadataReader r, object? c, TypeSpecificationHandle h, byte k) => r.GetTypeSpecification(h).DecodeSignature(this,c);
    public string GetPrimitiveType(PrimitiveTypeCode c) => c.ToString();
    public string GetArrayType(string e, ArrayShape s) => e+"["+s.Rank+"]";
    public string GetSZArrayType(string e) => e+"[]";
    public string GetByReferenceType(string e) => e+"&";
    public string GetPointerType(string e) => e+"*";
    public string GetPinnedType(string e) => e;
    public string GetModifiedType(string m, string e, bool required) => e;
    public string GetGenericInstantiation(string t, ImmutableArray<string> a) => t+"<"+string.Join(",",a)+">";
    public string GetGenericMethodParameter(object? c, int i) => "!!"+i;
    public string GetGenericTypeParameter(object? c, int i) => "!"+i;
    public string GetFunctionPointerType(MethodSignature<string> s) => "fn";
}
