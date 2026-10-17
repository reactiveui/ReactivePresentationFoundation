using System.Reflection.Metadata;
using System.Reflection.PortableExecutable;
using System.Security.Cryptography;
using System.Text.Json;
using ReflectionAssembly = global::System.Reflection.Assembly;

internal static class Guard
{
 public const string CallerName="XamlXmlWriterParity.CanonicalV105";
 public const string CallerHash="2b5ffd1f5ddc75abbbc7f1dc247e304138fab2cb6d9bedda273490a9baa5d07d";
 public const string PdbHash="ade7b482e87f57cbf20cb8294fdd927a73a817c01ae69b2e4a5666ff9090904c";
 public const string CallerMvid="8b5345ee-fa5e-404f-9e0a-f6b412c998b4";
 public const string ManifestHash="f77294753d727461c9d516beff70a6a6a77abefb2e0e1e857f927e093875b1c1";
 public const string GenuineHash="d6503ce2ea8942f4137084a33c92db9cd34ecf6cb1ee7d24f1940dfd29a98a7c";
 public const string IdentityHash="6e8d6986c58dee717c3db5b559d03e61005e81500ea3f12d8b3fac4823b84670";
 public const string CapsuleHash="929723eeed8a40a0811e7315a323cc04441f20da8720e85bdcff529883842cbe";
 public const string SupplementName="XamlXmlWriterParity.GenericSupplementV145";
 public const string SupplementManifestHash="255968c16fa8ef435f8c864a9c7a913bfe119eab7deabc66440516b5254fea4c";
 public const string SupplementCallerHash="44a8480d33fb5bfaa0c64c3479ae4b559ca71261e90d886cc676c8960b55f4c1";
 public const string SupplementPdbHash="e0f65ae5f732dc1deb0649f5f93913224c95f956e475fec76e0a60615e07f1d0";
 public const string SupplementMvid="013aaf57-556b-45e6-809e-d58a244ae035";
 public const string SupplementExpectedHash="9b5e4fc49d66011e8077c643aa25922472ddc6da453549098847bd1a7a1c6bc7";
 public const string SupplementIdentityHash="bacd7b921aa9c8f40fa664eb5b7c339445daae6adacbd3ca49e3ca1e96cb5cbf";
 public const string CombinedManifestHash="d4cfd8af4135d248bf5666f04c784e1d987644ab94d839c7d54048bbfd6b3326";
 public const string CombinedV167ManifestHash="f9c96d96a377e2110b3f44c8243e317869ff40d8be7397d9f290385020e58126";
 internal sealed record SupplementProfile(string Name,string Type,int Rows,string Manifest,string Caller,string Pdb,string Mvid,string Expected,string Identity,string CodeView);
 public static readonly SupplementProfile V145=new(SupplementName,"XamlXmlWriterParityV145.Program",16,SupplementManifestHash,SupplementCallerHash,SupplementPdbHash,SupplementMvid,SupplementExpectedHash,SupplementIdentityHash,"f045ba76-db01-47b2-b3c0-91f80a3a0043");
 public static readonly SupplementProfile V167=new("XamlXmlWriterParity.GenericSupplementV167","XamlXmlWriterParityV167.Program",19,"bb51a368c289694de141f28f3c8e1ca03b3e66be941e65c4567b4b723d5bedbf","beee06fa48eddf8814f0d2375ef808a91179218a774e5072aa4ea861bc211cdb","065b52e3db669e4b9a47953b52d626b408c19cd7e5a145a37c62a9c824053b57","c527c0f7-5d90-41a5-9ff9-19484d8df0f9","1125d1b8e12b14c06f34e1af7cdb07877e64f6d79385846323e3b20813f51c69","7aca000ff9b2c62167f0394e026147b363deda55c2c83f6a79fb97f61120002b","2ede83a6-08bf-478d-bf01-8e46a3dd40e5");
 public static SupplementProfile Profile(string name)=>name==V145.Name?V145:name==V167.Name?V167:throw new InvalidOperationException("Only pinned V145 and V167 replacement supplement profiles are supported.");
 public static SupplementProfile PackedProfile(string fixture)
 {
  using var manifest=JsonDocument.Parse(File.ReadAllText(Path.Combine(fixture,"manifest.json")));
  return Profile(manifest.RootElement.GetProperty("supplementCaller").GetString()!);
 }
 public static readonly JsonSerializerOptions Json=new(){WriteIndented=true};
 public static void Require(bool condition,string message){if(!condition)throw new InvalidOperationException(message);}
 public static string Hash(string path)=>Convert.ToHexStringLower(SHA256.HashData(File.ReadAllBytes(path)));
 public static string Mvid(string path){using var pe=new PEReader(File.OpenRead(path));var md=pe.GetMetadataReader();return md.GetGuid(md.GetModuleDefinition().Mvid).ToString();}
 public static Dictionary<string,string> Inventory(IEnumerable<string> roots)=>roots.SelectMany(r=>Directory.GetFiles(r,"*",SearchOption.AllDirectories)).Select(Path.GetFullPath).Distinct().Order(StringComparer.Ordinal).ToDictionary(p=>p,Hash);
 public static bool Same(Dictionary<string,string> before,Dictionary<string,string> after)=>before.Count==after.Count&&before.All(p=>after.TryGetValue(p.Key,out string? value)&&p.Value==value);
 public static void Save(string path,object data){using var f=new FileStream(path,FileMode.CreateNew);JsonSerializer.Serialize(f,data,Json);}
 public static void Pair(string dll,string pdb)
 {
  using var pe=new PEReader(File.OpenRead(dll));using var provider=MetadataReaderProvider.FromPortablePdbStream(File.OpenRead(pdb));var id=provider.GetMetadataReader().DebugMetadataHeader!.Id;
  var cv=pe.ReadDebugDirectory().Where(e=>e.Type==DebugDirectoryEntryType.CodeView).Select(pe.ReadCodeViewDebugDirectoryData).Single();
  Require(cv.Age==1&&cv.Guid==new Guid(id.AsSpan(0,16))&&cv.Guid.ToString()=="7fb75f8a-7456-4f89-92ba-ece6578b2077","Frozen DLL CodeView/PDB ID mismatch.");
 }
 public static void Fixture(string fixture,bool sealedAnchor=true)
 {
  string manifest=Path.Combine(fixture,"manifest.json");if(sealedAnchor)Require(Hash(manifest)==(Directory.Exists(Path.Combine(fixture,"supplement"))?(PackedProfile(fixture)==V145?CombinedManifestHash:CombinedV167ManifestHash):ManifestHash),"Independent fixture manifest SHA anchor mismatch.");
  using var doc=JsonDocument.Parse(File.ReadAllText(manifest));var files=doc.RootElement.GetProperty("files");Require(Directory.GetFiles(fixture,"*",SearchOption.AllDirectories).Length==files.EnumerateObject().Count()+1,"Fixture recursive inventory changed.");
  foreach(var p in files.EnumerateObject())Require(Hash(Path.Combine(fixture,p.Name))==p.Value.GetString(),"Frozen fixture changed: "+p.Name);
  Require(Hash(Path.Combine(fixture,"expected.json"))==GenuineHash&&Hash(Path.Combine(fixture,"identity.json"))==IdentityHash&&Hash(Path.Combine(fixture,"canonical-v105.tar.gz"))==CapsuleHash,"Independent evidence anchors changed.");
  string dll=Path.Combine(fixture,"callers",CallerName+".dll"),pdb=Path.ChangeExtension(dll,".pdb");Require(Hash(dll)==CallerHash&&Hash(pdb)==PdbHash&&Mvid(dll)==CallerMvid,"Frozen caller SHA/PDB/MVID changed.");Pair(dll,pdb);
  using var identity=JsonDocument.Parse(File.ReadAllText(Path.Combine(fixture,"identity.json")));using var symbols=MetadataReaderProvider.FromPortablePdbStream(File.OpenRead(pdb));var md=symbols.GetMetadataReader();var documents=md.Documents.Select(h=>md.GetDocument(h)).ToArray();var originals=doc.RootElement.GetProperty("originals");
  Require(documents.Length==identity.RootElement.GetProperty("Documents").GetArrayLength(),"Frozen source document count changed.");
  for(int i=0;i<documents.Length;i++){var d=documents[i];string name=md.GetString(d.Name);Require(md.GetGuid(d.HashAlgorithm).ToString()=="8829d00f-11b8-4213-878b-770e8597ac16","SHA256 PDB documents required.");string checksum=Convert.ToHexStringLower(md.GetBlobBytes(d.Hash));var recorded=identity.RootElement.GetProperty("Documents")[i];Require(recorded.GetProperty("Name").GetString()==name&&recorded.GetProperty("Hash").GetString()==checksum,"Independent PDB/source identity mismatch.");Require(Hash(Path.Combine(fixture,"documents",i+".cs.txt"))==checksum&&Hash(name)==checksum,"Frozen PDB document/source checksum mismatch: "+name);}
  foreach(var p in originals.EnumerateObject())Require(Hash(p.Name)==p.Value.GetString(),"Original source/build/provenance changed: "+p.Name);
  if(Directory.Exists(Path.Combine(fixture,"supplement")))
  {
   var profile=Supplement(Path.Combine(fixture,"supplement"));Require(profile==PackedProfile(fixture)&&doc.RootElement.GetProperty("rows").GetInt32()==246+profile.Rows,"Packed replacement profile/count mismatch.");
   Require(!File.Exists(Path.Combine(fixture,"callers",(profile==V145?V167:V145).Name+".dll")),"Only one optional supplement caller may be packed.");
  }
 }
 public static SupplementProfile Supplement(string frozen)
 {
  using var doc=JsonDocument.Parse(File.ReadAllText(Path.Combine(frozen,"manifest-csharp.json")));var root=doc.RootElement;
  var profile=Profile(root.GetProperty("CallerName").GetString()!);
  Require(Hash(Path.Combine(frozen,"manifest-csharp.json"))==profile.Manifest,"Independent supplement manifest anchor mismatch.");
  Require(root.GetProperty("RowCount").GetInt32()==profile.Rows,"Supplement identity/count mismatch.");
  var files=root.GetProperty("files");Require(Directory.GetFiles(frozen,"*",SearchOption.AllDirectories).Length==files.EnumerateObject().Count()+1,"Supplement recursive inventory changed.");
  foreach(var p in files.EnumerateObject())Require(Hash(Path.Combine(frozen,p.Name))==p.Value.GetString(),"Supplement frozen bytes changed: "+p.Name);
  foreach(var p in root.GetProperty("originals").EnumerateObject())Require(Hash(p.Name)==p.Value.GetString(),"Supplement source/build/genuine pin changed: "+p.Name);
  Require(Hash(Path.Combine(frozen,"expected.json"))==profile.Expected&&Hash(Path.Combine(frozen,"identity.json"))==profile.Identity,"Supplement evidence anchor mismatch.");
  string dll=Path.Combine(frozen,"callers",profile.Name+".dll"),pdb=Path.ChangeExtension(dll,".pdb");Require(Hash(dll)==profile.Caller&&Hash(pdb)==profile.Pdb&&Mvid(dll)==profile.Mvid,"Supplement DLL/PDB/MVID mismatch.");
  using var pe=new PEReader(File.OpenRead(dll));using var symbols=MetadataReaderProvider.FromPortablePdbStream(File.OpenRead(pdb));var md=symbols.GetMetadataReader();
  using var identity=JsonDocument.Parse(File.ReadAllText(Path.Combine(frozen,"identity.json")));var id=identity.RootElement;
  Require(Convert.ToHexStringLower(md.DebugMetadataHeader!.Id.ToArray())==id.GetProperty("PdbId").GetString(),"Supplement portable PDB identity mismatch.");
  var cv=pe.ReadDebugDirectory().Where(e=>e.Type==DebugDirectoryEntryType.CodeView).Select(pe.ReadCodeViewDebugDirectoryData).Single();Require(cv.Age==1&&cv.Guid==new Guid(md.DebugMetadataHeader.Id.AsSpan(0,16))&&cv.Guid.ToString()==profile.CodeView,"Supplement CodeView/PDB pairing mismatch.");
  var documents=md.Documents.Select(h=>md.GetDocument(h)).ToArray();Require(documents.Length==id.GetProperty("Documents").GetArrayLength(),"Supplement PDB source count changed.");
  for(int i=0;i<documents.Length;i++){var d=documents[i];string name=md.GetString(d.Name),hash=Convert.ToHexStringLower(md.GetBlobBytes(d.Hash));var recorded=id.GetProperty("Documents")[i];Require(md.GetGuid(d.HashAlgorithm).ToString()=="8829d00f-11b8-4213-878b-770e8597ac16"&&recorded.GetProperty("Name").GetString()==name&&recorded.GetProperty("Hash").GetString()==hash&&Hash(name)==hash&&Hash(Path.Combine(frozen,"documents",i+".cs.txt"))==hash,"Supplement PDB source document mismatch: "+name);}
  return profile;
 }
 public static bool Under(string path,string root)=>path==root||path.StartsWith(root+Path.DirectorySeparatorChar,StringComparison.Ordinal);
}
