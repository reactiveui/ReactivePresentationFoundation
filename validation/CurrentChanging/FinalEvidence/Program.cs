using System.Security.Cryptography;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
using System.Xml.Linq;
if(args is not [var input,var output]) throw new ArgumentException("Use PROOF_INPUTS_JSON NEW_OUTPUT_JSON");
if(File.Exists(output)) throw new IOException("Output must be new.");
using var spec=Read(input);
var root=spec.RootElement;
var checks=new List<object>();var failures=0;
void Check(string name,bool valid){checks.Add(new{name,passed=valid});if(!valid)failures++;}
string PathOf(string name)=>root.GetProperty(name).GetString()!;
using(var metadata=Read(PathOf("metadata")))
{
 var contracts=metadata.RootElement.GetProperty("contracts").EnumerateArray().ToArray();
 Check("exactly two selected contracts",contracts.Length==2);
 foreach(var row in contracts)
 {
  var expected=JsonNode.Parse(row.GetProperty("reference").GetRawText())!;
  var actual=JsonNode.Parse(row.GetProperty("candidate").GetRawText())!;
  expected.AsObject().Remove("owner");actual.AsObject().Remove("owner");
  Check(row.GetProperty("name").GetString()+": exact flags/attributes/names/defaults/recursive NRT",JsonNode.DeepEquals(expected,actual));
  Check(row.GetProperty("name").GetString()+": facade owner",row.GetProperty("forwardedOwner").GetString()=="RPF.WindowsBase");
 }
}
using(var body=Read(PathOf("body")))
{
 Check("all old own WB metadata/bodies/fields unchanged",body.RootElement.GetProperty("passed").GetBoolean()&&body.RootElement.GetProperty("failures").GetArrayLength()==0);
 var counts=body.RootElement.GetProperty("retainedDispatcherFields");
 Check("retained operation8/dispatcher15 instance fields",counts.GetProperty("operationInstance").GetInt32()==8&&counts.GetProperty("dispatcherInstance").GetInt32()==15);
}
var sdk=File.ReadAllText(PathOf("beforeSdkLog"));
var diagnostics=Regex.Matches(sdk,@"Calls\.cs\((\d+,\d+)\): error (CS\d+):").Select(m=>m.Groups[1].Value+":"+m.Groups[2].Value).Distinct().ToArray();
Check("same-source before SDK eight missing-type errors",Exit(PathOf("beforeSdkExit"))==1&&diagnostics.Length==8&&diagnostics.All(d=>d.EndsWith(":CS0246",StringComparison.Ordinal))&&sdk.Contains("0 Warning(s)",StringComparison.Ordinal));
var afterSdk=File.ReadAllText(PathOf("afterSdkLog"));
Check("actual SDK after strict zero warnings/errors",Exit(PathOf("afterSdkExit"))==0&&afterSdk.Contains("0 Warning(s)",StringComparison.Ordinal)&&afterSdk.Contains("0 Error(s)",StringComparison.Ordinal));
var loadedCount=0;
foreach(var fixture in root.GetProperty("fixtures").EnumerateArray())
{
 using var doc=Read(fixture.GetProperty("observation").GetString()!);var observed=doc.RootElement;
 var label=fixture.GetProperty("label").GetString()!;
 Check(label+": fixture hash unchanged",observed.GetProperty("fixtureSha256Before").GetString()==fixture.GetProperty("fixtureSha").GetString()&&observed.GetProperty("fixtureSha256After").GetString()==fixture.GetProperty("fixtureSha").GetString());
 var expectedError=fixture.GetProperty("expectedError");
 var success=expectedError.ValueKind==JsonValueKind.Null;
 Check(label+": numeric exit and outcome",success?Exit(fixture.GetProperty("exit").GetString()!)==0&&observed.GetProperty("marker").GetInt32()==31&&observed.GetProperty("error").ValueKind==JsonValueKind.Null:Exit(fixture.GetProperty("exit").GetString()!)==1&&observed.GetProperty("error").GetProperty("type").GetString()==expectedError.GetString());
 var owner=fixture.GetProperty("requiredOwner").GetString()!;
 var actors=observed.GetProperty("observedActorsDuringRun").EnumerateArray().ToArray();
 Check(label+": actual required private owner",actors.Any(a=>a.GetProperty("Name").GetString()==owner&&!a.GetProperty("IsDefaultContext").GetBoolean()));
 foreach(var actor in actors.Where(a=>Families.Contains(a.GetProperty("Name").GetString()!)))
 {
  loadedCount++;var path=actor.GetProperty("Path").GetString()!;var name=actor.GetProperty("Name").GetString()!;
  var expectedHash=Hash(System.IO.Path.Combine(fixture.GetProperty("products").GetString()!,name+".dll"));
  Check(label+":"+name+" loaded hash/private",!actor.GetProperty("IsDefaultContext").GetBoolean()&&actor.GetProperty("Sha256").GetString()==expectedHash&&Hash(path)==expectedHash);
 }
}
var costs=new Dictionary<string,JsonElement>();
foreach(var metric in root.GetProperty("costs").EnumerateArray())
{
 var lines=File.ReadAllLines(metric.GetProperty("stdout").GetString()!).Where(s=>!string.IsNullOrWhiteSpace(s)).ToArray();
 using var values=JsonDocument.Parse(lines[0]);using var host=JsonDocument.Parse(lines[^1]);var h=host.RootElement;
 var label=metric.GetProperty("label").GetString()!;
 Check(label+": numeric host exit31/private owner/stable actor",Exit(metric.GetProperty("exit").GetString()!)==0&&h.GetProperty("marker").GetInt32()==31&&h.GetProperty("actualPrivateRequiredOwner").GetBoolean()&&h.GetProperty("fixtureSha256Before").GetString()==root.GetProperty("measureActorSha").GetString()&&h.GetProperty("fixtureSha256After").GetString()==root.GetProperty("measureActorSha").GetString());
 foreach(var actor in h.GetProperty("observedActorsDuringRun").EnumerateArray().Where(a=>Families.Contains(a.GetProperty("Name").GetString()!)))
 {
  loadedCount++;var path=actor.GetProperty("Path").GetString()!;var name=actor.GetProperty("Name").GetString()!;
  var expectedHash=Hash(System.IO.Path.Combine(metric.GetProperty("products").GetString()!,name+".dll"));
  Check(label+":"+name+" loaded hash/private",!actor.GetProperty("IsDefaultContext").GetBoolean()&&actor.GetProperty("Sha256").GetString()==expectedHash&&Hash(path)==expectedHash);
 }
 foreach(var value in values.RootElement.GetProperty("rows").EnumerateArray())
 {
  var name=value.GetProperty("Name").GetString()!;costs.Add(label+":"+name,value.Clone());
  Check(label+":"+name+" actual iterations",value.GetProperty("Iterations").GetInt32()==10000&&value.GetProperty("Warmup").GetInt32()==128&&value.GetProperty("Observed").GetInt32()==10000);
 }
}
foreach(var name in new[]{"PrivateTwoBoolConstructor","PrivateTwoBoolRead","PrivateTwoBoolSetPair","DependencyObjectConstructor","DependencyObjectGetValue","EscapingObjectPositive","EscapingArrayPositive"})
 Check(name+": same-actor retained allocations",costs["beforeRetained:"+name].GetProperty("AllocatedBytes").GetInt64()==costs["afterRetained:"+name].GetProperty("AllocatedBytes").GetInt64());
