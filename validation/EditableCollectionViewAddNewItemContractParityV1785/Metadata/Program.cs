using System.Reflection.Metadata;
using System.Reflection.PortableExecutable;
using System.Security.Cryptography;
using System.Text.Json;
using System.Text.Json.Nodes;

if (args.Length == 0) throw new ArgumentException("Use extract, compare, or controls.");
if (args[0] == "extract") { FullMetadata.Run(args); return; }
const string typeName = "System.ComponentModel.IEditableCollectionViewAddNewItem";
const string pinnedReferenceJson = "42a857e39dd31021218151cf5fad007b56766c43b0c4bd040983614620a4bd3f";
if (args[0] is not ("compare" or "controls") || args.Length != 4)
    throw new ArgumentException("Use compare|controls <retained-reference.json> <actual.json> <physical-WindowsBase.dll>.");
if (Convert.ToHexStringLower(SHA256.HashData(File.ReadAllBytes(args[1]))) != pinnedReferenceJson)
    throw new InvalidDataException("Retained genuine reference metadata hash differs.");
var reference = JsonNode.Parse(File.ReadAllText(args[1]))!["contract"]!;
var actualDocument = JsonNode.Parse(File.ReadAllText(args[2]))!;
var actual = actualDocument["contract"]!;
var facadePath = Path.GetFullPath(args[3]);
if (Path.GetFileName(facadePath) != "WindowsBase.dll" || Path.GetFullPath(actualDocument["source"]!.GetValue<string>()) != facadePath)
    throw new InvalidDataException("Require the physical defining WindowsBase assembly used for extraction.");
if (Convert.ToHexStringLower(SHA256.HashData(File.ReadAllBytes(facadePath))) != actualDocument["sha256"]!.GetValue<string>())
    throw new InvalidDataException("Actual metadata JSON does not match physical WindowsBase bytes.");
using (var pe = new PEReader(File.OpenRead(facadePath)))
{
    var metadata = pe.GetMetadataReader();
    var exports = metadata.ExportedTypes.Select(metadata.GetExportedType).Where(t => metadata.GetString(t.Namespace) + "." + metadata.GetString(t.Name) == typeName).ToArray();
    if (exports.Length != 0) throw new InvalidDataException("Interface must be defined in WindowsBase, with no forwarder.");
    var definitions = metadata.TypeDefinitions.Select(metadata.GetTypeDefinition).Where(t => metadata.GetString(t.Namespace) + "." + metadata.GetString(t.Name) == typeName).ToArray();
    if (definitions.Length != 1) throw new InvalidDataException("Missing or duplicate interface definition.");
    var methods = definitions[0].GetMethods().Select(metadata.GetMethodDefinition).ToArray();
    if (methods.Length != 2 || methods.Any(m => m.RelativeVirtualAddress != 0 || (m.Attributes & System.Reflection.MethodAttributes.Abstract) == 0))
        throw new InvalidDataException("Interface has executable bodies or incorrect MethodDef cardinality.");
    var rawMethods = methods.ToDictionary(m => metadata.GetString(m.Name), m => Convert.ToHexString(metadata.GetBlobBytes(m.Signature)), StringComparer.Ordinal);
    // Verified read-only against retained genuine SDK PE metadata, not inferred from C#.
    if (rawMethods["get_CanAddNewItem"] != "200002" || rawMethods["AddNewItem"] != "20011C1C")
        throw new InvalidDataException("Raw SDK MethodDef signature blob mismatch.");
    var assembly = metadata.GetAssemblyDefinition();
    var identity = System.Reflection.AssemblyName.GetAssemblyName(facadePath);
    if (metadata.GetString(assembly.Name) != "WindowsBase" || assembly.Version != new Version(10, 0, 0, 0) || Convert.ToHexStringLower(identity.GetPublicKeyToken()!) != "31bf3856ad364e35")
        throw new InvalidDataException("Defining WindowsBase identity differs from the genuine SDK.");
}
bool Equal(JsonNode candidate)
{
    return JsonNode.DeepEquals(reference, candidate);
}
if (!Equal(actual)) throw new InvalidDataException("Exact raw interface contract mismatch; no owner, attribute or nullability normalization.");
if (actual["methods"]!.AsArray().Count != 2 || actual["properties"]!.AsArray().Count != 1)
    throw new InvalidDataException("Expected three declared SDK rows including accessor.");
var leafControls = 0;
var cardinalityControls = 0;
if (args[0] == "controls")
{
    foreach (var path in Paths(actual, false))
    {
        var changed = actual.DeepClone();
        var parent = At(changed, path[..^1]);
        Set(parent, path[^1], JsonValue.Create("MUTATED"));
        if (Equal(changed)) throw new InvalidDataException("Accepted leaf mutation: " + string.Join('/', path));
        leafControls++;
    }
    foreach (var path in Paths(actual, true))
    {
        var added = actual.DeepClone();
        At(added, path).AsArray().Add("EXTRA_METADATA_ROW");
        if (Equal(added)) throw new InvalidDataException("Accepted added row: " + string.Join('/', path));
        cardinalityControls++;
        var existing = At(actual, path).AsArray();
        if (existing.Count == 0) continue;
        var removed = actual.DeepClone();
        At(removed, path).AsArray().RemoveAt(0);
        if (Equal(removed)) throw new InvalidDataException("Accepted removed row: " + string.Join('/', path));
        cardinalityControls++;
        var duplicate = actual.DeepClone();
        At(duplicate, path).AsArray().Add(existing[0]?.DeepClone());
        if (Equal(duplicate)) throw new InvalidDataException("Accepted duplicate row: " + string.Join('/', path));
        cardinalityControls++;
    }
}
Console.WriteLine(JsonSerializer.Serialize(new { passed = true, exactRawContract = true, declaredSdkRows = 3, owner = "WindowsBase, 10.0.0.0, 31bf3856ad364e35 (direct definition, no forwarder)", rejectedLeafMutations = leafControls, rejectedCardinalityMutations = cardinalityControls, coverage = "N/A: abstract declaration has no executable production bodies" }));

static JsonNode At(JsonNode node, string[] path)
{
    foreach (var part in path) node = node is JsonArray array ? array[int.Parse(part)]! : node[part]!;
    return node;
}
static void Set(JsonNode parent, string key, JsonNode? value)
{
    if (parent is JsonArray array) array[int.Parse(key)] = value; else parent[key] = value;
}
static IEnumerable<string[]> Paths(JsonNode? node, bool arrays)
{
    if (node is JsonObject obj)
    {
        foreach (var pair in obj)
            foreach (var suffix in Paths(pair.Value, arrays)) yield return [pair.Key, ..suffix];
    }
    else if (node is JsonArray array)
    {
        if (arrays) yield return [];
        for (var i = 0; i < array.Count; i++)
            foreach (var suffix in Paths(array[i], arrays)) yield return [i.ToString(), ..suffix];
    }
    else if (!arrays) yield return [];
}
