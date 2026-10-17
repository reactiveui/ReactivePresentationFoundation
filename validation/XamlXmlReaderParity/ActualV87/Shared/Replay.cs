using System.Reflection;
using System.Text.Json;
using System.Text.Json.Nodes;
using ReflectionAssembly = global::System.Reflection.Assembly;
internal static class Replay
{
 public static object Run(string callerPath,string expectedPath,string? streamsPath,string output,string? canonicalDirectory=null,string? bindingManifest=null,bool supplemental=false)
 {
  string workingDirectory=Directory.GetCurrentDirectory();
  bool v2;
  if(bindingManifest is not null) v2=Guard.CallerVariant(bindingManifest,callerPath,supplemental);
  else { Guard.Frozen(Path.GetDirectoryName(callerPath)!); v2=Guard.Hash(callerPath)==Guard.V2CallerHash; }
  var assembly=ReflectionAssembly.LoadFrom(callerPath); Guard.Require(Path.GetFullPath(assembly.Location)==Path.GetFullPath(callerPath) && assembly.ManifestModule.ModuleVersionId.ToString()==(supplemental?Guard.SupplementalMvid:v2?Guard.V2CallerMvid:Guard.CallerMvid),"Loaded frozen caller path/MVID mismatch.");
  var type=assembly.GetType("Program",true)!;
  var flags=BindingFlags.NonPublic|BindingFlags.Static;
  var main=type.GetMethod("Main",flags)!;
  string[] cases=((IEnumerable<string>)type.GetMethod("Cases",flags)!.Invoke(null,null)!).ToArray();
  var expected=JsonNode.Parse(File.ReadAllText(expectedPath))!["expected"]!.AsObject();
  var streams=streamsPath is null?new JsonObject():JsonNode.Parse(File.ReadAllText(streamsPath))!["streams"]!.AsObject();
  int requiredCases=supplemental?54:113,requiredStreams=supplemental?0:73;
  Guard.Require(cases.Length==requiredCases && expected.Count==requiredCases && cases.Distinct().Count()==requiredCases && cases.ToHashSet().SetEquals(expected.Select(x=>x.Key)) && streams.Count==requiredStreams,"Frozen case/stream inventory mismatch.");
  var rows=new Dictionary<string,JsonNode?>(); var failures=new List<string>(); var bytes=new Dictionary<string,bool>(); var rawDifferences=new List<object>();
  foreach(string name in cases)
  {
   string text; Exception? invocationError=null;
   var previous=Console.Out; using var capture=new StringWriter(System.Globalization.CultureInfo.InvariantCulture);
   try
   {
    // The single ordered [NotInParallel] test saves Console.Out and restores it in finally.
#pragma warning disable TUnit0055
    Console.SetOut(capture);
#pragma warning restore TUnit0055
    main.Invoke(null,new object[]{new[]{name}});
   }
   catch(Exception e) { while(e is TargetInvocationException { InnerException: not null } target) e=target.InnerException!; invocationError=e; }
   finally
   {
#pragma warning disable TUnit0055
    Console.SetOut(previous);
#pragma warning restore TUnit0055
   }
   text=capture.ToString(); JsonNode? actual;
   try { actual=JsonNode.Parse(text); }
   catch(JsonException) { actual=JsonSerializer.SerializeToNode(new{status="harness-invocation-error",capturedStdout=text,error=invocationError?.ToString()}); }
   rows.Add(name,actual);
   if(invocationError is not null) failures.Add(name+": harness invocation: "+invocationError);
   if(!JsonNode.DeepEquals(v2?Stable(expected[name]):expected[name],v2?Stable(actual):actual)) failures.Add(name+": observation");
   if(v2) CompareRaw(expected[name],actual,name,rawDifferences);
   if(streams.TryGetPropertyValue(name,out var stream) && !JsonNode.DeepEquals(stream,actual?["value"]?["nodes"])) failures.Add(name+": stream");
   if(canonicalDirectory is not null) bytes.Add(name,File.ReadAllBytes(Path.Combine(canonicalDirectory,name.Replace('/','_')+".stdout.txt")).AsSpan().SequenceEqual(System.Text.Encoding.UTF8.GetBytes(text)));
  }
  var report=new {scope="Frozen OWN Main invoked with one case; Console.Out restored in finally; V2 compares all stable public fields including HResult and recursive typed inner exceptions. Only raw on exact eight-field Error schema excluded from behavior comparison; raw observations and differences retained. No StackTrace or TargetSite equivalence claim. No private Microsoft reflection.",workingDirectory,finalWorkingDirectory=Directory.GetCurrentDirectory(),cases=cases.Length,streams=streams.Count,failures,rawDifferences,canonicalStdoutByteMatches=bytes,rows};
  File.WriteAllText(output,JsonSerializer.Serialize(report,Guard.Json));
  if(failures.Count!=0) throw new InvalidOperationException($"{failures.Count} frozen parity failures: "+string.Join(", ",failures));
  return report;
 }
 static bool IsError(JsonObject obj)=>obj.Count==8 && new[]{"type","param","Message","line","position","raw","HResult","inner"}.All(obj.ContainsKey) && obj["type"] is JsonValue && obj["Message"] is JsonValue && obj["raw"] is JsonValue && obj["HResult"] is JsonValue;
 static JsonNode? Stable(JsonNode? node)
 {
  if(node is JsonObject obj) { bool error=IsError(obj); var result=new JsonObject(); foreach(var p in obj) { if(error&&p.Key=="raw") continue; result.Add(p.Key,Stable(p.Value)); } return result; }
  if(node is JsonArray array) return new JsonArray(array.Select(Stable).ToArray()); return node?.DeepClone();
 }
 static void CompareRaw(JsonNode? expected,JsonNode? actual,string path,List<object> differences)
 {
  if(expected is JsonObject left && actual is JsonObject right)
  {
   if(IsError(left)&&IsError(right)&&!JsonNode.DeepEquals(left["raw"],right["raw"])) differences.Add(new{path=path+"/raw",expected=left["raw"]?.GetValue<string>(),actual=right["raw"]?.GetValue<string>()});
   foreach(var p in left) if(right.TryGetPropertyValue(p.Key,out var value)) CompareRaw(p.Value,value,path+"/"+p.Key,differences);
  }
  else if(expected is JsonArray a && actual is JsonArray b) for(int i=0;i<Math.Min(a.Count,b.Count);i++) CompareRaw(a[i],b[i],path+"/"+i,differences);
 }
}
