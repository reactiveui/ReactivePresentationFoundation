using System.Text.Json;
using System.Text.Json.Nodes;
const string root="/workspace/ReactivePresentationFoundation/validation/ApiBaselineV134/";
var rows=File.ReadLines(root+"capture/audit/reference-declarations.jsonl").Select(l=>JsonNode.Parse(l)!).ToArray();
var items=JsonNode.Parse(File.ReadAllText(root+"worklist.json"))!["workItems"]!.AsArray().ToDictionary(n=>n!["id"]!.GetValue<string>(),n=>n!);
var names=rows.GroupBy(n=>n["fullName"]!.GetValue<string>()).ToDictionary(g=>g.Key,g=>g.Select(n=>n["assembly"]!.GetValue<string>()+":"+g.Key).ToArray());
int edges=0;
foreach(var r in rows){
 string name=r["fullName"]!.GetValue<string>(),owner=r["assembly"]!.GetValue<string>(),id=owner+":"+name;
 var expected=new HashSet<string>(StringComparer.Ordinal);
 foreach(var dep in new[]{r["baseType"]?.GetValue<string>()??""}.Concat(r["interfaces"]!.AsArray().Select(n=>n!.GetValue<string>())).Where(s=>s.Length>0).Select(Normalize)){
 if(names.TryGetValue(dep,out var candidates)){if(candidates.Length!=1)throw new InvalidDataException("Ambiguous dependency");expected.Add(candidates[0]);}
 }
 int nesting=name.LastIndexOf('+');if(nesting>0)expected.Add(owner+":"+name[..nesting]);
 var actual=items[id]["prerequisites"]!.AsArray().Select(n=>n!.GetValue<string>()).ToHashSet(StringComparer.Ordinal);
 if(!expected.SetEquals(actual))throw new InvalidDataException("Edge set mismatch "+id);
 foreach(var p in expected)if(items[p]["rank"]!.GetValue<int>()>=items[id]["rank"]!.GetValue<int>())throw new InvalidDataException("Order mismatch");edges+=expected.Count;
}
File.WriteAllText(root+"independent-graph-verification.json",JsonSerializer.Serialize(new{referenceNodes=rows.Length,recomputedEdges=edges,everyPrerequisiteSetMatches=true,topologicalOrderVerified=true},new JsonSerializerOptions{WriteIndented=true}));
Console.WriteLine($"{rows.Length} nodes, {edges} independently derived edges; all exact sets and order pass.");
static string Normalize(string value){
 value=value.Replace("class ","",StringComparison.Ordinal).Replace("valuetype ","",StringComparison.Ordinal);int first=value.IndexOf('<');if(first<0)return value;
 string def=value[..first];if(def.Contains('`',StringComparison.Ordinal))return def;
 int depth=0,arity=1;foreach(char c in value.AsSpan(first+1)){if(c=='<')depth++;else if(c=='>'){if(depth==0)break;depth--;}else if(c==','&&depth==0)arity++;}return def+"`"+arity;
}
