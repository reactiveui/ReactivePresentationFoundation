using System.Security.Cryptography;
using System.Text.Json;
using System.Text.Json.Nodes;
if (args is not [var metadataPath, var output]) throw new ArgumentException("METADATA_JSON NEW_OUTPUT");
using var document = JsonDocument.Parse(File.ReadAllText(metadataPath));
var checks = new List<object>();
foreach (var contract in document.RootElement.GetProperty("contracts").EnumerateArray())
{
    var name = contract.GetProperty("name").GetString();
    var reference = Normalize(contract.GetProperty("reference"));
    var candidate = Normalize(contract.GetProperty("candidate"));
    checks.Add(new { name, passed = JsonNode.DeepEquals(reference, candidate), reference, candidate });
    checks.Add(new { name = name + " facade", passed = contract.GetProperty("forwardedOwner").GetString() == "RPF.WindowsBase" && contract.GetProperty("forwardingError").ValueKind == JsonValueKind.Null, reference = (JsonObject?)null, candidate = (JsonObject?)null });
}
var failures = checks.Count(c => !((bool)c.GetType().GetProperty("passed")!.GetValue(c)!));
if (File.Exists(output)) throw new IOException("Output must be new.");
File.WriteAllText(output, JsonSerializer.Serialize(new { passed = failures == 0, failures, checkCount = checks.Count, input = new { path = Path.GetFullPath(metadataPath), sha256 = Convert.ToHexStringLower(SHA256.HashData(File.ReadAllBytes(metadataPath))) }, checks, qualification = "All typed attributes/raw nullable carriers, flags, defaults, signatures, public/protected/explicit-interface rows and effective NRT compared. Only declared implementation owner and member declaration ordering normalize; no semantic/nullable attribute exclusions. Reference PE layout Size1 remains a reference placeholder, not a native or implementation storage-size comparison." }, new JsonSerializerOptions { WriteIndented = true }) + "\n");
return failures == 0 ? 0 : 1;
static JsonObject Normalize(JsonElement element)
{
    if (element.ValueKind != JsonValueKind.Object) throw new InvalidDataException("Type is missing.");
    var value = JsonNode.Parse(element.GetRawText())!.AsObject();
    value.Remove("owner");
    foreach (var name in new[] { "constructors", "methods", "properties", "events", "fields", "explicitInterfaceMethods", "explicitInterfaceEvents" })
    {
        var rows = value[name]!.AsArray().Select(row => row!.DeepClone()).OrderBy(row => row.ToJsonString(), StringComparer.Ordinal).ToArray();
        value[name] = new JsonArray(rows);
    }

    return value;
}
