using System.IO.Compression;
using System.Reflection;
using System.Text.Json;
using System.Xml.Linq;

if(args.Length==2&&args[0]=="syntax"){SyntaxCheck.Run(Path.GetFullPath(args[1]));return;}
if(args.Length==2&&args[0]=="verify"){Frozen.Verify(Path.GetFullPath(args[1]));Console.WriteLine("Frozen source/PE/PDB/CodeView and complete 41 unique rows (26 returns/15 throws) verified.");return;}
if (args.Length == 3 && args[0] == "references")
{
 string actor=Path.GetFullPath(args[1]),output=Path.GetFullPath(args[2]);
 Guard.Require(!File.Exists(output),"Fresh references file required.");
 var references=Directory.GetFiles(actor,"*.dll",SearchOption.AllDirectories).Where(p=>Guard.ManagedMvid(p) is not null).Order(StringComparer.Ordinal).ToArray();
 Guard.Require(references.Length>0,"Managed actor closure required.");
 var project=new XElement("Project",new XElement("ItemGroup",references.Select(p=>new XElement("Reference",new XAttribute("Include",AssemblyName.GetAssemblyName(p).FullName!),new XElement("HintPath",p),new XElement("Private","true")))));
 using(var stream=new FileStream(output,FileMode.CreateNew))project.Save(stream);
 Guard.Save(output+".identities.json",references.Select(p=>new{path=p,identity=AssemblyName.GetAssemblyName(p).FullName,sha256=Guard.Hash(p),mvid=Guard.Mvid(p)}));
 Console.WriteLine("Explicit private managed references: "+references.Length+"; native helpers are copied and byte guarded.");return;
}
if(args.Length!=2)throw new ArgumentException("Pack CANONICAL_PARITY_DIR FRESH_FIXTURE_DIR | references ACTOR FRESH_EXTERNAL_PROPS");
string source=Path.GetFullPath(args[0]),target=Path.GetFullPath(args[1]);
Guard.Require(!Directory.Exists(target),"Fresh fixture directory required.");Directory.CreateDirectory(target);
string identity=Path.Combine(source,"records/frozen-caller.json");
Guard.Require(Guard.Hash(identity)=="ac1aeb94c9892bfe9bdc7cdad2fdbb8d164fcc574c10ce8a36fbbc79c0416193","Fixed original identity changed.");
File.Copy(identity,Path.Combine(target,"identity.json"));
using var pin=JsonDocument.Parse(File.ReadAllText(identity));var id=pin.RootElement;
var originals=new SortedDictionary<string,string>(StringComparer.Ordinal);
var copies=new SortedDictionary<string,string>(StringComparer.Ordinal);
foreach(var item in id.GetProperty("Files").EnumerateArray())originals[item.GetProperty("Path").GetString()!]=item.GetProperty("Sha256").GetString()!;
foreach(var item in id.GetProperty("Documents").EnumerateArray())originals[item.GetProperty("Path").GetString()!]=item.GetProperty("Recorded").GetString()!;
foreach(var item in originals)
{
 Guard.Require(Guard.Hash(item.Key)==item.Value,"Original source/caller pin changed: "+item.Key);
 string relative=Path.GetRelativePath(source,item.Key);Guard.Require(!relative.StartsWith("..",StringComparison.Ordinal),"Unexpected original path.");
 string output=Path.Combine(target,"capsule",relative);Directory.CreateDirectory(Path.GetDirectoryName(output)!);File.Copy(item.Key,output);copies[item.Key]=Path.GetRelativePath(target,output);
}
Directory.CreateDirectory(Path.Combine(target,"callers"));
foreach(string suffix in new[]{".dll",".pdb",".deps.json",".runtimeconfig.json"})File.Copy(Path.Combine(source,"records/frozen-caller", "XamlAmbientAccessParity.CanonicalV188"+suffix),Path.Combine(target,"callers","XamlAmbientAccessParity.CanonicalV188"+suffix));
string genuine=Path.Combine(source,"records/genuine.json.gz");Guard.Require(Guard.Hash(genuine)=="2a3ab8a12bc9cab69c549f7bb720a1497eadd81695e9b60a822c19f3b40082ed","Fixed compressed genuine changed.");File.Copy(genuine,Path.Combine(target,"genuine.json.gz"));
using(var input=File.OpenRead(genuine))using(var zip=new GZipStream(input,CompressionMode.Decompress))using(var output=new FileStream(Path.Combine(target,"expected.json"),FileMode.CreateNew))zip.CopyTo(output);
foreach(string relative in new[]{"Evidence/Program.cs","HANDOFF.md","REPRODUCE.md"})
{
 string path=Path.Combine(source,relative),output=Path.Combine(target,"guidance",relative);Directory.CreateDirectory(Path.GetDirectoryName(output)!);File.Copy(path,output);originals[path]=Guard.Hash(path);copies[path]=Path.GetRelativePath(target,output);
}
originals[identity]=Guard.Hash(identity);originals[genuine]=Guard.Hash(genuine);
using var expected=JsonDocument.Parse(File.ReadAllText(Path.Combine(target,"expected.json")));var rows=expected.RootElement.GetProperty("Rows").EnumerateArray().ToArray();string[] ids=rows.Select(r=>r.GetProperty("Id").GetString()!).ToArray();
Guard.Require(ids.Length==41&&ids.Distinct(StringComparer.Ordinal).Count()==41,"41 exact unique cases required.");
int returns=rows.Count(r=>r.GetProperty("Outcome").GetString()=="return"),throws=rows.Count(r=>r.GetProperty("Outcome").GetString()=="throw");Guard.Require(returns+throws==41,"Canonical outcomes required.");
Guard.Save(Path.Combine(target,"expected-case-ids.json"),ids);
var files=Directory.GetFiles(target,"*",SearchOption.AllDirectories).Order(StringComparer.Ordinal).ToDictionary(p=>Path.GetRelativePath(target,p),Guard.Hash);
Guard.Save(Path.Combine(target,"manifest.json"),new{rows=41,returns,throws,originals,copies,files});
foreach(string file in new[]{"manifest.json","expected.json","expected-case-ids.json"})Console.WriteLine(file+" "+Guard.Hash(Path.Combine(target,file)));
Console.WriteLine($"41 unique canonical cases; {returns} returns; {throws} throws. No caller rebuild.");
