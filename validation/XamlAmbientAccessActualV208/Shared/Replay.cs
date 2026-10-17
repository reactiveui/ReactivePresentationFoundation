using System.Reflection;
using System.Text.Json;
using System.Text.Json.Nodes;

internal static class Replay
{
 internal static object Run(string fixtures,string output)
 {
  Frozen.Verify(fixtures);string actualPath=output+".actual.json",comparisonPath=output+".comparison.json";
  Guard.Require(!File.Exists(actualPath)&&!File.Exists(comparisonPath),"Fresh external observation outputs required.");
  string dll=Path.Combine(AppContext.BaseDirectory,Frozen.Name+".dll");var caller=System.Reflection.Assembly.LoadFrom(dll);
  Guard.Require(Path.GetFullPath(caller.Location)==dll&&caller.ManifestModule.ModuleVersionId.ToString()==Frozen.CallerMvid,"Loaded frozen caller path/MVID changed.");
  var method=caller.GetType("XamlAmbientAccessParityV188.Program",true)!.GetMethod("Collect",BindingFlags.Public|BindingFlags.Static,null,[typeof(string)],null)??throw new InvalidOperationException("Authored frozen public Collect(string) missing.");
  method.Invoke(null,[actualPath]);Frozen.Verify(fixtures);
  using var actualDocument=JsonDocument.Parse(File.ReadAllText(actualPath));Frozen.ValidateRows(fixtures,actualDocument.RootElement);
  var expected=JsonNode.Parse(File.ReadAllText(Path.Combine(fixtures,"expected.json")))!;var actual=JsonNode.Parse(File.ReadAllText(actualPath))!;
  // The original Evidence/Program.cs verify mode uses DeepEquals on Rows, with no error/message exclusions.
  bool equal=JsonNode.DeepEquals(expected["Rows"],actual["Rows"]);var rows=actual["Rows"]!.AsArray();string[] ids=rows.Select(r=>r!["Id"]!.GetValue<string>()).ToArray();
  var proof=new{rows=rows.Count,uniqueIds=ids.Distinct(StringComparer.Ordinal).Count(),returns=rows.Count(r=>r!["Outcome"]!.GetValue<string>()=="return"),throws=rows.Count(r=>r!["Outcome"]!.GetValue<string>()=="throw"),ids,complete=true,passed=equal,processId=Environment.ProcessId};
  Guard.Save(comparisonPath,new{proof,observations=rows,expectedRows=expected["Rows"],expectedCaller=expected["Caller"],actualCaller=actual["Caller"],expectedAssemblies=expected["Assemblies"],actualAssemblies=actual["Assemblies"],projection="Exact original Evidence verify JsonNode.DeepEquals(Rows); every recursive exception field including Message, Type, HResult, ParamName and Inner participates. No new exclusions. Caller and assembly identity observations remain retained evidence."});
  Guard.Require(equal,"Full exact canonical 41-row comparison failed; see "+comparisonPath);Console.WriteLine("41 unique frozen cases: exact complete rows PASS.");return proof;
 }
}
