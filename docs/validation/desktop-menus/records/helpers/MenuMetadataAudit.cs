using System.Collections.Immutable;
using System.Reflection;
using System.Reflection.Metadata;
using System.Reflection.PortableExecutable;
using System.Security.Cryptography;
using System.Text.Json;

var types = new[] { "System.Windows.Controls.Primitives.MenuBase", "System.Windows.Controls.Menu", "System.Windows.Controls.MenuItem" };
var reference = Read(args[0], true);
var product = Read(args[1], false);
var result = types.Select(name => new
{
    Type = name,
    ReferenceBase = reference[name].Base,
    ProductBase = product[name].Base,
    MissingDeclaredSignatures = reference[name].Members.Except(product[name].Members).Order(StringComparer.Ordinal).ToArray(),
    AdditiveDeclaredSignatures = product[name].Members.Except(reference[name].Members).Order(StringComparer.Ordinal).ToArray(),
    SharedDeclaredSignatures = product[name].Members.Intersect(reference[name].Members).Order(StringComparer.Ordinal).ToArray(),
}).ToArray();
File.WriteAllText(args[2], JsonSerializer.Serialize(new
{
    Scope = "Metadata-only declared public/protected signature comparison. No method bodies read; no target assembly loaded or executed. Types remain partial.",
    ReferencePath = Path.GetFullPath(args[0]), ReferenceSha256 = Convert.ToHexStringLower(SHA256.HashData(File.ReadAllBytes(args[0]))),
    ProductPath = Path.GetFullPath(args[1]), ProductSha256 = Convert.ToHexStringLower(SHA256.HashData(File.ReadAllBytes(args[1]))),
    Types = result,
}, new JsonSerializerOptions { WriteIndented = true }));
if (result.Any(t => t.ReferenceBase != t.ProductBase)) return 1;
return 0;

Dictionary<string, (string Base, HashSet<string> Members)> Read(string path, bool requireReference)
{
    using var stream = File.OpenRead(path);
    using var pe = new PEReader(stream);
    var reader = pe.GetMetadataReader();
    var provider = new Names();
    if (requireReference && !reader.CustomAttributes.Any(handle =>
    {
        var attribute = reader.GetCustomAttribute(handle);
        return attribute.Constructor.Kind == HandleKind.MemberReference &&
            provider.Name(reader, reader.GetMemberReference((MemberReferenceHandle)attribute.Constructor).Parent) == "System.Runtime.CompilerServices.ReferenceAssemblyAttribute";
    })) throw new InvalidDataException("ReferenceAssemblyAttribute is required.");
    var results = new Dictionary<string, (string, HashSet<string>)>(StringComparer.Ordinal);
    foreach (var handle in reader.TypeDefinitions)
    {
        var type = reader.GetTypeDefinition(handle);
        var name = provider.Name(reader, handle);
        if (!types.Contains(name)) continue;
        var members = new HashSet<string>(StringComparer.Ordinal);
        foreach (var member in type.GetMethods())
        {
            var method = reader.GetMethodDefinition(member);
            var access = method.Attributes & MethodAttributes.MemberAccessMask;
            if (access is not (MethodAttributes.Public or MethodAttributes.Family or MethodAttributes.FamORAssem)) continue;
            var signature = method.DecodeSignature(provider, (object?)null);
            members.Add($"method {reader.GetString(method.Name)}({string.Join(",", signature.ParameterTypes)}) -> {signature.ReturnType}");
        }
        foreach (var member in type.GetFields())
        {
            var field = reader.GetFieldDefinition(member);
            var access = field.Attributes & FieldAttributes.FieldAccessMask;
            if (access is FieldAttributes.Public or FieldAttributes.Family or FieldAttributes.FamORAssem)
                members.Add($"field {reader.GetString(field.Name)} : {field.DecodeSignature(provider, (object?)null)}");
        }
        results.Add(name, (provider.Name(reader, type.BaseType), members));
    }
    return results;
}

sealed class Names : ISignatureTypeProvider<string, object?>
{
    public string Name(MetadataReader r, EntityHandle h) => h.Kind switch
    {
        HandleKind.TypeDefinition => GetTypeFromDefinition(r, (TypeDefinitionHandle)h, 0),
        HandleKind.TypeReference => GetTypeFromReference(r, (TypeReferenceHandle)h, 0),
        HandleKind.TypeSpecification => GetTypeFromSpecification(r, null, (TypeSpecificationHandle)h, 0),
        _ => h.IsNil ? "" : throw new InvalidDataException("Unsupported metadata type handle."),
    };
    public string GetTypeFromDefinition(MetadataReader r, TypeDefinitionHandle h, byte k) { var t = r.GetTypeDefinition(h); return r.GetString(t.Namespace) + "." + r.GetString(t.Name); }
    public string GetTypeFromReference(MetadataReader r, TypeReferenceHandle h, byte k) { var t = r.GetTypeReference(h); return r.GetString(t.Namespace) + "." + r.GetString(t.Name); }
    public string GetTypeFromSpecification(MetadataReader r, object? c, TypeSpecificationHandle h, byte k) => r.GetTypeSpecification(h).DecodeSignature(this, c);
    public string GetPrimitiveType(PrimitiveTypeCode c) => "System." + c;
    public string GetSZArrayType(string e) => e + "[]";
    public string GetArrayType(string e, ArrayShape s) => e + "[" + new string(',', s.Rank - 1) + "]";
    public string GetByReferenceType(string e) => e + "&";
    public string GetPointerType(string e) => e + "*";
    public string GetPinnedType(string e) => e;
    public string GetGenericInstantiation(string g, ImmutableArray<string> a) => g + "<" + string.Join(",", a) + ">";
    public string GetGenericMethodParameter(object? c, int i) => "!!" + i;
    public string GetGenericTypeParameter(object? c, int i) => "!" + i;
    public string GetModifiedType(string m, string t, bool r) => t + (r ? " modreq(" : " modopt(") + m + ")";
    public string GetFunctionPointerType(MethodSignature<string> s) => "fn(" + string.Join(",", s.ParameterTypes) + ")->" + s.ReturnType;
}
