using System.Reflection;
using System.Reflection.Metadata;
using System.Reflection.PortableExecutable;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;

if (args[0] == "--compare")
{
    var expected = Normalize(args[1]);
    var actual = Normalize(args[2]);
    File.WriteAllText(args[3] + "-reference-declaration.json", expected);
    File.WriteAllText(args[3] + "-actor-declaration.json", actual);
    Console.WriteLine(expected == actual ? "PASS: canonical public declarations including attribute constructor signatures match." : "FAIL: canonical public declarations differ.");
    Environment.ExitCode = expected == actual ? 0 : 1;
    return;
}

string[] wanted = ["System.Windows.Int32Rect", "System.Windows.Int32RectConverter", "System.Windows.Converters.Int32RectValueSerializer"];
var records = new List<object>();
var scopes = new List<object>();
foreach (var path in args)
{
    using var input = File.OpenRead(path);
    using var pe = new PEReader(input);
    var reader = pe.GetMetadataReader();
    var assembly = reader.GetString(reader.GetAssemblyDefinition().Name);
    scopes.Add(new { assembly, assemblyReferences = reader.AssemblyReferences.Select(h => { var reference = reader.GetAssemblyReference(h); return new { name = reader.GetString(reference.Name), version = reference.Version.ToString() }; }).ToArray(), assemblyAttributes = ReadAttributes(reader, reader.GetAssemblyDefinition().GetCustomAttributes()), moduleAttributes = ReadAttributes(reader, reader.GetModuleDefinition().GetCustomAttributes()) });
    foreach (var handle in reader.TypeDefinitions)
    {
        var type = reader.GetTypeDefinition(handle);
        var name = reader.GetString(type.Namespace) + "." + reader.GetString(type.Name);
        if (!wanted.Contains(name, StringComparer.Ordinal)) continue;
        var attributes = new List<object>();
        foreach (var attributeHandle in type.GetCustomAttributes())
        {
            var attribute = reader.GetCustomAttribute(attributeHandle);
            var constructor = attribute.Constructor.Kind == HandleKind.MemberReference
                ? reader.GetMemberReference((MemberReferenceHandle)attribute.Constructor).Parent : default;
            var attributeName = EntityName(reader, constructor);
            if (attributeName is not ("System.AttributeUsageAttribute" or "System.Windows.Markup.ContentPropertyAttribute" or "System.Windows.LocalizabilityAttribute")) continue;
            var blob = reader.GetBlobBytes(attribute.Value);
            attributes.Add(new { name = attributeName, blobHex = Convert.ToHexStringLower(blob), usage = attributeName == "System.AttributeUsageAttribute" ? DecodeUsage(blob) : null });
        }

        var constants = new List<object>();
        foreach (var fieldHandle in type.GetFields())
        {
            var field = reader.GetFieldDefinition(fieldHandle);
            if ((field.Attributes & FieldAttributes.FieldAccessMask) != FieldAttributes.Public || field.GetDefaultValue().IsNil) continue;
            var constant = reader.GetConstant(field.GetDefaultValue());
            var bytes = reader.GetBlobBytes(constant.Value);
            if (constant.TypeCode != ConstantTypeCode.Int32) throw new InvalidDataException("Unexpected enum constant storage.");
            constants.Add(new { name = reader.GetString(field.Name), value = BitConverter.ToInt32(bytes), blobHex = Convert.ToHexStringLower(bytes) });
        }

        var fields = type.GetFields().Select(h => reader.GetFieldDefinition(h)).Where(f => (f.Attributes & FieldAttributes.FieldAccessMask) is FieldAttributes.Public or FieldAttributes.Family or FieldAttributes.FamORAssem).Select(f => new { name = reader.GetString(f.Name), flags = f.Attributes.ToString(), signature = f.DecodeSignature(new SignatureNames(), (object?)null), attributes = ReadAttributes(reader, f.GetCustomAttributes()) }).ToArray();
        var properties = new List<object>();
        foreach (var propertyHandle in type.GetProperties())
        {
            var property = reader.GetPropertyDefinition(propertyHandle);
            
            var accessors = property.GetAccessors();
            if (accessors.Getter.IsNil || (reader.GetMethodDefinition(accessors.Getter).Attributes & MethodAttributes.MemberAccessMask) != MethodAttributes.Public) continue;
            properties.Add(new { name = reader.GetString(property.Name), attributes = ReadAttributes(reader, property.GetCustomAttributes()), getter = ReadMethod(reader, accessors.Getter), setter = ReadMethod(reader, accessors.Setter) });
        }
        var methods = type.GetMethods().Select(h => reader.GetMethodDefinition(h)).Where(m => (m.Attributes & MethodAttributes.MemberAccessMask) is MethodAttributes.Public or MethodAttributes.Family or MethodAttributes.FamORAssem || reader.GetString(m.Name) == "System.IFormattable.ToString").Select(m => new { name = reader.GetString(m.Name), flags = m.Attributes.ToString(), decodedSignature = DecodeMethod(reader, m), attributes = ReadAttributes(reader, m.GetCustomAttributes()), parameters = m.GetParameters().Select(p => { var parameter = reader.GetParameter(p); return new { sequence = parameter.SequenceNumber, name = reader.GetString(parameter.Name), flags = parameter.Attributes.ToString(), attributes = ReadAttributes(reader, parameter.GetCustomAttributes()) }; }).ToArray() }).ToArray();
        var layout = type.GetLayout();
        records.Add(new { type = name, assembly, path = Path.GetFullPath(path), sha256 = Convert.ToHexStringLower(SHA256.HashData(File.ReadAllBytes(path))), baseType = EntityName(reader, type.BaseType), metadataFlags = type.Attributes.ToString(), layout = new { layout.PackingSize, layout.Size }, interfaces = type.GetInterfaceImplementations().Select(h => EntityName(reader, reader.GetInterfaceImplementation(h).Interface)).ToArray(), attributes = ReadAttributes(reader, type.GetCustomAttributes()), constants, fields, properties, methods });
    }
}

