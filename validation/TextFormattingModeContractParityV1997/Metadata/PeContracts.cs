using System.Reflection;
using System.Reflection.Metadata;
using System.Reflection.PortableExecutable;
using System.Security.Cryptography;
using System.Text.Json;

internal static class PeContracts
{
    internal static void Verify(string path)
    {
        using var stream = File.OpenRead(path);
        using var pe = new PEReader(stream);
        var md = pe.GetMetadataReader();
        var assembly = md.GetAssemblyDefinition();
        Require(md.GetString(assembly.Name) == "WindowsBase" && assembly.Version == new Version(10, 0, 0, 0), "canonical defining assembly");
        Require(Convert.ToHexStringLower(SHA1.HashData(md.GetBlobBytes(assembly.PublicKey))[^8..].Reverse().ToArray()) == "31bf3856ad364e35", "canonical public key token");
        const string ns = "System.Windows.Media";
        const string name = "TextFormattingMode";
        var handles = md.TypeDefinitions.Where(h => { var t = md.GetTypeDefinition(h); return md.GetString(t.Namespace) == ns && md.GetString(t.Name) == name; }).ToArray();
        Require(handles.Length == 1, "one direct enum declaration");
        var handle = handles.Single();
        var type = md.GetTypeDefinition(handle);
        Require(type.Attributes == (TypeAttributes.Public | TypeAttributes.Sealed), "exact enum flags");
        Require(type.BaseType.Kind == HandleKind.TypeReference, "BCL enum base TypeRef");
        var baseType = md.GetTypeReference((TypeReferenceHandle)type.BaseType);
        Require(md.GetString(baseType.Namespace) == "System" && md.GetString(baseType.Name) == "Enum" && baseType.ResolutionScope.Kind == HandleKind.AssemblyReference, "System.Enum BCL base");
        var owner = md.GetAssemblyReference((AssemblyReferenceHandle)baseType.ResolutionScope);
        Require(md.GetString(owner.Name) == "System.Runtime" && owner.Version == new Version(10, 0, 0, 0) && md.GetString(owner.Culture) == "" && Convert.ToHexStringLower(md.GetBlobBytes(owner.PublicKeyOrToken)) == "b03f5f7f11d50a3a", "exact BCL base owner");
        Require(type.GetInterfaceImplementations().Count == 0 && type.GetGenericParameters().Count == 0 && type.GetProperties().Count == 0 && type.GetMethods().Count == 0 && type.GetEvents().Count == 0 && !type.GetNestedTypes().Any() && type.GetMethodImplementations().Count == 0, "zero methods/properties/events/inheritance/generics");
        var fields = type.GetFields().ToDictionary(h => md.GetString(md.GetFieldDefinition(h).Name));
        Require(fields.Count == 3 && fields.ContainsKey("value__") && fields.ContainsKey("Ideal") && fields.ContainsKey("Display"), "exact fields");
        foreach (var entry in fields)
        {
            var field = md.GetFieldDefinition(entry.Value);
            Require(field.GetCustomAttributes().Count == 0 && field.GetMarshallingDescriptor().IsNil && field.GetRelativeVirtualAddress() == 0 && field.GetOffset() == -1, "plain enum field metadata");
            var signature = md.GetBlobReader(field.Signature);
            Require(signature.ReadByte() == 0x06, "field signature header");
            if (entry.Key == "value__")
            {
                Require(field.Attributes == (FieldAttributes.Public | FieldAttributes.SpecialName | FieldAttributes.RTSpecialName) && field.GetDefaultValue().IsNil, "exact underlying field flags without constant");
                Require(signature.ReadSignatureTypeCode() == SignatureTypeCode.Int32, "Int32 underlying enum");
            }
            else
            {
                Require(field.Attributes == (FieldAttributes.Public | FieldAttributes.Static | FieldAttributes.Literal | FieldAttributes.HasDefault), "exact literal flags");
                Require(signature.ReadByte() == 0x11 && signature.ReadTypeHandle() == handle, "literal is exact enum value type");
                Require(!field.GetDefaultValue().IsNil, "literal constant row");
                var constant = md.GetConstant(field.GetDefaultValue());
                var value = md.GetBlobReader(constant.Value);
                Require(constant.TypeCode == ConstantTypeCode.Int32 && value.ReadInt32() == (entry.Key == "Ideal" ? 0 : 1) && value.RemainingBytes == 0, "exact constant value and type");
            }
            Require(signature.RemainingBytes == 0, "no field signature modifiers");
        }
        Require(type.GetCustomAttributes().Count == 1, "exact TypeForwardedFrom attribute cardinality");
        var attribute = md.GetCustomAttribute(type.GetCustomAttributes().Single());
        Require(attribute.Constructor.Kind == HandleKind.MemberReference, "attribute constructor reference");
        var constructor = md.GetMemberReference((MemberReferenceHandle)attribute.Constructor);
        Require(md.GetString(constructor.Name) == ".ctor" && constructor.Parent.Kind == HandleKind.TypeReference, "attribute constructor shape");
        var attributeType = md.GetTypeReference((TypeReferenceHandle)constructor.Parent);
        Require(md.GetString(attributeType.Namespace) == "System.Runtime.CompilerServices" && md.GetString(attributeType.Name) == "TypeForwardedFromAttribute", "exact attribute type");
        var blob = md.GetBlobReader(attribute.Value);
        Require(blob.ReadUInt16() == 1, "attribute prolog");
        Require(blob.ReadSerializedString() == "PresentationCore, PublicKey=0024000004800000940000000602000000240000525341310004000001000100b5fc90e7027f67871e773a8fde8938c81dd402ba65b9201d60593e96c492651e889cc13f1415ebb53fac1131ae0bd333c5ee6021672d9718ea31a8aebd0da0072f25d87dba6fc90ffd598ed4da35e44c398c454307e8e33b8426143daec9f596836f97c8f74750e5975c64e2189f45def46b2a2b1247adc3652bf5c308055da9" && blob.ReadUInt16() == 0 && blob.RemainingBytes == 0, "exact historic owner string without named arguments");
        foreach (var h in md.ExportedTypes)
        {
            var exported = md.GetExportedType(h);
            Require(md.GetString(exported.Namespace) != ns || md.GetString(exported.Name) != name, "direct owner without forwarding");
        }
        Console.WriteLine(JsonSerializer.Serialize(new { path = Path.GetFullPath(path), sha256 = Convert.ToHexStringLower(SHA256.HashData(File.ReadAllBytes(path))), mvid = md.GetGuid(md.GetModuleDefinition().Mvid), canonicalOwner = "WindowsBase", enumLiterals = 2, executableProductionMethodBodies = 0, coverage = "N/A" }));
    }

    private static void Require(bool condition, string reason)
    {
        if (!condition) throw new InvalidDataException(reason);
    }
}
