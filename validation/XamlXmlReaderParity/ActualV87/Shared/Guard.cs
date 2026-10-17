using System.Reflection.Metadata;
using System.Reflection.PortableExecutable;
using System.Security.Cryptography;
using System.Text.Json;
using ReflectionAssembly = global::System.Reflection.Assembly;
internal static class Guard
{
 public const string Name = "XamlXmlReaderParity.Canonical";
 public const string CallerHash = "61b60c691f8af870cf19bbf419d6846ba9c1ef8e42f00b902915f9caaa3f7400";
 public const string CallerMvid = "0c7f0578-186b-42d1-88b5-7fc5e21983bc";
 public const string PdbHash = "c547801a6a8f3d36d3d414bfcc750528548cf05fd274dbcce7901d2882aa19ad";
 public const string V2CallerHash = "e6c04737777ea8da631340f1e79e63a5b69acc36969c5307ce7375b0979a5d48";
 public const string V2CallerMvid = "cd62a0e4-391e-4cf6-9b65-e2b7fe5dc5c1";
 public const string V2PdbHash = "4130157e37b3a680131d51d7a43fb457a3bb5e3a8a36b5b7f93335b8c1d12a98";
 public const string V2PinsHash = "cf20b1e41297e58e6db597644298aea00ca68da8c8adcb5a293f0eebb48b5660";
 public const string PinsHash = "8ebdced20bf01b53deaf1a9f56cb45096daaf5a0c5f4d1e3b3af7b1e0ff36900";
 public const string SupplementalName = "XamlXmlReaderParity.SupplementV119";
 public const string SupplementalHash = "5395a3ced025e09b001be939573c0c90aab930259830cc948167294193b2ed62";
 public const string SupplementalMvid = "292e29f8-c69c-4660-8257-7920a8cd730f";
 public const string SupplementalPdbHash = "432658311cb2c408ab9dfee92e2cd0592dc0450bb2a54ab15e6336fa832d75af";
 public const string SupplementalPinsHash = "1b666dac2f20677c627d9fd8413dbfc2d48773eaaf2d8bb74a7f6cda80d803dd";
 public static readonly JsonSerializerOptions Json = new() { WriteIndented = true };
 public static string Hash(string path) => Convert.ToHexStringLower(SHA256.HashData(File.ReadAllBytes(path)));
 public static string Mvid(string path) { using var pe = new PEReader(File.OpenRead(path)); var md=pe.GetMetadataReader(); return md.GetGuid(md.GetModuleDefinition().Mvid).ToString(); }
 public static void Require(bool condition,string message) { if(!condition) throw new InvalidOperationException(message); }
 public static void Frozen(string dir)
 {
  string dll=Path.Combine(dir,Name+".dll"), pdb=Path.Combine(dir,Name+".pdb");
  bool v2=Hash(dll)==V2CallerHash;
  Require(Hash(dll)==(v2?V2CallerHash:CallerHash) && Mvid(dll)==(v2?V2CallerMvid:CallerMvid) && Hash(pdb)==(v2?V2PdbHash:PdbHash),"Original or additive Error-only V2 frozen caller DLL/PDB/MVID mismatch.");
  using var pe=new PEReader(File.OpenRead(dll)); using var symbols=MetadataReaderProvider.FromPortablePdbStream(File.OpenRead(pdb));
  var id=symbols.GetMetadataReader().DebugMetadataHeader!.Id;
  Require(pe.ReadDebugDirectory().Where(x=>x.Type==DebugDirectoryEntryType.CodeView).Select(pe.ReadCodeViewDebugDirectoryData).Single().Guid==new Guid(id.AsSpan(0,16)),"Original caller CodeView/PDB mismatch.");
 }
 public static Dictionary<string,string> Inventory(IEnumerable<string> roots) => roots.SelectMany(r=>Directory.GetFiles(r,"*",SearchOption.AllDirectories)).Distinct().Order(StringComparer.Ordinal).ToDictionary(p=>p,Hash);
 public static void Original(string root)
 {
  string pins=Path.Combine(root,"records/pins.json"); Require(Hash(pins)==PinsHash,"Independent original pin receipt anchor mismatch.");
  using var json=JsonDocument.Parse(File.ReadAllText(pins));
  foreach(var p in json.RootElement.GetProperty("files").EnumerateObject()) Require(Hash(Path.Combine(root,p.Name))==p.Value.GetString(),"Original frozen source/input/receipt changed: "+p.Name);
 }
 public static void Fixture(string fixture)
 {
  Frozen(Path.Combine(fixture,"callers"));
  Require(Hash(Path.Combine(fixture,"pins.json"))==PinsHash,"Fixture original receipt anchor changed.");
  string v2Pins=Path.Combine(fixture,"v2-pins.json");
  if(File.Exists(v2Pins))
  {
   Require(Hash(v2Pins)==V2PinsHash,"Immutable V2 source/oracle/inputs/actor receipt anchor mismatch.");
   using var v2=JsonDocument.Parse(File.ReadAllText(v2Pins));
   foreach(var file in v2.RootElement.GetProperty("files").EnumerateObject()) Require(Hash(file.Name)==file.Value.GetString(),"V2 frozen inventory changed: "+file.Name);
   return;
  }
  using var pins=JsonDocument.Parse(File.ReadAllText(Path.Combine(fixture,"pins.json")));
  var files=pins.RootElement.GetProperty("files");
  foreach(string path in Directory.GetFiles(fixture,"*",SearchOption.AllDirectories))
  {
   string relative=Path.GetRelativePath(fixture,path);
   if(relative.StartsWith("callers/",StringComparison.Ordinal)||relative is "fixture-manifest.json" or "pins.json") continue;
   if(relative=="dependency-source-pins.json") { Require(Hash(path)=="a72490d328047a15619b5e5d30a0e76cfaaf8c66138376da3f3bd434dc79638e","Dependency source pin receipt changed."); continue; }
   string key=relative.StartsWith("Inputs/",StringComparison.Ordinal)||relative.StartsWith("Oracle/",StringComparison.Ordinal)?relative:"records/"+relative;
   Require(Hash(path)==files.GetProperty(key).GetString(),"Fixture independent original source/input/oracle pin mismatch: "+path);
  }
 }
 public static void Loaded(string manifest)
 {
  using var json=JsonDocument.Parse(File.ReadAllText(manifest));
  foreach(var b in json.RootElement.GetProperty("bindings").EnumerateArray())
  {
   string source=b.GetProperty("source").GetString()!, runtime=b.GetProperty("runtime").GetString()!, hash=b.GetProperty("sha256").GetString()!;
   Require(Hash(source)==hash,"Independent immutable source SHA mismatch: "+source);
   if(b.GetProperty("mvid").ValueKind==JsonValueKind.String)
   {
    string mvid=b.GetProperty("mvid").GetString()!; Require(Mvid(source)==mvid,"Independent immutable source MVID mismatch.");
    var loaded=AppDomain.CurrentDomain.GetAssemblies().Where(a=>!a.IsDynamic && Path.GetFileName(a.Location)==Path.GetFileName(runtime)).ToArray();
    if(loaded.Length>0) Require(loaded.Length==1 && Path.GetFullPath(loaded[0].Location)==runtime && loaded[0].ManifestModule.ModuleVersionId.ToString()==mvid,"Loaded path/MVID mismatch: "+runtime);
   }
  }
 }
 public static bool CallerVariant(string manifest,string callerPath,bool supplemental=false)
 {
  using var json=JsonDocument.Parse(File.ReadAllText(manifest));
  var binding=json.RootElement.GetProperty("bindings").EnumerateArray().Single(b=>b.GetProperty("runtime").GetString()==Path.GetFullPath(callerPath));
  string source=binding.GetProperty("source").GetString()!, hash=binding.GetProperty("sha256").GetString()!, mvid=binding.GetProperty("mvid").GetString()!;
  bool v2=supplemental || hash==V2CallerHash;
  Require(hash==(supplemental?SupplementalHash:v2?V2CallerHash:CallerHash) && mvid==(supplemental?SupplementalMvid:v2?V2CallerMvid:CallerMvid),"Independent manifest frozen caller variant mismatch.");
  Require(Hash(source)==hash && Mvid(source)==mvid,"Independent immutable frozen caller source changed.");
  return v2;
 }
 public static void SupplementalSource(string root)
 {
  string pins=Path.Combine(root,"records/pins.json"); Require(Hash(pins)==SupplementalPinsHash,"Independent supplemental source receipt anchor mismatch.");
  using var document=JsonDocument.Parse(File.ReadAllText(pins));
  foreach(var file in document.RootElement.GetProperty("files").EnumerateObject()) Require(Hash(Path.Combine(root,file.Name))==file.Value.GetString(),"Supplemental original source/input/record changed: "+file.Name);
 }
 public static void SupplementalFrozen(string callers)
 {
  string dll=Path.Combine(callers,SupplementalName+".dll"),pdb=Path.Combine(callers,SupplementalName+".pdb");
  Require(Hash(dll)==SupplementalHash && Mvid(dll)==SupplementalMvid && Hash(pdb)==SupplementalPdbHash,"Independent supplemental frozen DLL/PDB/MVID mismatch.");
  using var pe=new PEReader(File.OpenRead(dll)); using var symbols=MetadataReaderProvider.FromPortablePdbStream(File.OpenRead(pdb));
  Require(pe.ReadDebugDirectory().Where(e=>e.Type==DebugDirectoryEntryType.CodeView).Select(pe.ReadCodeViewDebugDirectoryData).Single().Guid==new Guid(symbols.GetMetadataReader().DebugMetadataHeader!.Id.AsSpan(0,16)),"Supplemental CodeView/PDB mismatch.");
 }
 public static void SupplementalFixture(string fixture)
 {
  SupplementalSource(Path.Combine(fixture,"source")); SupplementalFrozen(Path.Combine(fixture,"callers"));
 }
}