Console.WriteLine(JsonSerializer.Serialize(new { scope = "Public declaration, interface map declaration, attribute constructor, NRT, and reference-stub layout metadata only; no target assembly load, private field inspection or method body reads", scopes, records }, new JsonSerializerOptions { WriteIndented = true }));

static string EntityName(MetadataReader reader, EntityHandle handle)
{
    if (handle.Kind == HandleKind.TypeReference)
    {
        var reference = reader.GetTypeReference((TypeReferenceHandle)handle);
        return reader.GetString(reference.Namespace) + "." + reader.GetString(reference.Name);
    }

    if (handle.Kind == HandleKind.TypeDefinition) { var type = reader.GetTypeDefinition((TypeDefinitionHandle)handle); return reader.GetString(type.Namespace) + "." + reader.GetString(type.Name); }
    return handle.IsNil ? "" : throw new InvalidDataException("Unexpected attribute constructor owner.");
}

static object[] ReadAttributes(MetadataReader reader, CustomAttributeHandleCollection handles) => handles.Select(h => { var attr = reader.GetCustomAttribute(h); var owner = attr.Constructor.Kind == HandleKind.MemberReference ? reader.GetMemberReference((MemberReferenceHandle)attr.Constructor).Parent : reader.GetMethodDefinition((MethodDefinitionHandle)attr.Constructor).GetDeclaringType(); var signature = attr.Constructor.Kind == HandleKind.MemberReference ? reader.GetMemberReference((MemberReferenceHandle)attr.Constructor).DecodeMethodSignature(new SignatureNames(), (object?)null) : reader.GetMethodDefinition((MethodDefinitionHandle)attr.Constructor).DecodeSignature(new SignatureNames(), (object?)null); var name = EntityName(reader, owner); var blob = reader.GetBlobBytes(attr.Value); return (object)new { name, constructorParameters = signature.ParameterTypes.ToArray(), blobHex = Convert.ToHexStringLower(blob), usage = name == "System.AttributeUsageAttribute" ? DecodeUsage(blob) : null }; }).ToArray();

static object? ReadMethod(MetadataReader reader, MethodDefinitionHandle handle)
{
    if (handle.IsNil) return null;
    var method = reader.GetMethodDefinition(handle);
    return new { name = reader.GetString(method.Name), flags = method.Attributes.ToString(), decodedSignature = DecodeMethod(reader, method), attributes = ReadAttributes(reader, method.GetCustomAttributes()), parameters = method.GetParameters().Select(h => { var p = reader.GetParameter(h); return new { sequence = p.SequenceNumber, name = reader.GetString(p.Name), flags = p.Attributes.ToString(), attributes = ReadAttributes(reader, p.GetCustomAttributes()) }; }).ToArray() };
}

