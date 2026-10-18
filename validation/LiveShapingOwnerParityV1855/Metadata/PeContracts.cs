using System.Reflection;
using System.Reflection.Metadata;
using System.Reflection.Metadata.Ecma335;
using System.Reflection.PortableExecutable;
using System.Security.Cryptography;
using System.Text.Json;

internal static class PeContracts
{
    internal static void Verify(string path, string? legacyPath)
    {
        path = Path.GetFullPath(path);
        using var stream = File.OpenRead(path);
        using var pe = new PEReader(stream);
        var md = pe.GetMetadataReader();
        var assembly = md.GetAssemblyDefinition();
        Require(md.GetString(assembly.Name) == "WindowsBase" && assembly.Version == new Version(10, 0, 0, 0), "canonical direct owner/version");
        Require(Convert.ToHexStringLower(SHA1.HashData(md.GetBlobBytes(assembly.PublicKey))[^8..].Reverse().ToArray()) == "31bf3856ad364e35", "canonical public key token");
        const string fullName = "System.ComponentModel.ICollectionViewLiveShaping";
        string Name(TypeDefinitionHandle h) { var t = md.GetTypeDefinition(h); return md.GetString(t.Namespace) + "." + md.GetString(t.Name); }
        var handles = md.TypeDefinitions.Where(h => Name(h) == fullName).ToArray();
        Require(handles.Length == 1, "one direct TypeDef");
        var type = md.GetTypeDefinition(handles.Single());
        Require(type.Attributes == (TypeAttributes.Public | TypeAttributes.Interface | TypeAttributes.Abstract | TypeAttributes.BeforeFieldInit), "exact interface flags");
        Require(type.BaseType.IsNil && type.GetInterfaceImplementations().Count == 0 && type.GetGenericParameters().Count == 0, "no inherited prerequisite or generic parameters");
        Require(type.GetProperties().Count == 9 && type.GetMethods().Count == 12 && type.GetFields().Count == 0 && type.GetEvents().Count == 0 && type.GetNestedTypes().Count() == 0 && type.GetMethodImplementations().Count == 0 && type.GetCustomAttributes().Count == 0, "exact member table cardinalities");
        var expected = new HashSet<string>(StringComparer.Ordinal);
        foreach (var suffix in new[] { "Sorting", "Filtering", "Grouping" })
        {
            expected.Add("get_CanChangeLive" + suffix);
            expected.Add("get_IsLive" + suffix);
            expected.Add("set_IsLive" + suffix);
            expected.Add("get_Live" + suffix + "Properties");
        }
        var rows = type.GetMethods().Select(h =>
        {
            var method = md.GetMethodDefinition(h);
            var name = md.GetString(method.Name);
            Require(expected.Remove(name), "exact method name: " + name);
            Require(method.Attributes == (MethodAttributes.Public | MethodAttributes.Virtual | MethodAttributes.HideBySig | MethodAttributes.NewSlot | MethodAttributes.Abstract | MethodAttributes.SpecialName), "exact abstract accessor flags: " + name);
            Require(method.ImplAttributes == MethodImplAttributes.IL && method.RelativeVirtualAddress == 0 && method.GetGenericParameters().Count == 0 && method.GetCustomAttributes().Count == 0, "zero executable body and no method annotations: " + name);
            return new { name, rva = method.RelativeVirtualAddress, flags = method.Attributes.ToString() };
        }).ToArray();
        Require(expected.Count == 0, "no missing accessors");
        foreach (var h in md.ExportedTypes)
        {
            var exported = md.GetExportedType(h);
            Require(md.GetString(exported.Namespace) + "." + md.GetString(exported.Name) != fullName, "contract has no ExportedType forwarder");
        }
        int? sequencePoints = null;
        var pdbPath = Path.ChangeExtension(path, ".pdb");
        if (File.Exists(pdbPath))
        {
            using var provider = MetadataReaderProvider.FromPortablePdbStream(File.OpenRead(pdbPath));
            var pdb = provider.GetMetadataReader();
            var codeView = pe.ReadDebugDirectory().Where(x => x.Type == DebugDirectoryEntryType.CodeView).Select(pe.ReadCodeViewDebugDirectoryData).Single();
            Require(codeView.Guid == new BlobContentId(pdb.DebugMetadataHeader!.Id).Guid, "matched PE/PDB");
            sequencePoints = type.GetMethods().Sum(h => pdb.GetMethodDebugInformation(MetadataTokens.MethodDebugInformationHandle(MetadataTokens.GetRowNumber(h))).GetSequencePoints().Count());
            Require(sequencePoints == 0, "zero sequence points");
        }
        if (legacyPath is not null)
        {
            using var legacyPe = new PEReader(File.OpenRead(legacyPath));
            var legacy = legacyPe.GetMetadataReader();
            Require(!legacy.TypeDefinitions.Any(h => { var t = legacy.GetTypeDefinition(h); return legacy.GetString(t.Namespace) + "." + legacy.GetString(t.Name) == fullName; }), "no duplicate legacy TypeDef");
            Require(!legacy.ExportedTypes.Any(h => { var t = legacy.GetExportedType(h); return legacy.GetString(t.Namespace) + "." + legacy.GetString(t.Name) == fullName; }), "no invented legacy forwarder");
            Require(!legacy.AssemblyReferences.Any(h => legacy.GetString(legacy.GetAssemblyReference(h).Name) == "WindowsBase"), "Base does not depend on Facade");
        }
        Console.WriteLine(JsonSerializer.Serialize(new { passed = true, path, sha256 = Convert.ToHexStringLower(SHA256.HashData(File.ReadAllBytes(path))), mvid = md.GetGuid(md.GetModuleDefinition().Mvid), canonicalOwner = "WindowsBase", properties = 9, abstractAccessors = 12, executableProductionMethods = 0, sequencePoints, coverage = "N/A: interface declarations only; zero production IL", rows }));
    }
    private static void Require(bool value, string reason) { if (!value) throw new InvalidDataException(reason); }
}
