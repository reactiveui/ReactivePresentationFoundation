using System.Reflection;
using System.Runtime.Loader;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.IO.Compression;
using ReflectionAssembly = global::System.Reflection.Assembly;
string root=Path.GetFullPath(args[1]); Guard.Original(root);
string work=Path.Combine(root,"ActualV87"), canonical=Path.Combine(work,"CanonicalV2");
string oldError="    static object Error(Exception e) => new { type = e.GetType().FullName, param = (e as ArgumentException)?.ParamName, e.Message, line = (e as XamlException)?.LineNumber, position = (e as XamlException)?.LinePosition, raw = e.ToString() };";
string newError="    static object Error(Exception e) => new { type = e.GetType().FullName, param = (e as ArgumentException)?.ParamName, e.Message, line = (e as XamlException)?.LineNumber, position = (e as XamlException)?.LinePosition, raw = e.ToString(), HResult = e.HResult, inner = e.InnerException is null ? null : Error(e.InnerException) };";
string original=File.ReadAllText(Path.Combine(root,"Oracle/Program.cs")); Guard.Require(original.Split(oldError).Length==2,"Exact original Error helper must occur once.");
if(args[0]=="prepare")
{
 Guard.Require(!Directory.Exists(canonical),"New canonical source required."); Directory.CreateDirectory(canonical);
 File.WriteAllText(Path.Combine(canonical,"Program.cs"),original.Replace(oldError,newError,StringComparison.Ordinal));
 File.Copy(Path.Combine(root,"Oracle/PortableTypes.cs"),Path.Combine(canonical,"PortableTypes.cs"));
 File.Copy(Path.Combine(root,"Oracle/Oracle.csproj"),Path.Combine(canonical,"CanonicalV2.csproj"));
 File.WriteAllText(Path.Combine(work,"records/v2-source-diff-proof.json"),JsonSerializer.Serialize(new{originalSha256=Guard.Hash(Path.Combine(root,"Oracle/Program.cs")),newSha256=Guard.Hash(Path.Combine(canonical,"Program.cs")),onlyErrorHelperChanged=File.ReadAllText(Path.Combine(canonical,"Program.cs")).Replace(newError,oldError,StringComparison.Ordinal)==original,portableTypesUnchanged=Guard.Hash(Path.Combine(root,"Oracle/PortableTypes.cs"))==Guard.Hash(Path.Combine(canonical,"PortableTypes.cs")),oldError,newError,scope="Only OWN Error helper gains HResult and recursive typed inner; all operations and line counts unchanged."},Guard.Json));
}
else if(args[0]=="freeze")
{
 Guard.Require(Environment.Version.ToString()=="10.0.12" && Directory.GetCurrentDirectory()==root,"Exact genuine 10.0.12 and canonical CWD required.");
 Guard.Require(File.ReadAllText(Path.Combine(canonical,"Program.cs")).Replace(newError,oldError,StringComparison.Ordinal)==original,"Operations source changed.");
 string fixture=Path.GetFullPath(args[2]); Guard.Require(!Directory.Exists(fixture),"New immutable v2 fixture required."); Directory.CreateDirectory(fixture);
 string built=Path.Combine(canonical,"bin/Release/net10.0");
 string genuine=Path.Combine(root,"Oracle/bin/Release/net10.0");
 AssemblyLoadContext.Default.Resolving+=(context,name)=>{string path=Path.Combine(genuine,name.Name+".dll");return File.Exists(path)?context.LoadFromAssemblyPath(path):null;};
 var assembly=ReflectionAssembly.LoadFrom(Path.Combine(built,Guard.Name+".dll")); var type=assembly.GetType("Program",true)!; const BindingFlags flags=BindingFlags.Static|BindingFlags.NonPublic;
 var main=type.GetMethod("Main",flags)!; var cases=((IEnumerable<string>)type.GetMethod("Cases",flags)!.Invoke(null,null)!).ToArray();
 var expectedOriginal=JsonNode.Parse(File.ReadAllText(Path.Combine(root,"records/expected-public-observations.json")))!["expected"]!.AsObject(); var streamsOriginal=JsonNode.Parse(File.ReadAllText(Path.Combine(root,"records/expected-public-node-streams.json")))!["streams"]!.AsObject();
 var rows=new JsonObject(); var failures=new List<string>(); int originalErrorRows=0; int nonErrorRows=0;
 foreach(string name in cases)
 {
  var previous=Console.Out; using var capture=new StringWriter(System.Globalization.CultureInfo.InvariantCulture);
  try{Console.SetOut(capture);main.Invoke(null,new object[]{new[]{name}});}finally{Console.SetOut(previous);}
  var value=JsonNode.Parse(capture.ToString())!; rows.Add(name,value);
  if(expectedOriginal[name]?["status"]?.GetValue<string>()=="managed-exception") originalErrorRows++;else nonErrorRows++;
  if(!JsonNode.DeepEquals(Stable(value,true),Stable(expectedOriginal[name],true))) failures.Add(name+": original stable public fields");
  if(streamsOriginal.TryGetPropertyValue(name,out var stream)&&!JsonNode.DeepEquals(stream,value["value"]?["nodes"]))failures.Add(name+": original stream");
 }
 Guard.Require(cases.Length==113&&streamsOriginal.Count==73&&originalErrorRows==28&&nonErrorRows==85,"Original frozen inventory changed.");
 string callers=Path.Combine(fixture,"callers");Directory.CreateDirectory(callers);
 foreach(string ext in new[]{".dll",".pdb",".deps.json",".runtimeconfig.json"})File.Copy(Path.Combine(built,Guard.Name+ext),Path.Combine(callers,Guard.Name+ext));
 string frozen=Path.Combine(work,"records/frozen-caller-v2");Directory.CreateDirectory(frozen);
 foreach(string ext in new[]{".dll",".pdb"}){using var output=new GZipStream(File.Create(Path.Combine(frozen,Guard.Name+ext+".gz")),CompressionLevel.SmallestSize);output.Write(File.ReadAllBytes(Path.Combine(callers,Guard.Name+ext)));}
 foreach(string ext in new[]{".deps.json",".runtimeconfig.json"})File.Copy(Path.Combine(callers,Guard.Name+ext),Path.Combine(frozen,Guard.Name+ext));
 foreach(string dir in new[]{"Inputs","Oracle"})foreach(string file in Directory.GetFiles(Path.Combine(root,dir),"*",SearchOption.TopDirectoryOnly)){string dest=Path.Combine(fixture,dir,Path.GetFileName(file));Directory.CreateDirectory(Path.GetDirectoryName(dest)!);File.Copy(file,dest);}
 foreach(string file in Directory.GetFiles(canonical,"*",SearchOption.TopDirectoryOnly)){string dest=Path.Combine(fixture,"CanonicalV2",Path.GetFileName(file));Directory.CreateDirectory(Path.GetDirectoryName(dest)!);File.Copy(file,dest);}
 File.Copy(Path.Combine(root,"records/pins.json"),Path.Combine(fixture,"pins.json")); File.Copy(Path.Combine(root,"records/canonical-declared-rows.json"),Path.Combine(fixture,"canonical-declared-rows.json"));
 File.Copy(Path.Combine(root,"records/expected-public-node-streams.json"),Path.Combine(fixture,"expected-public-node-streams.json"));
 File.WriteAllText(Path.Combine(fixture,"expected-public-observations.json"),JsonSerializer.Serialize(new{scope="Version 2 genuine public observations: identical operations; recursive typed inner exceptions and HResult added; raw diagnostics preserved; no stack/TargetSite equivalence claim.",expected=rows},Guard.Json));
 var receipt=new{scope="New OWN canonical caller: original operations unchanged, only Error helper extended; original 113 full raw capsule remains immutable; no stack/TargetSite equivalence claim.",originalPinsSha256=Guard.PinsHash,callerSha256=Guard.Hash(Path.Combine(callers,Guard.Name+".dll")),callerMvid=Guard.Mvid(Path.Combine(callers,Guard.Name+".dll")),pdbSha256=Guard.Hash(Path.Combine(callers,Guard.Name+".pdb")),sourceDiffProofSha256=Guard.Hash(Path.Combine(work,"records/v2-source-diff-proof.json")),originalErrorRows,nonErrorRows,streams=streamsOriginal.Count,cases=cases.Length,failures,files=Guard.Inventory(new[]{fixture})};
 File.WriteAllText(Path.Combine(fixture,"v2-pins.json"),JsonSerializer.Serialize(receipt,Guard.Json)); File.Copy(Path.Combine(fixture,"v2-pins.json"),Path.Combine(work,"records/v2-pins.json")); Guard.Require(failures.Count==0,"Genuine v2 differs from original stable public operations.");
}
else throw new ArgumentException("prepare|freeze");
Guard.Original(root);
static bool IsError(JsonObject obj)=>obj.Count is 6 or 8 && new[]{"type","param","Message","line","position","raw"}.All(obj.ContainsKey) && obj["type"] is JsonValue && (obj.Count==6 || obj.ContainsKey("HResult")&&obj.ContainsKey("inner"));
static bool HasError(JsonNode? node)=>node is JsonObject obj?(IsError(obj)||obj.Any(p=>HasError(p.Value))):node is JsonArray array&&array.Any(HasError);
static JsonNode? Stable(JsonNode? node,bool originalComparison)
{
 if(node is JsonObject obj){bool error=IsError(obj);var clone=new JsonObject();foreach(var p in obj){if(error&&(p.Key=="raw"||originalComparison&&p.Key is "HResult" or "inner"))continue;clone.Add(p.Key,Stable(p.Value,originalComparison));}return clone;}
 if(node is JsonArray array)return new JsonArray(array.Select(n=>Stable(n,originalComparison)).ToArray());return node?.DeepClone();
}
