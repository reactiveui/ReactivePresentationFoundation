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
        var publicKey = md.GetBlobBytes(assembly.PublicKey);
        Require(Convert.ToHexStringLower(SHA1.HashData(publicKey)[^8..].Reverse().ToArray()) == "31bf3856ad364e35", "canonical WindowsBase public key token");
        const string interfaceName = "System.ComponentModel.IEditableCollectionView";
        const string enumName = "System.ComponentModel.NewItemPlaceholderPosition";
        string Name(TypeDefinitionHandle h) { var t = md.GetTypeDefinition(h); return md.GetString(t.Namespace) + "." + md.GetString(t.Name); }
        var interfaceHandles = md.TypeDefinitions.Where(h => Name(h) == interfaceName).ToArray();
        var enumHandles = md.TypeDefinitions.Where(h => Name(h) == enumName).ToArray();
        Require(interfaceHandles.Length == 1 && enumHandles.Length == 1, "one direct declaration per type");
        var type = md.GetTypeDefinition(interfaceHandles.Single());
        Require(type.Attributes == (TypeAttributes.Public | TypeAttributes.Interface | TypeAttributes.Abstract | TypeAttributes.BeforeFieldInit), "exact interface type flags");
        Require(type.BaseType.IsNil && type.GetInterfaceImplementations().Count == 0 && type.GetGenericParameters().Count == 0, "no base/interface/generic prerequisite");
        Require(type.GetProperties().Count == 8 && type.GetMethods().Count == 17 && type.GetFields().Count == 0 && type.GetEvents().Count == 0 && type.GetNestedTypes().Count() == 0 && type.GetMethodImplementations().Count == 0 && type.GetCustomAttributes().Count == 0, "exact interface member table cardinalities");
        foreach (var handle in type.GetMethods())
        {
            var method = md.GetMethodDefinition(handle);
            var flags = MethodAttributes.Public | MethodAttributes.Virtual | MethodAttributes.HideBySig | MethodAttributes.NewSlot | MethodAttributes.Abstract;
            if (md.GetString(method.Name).StartsWith("get_", StringComparison.Ordinal) || md.GetString(method.Name).StartsWith("set_", StringComparison.Ordinal)) flags |= MethodAttributes.SpecialName;
            Require(method.Attributes == flags && method.ImplAttributes == MethodImplAttributes.IL && method.RelativeVirtualAddress == 0 && method.GetGenericParameters().Count == 0 && method.GetCustomAttributes().Count == 0, "abstract method flags and no executable body: " + md.GetString(method.Name));
        }

        var enumeration = md.GetTypeDefinition(enumHandles.Single());
        Require(enumeration.Attributes == (TypeAttributes.Public | TypeAttributes.Sealed), "exact enum flags");
        Require(enumeration.GetFields().Count == 4 && enumeration.GetMethods().Count == 0 && enumeration.GetProperties().Count == 0 && enumeration.GetEvents().Count == 0 && enumeration.GetCustomAttributes().Count == 0, "exact enum cardinalities");
        var expected = new Dictionary<string, int>(StringComparer.Ordinal) { ["None"] = 0, ["AtBeginning"] = 1, ["AtEnd"] = 2 };
        foreach (var handle in enumeration.GetFields())
        {
            var field = md.GetFieldDefinition(handle);
            var name = md.GetString(field.Name);
            Require(field.GetCustomAttributes().Count == 0, "no enum field attributes");
            if (name == "value__")
            {
                Require(field.Attributes == (FieldAttributes.Public | FieldAttributes.SpecialName | FieldAttributes.RTSpecialName) && field.GetDefaultValue().IsNil && md.GetBlobBytes(field.Signature).SequenceEqual(new byte[] { 0x06, 0x08 }), "Int32 enum backing field");
                continue;
            }

            Require(expected.Remove(name, out var value), "exact enum literal name");
            Require(field.Attributes == (FieldAttributes.Public | FieldAttributes.Static | FieldAttributes.Literal | FieldAttributes.HasDefault), "exact enum literal flags");
            var constant = md.GetConstant(field.GetDefaultValue());
            Require(constant.TypeCode == ConstantTypeCode.Int32 && md.GetBlobReader(constant.Value).ReadInt32() == value, "exact enum literal value");
        }

        Require(expected.Count == 0, "no missing enum literal");
        foreach (var handle in md.ExportedTypes)
        {
            var exported = md.GetExportedType(handle);
            var name = md.GetString(exported.Namespace) + "." + md.GetString(exported.Name);
            Require(name != interfaceName && name != enumName, "new types must be direct definitions, not forwarded");
        }

        Console.WriteLine(JsonSerializer.Serialize(new { path = Path.GetFullPath(path), sha256 = Convert.ToHexStringLower(SHA256.HashData(File.ReadAllBytes(path))), moduleVersionId = md.GetGuid(md.GetModuleDefinition().Mvid), canonicalOwner = "WindowsBase", interfaceProperties = 8, interfaceMethodsIncludingAccessors = 17, abstractMethodsIncludingAccessors = 17, executableProductionMethodBodies = 0, enumLiteralCount = 3, coverage = "N/A: abstract declaration and enum only" }));
    }

    private static void Require(bool condition, string reason)
    {
        if (!condition) throw new InvalidDataException(reason);
    }
}
