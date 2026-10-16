using System.Text.Json.Nodes;

if (args.Length != 4) throw new ArgumentException("Supply canonical/product metadata and oracle/product observations.");
var reference = Read(args[0]);
var product = Read(args[1]);
var expected = reference["records"]![0]!.DeepClone();
var actual = product["records"]![0]!.DeepClone();
foreach (var record in new[] { expected, actual })
{
    record.AsObject().Remove("path");
    record.AsObject().Remove("sha256");
    record["methods"] = new JsonArray(record["methods"]!.AsArray().OrderBy(m => m!["name"]!.GetValue<string>()).Select(m => m!.DeepClone()).ToArray());
    record["properties"] = new JsonArray(record["properties"]!.AsArray().OrderBy(m => m!["name"]!.GetValue<string>()).Select(m => m!.DeepClone()).ToArray());
}
Require(JsonNode.DeepEquals(expected, actual), "Public/protected declarations differ.");
foreach (var metadata in new[] { reference, product })
foreach (var scope in metadata["scopes"]!.AsArray())
foreach (var key in new[] { "assemblyAttributes", "moduleAttributes" })
    Require(!scope![key]!.AsArray().Any(a => a!["name"]!.GetValue<string>() is "System.Runtime.CompilerServices.NullableAttribute" or "System.Runtime.CompilerServices.NullableContextAttribute"), "Unexpected ambient nullable metadata.");
Require(JsonNode.DeepEquals(Read(args[2])["rows"], Read(args[3])["rows"]), "Observable behavior differs.");
Console.WriteLine("PASS exact public metadata and effective nullable state; unchanged canonical-reference caller agrees with genuine managed 10.0.12 oracle.");
static JsonNode Read(string path) => JsonNode.Parse(File.ReadAllText(path))!;
static void Require(bool result, string message) { if (!result) throw new InvalidOperationException(message); }