foreach(var row in root.GetProperty("expectedCosts").EnumerateObject())
 Check(row.Name+": expected local bytes",costs[row.Name].GetProperty("BytesPerOperation").GetDouble()==row.Value.GetDouble());
var testRows=new List<object>();
foreach(var test in root.GetProperty("tests").EnumerateArray())
{
 var path=test.GetProperty("path").GetString()!;var expected=test.GetProperty("expected").GetInt32();var xml=XDocument.Load(path);XNamespace ns="http://microsoft.com/schemas/VisualStudio/TeamTest/2010";
 var results=xml.Descendants(ns+"UnitTestResult").ToArray();var counters=xml.Descendants(ns+"Counters").Single();
 var counts=counters.Attributes().ToDictionary(a=>a.Name.LocalName,a=>int.Parse(a.Value));
 var passed=Exit(test.GetProperty("exit").GetString()!)==0&&results.Length==expected&&results.All(r=>(string?)r.Attribute("outcome")=="Passed")&&counts["total"]==expected&&counts["executed"]==expected&&counts["passed"]==expected&&counts.Where(c=>c.Key is not "total" and not "executed" and not "passed").All(c=>c.Value==0);
 Check(test.GetProperty("label").GetString()+": full XML/exit/counters",passed);testRows.Add(new{path,expected,results=results.Length,counts,passed});
}
File.WriteAllText(output,JsonSerializer.Serialize(new{passed=failures==0,failures,checks,loadedOwnerObservations=loadedCount,tests=testRows,costs,input=Hash(input),qualification="Local RPF evidence only. Exact public reference declarations, no Microsoft implementation/runtime execution. False setter is explicit native-unverified RPF policy. No ICollectionView, native-platform or CPU-speed certification."},new JsonSerializerOptions{WriteIndented=true})+"\n");
return failures==0?0:1;
static JsonDocument Read(string path)=>JsonDocument.Parse(File.ReadAllText(path));
static int Exit(string path)=>int.Parse(File.ReadAllText(path).Trim());
static string Hash(string path)=>Convert.ToHexStringLower(SHA256.HashData(File.ReadAllBytes(path)));
static class Families { public static bool Contains(string name)=>name is "RPF.Core" or "RPF.WindowsBase" or "WindowsBase" or "PresentationCore" or "PresentationFramework" or "System.Xaml"; }
