using System.Text.Json;
using System.Text.Json.Nodes;

var before = Read(args[0]);
var after = Read(args[1]);
var reference = after.Single(row => (string?)row["snapshot"] == "reference");
var oldCandidate = before.Single(row => (string?)row["snapshot"] == "candidate");
var candidate = after.Single(row => (string?)row["snapshot"] == "candidate");
var oldTargets = Targets(oldCandidate);
var targets = Targets(candidate);
var referenceTargets = Targets(reference);
var rawEncodingEqual = referenceTargets.Length == 1 && targets.Length == 1 && JsonNode.DeepEquals(referenceTargets[0], targets[0]);
var normalizedTarget = targets.Single().DeepClone().AsObject();
var methodAttributes = normalizedTarget["attributes"]!.AsArray();
var omittedCompilerCarriers = new List<JsonNode>();
for (var index = methodAttributes.Count - 1; index >= 0; --index)
{
    var attribute = methodAttributes[index]!.AsObject();
    if ((string?)attribute["type"] == "System.Runtime.CompilerServices.NullableContextAttribute"
        && attribute["arguments"]!.AsArray().Count == 1
        && (string?)attribute["arguments"]![0]!["type"] == "System.Byte"
        && (string?)attribute["arguments"]![0]!["value"] == "(Byte)0"
        && attribute["namedArguments"]!.AsArray().Count == 0)
    {
        omittedCompilerCarriers.Add(attribute.DeepClone());
        methodAttributes.RemoveAt(index);
    }
}

var canonicalMatch = referenceTargets.Length == 1 && targets.Length == 1 && omittedCompilerCarriers.Count <= 1 && JsonNode.DeepEquals(referenceTargets[0], normalizedTarget);
var oldRest = Rest(oldCandidate);
var newRest = Rest(candidate);
var existingMetadataUnchanged = JsonNode.DeepEquals(oldRest, newRest);
var passed = oldTargets.Length == 0 && canonicalMatch && existingMetadataUnchanged;
Console.WriteLine(JsonSerializer.Serialize(new { passed, beforeCount = oldTargets.Length, afterCount = targets.Length, rawEncodingEqual, omittedCompilerCarriers, canonicalMatch, existingMetadataUnchanged, beforeFieldCount = oldCandidate["fields"]!.AsArray().Count, afterFieldCount = candidate["fields"]!.AsArray().Count, reference = referenceTargets, candidate = targets, scope = "Exact effective recursive NRT, names/types/flags/defaults/modifiers and every noncompiler attribute. Only the selected method's exact NullableContext(0) carrier is normalized; raw encoding remains published. Existing selected Dispatcher methods, events, hierarchy and own declared fields unchanged. No Microsoft body inspection or whole dispatcher behavior claim." }, new JsonSerializerOptions { WriteIndented = true }));
return passed ? 0 : 1;

static JsonObject[] Read(string path) => File.ReadAllLines(path).Select(line => JsonNode.Parse(line)!.AsObject()).ToArray();
static JsonNode[] Targets(JsonObject type) => type["methods"]!.AsArray().Where(method => (string?)method!["Name"] == "ValidatePriority").Select(method => method!.DeepClone()).ToArray();
static JsonObject Rest(JsonObject type)
{
    var clone = (JsonObject)type.DeepClone();
    var methods = clone["methods"]!.AsArray();
    for (var index = methods.Count - 1; index >= 0; --index)
    {
        if ((string?)methods[index]!["Name"] == "ValidatePriority") methods.RemoveAt(index);
    }

    return clone;
}
