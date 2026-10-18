using System.Security.Cryptography;
using System.Text.Json;

if (args.Length is < 1 or > 2)
{
    Console.Error.WriteLine("Usage: VerifyRestoreGraph.cs <graph.json> [fresh-package-root]");
    return 2;
}

using JsonDocument graph = JsonDocument.Parse(File.ReadAllText(args[0]));
JsonProperty project = graph.RootElement.GetProperty("projects").EnumerateObject().Single(
    item => item.Name.Replace('\\', '/').EndsWith("/RPF.PresentationCore.csproj", StringComparison.Ordinal));
JsonElement frameworks = project.Value.GetProperty("frameworks");
string[] versions = ["8.0.32", "9.0.21", "10.0.13"];
foreach (string target in new[] { "net8.0", "net9.0", "net10.0", "net11.0" })
{
    JsonElement framework = frameworks.GetProperty(target);
    List<string> actual = [];
    if (framework.TryGetProperty("downloadDependencies", out JsonElement downloads))
    {
        foreach (JsonElement download in downloads.EnumerateArray())
        {
            if (!string.Equals(download.GetProperty("name").GetString(),
                "Microsoft.WindowsDesktop.App.Ref", StringComparison.OrdinalIgnoreCase))
            {
                continue;
            }

            foreach (string range in download.GetProperty("version").GetString()!.Split(';'))
            {
                string[] bounds = range.Trim('[', ']', ' ').Split(',', StringSplitOptions.TrimEntries);
                if (bounds.Length > 2 || bounds.Any(bound => bound != bounds[0]))
                {
                    throw new InvalidDataException($"Expected an exact pinned version, found {range}.");
                }

                actual.Add(bounds[0]);
            }
        }
    }

    if (!actual.Order(StringComparer.Ordinal).SequenceEqual(versions.Order(StringComparer.Ordinal)))
    {
        throw new InvalidDataException($"{target}: expected exactly the three pinned downloads; got {string.Join(",", actual)}.");
    }

    Console.WriteLine($"{target}: all three pinned downloads present in the restore graph.");
}

if (args.Length == 2)
{
    (string Version, string Target, string Hash)[] packs =
    [
        ("8.0.32", "net8.0", "676A98B218136F877F716A43F8A11390FA0E1F8D84800253AD09A516235D7ED3"),
        ("9.0.21", "net9.0", "E0B51C9095C4FB6D517AF39D5EB87B75503B8934B67DA5922C2299BD2270E82B"),
        ("10.0.13", "net10.0", "BC08E2CDC2396A5BA481C77184C529C201E6D234DE4D7B5773241A61CF1A02A8"),
    ];
    foreach ((string version, string target, string expected) in packs)
    {
        string input = Path.Combine(args[1], "microsoft.windowsdesktop.app.ref", version,
            "ref", target, "PresentationFramework.dll");
        using FileStream file = File.OpenRead(input);
        string actual = Convert.ToHexString(SHA256.HashData(file));
        if (actual != expected)
        {
            throw new InvalidDataException($"Compiler contract hash mismatch: {input}.");
        }

        Console.WriteLine($"{version}: restored compiler contract hash matches.");
    }
}

return 0;
