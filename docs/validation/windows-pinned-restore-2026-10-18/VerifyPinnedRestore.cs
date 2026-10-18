using System.Security.Cryptography;
using System.Text.Json;

if (args.Length != 2)
{
    Console.Error.WriteLine("Usage: VerifyPinnedRestore.cs <graph.json> <fresh-package-root>");
    return 2;
}

string cache = Path.GetFullPath(args[1]);
using JsonDocument graph = JsonDocument.Parse(File.ReadAllText(args[0]));
JsonElement project = graph.RootElement.GetProperty("projects").EnumerateObject().Single(
    entry => entry.Name.Replace('\\', '/').EndsWith("/RPF.PresentationCore.csproj", StringComparison.Ordinal)).Value;
string graphCache = Path.GetFullPath(project.GetProperty("restore").GetProperty("packagesPath").GetString()!);
StringComparison pathComparison = OperatingSystem.IsWindows() ? StringComparison.OrdinalIgnoreCase : StringComparison.Ordinal;
if (!string.Equals(Path.TrimEndingDirectorySeparator(cache), Path.TrimEndingDirectorySeparator(graphCache), pathComparison))
{
    throw new InvalidDataException($"Graph package root differs from the isolated cache: {graphCache}; expected {cache}.");
}

(string Version, string Framework, string Hash)[] pins =
[
    ("8.0.32", "net8.0", "676A98B218136F877F716A43F8A11390FA0E1F8D84800253AD09A516235D7ED3"),
    ("9.0.21", "net9.0", "E0B51C9095C4FB6D517AF39D5EB87B75503B8934B67DA5922C2299BD2270E82B"),
    ("10.0.13", "net10.0", "BC08E2CDC2396A5BA481C77184C529C201E6D234DE4D7B5773241A61CF1A02A8"),
];
string[] required = pins.Select(pin => pin.Version).Order(StringComparer.Ordinal).ToArray();
foreach (string tfm in new[] { "net8.0", "net9.0", "net10.0", "net11.0" })
{
    JsonElement framework = project.GetProperty("frameworks").GetProperty(tfm);
    string[] actual = framework.TryGetProperty("downloadDependencies", out JsonElement downloads)
        ? downloads.EnumerateArray()
            .Where(item => string.Equals(item.GetProperty("name").GetString(), "Microsoft.WindowsDesktop.App.Ref", StringComparison.OrdinalIgnoreCase))
            .SelectMany(item => ExactVersions(item.GetProperty("version").GetString()!))
            .Order(StringComparer.Ordinal).ToArray()
        : [];
    if (!actual.SequenceEqual(required))
    {
        throw new InvalidDataException($"{tfm}: expected exactly three pinned downloads; got {string.Join(", ", actual)}.");
    }

    Console.WriteLine($"{tfm}: all three exact pins present in restore graph.");
}

foreach ((string version, string framework, string expectedHash) in pins)
{
    string file = Path.Combine(cache, "microsoft.windowsdesktop.app.ref", version, "ref", framework, "PresentationFramework.dll");
    using FileStream input = File.OpenRead(file);
    string actualHash = Convert.ToHexString(SHA256.HashData(input));
    if (actualHash != expectedHash)
    {
        throw new InvalidDataException($"Pinned compiler contract hash mismatch: {file}; actual {actualHash}.");
    }

    Console.WriteLine($"{file}: SHA256 {actualHash}");
}

return 0;

static IEnumerable<string> ExactVersions(string value)
{
    foreach (string part in value.Split(';'))
    {
        string range = part.Trim();
        if (!range.StartsWith('[') || !range.EndsWith(']'))
        {
            throw new InvalidDataException($"Expected inclusive exact range: {range}.");
        }

        string[] bounds = range[1..^1].Split(',', StringSplitOptions.TrimEntries);
        if (bounds.Length is < 1 or > 2 || bounds[0].Length == 0 || bounds.Any(bound => bound != bounds[0]))
        {
            throw new InvalidDataException($"Expected exact range: {range}.");
        }

        yield return bounds[0];
    }
}
