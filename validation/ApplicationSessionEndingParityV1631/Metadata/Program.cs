using System.Text.Json.Nodes;

// The parent Application contract is deliberately outside this bounded gate.
// Preserve every emitted member attribute and nullable encoding in this projection.
if (args.Length == 3 && args[0] == "extract")
{
    var output = new StringWriter();
    var original = Console.Out;
    try { Console.SetOut(output); FullMetadata.Run(args); }
    finally { Console.SetOut(original); }
    var root = JsonNode.Parse(output.ToString())!;
    var full = root["contract"]!;
    root["enclosingTypeAttributes"] = full["attributes"]!.DeepClone();
    root["contract"] = new JsonObject
    {
        ["name"] = full["name"]!.DeepClone(),
        ["assembly"] = full["assembly"]!.DeepClone(),
        ["methods"] = new JsonArray(full["methods"]!.AsArray().Where(m => m!["Name"]!.GetValue<string>() is "add_SessionEnding" or "remove_SessionEnding" or "OnSessionEnding").Select(m => m!.DeepClone()).ToArray()),
        ["events"] = new JsonArray(full["events"]!.AsArray().Where(e => e!["Name"]!.GetValue<string>() == "SessionEnding").Select(e => e!.DeepClone()).ToArray()),
    };
    Console.WriteLine(root.ToJsonString(new System.Text.Json.JsonSerializerOptions { WriteIndented = true }));
}
else FullMetadata.Run(args);
