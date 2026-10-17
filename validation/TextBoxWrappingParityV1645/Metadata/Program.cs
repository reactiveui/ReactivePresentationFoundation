using System.Text.Json.Nodes;

// Preserve the exact selected metadata, including nullable encodings and attributes.
if (args.Length == 3 && args[0] == "extract")
{
    if (args[2] != "System.Windows.Controls.TextBox") throw new ArgumentException("Expected TextBox");
    var output = new StringWriter();
    var original = Console.Out;
    try { Console.SetOut(output); FullMetadata.Run(args); }
    finally { Console.SetOut(original); }
    var root = JsonNode.Parse(output.ToString())!;
    var full = root["contract"]!;
    JsonArray Select(string category, params string[] names) => new(full[category]!.AsArray()
        .Where(m => names.Contains(m!["Name"]!.GetValue<string>())).Select(m => m!.DeepClone()).ToArray());
    var fields = Select("fields", "TextWrappingProperty");
    var properties = Select("properties", "TextWrapping");
    var methods = Select("methods", "get_TextWrapping", "set_TextWrapping");
    if (fields.Count != 1 || properties.Count != 1 || methods.Count != 2)
        throw new InvalidDataException("Expected exactly one field, one property, and two accessor methods");
    root["enclosingTypeAttributes"] = full["attributes"]!.DeepClone();
    root["contract"] = new JsonObject
    {
        ["name"] = full["name"]!.DeepClone(), ["assembly"] = full["assembly"]!.DeepClone(),
        ["fields"] = fields, ["properties"] = properties, ["methods"] = methods,
    };
    Console.WriteLine(root.ToJsonString(new System.Text.Json.JsonSerializerOptions { WriteIndented = true }));
}
else FullMetadata.Run(args);
