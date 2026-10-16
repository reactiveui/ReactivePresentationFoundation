using System.Reflection.Metadata;
using System.Reflection.PortableExecutable;
using System.Security.Cryptography;
using System.Text.Json;
internal static class EnumProof
{
    internal static void Write(string dll)
    {
        dll=Path.GetFullPath(dll);
        var pdb=Path.ChangeExtension(dll,".pdb");
        using var pe=new PEReader(File.OpenRead(dll));
        var metadata=pe.GetMetadataReader();
        var type=metadata.TypeDefinitions.Select(metadata.GetTypeDefinition).Single(value => metadata.GetString(value.Namespace)=="System.Windows.Markup" && metadata.GetString(value.Name)=="XamlWriterMode");
        var methods=type.GetMethods().ToArray();
        using var provider=MetadataReaderProvider.FromPortablePdbStream(File.OpenRead(pdb));
        var debug=provider.GetMetadataReader();
        var points=methods.Sum(handle => debug.GetMethodDebugInformation(handle).GetSequencePoints().Count());
        if(methods.Length!=0 || points!=0) throw new InvalidOperationException("Enum contains executable methods/sequence points.");
        Console.WriteLine(JsonSerializer.Serialize(new { dll, dllSha256=Hash(dll), mvid=metadata.GetGuid(metadata.GetModuleDefinition().Mvid), pdb, pdbSha256=Hash(pdb), type="System.Windows.Markup.XamlWriterMode", methodDefinitions=methods.Length, sequencePoints=points, coverage="N/A: declaration-only enum has no executable methods or sequence points." },new JsonSerializerOptions {WriteIndented=true}));
    }
    private static string Hash(string path)=>Convert.ToHexStringLower(SHA256.HashData(File.ReadAllBytes(path)));
}
