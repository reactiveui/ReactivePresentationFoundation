using System.Reflection;
using System.Text.Json;
using System.Text.Json.Nodes;

internal static class Replay
{
 static readonly HashSet<string> VariableMessages=new(StringComparer.Ordinal){"System.Xaml.XamlParseException","System.Xaml.XamlObjectWriterException","System.Xaml.XamlXmlWriterException","System.Xaml.XamlObjectReaderException"};
 internal static object Run(string fixtures,string output)
 {
  Frozen.Verify(fixtures);string actualPath=output+".actual.json",comparisonPath=output+".comparison.json",stdoutPath=output+".collector.stdout.txt";
  Guard.Require(!new[]{actualPath,comparisonPath,stdoutPath}.Any(File.Exists),"Fresh external collector/comparison outputs required.");
  string dll=Path.Combine(AppContext.BaseDirectory,Frozen.Name+".dll");var caller=System.Reflection.Assembly.LoadFrom(dll);
  Guard.Require(Path.GetFullPath(caller.Location)==Path.GetFullPath(dll)&&caller.ManifestModule.ModuleVersionId.ToString()==Frozen.CallerMvid,"Frozen loaded caller path/MVID mismatch.");
  var method=caller.GetType("XamlServicesParityV178.Program",true)!.GetMethod("Collect",BindingFlags.Public|BindingFlags.Static,null,[typeof(string)],null)??throw new InvalidOperationException("Frozen authored public Collect(string) missing.");
  var previous=Console.Out;using var captured=new StringWriter(System.Globalization.CultureInfo.InvariantCulture);
#pragma warning disable TUnit0055 // The sole NotInParallel collector must retain exact authored stdout.
  try{Console.SetOut(captured);method.Invoke(null,[actualPath]);}
  finally{Console.SetOut(previous);using var stream=new FileStream(stdoutPath,FileMode.CreateNew);using var writer=new StreamWriter(stream);writer.Write(captured.ToString());}
#pragma warning restore TUnit0055
  Frozen.Verify(fixtures);
  using var actualDocument=JsonDocument.Parse(File.ReadAllText(actualPath));Frozen.ValidateRows(fixtures,actualDocument.RootElement);
  var expected=JsonNode.Parse(File.ReadAllText(Path.Combine(fixtures,"expected.json")))!.AsObject();var actual=JsonNode.Parse(File.ReadAllText(actualPath))!.AsObject();
  var differences=new List<object>();var diagnostics=new List<object>();
  Guard.Require(expected.Select(p=>p.Key).Order(StringComparer.Ordinal).SequenceEqual(actual.Select(p=>p.Key).Order(StringComparer.Ordinal)),"Exact canonical top-level schema required.");
  foreach(var p in expected)
  {
   if(p.Key is "Caller" or "RuntimeBefore" or "RuntimeAfter")continue;
   Compare(p.Value,actual[p.Key],"/"+p.Key,differences,diagnostics,false);
  }
  var rows=actual["Rows"]!.AsArray();string[] ids=rows.Select(r=>r!["Id"]!.GetValue<string>()).ToArray();
  var proof=new{rows=rows.Count,uniqueIds=ids.Distinct(StringComparer.Ordinal).Count(),success=rows.Count(r=>r!["Error"] is null),expectedFailure=rows.Count(r=>r!["Error"] is not null),ids,complete=true,stableDifferenceCount=differences.Count,passed=differences.Count==0,processId=Environment.ProcessId};
  Guard.Save(comparisonPath,new{proof,stableDifferences=differences,diagnosticDifferences=diagnostics,observations=rows,expectedCaller=expected["Caller"],actualCaller=actual["Caller"],expectedRuntimeBefore=expected["RuntimeBefore"],actualRuntimeBefore=actual["RuntimeBefore"],expectedRuntimeAfter=expected["RuntimeAfter"],actualRuntimeAfter=actual["RuntimeAfter"],scope="Exact canonical v178 stable projection: full recursive key sets and fields; Raw and StackTrace diagnostic-only on recursive errors; Message diagnostic-only for exactly XamlParseException/XamlObjectWriterException/XamlXmlWriterException/XamlObjectReaderException when types agree. Every diagnostic remains in full actual observations and explicit differences. Caller/runtime hashes recorded by frozen Collect are evidence only under instrumentation; independent immutable-source and loaded path/MVID guards establish provenance."});
  Guard.Require(differences.Count==0,"Canonical 151-row stable differences: "+differences.Count+". See "+comparisonPath);
  Console.WriteLine("151 unique canonical cases: 87 success, 64 expected failure, zero stable differences.");return proof;
 }
 static void Compare(JsonNode? expected,JsonNode? actual,string path,List<object> differences,List<object> diagnostics,bool error)
 {
  if(expected is JsonObject e&&actual is JsonObject a)
  {
   foreach(string key in e.Select(p=>p.Key).Union(a.Select(p=>p.Key),StringComparer.Ordinal))
   {
    bool hasExpected=e.TryGetPropertyValue(key,out var left),hasActual=a.TryGetPropertyValue(key,out var right);
    if(!hasExpected||!hasActual){differences.Add(new{path=path+"/"+key,hasExpected,hasActual,expected=left?.DeepClone(),actual=right?.DeepClone()});continue;}
    bool diagnostic=error&&(key is "Raw" or "StackTrace"||key=="Message"&&VariableMessages.Contains(e["Type"]!.GetValue<string>())&&JsonNode.DeepEquals(e["Type"],a["Type"]));
    if(diagnostic){if(!JsonNode.DeepEquals(left,right))diagnostics.Add(new{path=path+"/"+key,expected=left?.DeepClone(),actual=right?.DeepClone()});continue;}
    Compare(left,right,path+"/"+key,differences,diagnostics,key is "Error" or "Inner");
   }
  }
  else if(expected is JsonArray eRows&&actual is JsonArray aRows)
  {
   for(int i=0;i<Math.Max(eRows.Count,aRows.Count);i++)
   {
    if(i>=eRows.Count||i>=aRows.Count)differences.Add(new{path=path+"/"+i,hasExpected=i<eRows.Count,hasActual=i<aRows.Count,expected=i<eRows.Count?eRows[i]?.DeepClone():null,actual=i<aRows.Count?aRows[i]?.DeepClone():null});
    else Compare(eRows[i],aRows[i],path+"/"+i,differences,diagnostics,false);
   }
  }
  else if(!JsonNode.DeepEquals(expected,actual))differences.Add(new{path,expected=expected?.DeepClone(),actual=actual?.DeepClone()});
 }
}
