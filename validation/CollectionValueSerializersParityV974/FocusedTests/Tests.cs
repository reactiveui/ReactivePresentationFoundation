using System.Text.Json;

public sealed class Tests
{
    [Test]
    public void ActualCandidateBehaviorAndGenuineReplay()
    {
        var actual = Scenarios.Run();
        var records = Environment.GetEnvironmentVariable("COLLECTION_SERIALIZERS_RECORDS") ?? AppContext.BaseDirectory;
        Directory.CreateDirectory(records);
        File.WriteAllText(Path.Combine(records, "candidate-observations.json"), JsonSerializer.Serialize(actual, new JsonSerializerOptions { WriteIndented = true }));
        foreach (var name in new[] { "PointCollection", "Point3DCollection", "Vector3DCollection" })
        {
            foreach (var suffix in new[]
            {
                "discovery=True", "canfrom:<null>=True", "from:<null>=!System.NotSupportedException",
                "from:1,,2=!System.InvalidOperationException", "from:abc=!System.FormatException",
                "canto:null=False", "canto:String=False", "to:null=!System.NotSupportedException",
                "to:String=!System.NotSupportedException", "empty=", "mutable-thread=!System.InvalidOperationException",
            })
                if (!actual.Contains(name + ":" + suffix)) throw new InvalidOperationException("Missing required behavior: " + name + ":" + suffix);
            var mutable = actual.Single(x => x.StartsWith(name + ":mutable=", StringComparison.Ordinal)).Split('=')[1];
            if (!actual.Contains(name + ":frozen=" + mutable) || !actual.Contains(name + ":frozen-thread=" + mutable)) throw new InvalidOperationException("Frozen serializer output differs.");
            if (!mutable.StartsWith("1.5,2.5", StringComparison.Ordinal)) throw new InvalidOperationException("Serialization followed the current French culture.");
            foreach (var input in new[] { "1,,2", "1" })
            {
                var row = actual.Single(x => x.StartsWith(name + ":tokenizer::" + input + ":parse:diagnostic=", StringComparison.Ordinal));
                using var diagnostic = JsonDocument.Parse(row[(row.IndexOf('=') + 1)..]);
                var message = diagnostic.RootElement.GetProperty("Message").GetString();
                var expectedMessage = input == "1,,2"
                    ? "Empty token encountered at position 3 while parsing '1,,2'."
                    : "Premature string termination encountered while parsing '1'.";
                if (message != expectedMessage || diagnostic.RootElement.GetProperty("ParamName").ValueKind != JsonValueKind.Null)
                    throw new InvalidOperationException("Collection tokenizer diagnostic differs: " + row);
            }
        }
        var genuine = Environment.GetEnvironmentVariable("COLLECTION_SERIALIZERS_GENUINE");
        if (genuine is not null)
        {
            var expected = JsonSerializer.Deserialize<string[]>(File.ReadAllText(genuine))!;
            if (!actual.SequenceEqual(expected)) throw new InvalidOperationException("Genuine replay differs:\n" + string.Join('\n', actual.Except(expected).Select(x => "candidate: " + x).Concat(expected.Except(actual).Select(x => "genuine: " + x))));
        }
    }
}
