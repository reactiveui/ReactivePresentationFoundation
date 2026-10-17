using System.Reflection;
using System.Text.Json.Nodes;

internal static class MarkupReplay
{
 public static int Run(string frozen,string output,Action audit)
 {
  audit();var assembly=System.Reflection.Assembly.LoadFrom(Path.Combine(AppContext.BaseDirectory,MarkupGuard.Name+".dll"));
  Guard.Require(Path.GetFullPath(assembly.Location)==Path.Combine(AppContext.BaseDirectory,MarkupGuard.Name+".dll")&&assembly.ManifestModule.ModuleVersionId.ToString()==MarkupGuard.Mvid,"Loaded unchanged markup caller path/MVID mismatch.");
  var run=assembly.GetType("XamlXmlMarkupReferenceCalls",true)!.GetMethod("Run",BindingFlags.Public|BindingFlags.Static,null,Type.EmptyTypes,null)??throw new InvalidOperationException("Authored public Run() missing.");
  string? result=null;var previous=Console.Out;using var stdout=new StringWriter(System.Globalization.CultureInfo.InvariantCulture);
#pragma warning disable TUnit0055
  try{Console.SetOut(stdout);result=(string)run.Invoke(null,null)!;}
  finally{Console.SetOut(previous);File.WriteAllText(output+".stdout.txt",stdout.ToString());}
#pragma warning restore TUnit0055
  File.WriteAllText(output+".actual.json",result);var expected=JsonNode.Parse(File.ReadAllText(Path.Combine(frozen,"expected.json")))!.AsArray();var actual=JsonNode.Parse(result)!.AsArray();
  Guard.Require(expected.Count==94&&actual.Count==94,"All94 rows must execute.");
  Guard.Require(expected.Select(r=>r!["id"]!.GetValue<string>()).SequenceEqual(actual.Select(r=>r!["id"]!.GetValue<string>()))&&actual.Select(r=>r!["id"]!.GetValue<string>()).Distinct().Count()==94,"All94 unique ordered stable IDs required.");
  var proof=new List<object>();int differences=0;
  for(int i=0;i<94;i++)
  {
   bool equal=JsonNode.DeepEquals(Stable(expected[i]),Stable(actual[i]));if(!equal)differences++;
   proof.Add(new{id=expected[i]!["id"]!.GetValue<string>(),pass=equal,expected=expected[i]?.DeepClone(),actual=actual[i]?.DeepClone(),stackDiagnostics=Stacks(expected[i],actual[i])});
  }
  audit();Guard.Save(output,new{rows=94,returns=actual.Count(r=>r!["error"] is null),expectedThrows=2,actualThrows=actual.Count(r=>r!["error"] is not null),stableDifferenceCount=differences,processId=Environment.ProcessId,proof,scope="Every row field, exact XML bytes as UTF8 text, typed recursive errors compared. Only Stack in exact six-key recursive typed error objects is diagnostic; complete expected/actual Stack retained. Authored public Run() called unchanged once; no generated expectations from actor."});
  return differences;
 }
 static bool Text(JsonNode? n)=>n is null||n is JsonValue v&&v.TryGetValue<string>(out _);
 static bool Error(JsonObject o)=>o.Count==6&&new[]{"Type","Message","HResult","ParamName","Inner","Stack"}.All(o.ContainsKey)&&o["Type"] is JsonValue t&&t.TryGetValue<string>(out _)&&o["Message"] is JsonValue m&&m.TryGetValue<string>(out _)&&o["HResult"] is JsonValue h&&h.TryGetValue<int>(out _)&&Text(o["ParamName"])&&Text(o["Stack"])&&(o["Inner"] is null||o["Inner"] is JsonObject inner&&Error(inner));
 static JsonNode? Stable(JsonNode? node)
 {
  if(node is JsonObject o){var copy=new JsonObject();bool error=Error(o);foreach(var p in o)if(!(error&&p.Key=="Stack"))copy.Add(p.Key,Stable(p.Value));return copy;}
  if(node is JsonArray a)return new JsonArray(a.Select(Stable).ToArray());return node?.DeepClone();
 }
 static object[] Stacks(JsonNode? expected,JsonNode? actual)
 {
  var result=new List<object>();void Visit(JsonNode? e,JsonNode? a,string path){if(e is JsonObject l&&a is JsonObject r){if(Error(l)&&Error(r)&&!JsonNode.DeepEquals(l["Stack"],r["Stack"]))result.Add(new{path=path+"/Stack",expected=l["Stack"]?.DeepClone(),actual=r["Stack"]?.DeepClone()});foreach(var p in l)if(r.TryGetPropertyValue(p.Key,out var value))Visit(p.Value,value,path+"/"+p.Key);}else if(e is JsonArray x&&a is JsonArray y)for(int i=0;i<Math.Min(x.Count,y.Count);i++)Visit(x[i],y[i],path+"/"+i);}
  Visit(expected,actual,"");return result.ToArray();
 }
 public static void OldProof(string fixture,string output)
 {
  var proof=new List<object>();foreach(var pair in new[]{(fixture,output),(Path.Combine(fixture,"supplement"),output+".supplement.json")})
  {
   using var expected=System.Text.Json.JsonDocument.Parse(File.ReadAllText(Path.Combine(pair.Item1,"expected.json")));using var actual=System.Text.Json.JsonDocument.Parse(File.ReadAllText(pair.Item2+".actual.json"));using var comparison=System.Text.Json.JsonDocument.Parse(File.ReadAllText(pair.Item2));
   var errors=comparison.RootElement.GetProperty("stableDifferences").EnumerateArray().ToArray();var left=expected.RootElement.GetProperty("Rows");var right=actual.RootElement.GetProperty("Rows");
   for(int i=0;i<left.GetArrayLength();i++){int row=i;bool pass=!errors.Any(d=>{string p=d.GetProperty("path").GetString()!;return p=="/Rows/"+row||p.StartsWith("/Rows/"+row+"/",StringComparison.Ordinal);});proof.Add(new{id=left[i].GetProperty("Id").GetString(),pass,expected=left[i].Clone(),actual=right[i].Clone()});}
  }
  Guard.Require(proof.Count==265,"Complete unchanged265 proof required.");Guard.Save(output+".case-proof.json",new{rows=265,processId=Environment.ProcessId,proof,scope="Case status follows unchanged legacy Replay exact typed diagnostic policy; full metadata and non-row differences remain authoritative in the independent legacy comparisons."});
 }
}
