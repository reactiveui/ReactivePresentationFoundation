using System.Text.Json.Nodes;

if (args.Length == 3 && args[0] == "extract")
{
    var output = new StringWriter();
    var original = Console.Out;
    try { Console.SetOut(output); FullMetadata.Run(args); }
    finally { Console.SetOut(original); }
    var root = JsonNode.Parse(output.ToString())!;
    var full = root["contract"]!;
    if (full["name"]!.GetValue<string>() != "System.Windows.FrameworkContentElement")
        throw new InvalidDataException("Resource projection requires System.Windows.FrameworkContentElement.");
    string[] names = ["get_Resources", "set_Resources", "ShouldSerializeResources", "FindResource", "TryFindResource"];
    var methods = full["methods"]!.AsArray().Where(m => names.Contains(m!["Name"]!.GetValue<string>(), StringComparer.Ordinal)).ToArray();
    var properties = full["properties"]!.AsArray().Where(p => p!["Name"]!.GetValue<string>() == "Resources").ToArray();
    if (properties.Length != 1 || methods.Length != names.Length || methods.Select(m => m!["Name"]!.GetValue<string>()).Distinct(StringComparer.Ordinal).Count() != names.Length)
        throw new InvalidDataException("Expected Resources and exactly one of each selected method.");
    root["enclosingTypeAttributes"] = full["attributes"]!.DeepClone();
    // Unrelated parent attributes are retained as evidence; nullable context affects these members.
    var contexts = full["attributes"]!.AsArray().Where(a => a!["type"]!.GetValue<string>() is "System.Runtime.CompilerServices.NullableContextAttribute" or "System.Runtime.CompilerServices.NullableAttribute");
    root["contract"] = new JsonObject
    {
        ["name"] = full["name"]!.DeepClone(), ["assembly"] = full["assembly"]!.DeepClone(),
        ["nullableContext"] = new JsonArray(contexts.Select(a => a!.DeepClone()).ToArray()),
        ["methods"] = new JsonArray(methods.Select(m => m!.DeepClone()).ToArray()),
        ["properties"] = new JsonArray(properties.Select(p => p!.DeepClone()).ToArray()),
    };
    Console.WriteLine(root.ToJsonString(new System.Text.Json.JsonSerializerOptions { WriteIndented = true }));
}
else FullMetadata.Run(args);
