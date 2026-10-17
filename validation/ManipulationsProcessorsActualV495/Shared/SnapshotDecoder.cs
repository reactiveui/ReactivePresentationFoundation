using System.Text.Json;

// Independent storage decoder adapted from V454; no actor/caller/product/guidance values.
internal static class SnapshotDecoder
{
    internal const int ScenarioCount = 7476;
    internal const int SnapshotCount = 23222;
    internal static void DecodeHost(string inputPath, string outputPath) => DecodeHostCore(inputPath, outputPath, false);
    internal static void DecodeOriginalHost(string inputPath, string outputPath) => DecodeHostCore(inputPath, outputPath, true);
    private static void DecodeHostCore(string inputPath, string outputPath, bool original)
    {
        using var input = File.OpenRead(inputPath);
        using var host = JsonDocument.Parse(input);
        var result = host.RootElement.GetProperty("result");
        if (result.ValueKind != JsonValueKind.String) throw new InvalidDataException("Host result must be a string.");
        DecodeResultCore(result.GetString()!, outputPath, original);
    }
    internal static void DecodeResult(string result, string outputPath) => DecodeResultCore(result, outputPath, false);
    private static void DecodeResultCore(string result, string outputPath, bool original)
    {
        using var document = JsonDocument.Parse(result);
        var rows = document.RootElement;
        if (rows.ValueKind != JsonValueKind.Array || rows.GetArrayLength() != 7477)
            throw new InvalidDataException("Expected 7476 scenario records and one encoding table record.");
        var rowItems = rows.EnumerateArray().ToArray();
        var tableRow = rowItems[7476];
        RequireProperties(tableRow, "id", "observation");
        if (tableRow.GetProperty("id").GetString() != "corpus/immutable-snapshots")
            throw new InvalidDataException("The final encoding table ID is missing.");
        var tableObservation = tableRow.GetProperty("observation");
        RequireProperties(tableObservation, "result", "error");
        if (tableObservation.GetProperty("error").ValueKind != JsonValueKind.Null)
            throw new InvalidDataException("The encoding table has an error.");
        var table = tableObservation.GetProperty("result");
        RequireProperties(table, "encoding", "scenarioCount", "indexBase", "referenceProperty", "snapshotCount", "entries");
        if (table.GetProperty("encoding").GetString() != "rpf-public-observation-object-dag-v1" ||
            table.GetProperty("scenarioCount").GetInt32() != 7476 ||
            table.GetProperty("indexBase").GetInt32() != 1 ||
            table.GetProperty("referenceProperty").GetString() != "$snapshot")
            throw new InvalidDataException("Unsupported snapshot encoding contract.");
        var entries = table.GetProperty("entries");
        if (entries.ValueKind != JsonValueKind.Array || entries.GetArrayLength() != table.GetProperty("snapshotCount").GetInt32())
            throw new InvalidDataException("Snapshot count and entries disagree.");
        var count = entries.GetArrayLength();
        if (original && count != SnapshotCount) throw new InvalidDataException("Exact original snapshot table count required.");
        if (count == int.MaxValue) throw new InvalidDataException("Snapshot count exceeds reference arithmetic bound.");
        var entryItems = entries.EnumerateArray().ToArray();
        for (var i = 0; i < count; i++)
        {
            if (entryItems[i].ValueKind != JsonValueKind.Object || IsReference(entryItems[i], out _))
                throw new InvalidDataException("Each snapshot entry must be an ordinary object.");
            Validate(entryItems[i], i + 1, 0); // Entry N may refer only to IDs strictly below N.
        }
        var ids = new HashSet<string>(StringComparer.Ordinal) { "corpus/immutable-snapshots" };
        for (var i = 0; i < 7476; i++)
        {
            var row = rowItems[i];
            RequireProperties(row, "id", "observation");
            var id = row.GetProperty("id").GetString();
            if (string.IsNullOrEmpty(id) || !ids.Add(id)) throw new InvalidDataException("Missing or duplicate scenario ID.");
            var observation = row.GetProperty("observation");
            RequireProperties(observation, "result", "error");
            Validate(observation, count + 1, 0);
        }

        // Shared finite work budget prevents exponential DAG expansion; subtraction cannot overflow.
        long remainingExpandedValues = 100_000_000L;
        var encodedNames = new Dictionary<string, JsonEncodedText>(StringComparer.Ordinal);
        using (var output = new FileStream(outputPath, FileMode.CreateNew, FileAccess.Write, FileShare.None))
        using (var writer = new Utf8JsonWriter(output))
        {
            writer.WriteStartArray();
            for (var i = 0; i < 7476; i++) WriteExpanded(writer, rowItems[i], 0);
            writer.WriteEndArray();
        }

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
            if (remainingExpandedValues == 0) throw new InvalidDataException("Expanded JSON work bound exceeded.");
            remainingExpandedValues--;
            if (depth > 128) throw new InvalidDataException("Expanded JSON nesting bound exceeded.");
            if (value.ValueKind == JsonValueKind.Object && value.TryGetProperty("$snapshot", out var reference)) { WriteExpanded(writer, entryItems[reference.GetInt32() - 1], depth + 1); return; }
            if (value.ValueKind == JsonValueKind.Object)
            {
                writer.WriteStartObject();
                foreach (var property in value.EnumerateObject())
                {
                    if (!encodedNames.TryGetValue(property.Name, out var encodedName)) encodedNames.Add(property.Name, encodedName = JsonEncodedText.Encode(property.Name));
                    writer.WritePropertyName(encodedName);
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

    }
}
