using System.Reflection.Metadata;
using System.Reflection.PortableExecutable;
using System.IO.Compression;
using System.Security.Cryptography;
using System.Text.Json;
internal static class Guard
{
 public const string ManifestHash="b0158b80ecc840ffaecec53c8d660ba8e83e6bd91008b1983fcf4ef752f82573";
 public const string SupplementalName="XamlObjectReaderParity.IncrementalV119";
 public const string SupplementalCallerHash="86437b0ffe030d717ab6913e55f8db25b7edfc71c776a9e7585e34e06bc36075";
 public const string SupplementalMvid="026cf1ab-a475-43a4-8fc5-9e0ad3ed143f";
 public const string SupplementalManifestHash="d0b98ff718889797f8759355271bb9632c79a767340a5b922cbbb28d5894b113";
 public const string SupplementalPdbHash="1ad4a9718b4148f7ed182ba0876abb1dbabd323e99985fd5c2a52e36044d4b7a";
 public const string SupplementalSourceHash="5a3d6778f448b66f16f5a62dc7debc761277f94c14b383eb9486baa5fd3ba88a";
 public const string SupplementalOriginalRoot="/workspace/ReactivePresentationFoundation/validation/XamlObjectReaderParity/IncrementalV119";
 public const int SupplementalCases=36;
 public static void Supplemental(string root)
 {
  string manifest=Path.Combine(root,"records/manifest.sha256");Require(Hash(manifest)==SupplementalManifestHash,"Independent supplemental manifest anchor mismatch.");
  string[] lines=File.ReadAllLines(manifest);Require(Directory.GetFiles(root,"*",SearchOption.AllDirectories).Length==lines.Length+1,"Supplemental recursive inventory changed.");
  foreach(string line in lines){string[] pair=line.Split("  ",2,StringSplitOptions.None);Require(pair.Length==2&&pair[1].StartsWith(SupplementalOriginalRoot+Path.DirectorySeparatorChar,StringComparison.Ordinal),"Malformed supplemental original-source pin.");string path=Path.GetFullPath(Path.Combine(root,Path.GetRelativePath(SupplementalOriginalRoot,pair[1])));Require(path.StartsWith(Path.GetFullPath(root)+Path.DirectorySeparatorChar,StringComparison.Ordinal)&&Hash(path)==pair[0],"Supplemental immutable file changed: "+line);}
  string dll=Path.Combine(root,"records/frozen-caller",SupplementalName+".dll"),pdb=Path.ChangeExtension(dll,".pdb"),source=Path.Combine(root,"Oracle/Program.cs");Require(Hash(dll)==SupplementalCallerHash&&Mvid(dll)==SupplementalMvid,"Supplemental caller identity changed.");Require(Hash(pdb)==SupplementalPdbHash&&Hash(source)==SupplementalSourceHash,"Supplemental PDB/source pins changed.");Pair(dll,pdb);SourceProof(pdb,source);
  foreach(string path in new[]{dll,pdb}){using var archive=new GZipStream(File.OpenRead(path+".gz"),CompressionMode.Decompress);using var bytes=new MemoryStream();archive.CopyTo(bytes);Require(bytes.ToArray().AsSpan().SequenceEqual(File.ReadAllBytes(path)),"Supplemental exact archive byte proof failed.");}
  Require(global::System.Reflection.AssemblyName.GetAssemblyName(dll).Name==SupplementalName,"Supplemental assembly name must remain unique.");
 }
 public static void Sealed(string fixture){Require(Hash(Path.Combine(fixture,"manifest.json"))==ManifestHash,"Independent sealed manifest anchor mismatch.");Fixture(fixture);OriginalPins(fixture);}
 public static readonly JsonSerializerOptions Json=new(){WriteIndented=true};
 public static string Hash(string p)=>Convert.ToHexStringLower(SHA256.HashData(File.ReadAllBytes(p)));
 public static string Mvid(string p){using var pe=new PEReader(File.OpenRead(p));var md=pe.GetMetadataReader();return md.GetGuid(md.GetModuleDefinition().Mvid).ToString();}
 public static void Require(bool ok,string message){if(!ok)throw new InvalidOperationException(message);}
 public static Dictionary<string,string> Inventory(IEnumerable<string> roots)=>roots.SelectMany(r=>Directory.GetFiles(r,"*",SearchOption.AllDirectories)).Distinct().Order(StringComparer.Ordinal).ToDictionary(p=>p,Hash);
 public static void SourceProof(string pdb,string source){using var provider=MetadataReaderProvider.FromPortablePdbStream(File.OpenRead(pdb));var reader=provider.GetMetadataReader();var documents=reader.Documents.Select(h=>reader.GetDocument(h)).Where(d=>reader.GetString(d.Name).EndsWith("/Program.cs",StringComparison.Ordinal)||reader.GetString(d.Name)=="Program.cs").ToArray();Require(documents.Length==1,"Unique Program.cs PDB document required.");Require(reader.GetBlobBytes(documents[0].Hash).AsSpan().SequenceEqual(SHA256.HashData(File.ReadAllBytes(source))),"Frozen PDB document/source checksum mismatch.");}
 public static void Pair(string dll,string pdb){using var pe=new PEReader(File.OpenRead(dll));using var symbols=MetadataReaderProvider.FromPortablePdbStream(File.OpenRead(pdb));var id=symbols.GetMetadataReader().DebugMetadataHeader!.Id;Require(pe.ReadDebugDirectory().Where(x=>x.Type==DebugDirectoryEntryType.CodeView).Select(pe.ReadCodeViewDebugDirectoryData).Single().Guid==new Guid(id.AsSpan(0,16)),"DLL CodeView/PDB mismatch: "+dll);}
 public static void Fixture(string fixture){using var doc=JsonDocument.Parse(File.ReadAllText(Path.Combine(fixture,"manifest.json")));Require(Directory.GetFiles(fixture,"*",SearchOption.AllDirectories).Length==doc.RootElement.GetProperty("files").EnumerateObject().Count()+1,"Fixture recursive inventory changed.");foreach(var p in doc.RootElement.GetProperty("files").EnumerateObject())Require(Hash(Path.Combine(fixture,p.Name))==p.Value.GetString(),"Immutable fixture changed: "+p.Name);foreach(var c in doc.RootElement.GetProperty("callers").EnumerateArray()){string dll=Path.Combine(fixture,"callers",c.GetProperty("name").GetString()+".dll");Require(Hash(dll)==c.GetProperty("sha256").GetString()&&Mvid(dll)==c.GetProperty("mvid").GetString(),"Caller pin mismatch.");Pair(dll,Path.ChangeExtension(dll,".pdb"));}}
 public static void OriginalPins(string fixture){using var doc=JsonDocument.Parse(File.ReadAllText(Path.Combine(fixture,"original-source-pins.json")));foreach(var p in doc.RootElement.EnumerateObject())Require(Hash(p.Name)==p.Value.GetString(),"Original immutable source/caller changed: "+p.Name);}
}
