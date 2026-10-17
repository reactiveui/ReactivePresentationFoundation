using System.Text.Json.Nodes;

if (args.Length != 2) throw new ArgumentException("Supply genuine 10.0.13 metadata and candidate metadata paths.");
var expected = Normalize(JsonNode.Parse(File.ReadAllText(args[0]))!);
var actual = Normalize(JsonNode.Parse(File.ReadAllText(args[1]))!);
Require(JsonNode.DeepEquals(expected, actual), "Public metadata differs.");
// Every scalar leaf is independently mutated. This detects ignored fields, properties,
// accessor flags, signatures, usage blobs, parameter names and nullability attributes.
var mutations = 0;
foreach (var path in Leaves(expected))
{
    var changed = expected.DeepClone();
    JsonNode cursor = changed;
    foreach (var segment in path[..^1]) cursor = Child(cursor, segment)!;
    var last = path[^1];
    if (cursor is JsonArray array) array[int.Parse(last)] = "MUTATED";
    else cursor[last] = "MUTATED";
    Require(!JsonNode.DeepEquals(expected, changed), "Comparator accepted mutation: " + string.Join('/', path));
    mutations++;
}
Require(mutations > 100, "Insufficient metadata mutation controls.");
Console.WriteLine($"PASS three complete public metadata contracts; {mutations} rejected leaf mutations.");

static JsonNode Normalize(JsonNode document)
{
    var records = document["records"]!.AsArray();
    Require(records.Count == 3, "Expected all three attribute declarations.");
    foreach (var record in records)
    {
        record!.AsObject().Remove("path");
        record.AsObject().Remove("sha256");
        foreach (var key in new[] { "methods", "properties", "attributes" })
            record[key] = new JsonArray(record[key]!.AsArray().OrderBy(n => n!["name"]!.GetValue<string>(), StringComparer.Ordinal).Select(n => n!.DeepClone()).ToArray());
    }
    foreach (var scope in document["scopes"]!.AsArray())
    foreach (var key in new[] { "assemblyAttributes", "moduleAttributes" })
        Require(!scope![key]!.AsArray().Any(a => a!["name"]!.GetValue<string>() is "System.Runtime.CompilerServices.NullableAttribute" or "System.Runtime.CompilerServices.NullableContextAttribute"), "Unexpected ambient nullable metadata.");
    return new JsonArray(records.OrderBy(n => n!["type"]!.GetValue<string>(), StringComparer.Ordinal).Select(n => n!.DeepClone()).ToArray());
}

static IEnumerable<string[]> Leaves(JsonNode? node)
{
    if (node is JsonObject obj)
        foreach (var pair in obj)
        foreach (var suffix in Leaves(pair.Value)) yield return [pair.Key, ..suffix];
    else if (node is JsonArray array)
        for (var i = 0; i < array.Count; i++)
        foreach (var suffix in Leaves(array[i])) yield return [i.ToString(), ..suffix];
    else yield return [];
}
static JsonNode? Child(JsonNode node, string key) => node is JsonArray array ? array[int.Parse(key)] : node[key];
static void Require(bool condition, string message) { if (!condition) throw new InvalidOperationException(message); }
