using System.Reflection.Metadata;
using System.Reflection.PortableExecutable;
using System.Text.Json;

internal static class MarkupGuard
{
 public const string ManifestHash="180808025049260e9bab903fe126007b59021a01fddf84d2490bf03caa0c8274";
 public const string Name="XamlXmlMarkupReferenceCallerV263";
 public const string Mvid="379954b4-8ccb-4eda-8ce8-a676fe8e6bcf";
 public static void Frozen(string frozen)
 {
  Guard.Require(Guard.Hash(Path.Combine(frozen,"manifest.json"))==ManifestHash,"Independent genuine94 manifest anchor changed.");
  using var document=JsonDocument.Parse(File.ReadAllText(Path.Combine(frozen,"manifest.json")));var root=document.RootElement;
  var files=root.GetProperty("files");Guard.Require(Directory.GetFiles(frozen,"*",SearchOption.AllDirectories).Length==files.EnumerateObject().Count()+1,"Frozen94 recursive paths changed.");
  foreach(var file in files.EnumerateObject())Guard.Require(Guard.Hash(Path.Combine(frozen,file.Name))==file.Value.GetString(),"Frozen94 file changed: "+file.Name);
  foreach(var file in root.GetProperty("originals").EnumerateObject())Guard.Require(Guard.Hash(file.Name)==file.Value.GetString(),"Genuine94 source/build/capture input changed: "+file.Name);
  string dll=Path.Combine(frozen,"callers",Name+".dll"),pdb=Path.ChangeExtension(dll,".pdb");
  Guard.Require(Guard.Hash(dll)=="1e47ea2204cf7990c99f68a2111d588f6425f76ee53f20d60faca2fadce004c7"&&Guard.Hash(pdb)=="f79a6619628a1694745c6cb37bcc68afa9b51dd8cb08a9a400a6662bcd5a0e22"&&Guard.Mvid(dll)==Mvid,"Frozen94 DLL/PDB/MVID changed.");
  PairAndSources(dll,pdb);
  string host=Path.Combine(frozen,"snapshots/validation/XamlXmlMarkupParityV263/CallerHost/bin/Release/net10.0/CallerHost.dll");PairAndSources(host,Path.ChangeExtension(host,".pdb"));
  using var rows=JsonDocument.Parse(File.ReadAllText(Path.Combine(frozen,"expected.json")));var all=rows.RootElement.EnumerateArray().ToArray();
  Guard.Require(all.Length==94&&all.Select(r=>r.GetProperty("id").GetString()).Distinct().Count()==94&&all.Count(r=>r.GetProperty("error").ValueKind!=JsonValueKind.Null)==2,"All94 independent expected rows required.");
 }
 public static Dictionary<string,string> PairAndSources(string dll,string pdb)
 {
  using var pe=new PEReader(File.OpenRead(dll));using var provider=MetadataReaderProvider.FromPortablePdbStream(File.OpenRead(pdb));var md=provider.GetMetadataReader();
  var entry=pe.ReadDebugDirectory().Single(e=>e.Type==DebugDirectoryEntryType.CodeView);var cv=pe.ReadCodeViewDebugDirectoryData(entry);var id=md.DebugMetadataHeader!.Id;
  Guard.Require(cv.Age==1&&cv.Guid==new Guid(id.AsSpan(0,16))&&entry.Stamp==System.Buffers.Binary.BinaryPrimitives.ReadUInt32LittleEndian(id.AsSpan(16,4)),"PE/portable PDB identity mismatch: "+dll);
  var result=new Dictionary<string,string>(StringComparer.Ordinal);
  foreach(var handle in md.Documents){var doc=md.GetDocument(handle);string path=Path.GetFullPath(md.GetString(doc.Name)),hash=Convert.ToHexStringLower(md.GetBlobBytes(doc.Hash));Guard.Require(md.GetGuid(doc.HashAlgorithm)==new Guid("8829d00f-11b8-4213-878b-770e8597ac16")&&Guard.Hash(path)==hash,"PE/PDB/source checksum mismatch: "+path);result.Add(path,hash);}
  Guard.Require(result.Count>0,"Portable PDB source documents required.");return result;
 }
 public static (int pid,int ppid,ulong ticks) Proc(int pid)
 {
  string stat=File.ReadAllText("/proc/"+pid+"/stat");string[] fields=stat[(stat.LastIndexOf(')')+2)..].Split(' ',StringSplitOptions.RemoveEmptyEntries);
  return(pid,int.Parse(fields[1],System.Globalization.CultureInfo.InvariantCulture),ulong.Parse(fields[19],System.Globalization.CultureInfo.InvariantCulture));
 }
}
