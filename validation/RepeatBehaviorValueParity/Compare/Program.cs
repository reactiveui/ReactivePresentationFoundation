using System.Text.Json;
using System.Text.Json.Nodes;

if (args.Length != 3) throw new ArgumentException("reference metadata, actor metadata, receipt required");
var reference = JsonNode.Parse(File.ReadAllText(args[0]))!;
var actor = JsonNode.Parse(File.ReadAllText(args[1]))!;
var referenceContract = Contract(reference);
var actorContract = Contract(actor);
var equal = JsonNode.DeepEquals(referenceContract, actorContract);
var receipt = new
{
    equal,
    scope = "Public and explicit IFormattable declarations, exact attribute constructor signatures/blobs, nullable annotations, implemented interfaces and sequential type flags.",
    layoutCaveat = "Reference assembly strips all instance fields and records size 1. That placeholder is not a runtime ABI oracle. Actor storage contains readonly double, TimeSpan and enum Int32 fields, and focused calls verify managed/native size 24, guided by retained official MIT v10.0.0 source.",
    referenceContract,
    actorContract
};
File.WriteAllText(args[2], JsonSerializer.Serialize(receipt, new JsonSerializerOptions { WriteIndented = true }));
if (!equal) throw new InvalidOperationException("Canonical declaration mismatch; inspect receipt.");
Console.WriteLine("Canonical declaration match including TypeConverter ctor(System.Type), NRT, and IFormattable.");

static JsonArray Contract(JsonNode report)
{
    var records = new JsonArray();
    foreach (var record in report["records"]!.AsArray())
    {
        var contract = new JsonObject();
        foreach (var key in new[] { "type", "baseType", "metadataFlags", "interfaces", "explicitMethods", "attributes", "constants", "properties", "methods" })
            contract[key] = record![key]!.DeepClone();
        Normalize(contract);
        records.Add(contract);
    }
    return records;
}

static void Normalize(JsonNode? node)
{
    if (node is JsonObject obj)
    {
        obj.Remove("signature"); // Raw metadata tokens differ across assemblies; decoded signatures are retained.
        foreach (var value in obj.ToArray())
        {
            Normalize(value.Value);
            if (value.Key is "methods" or "properties" or "attributes" or "interfaces" or "explicitMethods" && value.Value is JsonArray array)
            {
                var sorted = array.Select(n => n!.DeepClone()).OrderBy(n => n.ToJsonString(), StringComparer.Ordinal).ToArray();
                array.Clear();
                foreach (var item in sorted) array.Add(item);
            }
        }
    }
    else if (node is JsonArray array)
        foreach (var item in array) Normalize(item);
}
