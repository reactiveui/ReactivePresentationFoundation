using System.Reflection.Metadata;
using System.Reflection.Metadata.Ecma335;
using System.Reflection.PortableExecutable;
using System.Security.Cryptography;
using System.Text.Json;

internal static class DeclarationProof
{
    public static int Run(string path)
    {
        path=Path.GetFullPath(path);
        using var pe=new PEReader(File.OpenRead(path));
        var reader=pe.GetMetadataReader();
        string pdbPath=Path.ChangeExtension(path,".pdb");
        using var provider=MetadataReaderProvider.FromPortablePdbStream(File.OpenRead(pdbPath));
        var pdb=provider.GetMetadataReader();
        var codeView=pe.ReadDebugDirectory().Where(entry=>entry.Type==DebugDirectoryEntryType.CodeView).Select(pe.ReadCodeViewDebugDirectoryData).Single();
        var pdbId=new BlobContentId(pdb.DebugMetadataHeader!.Id);
        if(codeView.Guid!=pdbId.Guid) throw new InvalidOperationException("PE/PDB identity mismatch");
        string[] names={ "System.ComponentModel.IItemProperties", "System.ComponentModel.ICollectionViewLiveShaping" };
        var rows=reader.TypeDefinitions.Select(handle=>(handle,definition:reader.GetTypeDefinition(handle)))
            .Where(pair=>names.Contains(reader.GetString(pair.definition.Namespace)+"."+reader.GetString(pair.definition.Name)))
            .Select(pair=>new {
                type=reader.GetString(pair.definition.Namespace)+"."+reader.GetString(pair.definition.Name),
                methodCount=pair.definition.GetMethods().Count,
                executableMethods=pair.definition.GetMethods().Count(handle=>reader.GetMethodDefinition(handle).RelativeVirtualAddress!=0),
                sequencePoints=pair.definition.GetMethods().Sum(handle=>pdb.GetMethodDebugInformation(MetadataTokens.MethodDebugInformationHandle(MetadataTokens.GetRowNumber(handle))).GetSequencePoints().Count()),
                methods=pair.definition.GetMethods().Select(handle=>new { name=reader.GetString(reader.GetMethodDefinition(handle).Name), flags=reader.GetMethodDefinition(handle).Attributes.ToString(), rva=reader.GetMethodDefinition(handle).RelativeVirtualAddress }).ToArray()
            }).ToArray();
        bool passed=rows.Length==2 && rows.All(row=>row.executableMethods==0 && row.sequencePoints==0);
        Console.WriteLine(JsonSerializer.Serialize(new { passed, coverage="N/A: declaration-only interfaces with zero executable methods and zero PDB sequence points", path, sha256=Convert.ToHexStringLower(SHA256.HashData(File.ReadAllBytes(path))), pdbPath,pdbSha256=Convert.ToHexStringLower(SHA256.HashData(File.ReadAllBytes(pdbPath))), mvid=reader.GetGuid(reader.GetModuleDefinition().Mvid), pdbId=codeView.Guid, rows },new JsonSerializerOptions{WriteIndented=true}));
        return passed?0:1;
    }
}
