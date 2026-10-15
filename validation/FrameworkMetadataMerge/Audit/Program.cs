using System.Reflection;
using System.Reflection.Metadata;
using System.Reflection.PortableExecutable;
using System.Security.Cryptography;
using System.Text.Json;

string[] selectedNames = ["System.Windows.FrameworkPropertyMetadata", "System.Windows.FrameworkPropertyMetadataOptions", "System.Windows.Data.UpdateSourceTrigger", "System.Windows.UIPropertyMetadata", "System.Windows.PropertyMetadata"];
var names = new SignatureNames();
var results = new List<object>();
foreach (var path in args)
{
    using var input = File.OpenRead(path);
    using var pe = new PEReader(input);
    var reader = pe.GetMetadataReader();
    var assembly = reader.GetString(reader.GetAssemblyDefinition().Name);
    var selected = reader.TypeDefinitions.Select(reader.GetTypeDefinition).Where(t => selectedNames.Contains(reader.GetString(t.Namespace) + "." + reader.GetString(t.Name))).Select(t =>
    {
        var name = reader.GetString(t.Namespace) + "." + reader.GetString(t.Name);
        var hierarchyOnly = name is "System.Windows.Controls.Control" or "System.Windows.FrameworkElement";
        return new
        {
            name, physicalOwner = assembly, flags = t.Attributes.ToString(), baseType = Name(t.BaseType),
            interfaces = t.GetInterfaceImplementations().Select(h => Name(reader.GetInterfaceImplementation(h).Interface)).ToArray(),
            attributes = Attributes(t.GetCustomAttributes()),
            fields = t.GetFields().Select(reader.GetFieldDefinition).Where(f => (f.Attributes & FieldAttributes.FieldAccessMask) is FieldAttributes.Public or FieldAttributes.Family or FieldAttributes.FamORAssem).Select(f => new { name = reader.GetString(f.Name), flags = f.Attributes.ToString(), type = f.DecodeSignature(names, (object?)null), constant = f.GetDefaultValue().IsNil ? null : Convert.ToHexStringLower(reader.GetBlobBytes(reader.GetConstant(f.GetDefaultValue()).Value)), attributes = Attributes(f.GetCustomAttributes()) }).ToArray(),
            methods = hierarchyOnly ? [] : t.GetMethods().Select(reader.GetMethodDefinition).Where(m => Visible(m.Attributes)).Select(m =>
            {
                var signature = m.DecodeSignature(names, (object?)null);
                return new { name = reader.GetString(m.Name), flags = m.Attributes.ToString(), returnType = signature.ReturnType, parameterTypes = signature.ParameterTypes.ToArray(), attributes = Attributes(m.GetCustomAttributes()), parameters = m.GetParameters().Select(h => { var p = reader.GetParameter(h); return new { sequence = p.SequenceNumber, name = reader.GetString(p.Name), flags = p.Attributes.ToString(), attributes = Attributes(p.GetCustomAttributes()) }; }).ToArray() };
            }).ToArray(),
            properties = hierarchyOnly ? [] : t.GetProperties().Select(reader.GetPropertyDefinition).Where(p => PublicProperty(p)).Select(p => new { name = reader.GetString(p.Name), type = p.DecodeSignature(names, (object?)null).ReturnType, attributes = Attributes(p.GetCustomAttributes()) }).ToArray(),
            publicInterfaceMappings = t.GetMethodImplementations().Select(reader.GetMethodImplementation).Select(m => new { declaration = MethodName(m.MethodDeclaration), bodyDeclaration = MethodName(m.MethodBody) }).ToArray(),
        };
    }).ToArray();
    results.Add(new { path = Path.GetFullPath(path), sha256 = Convert.ToHexStringLower(SHA256.HashData(File.ReadAllBytes(path))), assembly, assemblyAttributes = Attributes(reader.GetAssemblyDefinition().GetCustomAttributes()), moduleAttributes = Attributes(reader.GetModuleDefinition().GetCustomAttributes()), selected });

    bool PublicProperty(PropertyDefinition p) { var a = p.GetAccessors(); return (!a.Getter.IsNil && Visible(reader.GetMethodDefinition(a.Getter).Attributes)) || (!a.Setter.IsNil && Visible(reader.GetMethodDefinition(a.Setter).Attributes)); }
    string Name(EntityHandle h) => h.IsNil ? "" : h.Kind switch { HandleKind.TypeDefinition => names.GetTypeFromDefinition(reader, (TypeDefinitionHandle)h, 0), HandleKind.TypeReference => names.GetTypeFromReference(reader, (TypeReferenceHandle)h, 0), _ => h.Kind.ToString() };
    object MethodName(EntityHandle h) => h.Kind switch
    {
        HandleKind.MemberReference => new { name = reader.GetString(reader.GetMemberReference((MemberReferenceHandle)h).Name), declaringType = Name(reader.GetMemberReference((MemberReferenceHandle)h).Parent) },
        HandleKind.MethodDefinition => new { name = reader.GetString(reader.GetMethodDefinition((MethodDefinitionHandle)h).Name), declaringType = Name(reader.GetMethodDefinition((MethodDefinitionHandle)h).GetDeclaringType()) },
        _ => throw new InvalidDataException("Unexpected interface declaration handle."),
    };
    object[] Attributes(CustomAttributeHandleCollection handles) => handles.Select(h => { var a = reader.GetCustomAttribute(h); var owner = a.Constructor.Kind == HandleKind.MemberReference ? reader.GetMemberReference((MemberReferenceHandle)a.Constructor).Parent : reader.GetMethodDefinition((MethodDefinitionHandle)a.Constructor).GetDeclaringType(); return (object)new { name = Name(owner), blobHex = Convert.ToHexStringLower(reader.GetBlobBytes(a.Value)) }; }).ToArray();
}
Console.WriteLine(JsonSerializer.Serialize(new { scope = "Selected public/protected content declarations, type attributes and public interface implementation mappings only; no bodies or target loads", results }, new JsonSerializerOptions { WriteIndented = true }));
static bool Visible(MethodAttributes attributes) => (attributes & MethodAttributes.MemberAccessMask) is MethodAttributes.Public or MethodAttributes.Family or MethodAttributes.FamORAssem;
