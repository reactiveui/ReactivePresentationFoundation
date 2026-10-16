using System.Globalization;
using System.Security.Cryptography;
using System.Text.Json;
using System.Xml.Linq;

if (args.Length == 0 || args.Length % 2 != 0) throw new ArgumentException("Supply TRX and actual-exit-file pairs.");
var failures = new List<string>();
var runs = new List<object>();
var total = 0;
for (var index = 0; index < args.Length; index += 2)
{
    var path = Path.GetFullPath(args[index]);
    var exitPath = Path.GetFullPath(args[index + 1]);
    var actualExit = int.Parse(File.ReadAllText(exitPath).Trim(), CultureInfo.InvariantCulture);
    var document = XDocument.Load(path);
    var results = document.Descendants().Where(e => e.Name.LocalName == "UnitTestResult").ToArray();
    var definitions = document.Descendants().Where(e => e.Name.LocalName == "UnitTest")
        .ToDictionary(e => (string?)e.Attribute("id") ?? throw new InvalidDataException("Test definition lacks an ID."),
            e => (string?)e.Descendants().Single(m => m.Name.LocalName == "TestMethod").Attribute("className"));
    var counterElements = document.Descendants().Where(e => e.Name.LocalName == "Counters").ToArray();
    if (actualExit != 0) failures.Add(path + ":nonzero process exit");
    if (results.Length == 0 || counterElements.Length == 0) failures.Add(path + ":missing results/counters");
    foreach (var result in results)
    {
        if ((string?)result.Attribute("outcome") != "Passed") failures.Add(path + ":" + (string?)result.Attribute("testName"));
        if (!definitions.ContainsKey((string?)result.Attribute("testId") ?? string.Empty)) failures.Add(path + ":unmatched test definition");
    }
    var counters = counterElements.Select(element => element.Attributes().ToDictionary(a => a.Name.LocalName,
        a => int.Parse(a.Value, CultureInfo.InvariantCulture))).ToArray();
    foreach (var counter in counters)
    {
        foreach (var required in new[] { "total", "executed", "passed" })
            if (!counter.TryGetValue(required, out var count) || count != results.Length) failures.Add(path + ":" + required);
        foreach (var other in counter.Where(p => p.Key is not ("total" or "executed" or "passed")))
            if (other.Value != 0) failures.Add(path + ":" + other.Key);
    }
    total += results.Length;
    runs.Add(new
    {
        path, sha256 = Hash(path), exitPath, exitSha256 = Hash(exitPath), actualExit, actualResults = results.Length, counters,
        newRows = results.Where(e => definitions.GetValueOrDefault((string?)e.Attribute("testId") ?? string.Empty) is
                "RPF.Presentation.Tests.HeaderedContentLayoutDispatchTests" or "RPF.Wpf.Skia.Tests.HeaderedContentLayoutDispatchRenderingTests")
            .Select(e => new { name = (string?)e.Attribute("testName"), outcome = (string?)e.Attribute("outcome"),
                className = definitions.GetValueOrDefault((string?)e.Attribute("testId") ?? string.Empty) }).ToArray(),
    });
}
Console.WriteLine(JsonSerializer.Serialize(new { passed = failures.Count == 0, total, runs, failures }, new JsonSerializerOptions { WriteIndented = true }));
return failures.Count == 0 ? 0 : 1;
static string Hash(string path) => Convert.ToHexStringLower(SHA256.HashData(File.ReadAllBytes(path)));
