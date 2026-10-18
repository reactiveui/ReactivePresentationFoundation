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
        Require(Convert.ToHexStringLower(SHA1.HashData(md.GetBlobBytes(assembly.PublicKey))[^8..].Reverse().ToArray()) == "31bf3856ad364e35", "canonical PresentationCore public key token");
        const string fullName = "System.Windows.Media.Animation.IEasingFunction";
        string Name(TypeDefinitionHandle h) { var t = md.GetTypeDefinition(h); return md.GetString(t.Namespace) + "." + md.GetString(t.Name); }
        var handles = md.TypeDefinitions.Where(h => Name(h) == fullName).ToArray();
        Require(handles.Length == 1, "one direct declaration");
        var type = md.GetTypeDefinition(handles.Single());
        Require(type.Attributes == (TypeAttributes.Public | TypeAttributes.Interface | TypeAttributes.Abstract | TypeAttributes.BeforeFieldInit), "exact interface flags");
        Require(type.BaseType.IsNil && type.GetInterfaceImplementations().Count == 0 && type.GetGenericParameters().Count == 0, "no inherited interface, base or generic parameter");
        Require(type.GetProperties().Count == 0 && type.GetMethods().Count == 1 && type.GetFields().Count == 0 && type.GetEvents().Count == 0 && !type.GetNestedTypes().Any() && type.GetMethodImplementations().Count == 0 && type.GetCustomAttributes().Count == 0, "exact interface table cardinalities without custom attributes");
        var method = md.GetMethodDefinition(type.GetMethods().Single());
        Require(md.GetString(method.Name) == "Ease", "canonical method name");
        Require(method.Attributes == (MethodAttributes.Public | MethodAttributes.Virtual | MethodAttributes.HideBySig | MethodAttributes.NewSlot | MethodAttributes.Abstract), "exact abstract newslot method flags");
        Require(method.ImplAttributes == MethodImplAttributes.IL && method.RelativeVirtualAddress == 0 && method.GetGenericParameters().Count == 0 && method.GetCustomAttributes().Count == 0, "abstract method RVA zero with no executable IL or added attributes");
        var parameters = method.GetParameters().Select(md.GetParameter).ToArray();
        Require(parameters.Length == 1, "one parameter row, no return annotation row");
        var parameter = parameters.Single();
        Require(parameter.SequenceNumber == 1 && md.GetString(parameter.Name) == "normalizedTime" && parameter.Attributes == ParameterAttributes.None && parameter.GetCustomAttributes().Count == 0 && parameter.GetDefaultValue().IsNil && parameter.GetMarshallingDescriptor().IsNil, "exact parameter name, flags and no defaults, annotations or marshaling");
        var signature = md.GetBlobBytes(method.Signature);
        Require(signature.SequenceEqual(new byte[] { 0x20, 0x01, 0x0d, 0x0d }), "exact instance double Ease(double) signature without modifiers");
        foreach (var handle in md.ExportedTypes)
        {
            var exported = md.GetExportedType(handle);
            Require(md.GetString(exported.Namespace) + "." + md.GetString(exported.Name) != fullName, "direct definition, no forwarding");
        }
        Console.WriteLine(JsonSerializer.Serialize(new { path = Path.GetFullPath(path), sha256 = Convert.ToHexStringLower(SHA256.HashData(File.ReadAllBytes(path))), mvid = md.GetGuid(md.GetModuleDefinition().Mvid), canonicalOwner = "PresentationCore", abstractMethods = 1, executableProductionMethodBodies = 0, coverage = "N/A" }));

    }

    private static void Require(bool condition, string reason)
    {
        if (!condition) throw new InvalidDataException(reason);
    }
}
