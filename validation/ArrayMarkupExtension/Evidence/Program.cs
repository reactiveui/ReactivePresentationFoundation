using System.Security.Cryptography;
using System.Text.Json;
using System.Text.RegularExpressions;

if (args is not [var root, var output] || File.Exists(output)) throw new ArgumentException("OWN_EPOCH NEW_REPORT");
var checks = new List<object>();
void Check(string name, bool pass) { checks.Add(new { name, pass }); if (!pass) throw new InvalidDataException(name); }
JsonDocument Read(string path) => JsonDocument.Parse(File.ReadAllText(Path.Combine(root, path)));
string Hash(string path) => Convert.ToHexStringLower(SHA256.HashData(File.ReadAllBytes(path)));
var products = Path.Combine(root, "final-shared003/products");
var sxHash = Hash(Path.Combine(products, "System.Xaml.dll"));
using var meta = Read("normal-sx005/metadata.json");
Check("whole-old-SX-and-canonical-reference-shape", meta.RootElement.GetProperty("passed").GetBoolean()
    && meta.RootElement.GetProperty("differences").GetArrayLength() == 0);
using var comparison = Read("current002/comparison.json");
Check("same-physical-original37-plus8-semantic", comparison.RootElement.GetProperty("passed").GetBoolean()
    && comparison.RootElement.GetProperty("count").GetInt32() == 45
    && comparison.RootElement.GetProperty("rows").EnumerateArray().All(row => row.GetProperty("valid").GetBoolean()));
using var sensitivity = Read("compare-build001/self-test.json");
Check("nine-projection-sensitivity-controls", sensitivity.RootElement.GetProperty("passed").GetBoolean()
    && sensitivity.RootElement.GetProperty("controls").GetArrayLength() == 9);
void Host(string directory, string runtime)
{
    var prefix = Path.Combine(root, directory);
    using var doc = JsonDocument.Parse(File.ReadAllText(Path.Combine(prefix, "host/observation.json")));
    var host = doc.RootElement;
    Check(directory + ":actual-host", File.ReadAllText(Path.Combine(prefix, "exit.txt")).Trim() == "0"
        && host.GetProperty("passed").GetBoolean() && host.GetProperty("marker").GetInt32() == 31
        && host.GetProperty("actualPrivateRequiredOwner").GetBoolean()
        && host.GetProperty("requiredOwner").GetString() == "System.Xaml"
        && host.GetProperty("fixtureSha256Before").GetString() == host.GetProperty("fixtureSha256After").GetString());
    var found = false;
    foreach (var owner in host.GetProperty("postRunActors").EnumerateArray())
    {
        if (owner.GetProperty("isDefaultContext").GetBoolean()) continue;
        var path = owner.GetProperty("path").GetString()!;
        var file = Path.GetFileName(path);
        if (file is not ("System.Xaml.dll" or "RPF.WindowsBase.dll" or "WindowsBase.dll" or "RPF.Core.dll"
            or "PresentationCore.dll" or "PresentationFramework.dll")) continue;
        found |= file == "System.Xaml.dll";
        Check(directory + ":private-owner:" + file, path == Path.Combine(root, runtime, file)
            && owner.GetProperty("sha256").GetString() == Hash(Path.Combine(products, file))
            && Hash(path) == Hash(Path.Combine(products, file)));
    }
    Check(directory + ":SX-loaded", found);
}
var costs = new List<JsonElement>();
foreach (var directory in Directory.EnumerateDirectories(Path.Combine(root, "current002/costs")).Order(StringComparer.Ordinal))
{
    var mode = Path.GetFileName(directory);
    Host("current002/costs/" + mode, "current002/runtime");
    using var costDoc = JsonDocument.Parse(File.ReadLines(Path.Combine(directory, "stdout.txt")).Single(line => line.StartsWith("{\"mode\":", StringComparison.Ordinal)));
    var cost = costDoc.RootElement;
    Check("cost:" + mode, cost.GetProperty("samples").GetInt32() == 512 && cost.GetProperty("warmup").GetInt32() == 128
        && cost.GetProperty("Calls").GetInt32() == 512 && cost.GetProperty("outcomeValid").GetBoolean()
        && cost.GetProperty("sha256").GetString() == sxHash
        && cost.GetProperty("path").GetString() == Path.Combine(root, "current002/runtime/System.Xaml.dll"));
    if (mode == "two-fresh-results") Check("512-actual-fresh-pairs", cost.GetProperty("FreshChecks").GetInt32() == 512);
    if (mode == "positive-escape") Check("positive4096-calibration", cost.GetProperty("bytes").GetInt64() >= 512L * 4096);
    costs.Add(cost.Clone());
}
Check("exact11-cost-modes", costs.Count == 11);
foreach (var caller in new[] { "Genuine", "SourceSdk" })
    foreach (var method in new[] { "Control", "NullValue", "ArrayValue" })
        Host("caller003/calls/" + caller + "-" + method, "caller003/runtime");
Check("SDK-before-is-absence-only", File.ReadAllText(Path.Combine(root, "sdk-before001/build.exit")).Trim() != "0"
    && Regex.Matches(File.ReadAllText(Path.Combine(root, "sdk-before001/build.txt")), "error CS0246").Count == 6
    && File.ReadAllText(Path.Combine(root, "sdk-before001/build.txt")).Contains("ArrayExtension", StringComparison.Ordinal));
Check("SDK-after-strict-success", File.ReadAllText(Path.Combine(root, "sdk-after001/build.exit")).Trim() == "0");
using var suite = Read("final-shared003/records/full-xml-proof.json");
Check("shared2687-XML-results", suite.RootElement.GetProperty("passed").GetBoolean()
    && suite.RootElement.GetProperty("total").GetInt32() == 2687
    && suite.RootElement.GetProperty("rows").EnumerateArray().Select(row => row.GetProperty("total").GetInt32()).SequenceEqual([637, 1875, 175]));
foreach (var family in new[] { "WindowsBase", "Presentation", "Wpf.Skia" })
    Check("suite-exit:" + family, File.ReadAllText(Path.Combine(root, "final-shared003/runs", family, "exit.txt")).Trim() == "0");
File.WriteAllText(output, JsonSerializer.Serialize(new { passed = true, sxHash, checks, costs,
    scope = "Actual source-frozen actor receipts; allocations reported rather than guessed. Runtime hash ledgers and original Csc/source ledgers are separate guarded inputs. No Microsoft bodies or native WPF policy claim." }, new JsonSerializerOptions { WriteIndented = true }));
return 0;
