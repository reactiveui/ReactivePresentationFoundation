using System.Text.Json;

// Original rows have already passed their independently pinned complete-byte SHA256.
// Comparing each row recursively with itself proves nothing about its field values.
// Retain the separate ordered unique identity/count proof in one bounded row pass.
internal static class OriginalRowProof
{
    internal static bool Verify(string rows, string ids, int expectedRows, int expectedReturns, int expectedThrows, bool inertia)
    {
        var ordered = JsonSerializer.Deserialize<string[]>(File.ReadAllText(ids));
        if (ordered is null || ordered.Length != expectedRows
            || ordered.Any(id => id is null)
            || ordered.Distinct(StringComparer.Ordinal).Count() != ordered.Length) return false;
        int count = 0, returns = 0;
        using var stream = File.OpenRead(rows);
        var iterator = JsonSerializer.DeserializeAsyncEnumerable<JsonElement>(stream).GetAsyncEnumerator();
        try
        {
            while (iterator.MoveNextAsync().AsTask().GetAwaiter().GetResult())
            {
                var row = iterator.Current;
                if (count >= ordered.Length || row.ValueKind != JsonValueKind.Object
                    || !row.TryGetProperty("id", out var id) || id.ValueKind != JsonValueKind.String
                    || !string.Equals(id.GetString(), ordered[count], StringComparison.Ordinal)) return false;
                var observation = row;
                if (inertia && (!row.TryGetProperty("observation", out observation) || observation.ValueKind != JsonValueKind.Object)) return false;
                if (!observation.TryGetProperty("error", out var error)) return false;
                if (error.ValueKind == JsonValueKind.Null) returns++;
                count++;
            }
        }
        finally { iterator.DisposeAsync().AsTask().GetAwaiter().GetResult(); }
        return count == expectedRows && returns == expectedReturns && count - returns == expectedThrows;
    }
}
