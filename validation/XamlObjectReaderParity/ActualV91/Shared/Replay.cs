using System.Reflection;
using System.Text.Json;
using System.Text.Json.Nodes;
using ReflectionAssembly = global::System.Reflection.Assembly;
internal static class Replay
{
 public static void Run(string fixture,string output,bool freeze=false,string? supplemental=null)
 {
 Guard.Fixture(fixture);using var manifest=JsonDocument.Parse(File.ReadAllText(Path.Combine(fixture,"manifest.json")));var failures=new List<string>();var rawDifferences=new List<object>();var stableDifferences=new List<object>();var capturedStdout=new Dictionary<string,string>();var rows=new Dictionary<string,JsonNode?>();var equivalent=new List<object>();
 int capsule=0;
 foreach(var entry in manifest.RootElement.GetProperty("callers").EnumerateArray()){
 string name=entry.GetProperty("name").GetString()!;string dll=Path.Combine(AppContext.BaseDirectory,name+".dll");
 // Coverage may rewrite the runner copy. Pin immutable source bytes and audit
 // loaded path/MVID here; Launcher checks runtime bytes before/after collection.
 Guard.Require(Guard.Hash(Path.Combine(fixture,"callers",name+".dll"))==entry.GetProperty("sha256").GetString(),"Immutable caller source pin mismatch.");
 var assembly=ReflectionAssembly.LoadFrom(dll);Guard.Require(Path.GetFullPath(assembly.Location)==Path.GetFullPath(dll)&&assembly.ManifestModule.ModuleVersionId.ToString()==entry.GetProperty("mvid").GetString(),"Loaded frozen caller path/MVID mismatch.");var main=assembly.EntryPoint??throw new InvalidOperationException("OWN frozen Main missing.");
 // The isolated [NotInParallel] test captures the genuine caller's OWN Main stdout
 // without moving its catch boundary. The saved writer is restored in finally.
#pragma warning disable TUnit0055 // Exact frozen entrypoint stdout capture requires Console.SetOut.
 string Invoke(string[] args){var log=assembly.GetType("Events")?.GetProperty("Log",BindingFlags.Public|BindingFlags.Static)?.GetValue(null);log?.GetType().GetMethod("Clear")!.Invoke(log,null);var previous=Console.Out;using var capture=new StringWriter(System.Globalization.CultureInfo.InvariantCulture);try{Console.SetOut(capture);main.Invoke(null,main.GetParameters().Length==0?null:new object[]{args});}finally{Console.SetOut(previous);}return capture.ToString();}
#pragma warning restore TUnit0055
 if(capsule==0){string[] names=Invoke(["--list"]).Split('\n',StringSplitOptions.RemoveEmptyEntries|StringSplitOptions.TrimEntries);Guard.Require(names.Length==44&&names.Distinct().Count()==44,"Original frozen 44-case order mismatch.");foreach(string caseName in names){
 string expectedPath=Path.Combine(fixture,"expected/0",caseName+".json");JsonNode expected=JsonNode.Parse(File.ReadAllText(expectedPath))!;string text=Invoke([caseName]);JsonNode actual=JsonNode.Parse(text)!;string key="Original/"+caseName;capturedStdout.Add(key,text);rows.Add(key,actual);if(!JsonNode.DeepEquals(Stable(expected["rows"]),Stable(actual["rows"])))failures.Add(key);if(!JsonNode.DeepEquals(expected["name"],actual["name"]))failures.Add(key+":name");Diff(Stable(expected["rows"]),Stable(actual["rows"]),key+"/rows",stableDifferences);Diff(expected["name"],actual["name"],key+"/name",stableDifferences);CompareRaw(expected["rows"],actual["rows"],key,rawDifferences);
 }}else{
 string text=Invoke([]);capturedStdout.Add(name,text);JsonArray actual=JsonNode.Parse(text)!.AsArray();JsonArray old=JsonNode.Parse(File.ReadAllText(Path.Combine(fixture,"expected",capsule.ToString(),"original.json")))!.AsArray();Guard.Require(actual.Count==new[]{0,15,37,26,20}[capsule]&&actual.Count==old.Count,"Frozen ordered batch count changed.");string canonicalPath=Path.Combine(fixture,"expected",capsule.ToString(),"canonical.json");
 if(freeze){var a=WithoutCatchDiagnostics(old);var b=WithoutCatchDiagnostics(actual);bool same=JsonNode.DeepEquals(a,b);equivalent.Add(new{capsule,allNonErrorFieldsAndEventsEqual=same,oldRawRetained=true});if(!same)failures.Add(name+": old non-error/events equivalence");File.WriteAllText(canonicalPath,text);}
 JsonArray expected=JsonNode.Parse(File.ReadAllText(canonicalPath))!.AsArray();
 for(int i=0;i<actual.Count;i++){string key=name+"/"+actual[i]!["name"]!.GetValue<string>();rows.Add(key,actual[i]?.DeepClone());if(!JsonNode.DeepEquals(Stable(expected[i]),Stable(actual[i])))failures.Add(key);Diff(Stable(expected[i]),Stable(actual[i]),key,stableDifferences);CompareRaw(expected[i],actual[i],key,rawDifferences);}
 }
 capsule++;
 }
 Guard.Require(rows.Count==142,"Original immutable 142-case inventory required.");
 if(supplemental is not null)
 {
  Guard.Supplemental(supplemental);
  string dll=Path.Combine(AppContext.BaseDirectory,Guard.SupplementalName+".dll");
  var assembly=ReflectionAssembly.LoadFrom(dll);
  Guard.Require(Path.GetFullPath(assembly.Location)==Path.GetFullPath(dll)&&assembly.ManifestModule.ModuleVersionId.ToString()==Guard.SupplementalMvid,"Loaded supplemental caller path/MVID mismatch.");
  string text=InvokeSupplemental(assembly);capturedStdout.Add(Guard.SupplementalName,text);
  JsonArray actual=JsonNode.Parse(text)!["cases"]!.AsArray(),expected=JsonNode.Parse(File.ReadAllText(Path.Combine(supplemental,"records/genuine.json")))!["cases"]!.AsArray();
  Guard.Require(actual.Count==Guard.SupplementalCases&&expected.Count==Guard.SupplementalCases,"Supplemental case inventory required.");
  for(int i=0;i<Guard.SupplementalCases;i++){string key=Guard.SupplementalName+"/"+expected[i]!["name"]!.GetValue<string>();rows.Add(key,actual[i]?.DeepClone());if(!JsonNode.DeepEquals(Stable(expected[i]),Stable(actual[i])))failures.Add(key);Diff(Stable(expected[i]),Stable(actual[i]),key,stableDifferences);CompareRaw(expected[i],actual[i],key,rawDifferences);}
 }
 Guard.Require(rows.Count==(supplemental is null?142:142+Guard.SupplementalCases),"Complete ordered case inventory mismatch.");File.WriteAllText(output,JsonSerializer.Serialize(new{cases=rows.Count,originalCases=142,supplementalCases=supplemental is null?0:Guard.SupplementalCases,scope="OWN frozen Main entrypoints; all public behavior fields and events compared; raw excluded only for exact six-field recursive typed Error schema. Runtime identity retained independently. No StackTrace or TargetSite equivalence claim.",failures,stableDifferences,rawDifferences,originalNonErrorEquivalence=equivalent,capturedStdout,rows},Guard.Json));
 if(freeze){string p=Path.Combine(fixture,"manifest.json");var m=JsonNode.Parse(File.ReadAllText(p))!.AsObject();var files=Guard.Inventory([fixture]).Where(x=>x.Key!=p).ToDictionary(x=>Path.GetRelativePath(fixture,x.Key),x=>x.Value);m["files"]=JsonSerializer.SerializeToNode(files);File.WriteAllText(p,m.ToJsonString(Guard.Json));}
 if(failures.Count>0)throw new InvalidOperationException(failures.Count+" parity differences: "+string.Join(", ",failures));
 }
 static string InvokeSupplemental(ReflectionAssembly assembly)
 {
  var main=assembly.EntryPoint??throw new InvalidOperationException("Supplemental OWN Main missing.");
  var previous=Console.Out;using var capture=new StringWriter(System.Globalization.CultureInfo.InvariantCulture);
  // The same sole [NotInParallel] test captures OWN Main without changing its
  // catch boundary and restores the saved writer even if invocation fails.
#pragma warning disable TUnit0055 // Frozen supplemental OWN Main stdout capture.
  try{Console.SetOut(capture);main.Invoke(null,main.GetParameters().Length==0?null:new object[]{Array.Empty<string>()});}
  finally{Console.SetOut(previous);}
#pragma warning restore TUnit0055
  return capture.ToString();
 }
 static bool IsError(JsonObject o)=>o.Count==6&&new[]{"type","Message","param","HResult","inner","raw"}.All(o.ContainsKey)&&o["type"] is JsonValue t&&t.TryGetValue<string>(out _)&&o["Message"] is JsonValue m&&m.TryGetValue<string>(out _)&&o["HResult"] is JsonValue h&&h.TryGetValue<int>(out _)&&o["raw"] is JsonValue r&&r.TryGetValue<string>(out _)&&(o["param"] is null||o["param"] is JsonValue p&&p.TryGetValue<string>(out _))&&(o["inner"] is null||o["inner"] is JsonObject inner&&IsError(inner));
 static void Diff(JsonNode? e,JsonNode? a,string path,List<object> differences){if(JsonNode.DeepEquals(e,a))return;if(e is JsonObject left&&a is JsonObject right){foreach(string key in left.Select(p=>p.Key).Union(right.Select(p=>p.Key))){bool hasExpected=left.TryGetPropertyValue(key,out var expected),hasActual=right.TryGetPropertyValue(key,out var actual);if(!hasExpected||!hasActual)differences.Add(new{path=path+"/"+key,hasExpected,hasActual,expected=expected?.DeepClone(),actual=actual?.DeepClone()});else Diff(expected,actual,path+"/"+key,differences);}return;}if(e is JsonArray l&&a is JsonArray r){for(int i=0;i<Math.Max(l.Count,r.Count);i++){if(i>=l.Count||i>=r.Count)differences.Add(new{path=path+"/"+i,hasExpected=i<l.Count,hasActual=i<r.Count,expected=i<l.Count?l[i]?.DeepClone():null,actual=i<r.Count?r[i]?.DeepClone():null});else Diff(l[i],r[i],path+"/"+i,differences);}return;}differences.Add(new{path,expected=e?.DeepClone(),actual=a?.DeepClone()});}
 static JsonNode? Stable(JsonNode? n){if(n is JsonObject o){var r=new JsonObject();foreach(var p in o){if(IsError(o)&&p.Key=="raw")continue;r.Add(p.Key,Stable(p.Value));}return r;}if(n is JsonArray a)return new JsonArray(a.Select(Stable).ToArray());return n?.DeepClone();}
 static JsonNode? WithoutCatchDiagnostics(JsonNode? n){if(n is JsonObject o){var r=new JsonObject();bool diagnostic=o.ContainsKey("error");foreach(var p in o){if(diagnostic&&p.Key is "error" or "Message" or "inner" or "innerMessage" or "raw")continue;r.Add(p.Key,WithoutCatchDiagnostics(p.Value));}return r;}if(n is JsonArray a)return new JsonArray(a.Select(WithoutCatchDiagnostics).ToArray());return n?.DeepClone();}
 static void CompareRaw(JsonNode? e,JsonNode? a,string path,List<object> diffs){if(e is JsonObject left&&a is JsonObject right){if(IsError(left)&&IsError(right)&&!JsonNode.DeepEquals(left["raw"],right["raw"]))diffs.Add(new{path=path+"/raw",expected=left["raw"]?.GetValue<string>(),actual=right["raw"]?.GetValue<string>()});foreach(var p in left)if(right.TryGetPropertyValue(p.Key,out var value))CompareRaw(p.Value,value,path+"/"+p.Key,diffs);}else if(e is JsonArray l&&a is JsonArray r)for(int i=0;i<Math.Min(l.Count,r.Count);i++)CompareRaw(l[i],r[i],path+"/"+i,diffs);}
}
