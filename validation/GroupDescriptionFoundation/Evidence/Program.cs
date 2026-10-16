using System.Text.Json.Nodes;

var checks = new List<object>();
var failed = new List<string>();
void Check(bool value, string name) { checks.Add(new { name, passed = value }); if (!value) failed.Add(name); }
if (args is ["metadata", var metadataPath, var bodyPath])
{
    var row = JsonNode.Parse(File.ReadAllText(metadataPath))!["contracts"]![0]!;
    var expected = row["reference"]!.DeepClone();
    var actual = row["candidate"]!.DeepClone();
    Check(expected["owner"]!.GetValue<string>() == "WindowsBase" && actual["owner"]!.GetValue<string>() == "RPF.WindowsBase", "Canonical and implementation declaring owners");
    expected.AsObject().Remove("owner"); actual.AsObject().Remove("owner");
    foreach (var family in new[] { "constructors", "methods", "properties", "events", "fields", "explicitInterfaceMethods", "explicitInterfaceEvents" })
    {
        static JsonArray Ordered(JsonNode node) => new(node.AsArray().Select(item => item!.DeepClone()).OrderBy(item => item.ToJsonString(), StringComparer.Ordinal).ToArray());
        expected[family] = Ordered(expected[family]!); actual[family] = Ordered(actual[family]!);
        Check(JsonNode.DeepEquals(expected[family], actual[family]), "Exact raw declaration/NRT/attribute family: " + family);
    }
    Check(JsonNode.DeepEquals(expected, actual), "Exact whole canonical snapshot apart from required assembly owner");
    Check(row["forwardedOwner"]!.GetValue<string>() == "RPF.WindowsBase" && row["forwardingError"] is null, "Facade resolves to actual implementation");
    var body = JsonNode.Parse(File.ReadAllText(bodyPath))!;
    Check(body["passed"]!.GetValue<bool>(), "Whole old implementation metadata and symbolic IL continuity");
    var added = body["added"]!.AsArray().Single()!;
    var fields = added["fields"]!.AsArray();
    Check(fields.Count == 4 && fields.All(field => field!["flags"]!.GetValue<string>() == "Private"), "Exactly four private instance fields without static owner roots");
    var referenceMappings = row["referencePe"]!["methodImplementations"]!.AsArray();
    var implementations = added["methods"]!.AsArray().Where(method => method!["overrides"]!.AsArray().Count != 0).ToArray();
    Check(referenceMappings.Count == 2 && implementations.Length == 2, "Two explicit public-interface event mappings");
    foreach (var mapping in referenceMappings)
    {
        var sourceName = mapping!["body"]!["name"]!.GetValue<string>();
        var targetName = mapping["declaration"]!["name"]!.GetValue<string>();
        var targetParent = mapping["declaration"]!["parent"]!.GetValue<string>();
        var implementation = implementations.SingleOrDefault(method => method!["FullName"]!.GetValue<string>().Contains("::" + sourceName + "(", StringComparison.Ordinal));
        Check(implementation is not null && implementation["overrides"]!.AsArray().Count == 1 && implementation["overrides"]![0]!.GetValue<string>() == "System.Void " + targetParent + "::" + targetName + "(System.ComponentModel.PropertyChangedEventHandler)", "Exact explicit event MethodImpl: " + sourceName);
    }
}
else if (args is ["trace", var officialPath, var privateLog, var privateObservation, var exitPath])
{
    var official = JsonNode.Parse(File.ReadAllText(officialPath))!;
    var observed = JsonNode.Parse(File.ReadAllText(privateObservation))!;
    var expectedTrace = JsonNode.Parse(official["stdout"]!.GetValue<string>());
    var actualTrace = JsonNode.Parse(File.ReadLines(privateLog).First());
    Check(official["passed"]!.GetValue<bool>() && official["officialOwner"]!.GetValue<bool>() && official["unchanged"]!.GetValue<bool>(), "Official completed with exact owner/inputs");
    Check(observed["passed"]!.GetValue<bool>() && observed["marker"]!.GetValue<int>() == 31 && File.ReadAllText(exitPath).Trim() == "0", "Private observation actual success/marker/exit");
    Check(observed["actualPrivateRequiredOwner"]!.GetValue<bool>() && observed["fixtureSha256Before"]!.GetValue<string>() == observed["fixtureSha256After"]!.GetValue<string>(), "Private actual owner and unchanged fixture");
    Check(JsonNode.DeepEquals(expectedTrace, actualTrace), "Exact complete public observation trace without exclusions");
}
else throw new ArgumentException("metadata METADATA BODY or trace OFFICIAL PRIVATE_LOG PRIVATE_OBSERVATION EXIT");
Console.WriteLine(System.Text.Json.JsonSerializer.Serialize(new { passed = failed.Count == 0, checks, failed }, new System.Text.Json.JsonSerializerOptions { WriteIndented = true }));
return failed.Count == 0 ? 0 : 1;
