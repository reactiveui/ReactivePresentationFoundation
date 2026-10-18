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
        Require(Convert.ToHexStringLower(SHA1.HashData(md.GetBlobBytes(assembly.PublicKey))[^8..].Reverse().ToArray()) == "31bf3856ad364e35", "canonical WindowsBase token");
        var results = new List<object>();
        foreach (var name in new[] { "MarkupObject", "MarkupProperty" })
        {
            var handles = md.TypeDefinitions.Where(h =>
            {
                var t = md.GetTypeDefinition(h);
                return md.GetString(t.Namespace) == "System.Windows.Markup.Primitives" && md.GetString(t.Name) == name;
            }).ToArray();
            Require(handles.Length == 1, "one direct definition for " + name);
            var type = md.GetTypeDefinition(handles.Single());
            Require(type.Attributes == (TypeAttributes.Public | TypeAttributes.Abstract | TypeAttributes.BeforeFieldInit), "exact type flags");
            Require(type.GetFields().Count == 0 && type.GetEvents().Count == 0 && type.GetNestedTypes().Count() == 0 && type.GetInterfaceImplementations().Count == 0 && type.GetGenericParameters().Count == 0 && type.GetCustomAttributes().Count == 0, "no hidden backing state, attributes, nested types or interfaces");
            Require(type.GetProperties().Count == (name == "MarkupObject" ? 4 : 16), "complete property table including internal properties");
            Require(type.GetMethods().Count == (name == "MarkupObject" ? 7 : 18), "complete method table including internal constructor and methods");
            var rows = new List<object>();
            var abstractCount = 0;
            var bodyCount = 0;
            foreach (var handle in type.GetMethods())
            {
                var method = md.GetMethodDefinition(handle);
                var methodName = md.GetString(method.Name);
                var abstractMethod = (method.Attributes & MethodAttributes.Abstract) != 0;
                Require(method.ImplAttributes == MethodImplAttributes.IL, "managed IL implementation flags");
                Require(method.GetCustomAttributes().Count == 0 && method.GetGenericParameters().Count == 0, "no method attributes or generics");
                if (abstractMethod)
                {
                    abstractCount++;
                    Require(method.RelativeVirtualAddress == 0, "abstract method must have RVA zero: " + methodName);
                }
                else
                {
                    bodyCount++;
                    Require(method.RelativeVirtualAddress != 0, "concrete body required: " + methodName);
                }
                if (methodName == ".ctor")
                    Require(method.Attributes == (MethodAttributes.Assembly | MethodAttributes.HideBySig | MethodAttributes.SpecialName | MethodAttributes.RTSpecialName), "internal constructor without accessibility widening");
                else if (methodName == "GetProperties")
                    Require(method.Attributes == (MethodAttributes.Assembly | MethodAttributes.Virtual | MethodAttributes.HideBySig | MethodAttributes.NewSlot | MethodAttributes.Abstract | MethodAttributes.CheckAccessOnOverride), "canonical internal abstract GetProperties slot");
                else if (methodName == "get_IsCollectionProperty")
                    Require(method.Attributes == (MethodAttributes.Assembly | MethodAttributes.HideBySig | MethodAttributes.SpecialName), "canonical internal collection getter");
                else if (methodName == "VerifyOnlySerializableTypes")
                    Require(method.Attributes == (MethodAttributes.Assembly | MethodAttributes.Virtual | MethodAttributes.HideBySig | MethodAttributes.NewSlot | MethodAttributes.CheckAccessOnOverride), "canonical internal verification slot");
                var parameterRows = method.GetParameters().Select(h => md.GetParameter(h)).ToArray();
                if (methodName is "GetProperties" or "AssignRootContext")
                {
                    Require(parameterRows.Length == 1 && parameterRows[0].SequenceNumber == 1 &&
                        md.GetString(parameterRows[0].Name) == (methodName == "GetProperties" ? "mapToConstructorArgs" : "context") &&
                        parameterRows[0].Attributes == ParameterAttributes.None && parameterRows[0].GetCustomAttributes().Count == 0, "exact parameter name/flags/attributes");
                }
                else Require(parameterRows.Length == 0, "no unexpected parameter rows: " + methodName);
                var signature = md.GetBlobBytes(method.Signature);
                if (methodName == "GetProperties") Require(signature[^1] == 0x02, "internal mapping argument is Boolean");
                if (methodName == "get_IsCollectionProperty") Require(signature.SequenceEqual(new byte[] { 0x20, 0x00, 0x02 }), "internal collection getter returns Boolean");
                if (methodName is ".ctor" or "VerifyOnlySerializableTypes") Require(signature.SequenceEqual(new byte[] { 0x20, 0x00, 0x01 }), "internal zero-argument void signature");
                var parameters = method.GetParameters().Select(h =>
                {
                    var p = md.GetParameter(h);
                    return new { sequence = p.SequenceNumber, name = md.GetString(p.Name), flags = p.Attributes.ToString(), attributes = p.GetCustomAttributes().Select(a => Convert.ToHexStringLower(md.GetBlobBytes(md.GetCustomAttribute(a).Value))).ToArray() };
                }).ToArray();
                rows.Add(new
                {
                    name = methodName, flags = method.Attributes.ToString(), implementation = method.ImplAttributes.ToString(),
                    signature = Convert.ToHexStringLower(md.GetBlobBytes(method.Signature)), parameters,
                    rva = method.RelativeVirtualAddress,
                    il = abstractMethod ? null : Convert.ToHexStringLower(pe.GetMethodBody(method.RelativeVirtualAddress).GetILBytes()!),
                    coverage = abstractMethod ? "N/A: abstract method, RVA zero" : "Required: actual production body, whole file line and branch coverage",
                });
            }
            Require(abstractCount == (name == "MarkupObject" ? 5 : 7), "all abstract slots accounted for");
            Require(bodyCount == (name == "MarkupObject" ? 2 : 11), "all concrete bodies accounted for");
            results.Add(new { name, abstractCount, bodyCount, methods = rows });
        }
        foreach (var handle in md.ExportedTypes)
        {
            var exported = md.GetExportedType(handle);
            Require(md.GetString(exported.Namespace) != "System.Windows.Markup.Primitives" || (md.GetString(exported.Name) != "MarkupObject" && md.GetString(exported.Name) != "MarkupProperty"), "no new forwarder");
        }
        Console.WriteLine(JsonSerializer.Serialize(new { path = Path.GetFullPath(path), sha256 = Convert.ToHexStringLower(SHA256.HashData(File.ReadAllBytes(path))), mvid = md.GetGuid(md.GetModuleDefinition().Mvid), types = results }, new JsonSerializerOptions { WriteIndented = true }));
    }

    private static void Require(bool condition, string reason)
    {
        if (!condition) throw new InvalidDataException(reason);
    }
}
