using System.Text.Json;
if(args.Length is <2 or >3)throw new ArgumentException("Pack ORIGINAL_WRITER_ROOT NEW_FIXTURE [SUPPLEMENT_ROOT]");
string root=Path.GetFullPath(args[0]),fixture=Path.GetFullPath(args[1]);Guard.Require(!Directory.Exists(fixture),"Fresh immutable fixture required.");
string? supplement=args.Length==3?Path.Combine(Path.GetFullPath(args[2]),"frozen"):null;var profile=supplement is null?null:Guard.Supplement(supplement);
string identity=Path.Combine(root,"records/frozen-caller-identity.json"),genuine=Path.Combine(root,"records/genuine-final.json"),capsule=Path.Combine(root,"records/frozen-caller/canonical-v105.tar.gz");
Guard.Require(Guard.Hash(identity)==Guard.IdentityHash&&Guard.Hash(genuine)==Guard.GenuineHash&&Guard.Hash(capsule)==Guard.CapsuleHash,"Independent original evidence anchors mismatch.");
using var id=JsonDocument.Parse(File.ReadAllText(identity));var originals=new Dictionary<string,string>();
foreach(var p in id.RootElement.GetProperty("Files").EnumerateArray()){string path=p.GetProperty("Path").GetString()!;Guard.Require(Guard.Hash(path)==p.GetProperty("Sha256").GetString(),"Frozen source/build input mismatch: "+path);originals.Add(path,Guard.Hash(path));}
Directory.CreateDirectory(fixture);Directory.CreateDirectory(Path.Combine(fixture,"callers"));Directory.CreateDirectory(Path.Combine(fixture,"documents"));
foreach(var entry in new[]{(identity,"identity.json"),(genuine,"expected.json"),(capsule,"canonical-v105.tar.gz")}){File.Copy(entry.Item1,Path.Combine(fixture,entry.Item2));originals[entry.Item1]=Guard.Hash(entry.Item1);}
Directory.CreateDirectory(Path.Combine(fixture,"provenance"));
foreach(string relative in new[]{"records/oracle-inputs.sha256","records/final-evidence.sha256","records/reference-public-contract.json","records/source-pdb-checksums-check.log","PublicObservation.schema.json","DESIGN-HANDOFF.md","REPRODUCE.md"}){string path=Path.Combine(root,relative);File.Copy(path,Path.Combine(fixture,"provenance",Path.GetFileName(path)));originals[path]=Guard.Hash(path);}
int index=0;foreach(var d in id.RootElement.GetProperty("Documents").EnumerateArray()){string path=d.GetProperty("Name").GetString()!;Guard.Require(Guard.Hash(path)==d.GetProperty("Hash").GetString(),"Original PDB source document mismatch.");File.Copy(path,Path.Combine(fixture,"documents",index+++".cs.txt"));originals[path]=Guard.Hash(path);}
foreach(string ext in new[]{".dll",".pdb",".deps.json",".runtimeconfig.json"}){string path=Path.Combine(root,"Oracle/bin/Release/net10.0",Guard.CallerName+ext);File.Copy(path,Path.Combine(fixture,"callers",Guard.CallerName+ext));originals[path]=Guard.Hash(path);}
string metadata=Path.Combine(root,"Oracle/bin/Release/net10.0/System.Reflection.MetadataLoadContext.dll");File.Copy(metadata,Path.Combine(fixture,"callers",Path.GetFileName(metadata)));originals[metadata]=Guard.Hash(metadata);
if(supplement is not null)
{
 foreach(string source in Directory.GetFiles(supplement,"*",SearchOption.AllDirectories)){string destination=Path.Combine(fixture,"supplement",Path.GetRelativePath(supplement,source));Directory.CreateDirectory(Path.GetDirectoryName(destination)!);File.Copy(source,destination);originals[source]=Guard.Hash(source);}
 foreach(string source in Directory.GetFiles(Path.Combine(supplement,"callers"))){string destination=Path.Combine(fixture,"callers",Path.GetFileName(source));if(File.Exists(destination))Guard.Require(Guard.Hash(destination)==Guard.Hash(source),"Independent caller dependency collision.");else File.Copy(source,destination);}
}
var files=Guard.Inventory([fixture]).ToDictionary(p=>Path.GetRelativePath(fixture,p.Key),p=>p.Value);
if(supplement is null)Guard.Save(Path.Combine(fixture,"manifest.json"),new{version=116,rows=246,caller=Guard.CallerName,compileReferenceVersion="10.0.13",runtimeVersion="10.0.12",originalRoot=root,originals,files});
else Guard.Save(Path.Combine(fixture,"manifest.json"),new{version=116,rows=246+profile!.Rows,caller=Guard.CallerName,supplementRoot=Path.GetFullPath(args[2]),supplementCaller=profile.Name,compileReferenceVersion="10.0.13",runtimeVersion="10.0.12",originalRoot=root,originals,files});
Guard.Fixture(fixture,false);Console.WriteLine("fixture="+fixture+" manifestSha256="+Guard.Hash(Path.Combine(fixture,"manifest.json")));
