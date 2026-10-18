using System.Text.Json;

if (args.Length is < 2 or > 3 || (args[0] != "before" && args[0] != "after") || (args[0] == "after" && args.Length != 3))
{
    Console.Error.WriteLine("Usage: VerifyRestoreGraph.cs before|after capture-directory [graph.json]");
    return 2;
}

string mode = args[0];
string captures = args[1];
string[] pins = ["8.0.32", "9.0.21", "10.0.13"];
Array.Sort(pins, StringComparer.Ordinal);
using JsonDocument? graph = args.Length == 3 ? JsonDocument.Parse(File.ReadAllText(args[2])) : null;
JsonElement frameworks = default;
if (graph is not null)
{
    JsonProperty project = graph.RootElement.GetProperty("projects").EnumerateObject().Single(
        item => item.Name.Replace('\\', '/').EndsWith("/RPF.PresentationCore.csproj", StringComparison.Ordinal));
    frameworks = project.Value.GetProperty("frameworks");
}

foreach (string tfm in new[] { "net8.0", "net9.0", "net10.0", "net11.0" })
{
    Download[] generated = ReadWindowsDesktop(Path.Combine(captures, $"{tfm}.generated.txt"));
    if (generated.Length != 1)
    {
        throw new InvalidDataException($"{tfm}: expected one SDK-generated WPF pack, got {generated.Length}.");
    }

    Download[] raw = ReadWindowsDesktop(Path.Combine(captures, $"{tfm}.downloads.txt"));
    int expectedCount = mode == "before" ? 2 : 1;
    if (raw.Length != expectedCount)
    {
        throw new InvalidDataException($"{tfm}: expected {expectedCount} raw WPF items, got {raw.Length}.");
    }

    if (!raw.Any(item => ParseExact(item.Version).Order(StringComparer.Ordinal).SequenceEqual(pins)))
    {
        throw new InvalidDataException($"{tfm}: three-pin declaration absent.");
    }

    if (mode == "before" && !raw.Any(item => ParseExact(item.Version).SequenceEqual(new[] { generated[0].Version })))
    {
        throw new InvalidDataException($"{tfm}: SDK-generated pack absent from raw downloads.");
    }

    if (graph is not null)
    {
        JsonElement framework = frameworks.GetProperty(tfm);
        string[] actual = framework.TryGetProperty("downloadDependencies", out JsonElement downloads)
            ? downloads.EnumerateArray()
                .Where(item => IsWindowsDesktop(item.GetProperty("name").GetString()!))
                .SelectMany(item => ParseExact(item.GetProperty("version").GetString()!))
                .Order(StringComparer.Ordinal).ToArray()
            : [];
        if (!actual.SequenceEqual(pins))
        {
            throw new InvalidDataException($"{tfm}: expected exactly three graph pins, got {string.Join(", ", actual)}.");
        }
    }

    Console.WriteLine($"{tfm}: SDK generated {generated[0].Version}; {expectedCount} raw WPF item(s)" +
        (graph is not null ? "; graph has exactly the three reviewed pins." : "."));
}

return 0;

static bool IsWindowsDesktop(string name) => string.Equals(name, "Microsoft.WindowsDesktop.App.Ref", StringComparison.OrdinalIgnoreCase);

static Download[] ReadWindowsDesktop(string file) => File.ReadAllLines(file)
    .Where(line => !string.IsNullOrWhiteSpace(line))
    .Select(line =>
    {
        int separator = line.IndexOf('|');
        if (separator < 1)
        {
            throw new InvalidDataException($"Malformed capture row: {line}");
        }

        return new Download(line[..separator], line[(separator + 1)..]);
    })
    .Where(item => IsWindowsDesktop(item.Name)).ToArray();

static IEnumerable<string> ParseExact(string version)
{
    foreach (string item in version.Split(';'))
    {
        string range = item.Trim();
        if (!range.StartsWith('[') || !range.EndsWith(']'))
        {
            throw new InvalidDataException($"Not an exact pinned version: {range}");
        }

        string[] bounds = range[1..^1].Split(',', StringSplitOptions.TrimEntries);
        if (bounds.Length is < 1 or > 2 || bounds[0].Length == 0 || bounds.Any(bound => bound != bounds[0]))
        {
            throw new InvalidDataException($"Not an exact pinned version: {range}");
        }

        yield return bounds[0];
    }
}

internal readonly record struct Download(string Name, string Version);
