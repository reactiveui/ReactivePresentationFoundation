using System.Text.Json.Nodes;

public sealed class FontWeightConverterTests
{
    [Test]
    public void PublicConversionsAndDiscoveryOnSelectedActor()
    {
        var actor = Environment.GetEnvironmentVariable("FONT_WEIGHT_ACTOR") ?? throw new InvalidOperationException("FONT_WEIGHT_ACTOR must select the verified actor assembly.");
        var observation = FontWeightPublicMatrix.Run(actor);
        var parsed = JsonNode.Parse(observation)!;
        var rows = parsed["rows"]!.AsArray().ToDictionary(row => row!["id"]!.GetValue<string>(), row => row!);
        var failures = new List<string>();
        void Check(bool condition, string id) { if (!condition) failures.Add(id + ": " + rows.GetValueOrDefault(id)?.ToJsonString()); }
        void Result(string id, object expected)
        {
            var row = rows[id];
            Check(row["error"] is null && row["result"]?.ToJsonString() == System.Text.Json.JsonSerializer.Serialize(expected), id);
        }
        void Weight(string id, int expected)
        {
            var row = rows[id];
            Check(row["error"] is null && row["result"]?["type"]?.GetValue<string>() == "System.Windows.FontWeight" && row["result"]?["weight"]?.GetValue<int>() == expected, id);
        }
        void Error(string id, string type, string? parameter = null)
        {
            var row = rows[id];
            Check(row["error"]?["type"]?.GetValue<string>() == type && row["error"]?["parameter"]?.GetValue<string>() == parameter, id);
        }
        Result("discovery", "System.Windows.FontWeightConverter");
        foreach (var source in new[] { "System.String" }) Result("can-from/" + source, true);
        foreach (var source in new[] { "", "System.Int32", "System.Object", "System.Windows.FontWeight", "System.ComponentModel.Design.Serialization.InstanceDescriptor" }) Result("can-from/" + source, false);
        foreach (var destination in new[] { "System.String", "System.ComponentModel.Design.Serialization.InstanceDescriptor" }) Result("can-to/" + destination, true);
        foreach (var destination in new[] { "", "System.Int32", "System.Object", "System.Windows.FontWeight" }) Result("can-to/" + destination, false);
        var known = new (string name, int weight)[] { ("Thin", 100), ("ExtraLight", 200), ("UltraLight", 200), ("Light", 300), ("Normal", 400), ("Regular", 400), ("Medium", 500), ("DemiBold", 600), ("SemiBold", 600), ("Bold", 700), ("ExtraBold", 800), ("UltraBold", 800), ("Black", 900), ("Heavy", 900), ("ExtraBlack", 950), ("UltraBlack", 950) };
        foreach (var culture in new[] { "", "fr-FR", "tr-TR", "custom", "null" })
        {
            foreach (var (name, weight) in known) Weight("string/" + culture + "/" + name, weight);
            foreach (var number in new[] { 1, 99, 100, 200, 300, 350, 400, 500, 600, 700, 800, 900, 950, 999 }) Weight("string/" + culture + "/" + number, number);
            Error("string/" + culture + "/ Bold ", "System.FormatException");
            Error("string/" + culture + "/\tBold\r\n", "System.FormatException");
            Weight("string/" + culture + "/BOLD", 700);
            Error("string/" + culture + "/\u00a0Bold\u00a0", "System.FormatException");
            foreach (var text in new[] { "", " ", "Roman", "Semi-Bold", "400.0", "4e2", "NaN", "Infinity", "2147483648", "٤٠٠", "４００" }) Error("string/" + culture + "/" + text, "System.FormatException");
            foreach (var text in new[] { "0", "1000" }) Error("string/" + culture + "/" + text, "System.ArgumentOutOfRangeException", "weightValue");
            foreach (var (name, weight) in new[] { ("Thin", 100), ("ExtraLight", 200), ("Light", 300), ("Normal", 400), ("Medium", 500), ("SemiBold", 600), ("Bold", 700), ("ExtraBold", 800), ("Black", 900), ("ExtraBlack", 950), ("1", 1), ("350", 350), ("999", 999) })
            {
                Result("weight-to-string/" + culture + "/" + weight, name);
                var descriptorId = "weight-to-descriptor/" + culture + "/" + weight;
                var row = rows[descriptorId];
                Check(row["error"] is null && row["result"]?["member"]?.GetValue<string>() == "System.Windows.FontWeight FromOpenTypeWeight(Int32)" && row["result"]?["complete"]?.GetValue<bool>() == true && row["result"]?["arguments"]?[0]?.GetValue<int>() == weight && row["result"]?["invoked"]?["weight"]?.GetValue<int>() == weight, descriptorId);
            }
            foreach (var name in new[] { "null", "object", "weight" }) Error("to/" + culture + "/" + name + "/", "System.ArgumentNullException", "destinationType");
            Error("to/" + culture + "/weight/System.Int32", "System.NotSupportedException");
        }
        Error("from/null", "System.NotSupportedException");
        foreach (var name in new[] { "object", "int", "uint", "short", "byte", "long", "double", "decimal", "bool", "char", "date", "dbnull", "weight", "descriptor" }) Error("from/" + name, "System.ArgumentException", "value");
        Weight("string/custom/plus400", 400);
        Weight("current-culture-numeric", 400);
        Weight("current-culture-name", 700);
        Error("string/custom/+400", "System.FormatException");
        for (var number = 1; number <= 999; number++) Weight("roundtrip/" + number, number);
        foreach (var id in rows.Keys.Where(id => id.StartsWith("malformed/", StringComparison.Ordinal))) Error(id, "System.FormatException");
        var recordPath = Environment.GetEnvironmentVariable("FONT_WEIGHT_OBSERVATION");
        if (recordPath is not null) File.WriteAllText(recordPath, observation);
        if (failures.Count != 0) throw new InvalidOperationException(string.Join(Environment.NewLine, failures));
    }
}
