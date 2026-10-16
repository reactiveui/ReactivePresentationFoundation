using System.Security.Cryptography;
using System.Text.Json;
using System.Text.RegularExpressions;
if (args is not [var admission, var output]) throw new ArgumentException("Use ADMISSION_DIRECTORY NEW_JSON");
var checks = new List<object>();
var failed = 0;
void Check(string name, bool condition) { checks.Add(new { name, passed = condition }); if (!condition) failed++; }
using var metadata = JsonDocument.Parse(File.ReadAllText(Path.Combine(admission, "metadata-before001.json")));
var contracts = metadata.RootElement.GetProperty("contracts").EnumerateArray().ToArray();
Check("two missing implementation types and facade exports", contracts.Length == 2 && contracts.All(c => c.GetProperty("candidate").ValueKind == JsonValueKind.Null && c.GetProperty("forwardedOwner").ValueKind == JsonValueKind.Null));
var reference = contracts.Select(c => c.GetProperty("reference")).ToArray();
Check("canonical args open EventArgs", reference[0].GetProperty("baseType").GetString() == "System.EventArgs" && !reference[0].GetProperty("flags").GetString()!.Contains("Sealed", StringComparison.Ordinal));
Check("canonical delegate sealed MulticastDelegate", reference[1].GetProperty("baseType").GetString() == "System.MulticastDelegate" && reference[1].GetProperty("flags").GetString()!.Contains("Sealed", StringComparison.Ordinal));
Check("nine canonical callables and two properties", reference.Sum(t => t.GetProperty("constructors").GetArrayLength() + t.GetProperty("methods").GetArrayLength()) == 9 && reference.Sum(t => t.GetProperty("properties").GetArrayLength()) == 2);
Check("genuine strict build success", File.ReadAllText(Path.Combine(admission, "genuine-before-build001.exit")).Trim() == "0");
var sdk = File.ReadAllText(Path.Combine(admission, "sdk-before-build001.txt"));
var diagnostics = Regex.Matches(sdk, @"Calls\.cs\((\d+,\d+)\): error (CS\d+):").Select(m => m.Groups[1].Value + ":" + m.Groups[2].Value).Distinct().ToArray();
Check("actual SDK eight missing-type errors", File.ReadAllText(Path.Combine(admission, "sdk-before-build001.exit")).Trim() == "1" && diagnostics.Length == 8 && diagnostics.All(d => d.EndsWith(":CS0246", StringComparison.Ordinal)) && sdk.Contains("0 Warning(s)", StringComparison.Ordinal));
var observations = new List<object>();
foreach (var method in new[] { "Control", "Defaults", "Cancelable", "NonCancelableTrue", "NonCancelableFalseProbe", "DelegateContract" })
{
    using var doc = JsonDocument.Parse(File.ReadAllText(Path.Combine(admission, "host-before002-" + method, "observation.json")));
    var r = doc.RootElement;
    var control = method == "Control";
    var exit = int.Parse(File.ReadAllText(Path.Combine(admission, "host-before002-" + method + ".exit")));
    var actors = r.GetProperty("observedActorsDuringRun").EnumerateArray().ToArray();
    Check(method + " fixture unchanged", r.GetProperty("fixtureSha256Before").GetString() == r.GetProperty("fixtureSha256After").GetString());
    Check(method + " expected outcome", control ? exit == 0 && r.GetProperty("marker").GetInt32() == 31 && r.GetProperty("actualPrivateRequiredOwner").GetBoolean() : exit == 1 && r.GetProperty("error").GetProperty("type").GetString() == "System.TypeLoadException");
    var owner = control ? "RPF.WindowsBase" : "WindowsBase";
    Check(method + " actual private owner", actors.Any(a => a.GetProperty("Name").GetString() == owner && !a.GetProperty("IsDefaultContext").GetBoolean() && Convert.ToHexStringLower(SHA256.HashData(File.ReadAllBytes(a.GetProperty("Path").GetString()!))) == a.GetProperty("Sha256").GetString()));
    observations.Add(new { method, exit, marker = r.GetProperty("marker").Clone(), error = r.GetProperty("error").Clone(), requiredActualOwner = owner, fixtureSha256 = r.GetProperty("fixtureSha256Before").GetString() });
}
if (File.Exists(output)) throw new IOException("Output must be new.");
File.WriteAllText(output, JsonSerializer.Serialize(new { passed = failed == 0, failed, checks, observations, scope = "Before-only missing API admission; no product implementation, native WPF execution or after behavior certification" }, new JsonSerializerOptions { WriteIndented = true }) + "\n");
return failed == 0 ? 0 : 1;
