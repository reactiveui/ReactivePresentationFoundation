using System.Text.Json;
using System.Text.Json.Nodes;

if (args.Length != 4)
{
    throw new ArgumentException("Usage: Compare <reference.json> <runtime.json> <candidate.json> <receipt.json>");
}

var reference = Load(args[0]);
var runtime = Load(args[1]);
var candidate = Load(args[2]);
var refType = Type(reference);
var runtimeType = Type(runtime);
var candidateType = Type(candidate);
var publicRefRuntime = JsonNode.DeepEquals(refType["publicContract"], runtimeType["publicContract"]);
var publicRefCandidate = JsonNode.DeepEquals(refType["publicContract"], candidateType["publicContract"]);
var privateRuntimeCandidate = JsonNode.DeepEquals(runtimeType["privateFields"], candidateType["privateFields"]);
const string CanonicalOwner = "ReachFramework, Version=10.0.0.0, Culture=neutral, PublicKeyToken=31bf3856ad364e35";
var exactOwners = (string?)reference["assembly"] == CanonicalOwner
    & (string?)runtime["assembly"] == CanonicalOwner
    & (string?)candidate["assembly"] == CanonicalOwner;
var pinnedInputs = (string?)reference["sha256"] == "e0778034b9a4f63dd36c01c0be81bd30eed44587094a63798d0283242e46e482"
    & reference["length"]!.GetValue<long>() == 49960
    & (string?)reference["mvid"] == "571c56cf-cca1-4431-b77f-f4a9e8a7803e"
    & (string?)runtime["sha256"] == "cf1d5720787ef5b35271db8a2b4a22cdbe7a6f7dba28ca69e293c8e1fe89d921"
    & runtime["length"]!.GetValue<long>() == 1578832
    & (string?)runtime["mvid"] == "b981520b-8217-4197-88b4-302cefe0a0b0";
var publicContract = candidateType["publicContract"]!.AsObject();
var methods = publicContract["methods"]!.AsArray();
var properties = publicContract["properties"]!.AsArray();
var fields = candidateType["privateFields"]!.AsArray();
var exactType = (string?)publicContract["flags"] == "Public, BeforeFieldInit"
    & ((string?)publicContract["baseType"])?.StartsWith("System.Object,", StringComparison.Ordinal) == true
    & publicContract["attributes"]!.AsArray().Count == 0
    & publicContract["interfaces"]!.AsArray().Count == 0;
var exactPublicShape = methods.Count == 7
    & properties.Count == 3
    & publicContract["fields"]!.AsArray().Count == 0
    & publicContract["events"]!.AsArray().Count == 0
    & publicContract["nestedTypes"]!.AsArray().Count == 0
    & publicContract["genericParameters"]!.AsArray().Count == 0
    & Names(methods, "Name").SequenceEqual(new[] { ".ctor", "get_PageUri", "get_StartX", "get_StartY", "set_PageUri", "set_StartX", "set_StartY" })
    & Names(properties, "Name").SequenceEqual(new[] { "PageUri", "StartX", "StartY" });
var exactPrivateShape = fields.Count == 3
    & Field(fields, "_pageUri", "System.Uri,")
    & Field(fields, "_startX", "System.Double,")
    & Field(fields, "_startY", "System.Double,");
var passed = publicRefRuntime & publicRefCandidate & privateRuntimeCandidate & exactOwners & pinnedInputs & exactType & exactPublicShape & exactPrivateShape;
var receipt = new
{
    passed,
    publicRefRuntime,
    publicRefCandidate,
    privateRuntimeCandidate,
    exactOwners,
    pinnedInputs,
    exactType,
    exactPublicShape,
    exactPrivateShape,
    referenceSha256 = reference["sha256"],
    runtimeSha256 = runtime["sha256"],
    candidateSha256 = candidate["sha256"],
    referenceMvid = reference["mvid"],
    runtimeMvid = runtime["mvid"],
    candidateMvid = candidate["mvid"],
    scope = "Exact public/protected REF-runtime-candidate metadata and exact runtime-candidate declared private fields for System.Windows.Xps.Packaging.SpotLocation. Includes flags, attributes, accessor parameter names, implementation flags, modifiers, defaults, and recursive nullability.",
};
var output = Path.GetFullPath(args[3]);
Directory.CreateDirectory(Path.GetDirectoryName(output)!);
File.WriteAllText(output, JsonSerializer.Serialize(receipt, new JsonSerializerOptions { WriteIndented = true }) + Environment.NewLine);
Console.WriteLine(JsonSerializer.Serialize(receipt));
return passed ? 0 : 1;

static JsonObject Load(string path) => JsonNode.Parse(File.ReadAllText(Path.GetFullPath(path)))!.AsObject();
static JsonObject Type(JsonObject root) => root["types"]!.AsArray().Select(value => value!.AsObject()).Single(value => (string?)value["name"] == "System.Windows.Xps.Packaging.SpotLocation");
static string[] Names(JsonArray values, string property) => values.Select(value => (string?)value![property] ?? string.Empty).Order(StringComparer.Ordinal).ToArray();
static bool Field(JsonArray fields, string name, string typePrefix)
{
    var field = fields.Select(value => value!.AsObject()).SingleOrDefault(value => (string?)value["Name"] == name);
    if (field is null)
    {
        return false;
    }

    return ((string?)field["type"])?.StartsWith(typePrefix, StringComparison.Ordinal) == true
        & (string?)field["flags"] == "Private"
        & field["attributes"]!.AsArray().Count == 0
        & field["requiredModifiers"]!.AsArray().Count == 0
        & field["optionalModifiers"]!.AsArray().Count == 0;
}
