using System.Diagnostics;
using System.Security.Cryptography;
using System.Text.Json;
using System.Text.RegularExpressions;
using System.Xml.Linq;
var root = Path.GetFullPath(args[1]);
if (args[0] == "manifest")
{
    var files = new List<object>();
    var existing = new[] { "Dispatcher.cs", "DispatcherOperation.cs", "Dispatcher.Priority.cs", "Dispatcher.Invoke.cs", "DispatcherTimer.cs" };
    foreach (var name in existing)
    {
        var path = "src/RPF.WindowsBase/" + name;
        using var proc = Process.Start(new ProcessStartInfo("git") { ArgumentList = { "diff", "--unified=0", "HEAD", "--", path }, RedirectStandardOutput = true, WorkingDirectory = root })!;
        var diff = proc.StandardOutput.ReadToEnd(); proc.WaitForExit();
        var ranges = Patterns.Hunks().Matches(diff).Select(m => new { start = int.Parse(m.Groups[1].Value), count = m.Groups[2].Success ? int.Parse(m.Groups[2].Value) : 1 }).Where(r => r.count > 0).Select(r => new { start = r.start, end = r.start + r.count - 1 }).ToArray();
        files.Add(new { path, ranges });
    }
    foreach (var name in new[] { "Dispatcher.Hooks.cs", "DispatcherHooks.cs", "DispatcherHookEventArgs.cs" }) files.Add(new { path = "src/RPF.WindowsBase/" + name, ranges = (object?)null });
    const string facadePath = "src/RPF.WindowsBase.Facade/TypeForwarders.cs";
    using var facadeDiff = Process.Start(new ProcessStartInfo("git") { ArgumentList = { "diff", "--unified=0", "HEAD", "--", facadePath }, RedirectStandardOutput = true, WorkingDirectory = root })!;
    var facadeText = facadeDiff.StandardOutput.ReadToEnd(); facadeDiff.WaitForExit();
    var facadeRanges = Patterns.Hunks().Matches(facadeText).Select(m => new { start = int.Parse(m.Groups[1].Value), count = m.Groups[2].Success ? int.Parse(m.Groups[2].Value) : 1 }).Where(r => r.count > 0).Select(r => new { start = r.start, end = r.start + r.count - 1 }).ToArray();
    var nonExecutableFiles = new[]
    {
        new { path = "src/RPF.WindowsBase/DispatcherHookEventHandler.cs", ranges = (object?)null, reason = "Whole new file is a delegate declaration with no executable user source sequence points; exact public metadata and unchanged genuine caller gate it." },
        new { path = facadePath, ranges = (object?)facadeRanges, reason = "Changed lines are assembly TypeForwardedTo attributes with no executable source sequence points; unchanged genuine caller executes all six hooks through the actual NET10 facade." },
    };
    File.WriteAllText(args[2], JsonSerializer.Serialize(new { files, nonExecutableFiles }, new JsonSerializerOptions { WriteIndented = true }) + "\n");
}
else if (args[0] == "hash")
{
    var selected = args.Skip(3).SelectMany(p => Directory.Exists(p) ? Directory.GetFiles(p, "*", SearchOption.AllDirectories).Where(f => !f.Contains("/obj/", StringComparison.Ordinal) && !f.Contains("/bin/", StringComparison.Ordinal)) : new[] { p }).Distinct().Order(StringComparer.Ordinal);
    File.WriteAllText(args[2], JsonSerializer.Serialize(selected.ToDictionary(Path.GetFullPath, p => Convert.ToHexStringLower(SHA256.HashData(File.ReadAllBytes(p)))), new JsonSerializerOptions { WriteIndented = true }) + "\n");
}
else if (args[0] == "execute")
{
    var prefix = Path.GetFullPath(args[2]);
    var actor = Path.GetFullPath(args[3]);
    var fixture = Path.GetFullPath(args[4]);
    var directory = Path.GetDirectoryName(fixture)!;
    var product = Path.Combine(directory, "RPF.WindowsBase.dll");
    foreach (var name in new[] { "RPF.WindowsBase.dll", "RPF.WindowsBase.pdb" })
        if (Hash(Path.Combine(actor, name)) != Hash(Path.Combine(directory, name))) throw new InvalidOperationException("Copied actor input mismatch: " + name);
    var paths = Directory.GetFiles(directory).Concat(Directory.GetFiles(actor)).Where(p => Path.GetExtension(p) is ".dll" or ".pdb" or ".json").Distinct(StringComparer.Ordinal).Order(StringComparer.Ordinal).ToArray();
    var files = paths.ToDictionary(p => p, Hash);
    var coverage = args.Skip(5).Contains("--coverage", StringComparer.Ordinal);
    var before = prefix + "-before.json";
    File.WriteAllText(before, JsonSerializer.Serialize(new { product, actorSha256 = Hash(Path.Combine(actor, "RPF.WindowsBase.dll")), coverage, files }, new JsonSerializerOptions { WriteIndented = true }));
    var start = new ProcessStartInfo("dotnet") { WorkingDirectory = root };
    start.ArgumentList.Add(fixture);
    foreach (var option in args.Skip(5)) start.ArgumentList.Add(option);
    start.Environment["HOOKS_ACTOR_SHA256"] = files[product];
    start.Environment["HOOKS_EXPECTED_PRODUCT_PATH"] = product;
    start.Environment["HOOKS_EXECUTION_RECEIPT"] = before;
    start.Environment["HOOKS_COVERAGE_RUN"] = coverage ? "1" : "0";
    using var process = Process.Start(start)!;
    process.WaitForExit();
    var restoredFiles = paths.ToDictionary(p => p, Hash);
    var restored = files.All(p => restoredFiles[p.Key] == p.Value);
    File.WriteAllText(prefix + "-after.json", JsonSerializer.Serialize(new { exitCode = process.ExitCode, restored, files = restoredFiles }, new JsonSerializerOptions { WriteIndented = true }));
    if (!restored) throw new InvalidOperationException("Coverage collector did not restore pinned execution inputs.");
    Environment.ExitCode = process.ExitCode;
}
else if (args[0] == "gaps")
{
    using var json = JsonDocument.Parse(File.ReadAllText(args[2]));
    foreach (var file in json.RootElement.GetProperty("files").EnumerateArray())
    {
        var path = file.GetProperty("path").GetString();
        foreach (var line in file.GetProperty("executableLines").EnumerateArray())
            if (!line.GetProperty("covered").GetBoolean() || line.GetProperty("coveredBranches").GetInt32() < line.GetProperty("totalBranches").GetInt32()) Console.WriteLine($"{path}:{line.GetProperty("number")}: {line.GetProperty("covered")} {line.GetProperty("coveredBranches")}/{line.GetProperty("totalBranches")}");
    }
}
static string Hash(string path) => Convert.ToHexStringLower(SHA256.HashData(File.ReadAllBytes(path)));
static partial class Patterns
{
    [GeneratedRegex(@"(?m)^@@ -\d+(?:,\d+)? \+(\d+)(?:,(\d+))? @@")]
    internal static partial Regex Hunks();
}
