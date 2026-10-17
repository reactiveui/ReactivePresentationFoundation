using System.Text.Json;

// Independent storage decoder: no actor, caller, product, guidance or expected values.
// Validate the complete DAG before creating the expanded output. Output uses CreateNew.
if (args.Length != 2) throw new ArgumentException("Usage: ManipulationProcessorSnapshotDecoder original-host.raw.json fresh-expanded.inline.json");
var inputPath = Path.GetFullPath(args[0]);
var outputPath = Path.GetFullPath(args[1]);
using var input = File.OpenRead(inputPath);
using var host = JsonDocument.Parse(input);
var hostResult = host.RootElement.GetProperty("result");
if (hostResult.ValueKind != JsonValueKind.String) throw new InvalidDataException("The unchanged host .result must be a string.");
using var document = JsonDocument.Parse(hostResult.GetString()!);
var rowArray = document.RootElement;
if (rowArray.ValueKind != JsonValueKind.Array || rowArray.GetArrayLength() != 4129)
    throw new InvalidDataException("Expected 4128 scenario records and one encoding table record.");
// Materialize once: JsonElement array indexing scans preceding elements.
var rows = rowArray.EnumerateArray().ToArray();
var tableRow = rows[4128];
RequireProperties(tableRow, "id", "result", "error");
if (tableRow.GetProperty("id").GetString() != "corpus/immutable-snapshots")
    throw new InvalidDataException("The final encoding table ID is missing.");
var tableObservation = tableRow;
if (tableObservation.GetProperty("error").ValueKind != JsonValueKind.Null)
    throw new InvalidDataException("The encoding table has an error.");
var table = tableObservation.GetProperty("result");
RequireProperties(table, "encoding", "scenarioCount", "indexBase", "referenceProperty", "snapshotCount", "entries");
if (table.GetProperty("encoding").GetString() != "rpf-public-observation-object-dag-v1" ||
    table.GetProperty("scenarioCount").GetInt32() != 4128 ||
    table.GetProperty("indexBase").GetInt32() != 1 ||
    table.GetProperty("referenceProperty").GetString() != "$snapshot")
    throw new InvalidDataException("Unsupported snapshot encoding contract.");
var entryArray = table.GetProperty("entries");
if (entryArray.ValueKind != JsonValueKind.Array || entryArray.GetArrayLength() != table.GetProperty("snapshotCount").GetInt32())
    throw new InvalidDataException("Snapshot count and entries disagree.");
var entries = entryArray.EnumerateArray().ToArray();
var count = entries.Length;
for (var i = 0; i < count; i++)
{
    if (entries[i].ValueKind != JsonValueKind.Object || IsReference(entries[i], out _))
        throw new InvalidDataException("Each snapshot entry must be an ordinary object.");
    Validate(entries[i], i + 1, 0); // Entry N may refer only to IDs strictly below N.
}
var ids = new HashSet<string>(StringComparer.Ordinal) { "corpus/immutable-snapshots" };
for (var i = 0; i < 4128; i++)
{
    var row = rows[i];
    RequireProperties(row, "id", "result", "error");
    var id = row.GetProperty("id").GetString();
    if (string.IsNullOrEmpty(id) || !ids.Add(id)) throw new InvalidDataException("Missing or duplicate scenario ID.");
    Validate(row.GetProperty("result"), count + 1, 0);
    Validate(row.GetProperty("error"), count + 1, 0);
}

using (var output = new FileStream(outputPath, FileMode.CreateNew, FileAccess.Write, FileShare.None))
using (var writer = new Utf8JsonWriter(output))
{
    writer.WriteStartArray();
    for (var i = 0; i < 4128; i++) WriteExpanded(writer, rows[i], 0);
    writer.WriteEndArray();
}
Console.WriteLine(JsonSerializer.Serialize(new { inputPath, outputPath, scenarioCount = 4128,
    encodingRecordCount = 1, snapshotCount = count, expandedBytes = new FileInfo(outputPath).Length }));

static void RequireProperties(JsonElement value, params string[] names)
{
    if (value.ValueKind != JsonValueKind.Object) throw new InvalidDataException("Expected object.");
    var found = new HashSet<string>(StringComparer.Ordinal);
    foreach (var property in value.EnumerateObject())
        if (!found.Add(property.Name)) throw new InvalidDataException("Duplicate JSON property: " + property.Name);
    if (!found.SetEquals(names)) throw new InvalidDataException("Unexpected object properties.");
}

static bool IsReference(JsonElement value, out int id)
{
    id = 0;
    if (value.ValueKind != JsonValueKind.Object || !value.TryGetProperty("$snapshot", out var marker)) return false;
    RequireProperties(value, "$snapshot");
    if (marker.ValueKind != JsonValueKind.Number || !marker.TryGetInt32(out id) || id < 1)
        throw new InvalidDataException("Snapshot ID must be a positive Int32.");
    return true;
}

static void Validate(JsonElement value, int exclusiveUpperId, int depth)
{
    if (depth > 128) throw new InvalidDataException("Encoded JSON nesting bound exceeded.");
    if (IsReference(value, out var id))
    {
        if (id >= exclusiveUpperId) throw new InvalidDataException("Snapshot reference is out of range or is not backwards.");
        return;
    }
    if (value.ValueKind == JsonValueKind.Object)
    {
        var names = new HashSet<string>(StringComparer.Ordinal);
        foreach (var property in value.EnumerateObject())
        {
            if (!names.Add(property.Name)) throw new InvalidDataException("Duplicate JSON property: " + property.Name);
            Validate(property.Value, exclusiveUpperId, depth + 1);
        }
    }
    else if (value.ValueKind == JsonValueKind.Array)
        foreach (var element in value.EnumerateArray()) Validate(element, exclusiveUpperId, depth + 1);
}

void WriteExpanded(Utf8JsonWriter writer, JsonElement value, int depth)
{
    if (depth > 128) throw new InvalidDataException("Expanded JSON nesting bound exceeded.");
    if (IsReference(value, out var id)) { WriteExpanded(writer, entries[id - 1], depth + 1); return; }
    if (value.ValueKind == JsonValueKind.Object)
    {
        writer.WriteStartObject();
        foreach (var property in value.EnumerateObject())
        {
            writer.WritePropertyName(property.Name);
            WriteExpanded(writer, property.Value, depth + 1);
        }
        writer.WriteEndObject();
    }
    else if (value.ValueKind == JsonValueKind.Array)
    {
        writer.WriteStartArray();
        foreach (var element in value.EnumerateArray()) WriteExpanded(writer, element, depth + 1);
        writer.WriteEndArray();
    }
    else value.WriteTo(writer);
}
