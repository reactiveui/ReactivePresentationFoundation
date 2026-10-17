using System.Reflection;
using System.Text.Json.Nodes;
using ReflectionAssembly = global::System.Reflection.Assembly;

internal static class Replay
{
 public static void Run(string fixture,string output)
 {
  Guard.Fixture(fixture);bool supplement=Directory.Exists(Path.Combine(fixture,"supplement"));
  int differences=RunOne(fixture,output,Guard.CallerName,Guard.CallerMvid,"XamlXmlWriterParityV105.Program",246,()=>Guard.Fixture(fixture));
  if(supplement)
  {
   string nested=Path.Combine(fixture,"supplement");var profile=Guard.PackedProfile(fixture);int total=246+profile.Rows;
   differences+=RunOne(nested,output+".supplement.json",profile.Name,profile.Mvid,profile.Type,profile.Rows,()=>Guard.Fixture(fixture));
   var all=new[]{output+".actual.json",output+".supplement.json.actual.json"}.SelectMany(path=>JsonNode.Parse(File.ReadAllText(path))!["Rows"]!.AsArray().Select(row=>row!["Id"]!.GetValue<string>())).ToArray();
   Guard.Require(all.Length==total&&all.Distinct(StringComparer.Ordinal).Count()==total,"All "+total+" rows must have independent unique IDs.");
   Guard.Save(output+".combined.json",new{rows=total,originalRows=246,supplementRows=profile.Rows,stableDifferenceCount=differences,original=output,supplement=output+".supplement.json",processId=Environment.ProcessId});
  }
  Guard.Require(differences==0,"Canonical writer parity differences: "+differences+". See "+output);
 }
 static int RunOne(string fixture,string output,string caller,string mvid,string type,int count,Action audit)
 {
  audit();Guard.Require(!File.Exists(output)&&!File.Exists(output+".actual.json")&&!File.Exists(output+".stdout.txt"),"Fresh external outputs required.");
  string dll=Path.Combine(AppContext.BaseDirectory,caller+".dll");
  // During collection, only immutable source hashes and loaded path/MVID are
  // authoritative. Coverage may rewrite runner copies, including this caller.
  var assembly=ReflectionAssembly.LoadFrom(dll);Guard.Require(Path.GetFullPath(assembly.Location)==Path.GetFullPath(dll)&&assembly.ManifestModule.ModuleVersionId.ToString()==mvid,"Loaded frozen caller path/MVID mismatch.");
  MethodInfo collect=assembly.GetType(type,true)!.GetMethod("Collect",BindingFlags.Public|BindingFlags.Static,null,[typeof(string)],null)??throw new InvalidOperationException("Frozen public Collect(string) missing.");
  var previous=Console.Out;using var stdout=new StringWriter(System.Globalization.CultureInfo.InvariantCulture);
#pragma warning disable TUnit0055 // Exact frozen public collector stdout capture in the sole NotInParallel test.
  try{Console.SetOut(stdout);collect.Invoke(null,[output+".actual.json"]);}
  finally{Console.SetOut(previous);using var file=new FileStream(output+".stdout.txt",FileMode.CreateNew);using var writer=new StreamWriter(file);writer.Write(stdout.ToString());}
#pragma warning restore TUnit0055
  var expected=JsonNode.Parse(File.ReadAllText(Path.Combine(fixture,"expected.json")))!.AsObject();var actual=JsonNode.Parse(File.ReadAllText(output+".actual.json"))!.AsObject();
  Guard.Require(expected.Select(p=>p.Key).Order().SequenceEqual(actual.Select(p=>p.Key).Order()),"Top-level canonical schema changed.");
  JsonArray left=expected["Rows"]!.AsArray(),right=actual["Rows"]!.AsArray();Guard.Require(left.Count==count&&right.Count==count&&actual["RowCount"]!.GetValue<int>()==count,"All genuine ordered rows required: "+count);
  Guard.Require(left.Select(r=>r!["Id"]!.GetValue<string>()).Distinct().Count()==count&&left.Select(r=>r!["Id"]!.GetValue<string>()).SequenceEqual(right.Select(r=>r!["Id"]!.GetValue<string>())),"Unique frozen row IDs/order changed.");
  var stableDifferences=new List<object>();var diagnosticDifferences=new List<object>();
  foreach(var p in expected){if(p.Key is "Caller" or "Runtime")continue;Diff(Stable(p.Value),Stable(actual[p.Key]),"/"+p.Key,stableDifferences);Diagnostics(p.Value,actual[p.Key],"/"+p.Key,diagnosticDifferences);}
  audit();
  Guard.Save(output,new{rows=count,processId=Environment.ProcessId,stableDifferenceCount=stableDifferences.Count,stableDifferences,diagnosticDifferences,capturedStdout=stdout.ToString(),expectedCaller=expected["Caller"],actualCaller=actual["Caller"],expectedRuntime=expected["Runtime"],actualRuntime=actual["Runtime"],scope="All ordered rows, typed inputs/results, callbacks, partial XML, metadata, culture and recursive semantic error fields compared. Only Raw and StackTrace excluded, solely on exact ten-field typed recursive error objects. Both diagnostic fields and their differences retained. Caller/runtime identity retained independently and audited by launcher. No StackTrace or TargetSite equivalence claim. Frozen Collect itself records hashes of runner files; those in-flight hashes are evidence only, never immutable-byte guards."});
  return stableDifferences.Count;
 }
 static bool StringOrNull(JsonNode? n)=>n is null||n is JsonValue v&&v.TryGetValue<string>(out _);
 static bool IntOrNull(JsonNode? n)=>n is null||n is JsonValue v&&v.TryGetValue<int>(out _);
 static bool IsError(JsonObject o)=>o.Count==10&&new[]{"Type","Message","HResult","ParamName","ObjectName","LineNumber","LinePosition","StackTrace","Raw","Inner"}.All(o.ContainsKey)&&o["Type"] is JsonValue t&&t.TryGetValue<string>(out _)&&o["Message"] is JsonValue m&&m.TryGetValue<string>(out _)&&o["HResult"] is JsonValue h&&h.TryGetValue<int>(out _)&&StringOrNull(o["ParamName"])&&StringOrNull(o["ObjectName"])&&IntOrNull(o["LineNumber"])&&IntOrNull(o["LinePosition"])&&StringOrNull(o["StackTrace"])&&o["Raw"] is JsonValue r&&r.TryGetValue<string>(out _)&&(o["Inner"] is null||o["Inner"] is JsonObject inner&&IsError(inner));
 static JsonNode? Stable(JsonNode? n){if(n is JsonObject o){bool error=IsError(o);var result=new JsonObject();foreach(var p in o){if(error&&p.Key is "Raw" or "StackTrace")continue;result.Add(p.Key,Stable(p.Value));}return result;}if(n is JsonArray a)return new JsonArray(a.Select(Stable).ToArray());return n?.DeepClone();}
 static void Diagnostics(JsonNode? e,JsonNode? a,string path,List<object> diffs){if(e is JsonObject l&&a is JsonObject r){if(IsError(l)&&IsError(r))foreach(string key in new[]{"Raw","StackTrace"})if(!JsonNode.DeepEquals(l[key],r[key]))diffs.Add(new{path=path+"/"+key,expected=l[key]?.DeepClone(),actual=r[key]?.DeepClone()});foreach(var p in l)if(r.TryGetPropertyValue(p.Key,out var v))Diagnostics(p.Value,v,path+"/"+p.Key,diffs);}else if(e is JsonArray x&&a is JsonArray y)for(int i=0;i<Math.Min(x.Count,y.Count);i++)Diagnostics(x[i],y[i],path+"/"+i,diffs);}
 static void Diff(JsonNode? e,JsonNode? a,string path,List<object> diffs){if(JsonNode.DeepEquals(e,a))return;if(e is JsonObject l&&a is JsonObject r){foreach(string key in l.Select(p=>p.Key).Union(r.Select(p=>p.Key))){bool hasExpected=l.TryGetPropertyValue(key,out var x),hasActual=r.TryGetPropertyValue(key,out var y);if(!hasExpected||!hasActual)diffs.Add(new{path=path+"/"+key,hasExpected,hasActual,expected=x?.DeepClone(),actual=y?.DeepClone()});else Diff(x,y,path+"/"+key,diffs);}return;}if(e is JsonArray left&&a is JsonArray right){for(int i=0;i<Math.Max(left.Count,right.Count);i++){if(i>=left.Count||i>=right.Count)diffs.Add(new{path=path+"/"+i,hasExpected=i<left.Count,hasActual=i<right.Count,expected=i<left.Count?left[i]?.DeepClone():null,actual=i<right.Count?right[i]?.DeepClone():null});else Diff(left[i],right[i],path+"/"+i,diffs);}return;}diffs.Add(new{path,expected=e?.DeepClone(),actual=a?.DeepClone()});}
}
