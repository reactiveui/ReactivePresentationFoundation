using System.IO;
using System.Text.Json;
using System.Text.Json.Nodes;
var directory="/tmp/rpf-line249-audit-out";
Dictionary<string,JsonNode> Read(string file)=>File.ReadLines(Path.Combine(directory,file)).Select(line=>JsonNode.Parse(line)!).ToDictionary(node=>(string)node["fullName"]!);
var reference=Read("reference-declarations.jsonl");
var candidate=Read("candidate-declarations.jsonl");
JsonArray Members(JsonNode node)=>new(node["members"]!.AsArray().Where(member=>((string)member!["name"]!).Contains("LineHeight",StringComparison.Ordinal)||((string)member!["name"]!).Contains("LineStackingStrategy",StringComparison.Ordinal)).OrderBy(member=>(string)member!["kind"]!).ThenBy(member=>(string)member!["name"]!).ThenBy(member=>(string)member!["signature"]!).Select(member=>member!.DeepClone()).ToArray());
JsonArray comparisons=[];
foreach(var name in new[]{"System.Windows.Documents.Block","System.Windows.Controls.TextBlock","System.Windows.Documents.FlowDocument"})
{
    var expected=Members(reference[name]);
    var actual=Members(candidate[name]);
    var exact=JsonNode.DeepEquals(expected,actual);
    comparisons.Add((JsonNode)new JsonObject{["type"]=name,["exactDecodedDeclarations"]=exact,["referenceRowCount"]=expected.Count,["candidateRowCount"]=actual.Count,["referenceMembers"]=expected,["candidateMembers"]=actual});
    Console.WriteLine(name+": "+expected.Count+" reference rows, "+actual.Count+" candidate rows, exact="+exact);
    if(!exact) throw new InvalidOperationException("Line-height declaration difference");
}
var output=new JsonObject{["referenceVersion"]="10.0.13",["scope"]="Only declared LineHeight/LineStackingStrategy fields, CLR properties, accessors and static attached wrappers on the three stated owners. Nullable annotations/custom attributes are outside this declaration decoder. Not a full owner/WPF API audit.",["comparisons"]=comparisons};
File.WriteAllText("/home/engineer/.copilot/repos/ReactivePresentationFoundation/docs/compatibility-receipts/decorations215/line249/api-comparison.json",output.ToJsonString(new JsonSerializerOptions{WriteIndented=true})+"\n");
