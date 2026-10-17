using System.Text.Json;
using System.Text.Json.Nodes;

if (args.Length == 3 && args[0] == "event-owner-slice")
{
    // Consume the full raw observer output without normalizing any selected metadata.
    // Existing data formats, clipboard behavior, and the full DataObject API are outside this gate.
    var root = JsonNode.Parse(File.ReadAllText(args[1]))!;
    var contract = root["contract"]!;
    if (contract["name"]!.GetValue<string>() != "System.Windows.DataObject")
        throw new InvalidDataException("Expected full System.Windows.DataObject observation.");
    var fields = new[] { "CopyingEvent", "PastingEvent", "SettingDataEvent" };
    var methods = new[]
    {
        "AddCopyingHandler", "RemoveCopyingHandler", "AddPastingHandler", "RemovePastingHandler",
        "AddSettingDataHandler", "RemoveSettingDataHandler",
    };
    JsonArray Select(string key, string[] names)
    {
        var selected = contract[key]!.AsArray().Where(n => names.Contains(n!["Name"]!.GetValue<string>())).Select(n => n!.DeepClone()).ToArray();
        if (selected.Length != names.Length || names.Any(name => selected.Count(n => n["Name"]!.GetValue<string>() == name) != 1))
            throw new InvalidDataException("Missing or duplicated scoped service member: " + key);
        return new JsonArray(selected);
    }
    var scoped = new JsonObject
    {
        ["name"] = contract["name"]!.DeepClone(),
        ["assembly"] = contract["assembly"]!.DeepClone(),
        ["fields"] = Select("fields", fields),
        ["methods"] = Select("methods", methods),
    };
    root["contract"] = scoped;
    File.WriteAllText(args[2], root.ToJsonString(new JsonSerializerOptions { WriteIndented = true }));
}
else
{
    FullMetadata.Run(args);
}
