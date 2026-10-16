using System.Text.Json;
using System.Text.Json.Nodes;
if (args[0] == "rows")
{
    var left=JsonNode.Parse(File.ReadAllText(args[1]))!;
    var right=JsonNode.Parse(File.ReadAllText(args[2]))!;
    if (!JsonNode.DeepEquals(left["rows"],right["rows"])) throw new InvalidOperationException("Public behavior rows differ.");
    if (left["callerSha256"] is not null && !JsonNode.DeepEquals(left["callerSha256"],right["callerSha256"])) throw new InvalidOperationException("Reference caller changed.");
    Console.WriteLine(JsonSerializer.Serialize(new{equal=true,rows=left["rows"]!.AsArray().Count,reference=args[1],candidate=args[2]}));
}
else if(args[0] == "metadata")
{
    var root=JsonNode.Parse(File.ReadAllText(args[1]))!;
    var records=root["records"]!.AsArray();
    foreach(var type in new[]{"System.Windows.FontWeight","System.Windows.FontWeights"})
    {
        var matches=records.Where(r=>r!["type"]!.GetValue<string>()==type).ToArray();
        if(matches.Length!=2) throw new InvalidOperationException("Expected canonical and candidate metadata.");
        JsonObject Normalize(JsonNode node)
        {
            var result=new JsonObject();
            foreach(var key in new[]{"type","baseType","metadataFlags","attributes","interfaces","constants","publicFields"}) result[key]=node[key]!.DeepClone();
            result["layoutPackingSize"] = node["layout"]!["packingSize"]!.DeepClone();
            foreach(var key in new[]{"methods","properties"}) result[key]=new JsonArray(node[key]!.AsArray().Select(x=>x!.DeepClone()).OrderBy(x=>x["name"]!.GetValue<string>(),StringComparer.Ordinal).ThenBy(x=>x["signature"]!.ToJsonString(),StringComparer.Ordinal).ToArray());
            return result;
        }
        if(!JsonNode.DeepEquals(Normalize(matches[0]!),Normalize(matches[1]!))) throw new InvalidOperationException("Public metadata differs: "+type);
    }
    Console.WriteLine(JsonSerializer.Serialize(new{equal=true,types=2,metadata=args[1],layoutScope="SequentialLayout flags and packing size compared. Raw ClassLayout size retained but not equated: reference-only value type stub has no private storage and reports size 1; public MIT source guidance defines Int32 storage, actual Marshal.SizeOf is tested as 4."}));
}
else throw new ArgumentException("Expected rows or metadata mode.");
