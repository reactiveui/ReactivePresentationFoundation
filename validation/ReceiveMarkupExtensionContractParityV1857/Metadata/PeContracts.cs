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
        Require(Convert.ToHexStringLower(SHA1.HashData(md.GetBlobBytes(assembly.PublicKey))[^8..].Reverse().ToArray()) == "31bf3856ad364e35", "canonical WindowsBase public key token");
        const string fullName = "System.Windows.Markup.IReceiveMarkupExtension";
        string Name(TypeDefinitionHandle h) { var t = md.GetTypeDefinition(h); return md.GetString(t.Namespace) + "." + md.GetString(t.Name); }
        var handles = md.TypeDefinitions.Where(h => Name(h) == fullName).ToArray();
        Require(handles.Length == 1, "one direct declaration");
        var type = md.GetTypeDefinition(handles.Single());
        Require(type.Attributes == (TypeAttributes.Public | TypeAttributes.Interface | TypeAttributes.Abstract | TypeAttributes.BeforeFieldInit), "exact interface flags");
        Require(type.BaseType.IsNil && type.GetInterfaceImplementations().Count == 0 && type.GetGenericParameters().Count == 0, "no inherited interface, base or generic parameter");
        Require(type.GetProperties().Count == 0 && type.GetMethods().Count == 1 && type.GetFields().Count == 0 && type.GetEvents().Count == 0 && !type.GetNestedTypes().Any() && type.GetMethodImplementations().Count == 0 && type.GetCustomAttributes().Count == 1, "exact interface table cardinalities including obsolete attribute");
        var method = md.GetMethodDefinition(type.GetMethods().Single());
        Require(md.GetString(method.Name) == "ReceiveMarkupExtension", "canonical method name");
        Require(method.Attributes == (MethodAttributes.Public | MethodAttributes.Virtual | MethodAttributes.HideBySig | MethodAttributes.NewSlot | MethodAttributes.Abstract), "exact abstract newslot method flags");
        Require(method.ImplAttributes == MethodImplAttributes.IL && method.RelativeVirtualAddress == 0 && method.GetGenericParameters().Count == 0 && method.GetCustomAttributes().Count == 0, "abstract method RVA zero with no executable IL or added attributes");
        var parameters = method.GetParameters().Select(md.GetParameter).ToArray();
        Require(parameters.Length == 3, "exact three parameter rows, no return annotation row");
        string[] parameterNames = ["property", "markupExtension", "serviceProvider"];
        for (var i = 0; i < parameters.Length; i++)
            Require(parameters[i].SequenceNumber == i + 1 && md.GetString(parameters[i].Name) == parameterNames[i] && parameters[i].Attributes == ParameterAttributes.None && parameters[i].GetCustomAttributes().Count == 0 && parameters[i].GetDefaultValue().IsNil && parameters[i].GetMarshallingDescriptor().IsNil, "exact parameter names, flags, absence of defaults, modifiers and nullable attributes");

        var signature = md.GetBlobReader(method.Signature);
        Require(signature.ReadByte() == 0x20 && signature.ReadCompressedInteger() == 3 && signature.ReadByte() == 0x01 && signature.ReadByte() == 0x0e, "instance nongeneric void method with string first parameter");
        Require(signature.ReadByte() == 0x12, "class MarkupExtension parameter");
        VerifyReference(signature.ReadTypeHandle(), "System.Windows.Markup", "MarkupExtension", "System.Xaml");
        Require(signature.ReadByte() == 0x12, "class IServiceProvider parameter");
        VerifyReference(signature.ReadTypeHandle(), "System", "IServiceProvider", "System.ComponentModel");
        Require(signature.RemainingBytes == 0, "no extra signature type or modifier");
        foreach (var handle in md.ExportedTypes)
        {
            var exported = md.GetExportedType(handle);
            Require(md.GetString(exported.Namespace) + "." + md.GetString(exported.Name) != fullName, "direct definition, no forwarding");
        }
        Console.WriteLine(JsonSerializer.Serialize(new { path = Path.GetFullPath(path), sha256 = Convert.ToHexStringLower(SHA256.HashData(File.ReadAllBytes(path))), mvid = md.GetGuid(md.GetModuleDefinition().Mvid), canonicalOwner = "WindowsBase", abstractMethods = 1, executableProductionMethodBodies = 0, coverage = "N/A" }));

        void VerifyReference(EntityHandle handle, string ns, string name, string owner)
        {
            Require(handle.Kind == HandleKind.TypeReference, "existing prerequisite must be a type reference");
            var reference = md.GetTypeReference((TypeReferenceHandle)handle);
            Require(md.GetString(reference.Namespace) == ns && md.GetString(reference.Name) == name && reference.ResolutionScope.Kind == HandleKind.AssemblyReference, "exact prerequisite type reference");
            var dependency = md.GetAssemblyReference((AssemblyReferenceHandle)reference.ResolutionScope);
            Require(md.GetString(dependency.Name) == owner && dependency.Version == new Version(10, 0, 0, 0), "actual prerequisite owner and version");
            Require(Convert.ToHexStringLower(md.GetBlobBytes(dependency.PublicKeyOrToken)) == (owner == "System.Xaml" ? "b77a5c561934e089" : "b03f5f7f11d50a3a"), "actual prerequisite public key token");
        }
    }

    private static void Require(bool condition, string reason)
    {
        if (!condition) throw new InvalidDataException(reason);
    }
}
