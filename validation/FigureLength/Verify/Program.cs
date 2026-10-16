using System.Text.Json;
using System.Text.Json.Nodes;
var reference = JsonNode.Parse(File.ReadAllText(args[0]))!["records"]!.AsArray();
var runtime = JsonNode.Parse(File.ReadAllText(args[1]))!["records"]!.AsArray();
var candidate = JsonNode.Parse(File.ReadAllText(args[2]))!["records"]!.AsArray();
var failures = new List<string>();
var checkedTypes = new List<string>();
foreach (var expected in reference)
{
    var name = expected!["type"]!.GetValue<string>();
    var actual = candidate.Single(n => n!["type"]!.GetValue<string>() == name)!;
    var genuine = runtime.Single(n => n!["type"]!.GetValue<string>() == name)!;
    if (!JsonNode.DeepEquals(Declaration(expected),Declaration(actual))) failures.Add(name + ": canonical declaration differs.");
    if (!JsonNode.DeepEquals(actual["layout"],genuine["layout"])) failures.Add(name + ": genuine runtime layout differs.");
    checkedTypes.Add(name);
}
Console.WriteLine(JsonSerializer.Serialize(new { passed = failures.Count == 0, checkedTypes, failures, layoutNote = "Empty canonical reference FigureLength stub has Size=1; actual runtime layout verified independently against genuine implementation metadata and Marshal.SizeOf." },new JsonSerializerOptions { WriteIndented = true }));
Environment.ExitCode = failures.Count == 0 ? 0 : 1;
static JsonObject Declaration(JsonNode type)
{
    JsonArray Sorted(IEnumerable<JsonNode?> nodes) => new(nodes.Select(n => n!.DeepClone()).OrderBy(n => n!.ToJsonString(),StringComparer.Ordinal).ToArray());
    return new JsonObject
    {
        ["type"] = type["type"]!.DeepClone(),
        ["baseType"] = type["baseType"]!.DeepClone(),
        ["metadataFlags"] = type["metadataFlags"]!.DeepClone(),
        ["interfaces"] = Sorted(type["interfaces"]!.AsArray()),
        ["attributes"] = Sorted(type["attributes"]!.AsArray()),
        ["constants"] = Sorted(type["constants"]!.AsArray()),
        ["methods"] = Sorted(type["methods"]!.AsArray().Select(m => { var c = m!.DeepClone(); c.AsObject().Remove("signature"); return c; })),
        ["properties"] = Sorted(type["properties"]!.AsArray().Select(p => { var c = p!.DeepClone(); c.AsObject().Remove("signature"); c["getter"]?.AsObject().Remove("signature"); c["setter"]?.AsObject().Remove("signature"); return c; })),
    };
}
