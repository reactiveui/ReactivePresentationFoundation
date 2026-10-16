using System.Text.Json.Nodes;
using System.Security.Cryptography;
using System.Xml.Linq;
if (args[0] == "compare")
{
    var expected = JsonNode.Parse(File.ReadAllText(args[1]))!["rows"]!.AsArray();
    var actual = JsonNode.Parse(File.ReadAllText(args[2]))!["rows"]!.AsArray();
    var failures = new List<object>();
    for (var i = 0; i < Math.Min(expected.Count, actual.Count); i++) if (!JsonNode.DeepEquals(expected[i], actual[i])) failures.Add(new { expected = expected[i], actual = actual[i] });
    Console.WriteLine(System.Text.Json.JsonSerializer.Serialize(new { expectedCount = expected.Count, actualCount = actual.Count, failures }, new System.Text.Json.JsonSerializerOptions { WriteIndented = true }));
    if (failures.Count != 0 || expected.Count != actual.Count) Environment.ExitCode = 1;
}
else if (args[0] == "metadata")
{
    JsonObject Normalize(string path)
    {
        var node = JsonNode.Parse(File.ReadAllText(path))!["records"]![0]!.DeepClone().AsObject();
        foreach (var key in new[] { "path", "sha256", "assembly" }) node.Remove(key);
        foreach (var method in node["methods"]!.AsArray()) method!.AsObject().Remove("signature");
        var methods = node["methods"]!.AsArray().Select(x => x!.DeepClone()).OrderBy(x => x["name"]!.GetValue<string>(), StringComparer.Ordinal).ToArray();
        node["methods"] = new JsonArray(methods);
        return node;
    }
    var expected = Normalize(args[1]); var actual = Normalize(args[2]);
    var match = JsonNode.DeepEquals(expected, actual);
    Console.WriteLine(System.Text.Json.JsonSerializer.Serialize(new { match, expected, actual }, new System.Text.Json.JsonSerializerOptions { WriteIndented = true }));
    if (!match) Environment.ExitCode = 1;
}
else if (args[0] == "coverage")
{
    var document = XDocument.Load(args[1]);
    var classes = document.Descendants("class").Where(x => ((string?)x.Attribute("filename"))?.EndsWith("/FontSizeConverter.cs", StringComparison.Ordinal) == true).ToArray();
    var lines = classes.SelectMany(x => x.Element("lines")!.Elements("line")).GroupBy(x => (int)x.Attribute("number")!).Select(g => g.First()).ToArray();
    var coveredLines = lines.Count(x => (int)x.Attribute("hits")! > 0);
    var branches = lines.SelectMany(x => x.Descendants("condition")).Select(x => (string)x.Attribute("coverage")!).ToArray();
    Console.WriteLine(System.Text.Json.JsonSerializer.Serialize(new { classes = classes.Length, lines = lines.Length, coveredLines, linePercent = 100d * coveredLines / lines.Length, branches, classMetrics = classes.Select(x => new { name = (string?)x.Attribute("name"), lineRate = (string?)x.Attribute("line-rate"), branchRate = (string?)x.Attribute("branch-rate") }) }, new System.Text.Json.JsonSerializerOptions { WriteIndented = true }));
}
else if (args[0] == "freeze") foreach (var path in args.Skip(1)) Console.WriteLine(Convert.ToHexStringLower(SHA256.HashData(File.ReadAllBytes(path))) + "  " + Path.GetFullPath(path));
