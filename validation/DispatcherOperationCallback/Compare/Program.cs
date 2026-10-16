using System.Text.Json;
using System.Text.Json.Nodes;
using System.Reflection.Metadata;
using System.Reflection.PortableExecutable;

var rows = File.ReadAllLines(args[0]).Select(line => JsonNode.Parse(line)!.AsObject()).ToArray();
var reference = rows.Single(row => (string?)row["snapshot"] == "reference");
var candidate = rows.Single(row => (string?)row["snapshot"] == "candidate");
var fieldCount = candidate["fields"]!.AsArray().Count;
var left = Normalize(reference);
var right = Normalize(candidate);
var exactPublicMetadata = JsonNode.DeepEquals(left, right);
var expectedForwarder = "[assembly: TypeForwardedTo(typeof(System.Windows.Threading.DispatcherOperationCallback))]";
var before = File.ReadAllLines(args[1]).Where(line => line.StartsWith("[assembly: TypeForwardedTo(", StringComparison.Ordinal)).ToArray();
var after = File.ReadAllLines(args[2]).Where(line => line.StartsWith("[assembly: TypeForwardedTo(", StringComparison.Ordinal)).ToArray();
var added = after.Except(before, StringComparer.Ordinal).ToArray();
var removed = before.Except(after, StringComparer.Ordinal).ToArray();
var oneForwarder = added.Length == 1 && added[0] == expectedForwarder && removed.Length == 0 && after.Length == before.Length + 1;
var emittedBefore = Forwarders(args[3]);
var emittedAfter = Forwarders(args[4]);
var emittedAdded = emittedAfter.Except(emittedBefore, StringComparer.Ordinal).ToArray();
var emittedRemoved = emittedBefore.Except(emittedAfter, StringComparer.Ordinal).ToArray();
var oneEmittedForwarder = emittedAdded.Length == 1 && emittedRemoved.Length == 0 &&
    emittedAfter.Length == emittedBefore.Length + 1 &&
    emittedAdded[0].StartsWith("System.Windows.Threading.DispatcherOperationCallback|", StringComparison.Ordinal) &&
    emittedAdded[0].Contains("|RPF.WindowsBase,", StringComparison.Ordinal);
var passed = exactPublicMetadata && fieldCount == 0 && oneForwarder && oneEmittedForwarder && candidate["methods"]!.AsArray().Count == 4;
Console.WriteLine(JsonSerializer.Serialize(new { passed, exactPublicMetadata, referenceMethodDefinitions = reference["methods"]!.AsArray().Count, candidateMethodDefinitions = candidate["methods"]!.AsArray().Count, ownDeclaredFields = fieldCount, beforeForwarders = before.Length, afterForwarders = after.Length, added, removed, emittedBefore, emittedAfter, emittedAdded, emittedRemoved, scope = "Exact public/protected delegate metadata including runtime implementation flags, names, raw attributes, defaults/modifiers and recursive NRT; only snapshot labels and the candidate-only private-field inspection view are removed. Exactly one canonical facade source and emitted exported-type forwarder; genuine runtime identity is checked separately. No Microsoft body reads." }, new JsonSerializerOptions { WriteIndented = true }));
return passed ? 0 : 1;

static JsonObject Normalize(JsonObject value)
{
    var clone = (JsonObject)value.DeepClone();
    clone.Remove("snapshot");
    clone.Remove("fields");
    return clone;
}

static string[] Forwarders(string path)
{
    using var stream = File.OpenRead(path);
    using var image = new PEReader(stream);
    var reader = image.GetMetadataReader();
    return reader.ExportedTypes.Select(handle =>
    {
        var type = reader.GetExportedType(handle);
        var identity = Identity(handle);
        return identity.Name + "|" + type.Attributes + "|" + identity.Target;
    }).Order(StringComparer.Ordinal).ToArray();

    (string Name, string Target) Identity(ExportedTypeHandle handle)
    {
        var type = reader.GetExportedType(handle);
        if (type.Implementation.Kind == HandleKind.ExportedType)
        {
            var parent = Identity((ExportedTypeHandle)type.Implementation);
            return (parent.Name + "+" + reader.GetString(type.Name), parent.Target);
        }

        if (type.Implementation.Kind != HandleKind.AssemblyReference) throw new InvalidOperationException("Unexpected exported-type implementation.");
        var assembly = reader.GetAssemblyReference((AssemblyReferenceHandle)type.Implementation);
        var target = reader.GetString(assembly.Name) + "," + assembly.Version + "," + reader.GetString(assembly.Culture) + "," +
            Convert.ToHexString(reader.GetBlobBytes(assembly.PublicKeyOrToken)) + "," + assembly.Flags;
        return (reader.GetString(type.Namespace) + "." + reader.GetString(type.Name), target);
    }
}
