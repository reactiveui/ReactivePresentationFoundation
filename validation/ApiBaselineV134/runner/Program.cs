using static CaptureSupport;
using System.Text.Json;
using System.Text.Json.Nodes;
const string root = "/workspace/ReactivePresentationFoundation";
const string output = root + "/validation/ApiBaselineV134";
const string capture = output + "/capture";
const string desktop = "/workspace/toolchains/nuget/microsoft.windowsdesktop.app.ref/10.0.13/ref/net10.0";
const string planner = output + "/tools/planner/bin/Release/net10.0/WpfApiPriorityPlan.dll";
const string audit = output + "/tools/audit/bin/Release/net10.0/SupportingAudit.dll";
const string summary = output + "/tools/capture/bin/Release/net11.0/ApiBaseline.dll";
if (args.Length == 1 && args[0] == "--verify") {
 Run("root-audit", audit, capture + "/expanded-inputs.json", output + "/root-audit");
 foreach(var name in new[]{"reference-declarations.jsonl","candidate-declarations.jsonl","type-comparisons.jsonl","member-gaps.jsonl","assembly-metadata.json","summary.json"}) {
 var path=capture+"/audit/"+name; if(File.Exists(path) && Guard(path).sha256!=Guard(output+"/root-audit/"+name).sha256) throw new InvalidOperationException("Mismatch "+name);
 }
 Run("root-plan",planner,"plan",capture+"/audit",capture+"/expanded-inputs.json",output+"/root-worklist.json");
 if(Guard(output+"/worklist.json").sha256!=Guard(output+"/root-worklist.json").sha256)throw new InvalidOperationException("Worklist mismatch");
 Write(output+"/root-reproduction-result.json",new{passed=true,utc=DateTimeOffset.UtcNow});return;
}
Run("manifest", planner,"manifest",capture+"/core-inputs.json",desktop,capture+"/initial-expanded-inputs.json");
var manifest=Read(capture+"/initial-expanded-inputs.json");
Write(output+"/original-reference-identities.json",manifest["reference"]!.AsArray().Select(n=>n!["file"]!.DeepClone()).ToArray());
Directory.CreateDirectory(capture+"/references");Directory.CreateDirectory(capture+"/evidence");
foreach(var node in manifest["reference"]!.AsArray()){
 var file=node!["file"]!;var source=file["path"]!.GetValue<string>();var target=capture+"/references/"+Path.GetFileName(source);File.Copy(source,target);
 if(Guard(source).sha256!=Guard(target).sha256)throw new InvalidOperationException("Reference copy mismatch");node["file"]=JsonSerializer.SerializeToNode(Guard(target));
}
var evidence=manifest["evidence"]!.AsArray();
for(int i=0;i<evidence.Count;i++){
 var source=evidence[i]!["path"]!.GetValue<string>();var target=capture+"/evidence/"+Path.GetFileName(source);File.Copy(source,target);evidence[i]=JsonSerializer.SerializeToNode(Guard(target));
 if(Path.GetFileName(source)=="wpf-control-compatibility.json")manifest["controlInventoryPath"]=target;
}
Write(capture+"/expanded-inputs.json",manifest);
var toolsBefore=ToolPaths().Where(p=>!p.Contains("/runner/obj/",StringComparison.Ordinal)&&!p.Contains("/runner/bin/",StringComparison.Ordinal)).Select(Guard).ToArray();
var frameworkBefore=Framework();Write(output+"/tool-identities-before.json",toolsBefore);Write(output+"/resolver-identities-before.json",frameworkBefore);
var frozen=Directory.GetFiles(capture,"*",SearchOption.AllDirectories).Order(StringComparer.Ordinal).Select(Guard).ToArray();Write(output+"/frozen-inputs-before.json",frozen);
Write(output+"/assembly-identities.json",manifest["reference"]!.AsArray().Concat(manifest["candidate"]!.AsArray()).Select(n=>PeIdentity(n!["file"]!["path"]!.GetValue<string>())).ToArray());
Run("audit",audit,capture+"/expanded-inputs.json",capture+"/audit");
Run("plan",planner,"plan",capture+"/audit",capture+"/expanded-inputs.json",output+"/worklist.json");
Run("summary",summary,"summarize",capture+"/audit",output+"/summary.json");
var rows=File.ReadLines(capture+"/audit/type-comparisons.jsonl").Select(l=>JsonNode.Parse(l)!).ToArray();
var result=Read(output+"/summary.json");var plan=Read(output+"/worklist.json");var items=plan["workItems"]!.AsArray();var ranks=items.ToDictionary(n=>n!["id"]!.GetValue<string>(),n=>Int(n!,"rank"));
var counts=new Dictionary<string,int>{["referenceTypes"]=rows.Length,["presentTypes"]=rows.Count(n=>!n["missingType"]!.GetValue<bool>()),["allReferenceRows"]=rows.Sum(n=>Int(n,"referenceDeclarationRows")),["sdkMatchedRows"]=rows.Sum(n=>Int(n,"referenceDeclarationRows")-Int(n,"missingSdkSignatureRows")),["strictMatchedRows"]=rows.Sum(n=>Int(n,"referenceDeclarationRows")-Int(n,"missingExactDeclarationRows")),["workItems"]=items.Count,["dependencyEdges"]=items.Sum(n=>n!["prerequisites"]!.AsArray().Count)};
foreach(var k in counts.Keys.Take(5))if(Int(result,k)!=counts[k])throw new InvalidOperationException("Count mismatch "+k);
var topo=items.All(n=>n!["prerequisites"]!.AsArray().All(q=>ranks[q!.GetValue<string>()]<Int(n,"rank")));
if(!topo||Int(plan["totals"]!,"dependencyEdges")!=counts["dependencyEdges"])throw new InvalidOperationException("Graph mismatch");
Write(output+"/independent-counts.json",new{counts,topologicalOrderVerified=topo});
var checks=new Dictionary<string,bool>{["frozenInputsUnchanged"]=frozen.All(g=>Guard(g.path)==g),["toolFilesUnchanged"]=toolsBefore.All(g=>Guard(g.path)==g),["resolverUnchanged"]=frameworkBefore.SequenceEqual(Framework()),["referenceCount22"]=manifest["reference"]!.AsArray().Count==22,["candidateCount6"]=manifest["candidate"]!.AsArray().Count==6};
Write(output+"/input-stability-result.json",checks);if(checks.Values.Any(v=>!v))throw new InvalidOperationException("Guard failed");
Write(output+"/raw-artifact-hashes.json",Directory.GetFiles(capture+"/audit").Order(StringComparer.Ordinal).Select(Guard).ToArray());
Console.WriteLine(JsonSerializer.Serialize(counts));
