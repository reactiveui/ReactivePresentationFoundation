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
        const string ns = "System.Windows.Media.Animation";
        bool Named(TypeDefinitionHandle h, string name) { var t = md.GetTypeDefinition(h); return md.GetString(t.Namespace) == ns && md.GetString(t.Name) == name; }
        var handles = md.TypeDefinitions.Where(h => Named(h, "IKeyFrame")).ToArray();
        Require(handles.Length == 1, "one direct interface declaration");
        var type = md.GetTypeDefinition(handles.Single());
        Require(type.Attributes == (TypeAttributes.Public | TypeAttributes.Interface | TypeAttributes.Abstract | TypeAttributes.BeforeFieldInit), "exact interface flags");
        Require(type.BaseType.IsNil && type.GetInterfaceImplementations().Count == 0 && type.GetGenericParameters().Count == 0, "no inherited contract or generic parameters");
        Require(type.GetProperties().Select(h => md.GetString(md.GetPropertyDefinition(h).Name)).Order(StringComparer.Ordinal).SequenceEqual(new[] { "KeyTime", "Value" }), "exact distinct properties");
        Require(type.GetProperties().Count == 2 && type.GetMethods().Count == 4 && type.GetFields().Count == 0 && type.GetEvents().Count == 0 && !type.GetNestedTypes().Any() && type.GetMethodImplementations().Count == 0 && type.GetCustomAttributes().Count == 0, "exact interface table cardinalities without attributes");
        void ReadType(ref BlobReader reader, string expected)
        {
            if (expected == "KeyTime")
            {
                Require(reader.ReadByte() == 0x11, "KeyTime must use VALUETYPE encoding");
                reader.Offset--;
            }
            var code = reader.ReadSignatureTypeCode();
            if (expected == "void") { Require(code == SignatureTypeCode.Void, "void signature"); return; }
            if (expected == "object") { Require(code == SignatureTypeCode.Object, "oblivious object signature"); return; }
            Require(code == SignatureTypeCode.TypeHandle, "KeyTime value type signature");
            var handle = reader.ReadTypeHandle();
            Require(handle.Kind == HandleKind.TypeDefinition && Named((TypeDefinitionHandle)handle, "KeyTime"), "KeyTime directly defined in same canonical owner");
            var keyTime = md.GetTypeDefinition((TypeDefinitionHandle)handle);
            Require((keyTime.Attributes & TypeAttributes.VisibilityMask) == TypeAttributes.Public && keyTime.BaseType.Kind == HandleKind.TypeReference, "public KeyTime struct");
            var baseType = md.GetTypeReference((TypeReferenceHandle)keyTime.BaseType);
            Require(md.GetString(baseType.Namespace) == "System" && md.GetString(baseType.Name) == "ValueType", "KeyTime is a struct");
        }
        var methods = type.GetMethods().ToDictionary(h => md.GetString(md.GetMethodDefinition(h).Name), StringComparer.Ordinal);
        foreach (var propertyHandle in type.GetProperties())
        {
            var property = md.GetPropertyDefinition(propertyHandle);
            var name = md.GetString(property.Name);
            Require(name is "KeyTime" or "Value", "exact property name");
            var expected = name == "Value" ? "object" : "KeyTime";
            Require(property.Attributes == PropertyAttributes.None && property.GetCustomAttributes().Count == 0 && property.GetDefaultValue().IsNil, "plain read/write property");
            var signature = md.GetBlobReader(property.Signature);
            Require(signature.ReadByte() == 0x28 && signature.ReadCompressedInteger() == 0, "instance property with no index parameters");
            ReadType(ref signature, expected);
            Require(signature.RemainingBytes == 0, "no property signature modifiers");
            var accessors = property.GetAccessors();
            Require(!accessors.Getter.IsNil && !accessors.Setter.IsNil && accessors.Others.Length == 0, "exact getter and setter semantics");
            foreach (var setter in new[] { false, true })
            {
                var methodName = (setter ? "set_" : "get_") + name;
                var handle = setter ? accessors.Setter : accessors.Getter;
                Require(methods.TryGetValue(methodName, out var namedHandle) && namedHandle == handle, "accessor association and name");
                var method = md.GetMethodDefinition(handle);
                Require(method.Attributes == (MethodAttributes.Public | MethodAttributes.Virtual | MethodAttributes.HideBySig | MethodAttributes.NewSlot | MethodAttributes.Abstract | MethodAttributes.SpecialName), "exact abstract accessor flags");
                Require(method.ImplAttributes == MethodImplAttributes.IL && method.RelativeVirtualAddress == 0 && method.GetGenericParameters().Count == 0 && method.GetCustomAttributes().Count == 0, "no executable bodies or accessor attributes");
                var parameters = method.GetParameters().Select(md.GetParameter).ToArray();
                Require(parameters.Length == (setter ? 1 : 0), "exact parameter row cardinality");
                foreach (var parameter in parameters)
                    Require(parameter.SequenceNumber == 1 && md.GetString(parameter.Name) == "value" && parameter.Attributes == ParameterAttributes.None && parameter.GetCustomAttributes().Count == 0 && parameter.GetDefaultValue().IsNil && parameter.GetMarshallingDescriptor().IsNil, "setter value parameter without annotations or default");
                var methodSignature = md.GetBlobReader(method.Signature);
                Require(methodSignature.ReadByte() == 0x20 && methodSignature.ReadCompressedInteger() == (setter ? 1 : 0), "instance nongeneric accessor signature");
                ReadType(ref methodSignature, setter ? "void" : expected);
                if (setter) ReadType(ref methodSignature, expected);
                Require(methodSignature.RemainingBytes == 0, "no accessor signature modifiers");
            }
        }
        foreach (var handle in md.ExportedTypes)
        {
            var exported = md.GetExportedType(handle);
            Require(md.GetString(exported.Namespace) != ns || md.GetString(exported.Name) is not ("IKeyFrame" or "KeyTime"), "direct owner without forwarding");
        }
        Console.WriteLine(JsonSerializer.Serialize(new { path = Path.GetFullPath(path), sha256 = Convert.ToHexStringLower(SHA256.HashData(File.ReadAllBytes(path))), mvid = md.GetGuid(md.GetModuleDefinition().Mvid), canonicalOwner = "PresentationCore", abstractAccessors = 4, properties = 2, executableProductionMethodBodies = 0, coverage = "N/A" }));
    }

    private static void Require(bool condition, string reason)
    {
        if (!condition) throw new InvalidDataException(reason);
    }
}
