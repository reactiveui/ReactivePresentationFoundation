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
        Require(md.GetString(assembly.Name) == "PresentationFramework" && assembly.Version == new Version(10, 0, 0, 0), "canonical defining assembly");
        Require(Convert.ToHexStringLower(SHA1.HashData(md.GetBlobBytes(assembly.PublicKey))[^8..].Reverse().ToArray()) == "31bf3856ad364e35", "canonical PresentationFramework public key token");
        const string fullName = "System.Windows.Controls.Primitives.IContainItemStorage";
        string Name(TypeDefinitionHandle h) { var t = md.GetTypeDefinition(h); return md.GetString(t.Namespace) + "." + md.GetString(t.Name); }
        var handles = md.TypeDefinitions.Where(h => Name(h) == fullName).ToArray();
        Require(handles.Length == 1, "one direct declaration");
        var type = md.GetTypeDefinition(handles.Single());
        Require(type.Attributes == (TypeAttributes.Public | TypeAttributes.Interface | TypeAttributes.Abstract | TypeAttributes.BeforeFieldInit), "exact interface flags");
        Require(type.BaseType.IsNil && type.GetInterfaceImplementations().Count == 0 && type.GetGenericParameters().Count == 0, "no base/interface/generic prerequisite");
        Require(type.GetMethods().Count == 5 && type.GetProperties().Count == 0 && type.GetFields().Count == 0 && type.GetEvents().Count == 0 && type.GetNestedTypes().Count() == 0 && type.GetMethodImplementations().Count == 0 && type.GetCustomAttributes().Count == 0, "exact member table cardinalities");
        var expected = new Dictionary<string, string[]>(StringComparer.Ordinal)
        {
            ["StoreItemValue"] = ["item", "dp", "value"], ["ReadItemValue"] = ["item", "dp"],
            ["ClearItemValue"] = ["item", "dp"], ["ClearValue"] = ["dp"], ["Clear"] = []
        };
        foreach (var handle in type.GetMethods())
        {
            var method = md.GetMethodDefinition(handle);
            var name = md.GetString(method.Name);
            Require(expected.Remove(name, out var parameters), "exact method name");
            Require(method.Attributes == (MethodAttributes.Public | MethodAttributes.Virtual | MethodAttributes.HideBySig | MethodAttributes.NewSlot | MethodAttributes.Abstract) && method.ImplAttributes == MethodImplAttributes.IL, "abstract method flags: " + name);
            Require(method.RelativeVirtualAddress == 0 && method.GetGenericParameters().Count == 0 && method.GetCustomAttributes().Count == 0, "no method body/generic/attributes: " + name);
            var rows = method.GetParameters().Select(md.GetParameter).ToArray();
            Require(rows.Length == parameters!.Length, "exact parameter row cardinality including absence of return row");
            for (var i = 0; i < rows.Length; i++)
            {
                var p = rows[i];
                Require(p.SequenceNumber == i + 1 && md.GetString(p.Name) == parameters[i] && p.Attributes == ParameterAttributes.None && p.GetDefaultValue().IsNil && p.GetCustomAttributes().Count == 0 && p.GetMarshallingDescriptor().IsNil, "exact parameter flags/name/attributes: " + name);
            }
        }
        Require(expected.Count == 0, "no missing method");
        foreach (var handle in md.ExportedTypes)
        {
            var exported = md.GetExportedType(handle);
            Require(md.GetString(exported.Namespace) + "." + md.GetString(exported.Name) != fullName, "direct definition, no forwarder");
        }
        Console.WriteLine(JsonSerializer.Serialize(new { path = Path.GetFullPath(path), sha256 = Convert.ToHexStringLower(SHA256.HashData(File.ReadAllBytes(path))), canonicalOwner = "PresentationFramework", methods = 5, abstractMethodsIncludingAccessors = 5, executableProductionMethodBodies = 0, coverage = "N/A: abstract interface declaration only; every method RVA is zero" }));
    }
    private static void Require(bool condition, string reason)
    {
        if (!condition) throw new InvalidDataException(reason);
    }
}
