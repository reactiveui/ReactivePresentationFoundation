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
        Require(md.GetString(assembly.Name) == "PresentationCore" && assembly.Version == new Version(10, 0, 0, 0), "canonical defining assembly");
        Require(Convert.ToHexStringLower(SHA1.HashData(md.GetBlobBytes(assembly.PublicKey))[^8..].Reverse().ToArray()) == "31bf3856ad364e35", "canonical public key token");
        const string ns = "System.Windows.Input";
        const string name = "IInputLanguageSource";
        var handles = md.TypeDefinitions.Where(h => { var t = md.GetTypeDefinition(h); return md.GetString(t.Namespace) == ns && md.GetString(t.Name) == name; }).ToArray();
        Require(handles.Length == 1, "one direct interface declaration");
        var type = md.GetTypeDefinition(handles.Single());
        Require(type.Attributes == (TypeAttributes.Public | TypeAttributes.Interface | TypeAttributes.Abstract | TypeAttributes.BeforeFieldInit), "exact interface flags");
        Require(type.BaseType.IsNil && type.GetInterfaceImplementations().Count == 0 && type.GetGenericParameters().Count == 0, "no inherited contract or generic parameters");
        Require(type.GetProperties().Count == 2 && type.GetMethods().Count == 5 && type.GetFields().Count == 0 && type.GetEvents().Count == 0 && !type.GetNestedTypes().Any() && type.GetMethodImplementations().Count == 0 && type.GetCustomAttributes().Count == 0, "exact seven declaration rows without attributes");
        void ReadType(ref BlobReader reader, string expected)
        {
            if (expected == "void") { Require(reader.ReadSignatureTypeCode() == SignatureTypeCode.Void, "void signature"); return; }
            Require(reader.ReadByte() == 0x12, "BCL reference uses CLASS encoding");
            var handle = reader.ReadTypeHandle();
            Require(handle.Kind == HandleKind.TypeReference, "BCL TypeRef");
            var reference = md.GetTypeReference((TypeReferenceHandle)handle);
            var expectedNamespace = expected == "CultureInfo" ? "System.Globalization" : "System.Collections";
            Require(md.GetString(reference.Namespace) == expectedNamespace && md.GetString(reference.Name) == expected, "exact BCL type");
            Require(reference.ResolutionScope.Kind == HandleKind.AssemblyReference, "BCL assembly scope");
            var owner = md.GetAssemblyReference((AssemblyReferenceHandle)reference.ResolutionScope);
            Require(md.GetString(owner.Name) == "System.Runtime" && owner.Version == new Version(10, 0, 0, 0)
                && md.GetString(owner.Culture) == "" && Convert.ToHexStringLower(md.GetBlobBytes(owner.PublicKeyOrToken)) == "b03f5f7f11d50a3a"
                && owner.Flags == 0, "exact BCL assembly identity");
        }
        var expectedMethods = new Dictionary<string, (string Returns, string[] Parameters)>(StringComparer.Ordinal)
        {
            ["Initialize"] = ("void", []), ["Uninitialize"] = ("void", []),
            ["get_CurrentInputLanguage"] = ("CultureInfo", []), ["set_CurrentInputLanguage"] = ("void", ["CultureInfo"]),
            ["get_InputLanguageList"] = ("IEnumerable", []),
        };
        var methods = type.GetMethods().ToDictionary(h => md.GetString(md.GetMethodDefinition(h).Name), StringComparer.Ordinal);
        Require(methods.Keys.Order(StringComparer.Ordinal).SequenceEqual(expectedMethods.Keys.Order(StringComparer.Ordinal)), "exact method names");
        foreach (var pair in methods)
        {
            var method = md.GetMethodDefinition(pair.Value);
            var expected = expectedMethods[pair.Key];
            var flags = MethodAttributes.Public | MethodAttributes.Virtual | MethodAttributes.HideBySig | MethodAttributes.NewSlot | MethodAttributes.Abstract;
            if (pair.Key.StartsWith("get_", StringComparison.Ordinal) || pair.Key.StartsWith("set_", StringComparison.Ordinal)) flags |= MethodAttributes.SpecialName;
            Require(method.Attributes == flags, "exact abstract method flags");
            Require(method.ImplAttributes == MethodImplAttributes.IL && method.RelativeVirtualAddress == 0 && method.GetGenericParameters().Count == 0 && method.GetCustomAttributes().Count == 0, "zero IL and no method attributes");
            var parameters = method.GetParameters().Select(md.GetParameter).ToArray();
            Require(parameters.Length == expected.Parameters.Length, "parameter row cardinality");
            foreach (var parameter in parameters)
                Require(parameter.SequenceNumber == 1 && md.GetString(parameter.Name) == "value" && parameter.Attributes == ParameterAttributes.None && parameter.GetCustomAttributes().Count == 0 && parameter.GetDefaultValue().IsNil && parameter.GetMarshallingDescriptor().IsNil, "plain setter value parameter");
            var signature = md.GetBlobReader(method.Signature);
            Require(signature.ReadByte() == 0x20 && signature.ReadCompressedInteger() == expected.Parameters.Length, "instance nongeneric method signature");
            ReadType(ref signature, expected.Returns);
            foreach (var parameter in expected.Parameters) ReadType(ref signature, parameter);
            Require(signature.RemainingBytes == 0, "no signature modifiers");
        }
        var properties = type.GetProperties().ToDictionary(h => md.GetString(md.GetPropertyDefinition(h).Name), StringComparer.Ordinal);
        Require(properties.Keys.Order(StringComparer.Ordinal).SequenceEqual(new[] { "CurrentInputLanguage", "InputLanguageList" }), "exact distinct properties");
        foreach (var pair in properties)
        {
            var property = md.GetPropertyDefinition(pair.Value);
            Require(property.Attributes == PropertyAttributes.None && property.GetCustomAttributes().Count == 0 && property.GetDefaultValue().IsNil, "plain property");
            var signature = md.GetBlobReader(property.Signature);
            Require(signature.ReadByte() == 0x28 && signature.ReadCompressedInteger() == 0, "instance property without index parameters");
            ReadType(ref signature, pair.Key == "CurrentInputLanguage" ? "CultureInfo" : "IEnumerable");
            Require(signature.RemainingBytes == 0, "no property modifiers");
            var accessors = property.GetAccessors();
            Require(accessors.Getter == methods["get_" + pair.Key] && accessors.Others.Length == 0, "exact getter association");
            Require(pair.Key == "CurrentInputLanguage" ? accessors.Setter == methods["set_CurrentInputLanguage"] : accessors.Setter.IsNil, "exact setter association and readonly list");
        }
        foreach (var handle in md.ExportedTypes)
        {
            var exported = md.GetExportedType(handle);
            Require(md.GetString(exported.Namespace) != ns || md.GetString(exported.Name) != name, "direct owner without forwarding");
        }
        Console.WriteLine(JsonSerializer.Serialize(new { path = Path.GetFullPath(path), sha256 = Convert.ToHexStringLower(SHA256.HashData(File.ReadAllBytes(path))), mvid = md.GetGuid(md.GetModuleDefinition().Mvid), canonicalOwner = "PresentationCore", abstractMethods = 5, properties = 2, executableProductionMethodBodies = 0, coverage = "N/A" }));
    }

    private static void Require(bool condition, string reason)
    {
        if (!condition) throw new InvalidDataException(reason);
    }
}
