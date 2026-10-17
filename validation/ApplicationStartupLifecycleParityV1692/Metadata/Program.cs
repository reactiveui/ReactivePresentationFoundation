using System.Text.Json.Nodes;

// Full parent surface is outside the gate; parent attributes remain in the raw comparison.
// Preserve every emitted member attribute and nullable encoding in this projection.
if (args.Length == 3 && args[0] == "extract")
{
    var output = new StringWriter();
    var original = Console.Out;
    try { Console.SetOut(output); FullMetadata.Run(args); }
    finally { Console.SetOut(original); }
    var root = JsonNode.Parse(output.ToString())!;
    var full = root["contract"]!;
    if (full["name"]!.GetValue<string>() != "System.Windows.Application")
        throw new InvalidDataException("Startup projection requires System.Windows.Application.");
    var methods = full["methods"]!.AsArray().Where(m => m!["Name"]!.GetValue<string>() is "add_Startup" or "remove_Startup" or "OnStartup").ToArray();
    var events = full["events"]!.AsArray().Where(e => e!["Name"]!.GetValue<string>() == "Startup").ToArray();
    if (events.Length != 1 || methods.Length != 3 ||
        methods.Select(m => m!["Name"]!.GetValue<string>()).Distinct(StringComparer.Ordinal).Count() != 3)
        throw new InvalidDataException("Startup projection requires exactly one Startup event and one each of add_Startup, remove_Startup and OnStartup.");
    root["enclosingTypeAttributes"] = full["attributes"]!.DeepClone();
    root["contract"] = new JsonObject
    {
        ["name"] = full["name"]!.DeepClone(),
        ["assembly"] = full["assembly"]!.DeepClone(),
        ["enclosingTypeAttributes"] = full["attributes"]!.DeepClone(),
        ["methods"] = new JsonArray(methods.Select(m => m!.DeepClone()).ToArray()),
        ["events"] = new JsonArray(events.Select(e => e!.DeepClone()).ToArray()),
    };
    Console.WriteLine(root.ToJsonString(new System.Text.Json.JsonSerializerOptions { WriteIndented = true }));
}
else FullMetadata.Run(args);