static string Normalize(string path)
{
    var records = JsonNode.Parse(File.ReadAllText(path))!["records"]!.AsArray();
    foreach (var node in records)
    {
        var record = node!.AsObject();
        record["packingSize"] = record["layout"]!["PackingSize"]!.DeepClone();
        foreach (var key in new[] { "assembly", "path", "sha256", "layout" }) record.Remove(key);
        foreach (var key in new[] { "methods", "properties", "attributes", "fields" })
        {
            var sorted = record[key]!.AsArray().Select(n => n!.DeepClone()).OrderBy(n => n["name"]?.GetValue<string>(), StringComparer.Ordinal).ThenBy(n => n.ToJsonString(), StringComparer.Ordinal).ToArray();
            record[key] = new JsonArray(sorted);
        }
    }
    return new JsonArray(records.Select(n => n!.DeepClone()).OrderBy(n => n["type"]!.GetValue<string>(), StringComparer.Ordinal).ToArray()).ToJsonString(new JsonSerializerOptions { WriteIndented = true });
}

static object DecodeUsage(byte[] blob)
{
    if (blob.Length < 8 || BitConverter.ToUInt16(blob) != 1) throw new InvalidDataException("Invalid public AttributeUsage blob.");
    var targets = BitConverter.ToInt32(blob, 2);
    var count = BitConverter.ToUInt16(blob, 6);
    var position = 8;
    var named = new Dictionary<string, bool>(StringComparer.Ordinal);
    for (var index = 0; index < count; index++)
    {
        if (position + 3 > blob.Length || blob[position++] != 0x54 || blob[position++] != 0x02) throw new InvalidDataException("Unexpected AttributeUsage named argument.");
        var length = blob[position++];
        if (length >= 0x80 || position + length + 1 > blob.Length) throw new InvalidDataException("Unexpected AttributeUsage property encoding.");
        var name = Encoding.UTF8.GetString(blob, position, length);
        position += length;
        named.Add(name, blob[position++] != 0);
    }

    if (position != blob.Length) throw new InvalidDataException("Trailing AttributeUsage bytes.");
    return new { targets, targetNames = ((AttributeTargets)targets).ToString(), explicitNamedArguments = named, inherited = named.GetValueOrDefault("Inherited", true), allowMultiple = named.GetValueOrDefault("AllowMultiple", false) };
}

static object DecodeMethod(MetadataReader reader, MethodDefinition method)
{
    var signature = method.DecodeSignature(new SignatureNames(), (object?)null);
    return new { header = signature.Header.RawValue, signature.GenericParameterCount, signature.RequiredParameterCount, signature.ReturnType, parameters = signature.ParameterTypes.ToArray() };
}
sealed class SignatureNames : ISignatureTypeProvider<string, object?>
{
    public string GetArrayType(string elementType, ArrayShape shape) => elementType + "[rank=" + shape.Rank + "]";
    public string GetByReferenceType(string elementType) => elementType + "&";
    public string GetFunctionPointerType(MethodSignature<string> signature) => "fnptr:" + signature.ReturnType;
    public string GetGenericInstantiation(string genericType, System.Collections.Immutable.ImmutableArray<string> typeArguments) => genericType + "<" + string.Join(",", typeArguments) + ">";
    public string GetGenericMethodParameter(object? genericContext, int index) => "!!" + index;
    public string GetGenericTypeParameter(object? genericContext, int index) => "!" + index;
    public string GetModifiedType(string modifier, string unmodifiedType, bool isRequired) => unmodifiedType + (isRequired ? " modreq(" : " modopt(") + modifier + ")";
    public string GetPinnedType(string elementType) => elementType + " pinned";
    public string GetPointerType(string elementType) => elementType + "*";
    public string GetPrimitiveType(PrimitiveTypeCode typeCode) => typeCode.ToString();
    public string GetSZArrayType(string elementType) => elementType + "[]";
    public string GetTypeFromDefinition(MetadataReader reader, TypeDefinitionHandle handle, byte rawTypeKind) { var type = reader.GetTypeDefinition(handle); return reader.GetString(type.Namespace) + "." + reader.GetString(type.Name); }
    public string GetTypeFromReference(MetadataReader reader, TypeReferenceHandle handle, byte rawTypeKind) { var type = reader.GetTypeReference(handle); return reader.GetString(type.Namespace) + "." + reader.GetString(type.Name); }
    public string GetTypeFromSpecification(MetadataReader reader, object? genericContext, TypeSpecificationHandle handle, byte rawTypeKind) => reader.GetTypeSpecification(handle).DecodeSignature(this, genericContext);
}
