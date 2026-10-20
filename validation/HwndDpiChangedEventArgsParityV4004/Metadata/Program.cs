using System.Text.Json;
using System.Text.Json.Nodes;

if (args.Length >= 4 && args[0] == "pair")
{
    var results = args[3..].Select(typeName =>
    {
        JsonNode reference = Extract(args[1], typeName)["contract"]!;
        JsonNode candidate = Extract(args[2], typeName)["contract"]!;
        return new
        {
            type = typeName,
            exact = JsonNode.DeepEquals(reference, candidate),
            scalarLeaves = CountLeaves(reference),
        };
    }).ToArray();
    Console.WriteLine(JsonSerializer.Serialize(new
    {
        passed = results.All(static result => result.exact),
        scope = "All declared public/protected metadata; raw equality required, including nullable encodings",
        results,
    }, new JsonSerializerOptions { WriteIndented = true }));
    Environment.ExitCode = results.All(static result => result.exact) ? 0 : 1;
}
else
{
    FullMetadata.Run(args);
}

static JsonNode Extract(string assemblyPath, string typeName)
{
    TextWriter original = Console.Out;
    using var output = new StringWriter(System.Globalization.CultureInfo.InvariantCulture);
    try
    {
        Console.SetOut(output);
        FullMetadata.Run(["extract", assemblyPath, typeName]);
    }
    finally
    {
        Console.SetOut(original);
    }

    return JsonNode.Parse(output.ToString())!;
}

static int CountLeaves(JsonNode? node)
{
    if (node is JsonObject obj)
    {
        return obj.Sum(static pair => CountLeaves(pair.Value));
    }

    if (node is JsonArray array)
    {
        return array.Sum(static child => CountLeaves(child));
    }

    return 1;
}
