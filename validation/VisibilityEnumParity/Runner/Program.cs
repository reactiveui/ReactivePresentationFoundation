using System.Globalization;
using System.Reflection;
using System.Runtime.Loader;
using System.Security.Cryptography;
using System.Text.Json;

var genuinePath = Path.GetFullPath(args[0]);
var candidateDirectory = Path.GetFullPath(args[1]);
var context = new AssemblyLoadContext("CanonicalReferenceCaller", true);
context.Resolving += (_, name) => File.Exists(Path.Combine(candidateDirectory, name.Name + ".dll")) ? context.LoadFromAssemblyPath(Path.Combine(candidateDirectory, name.Name + ".dll")) : null;
var caller = context.LoadFromAssemblyPath(genuinePath).GetType("VisibilityEnumParity.Genuine.Calls", true)!;
var beforeHash = Convert.ToHexString(SHA256.HashData(File.ReadAllBytes(genuinePath)));
object? Invoke(string name, params object[] values) => caller.GetMethod(name)!.Invoke(null, values);
var observations = new List<object>();
for (var i = 0; i <= byte.MaxValue; i++)
{
    var value = (byte)i;
    var name = i switch { 0 => "Visible", 1 => "Hidden", 2 => "Collapsed", _ => i.ToString(CultureInfo.InvariantCulture) };
    var expected = new[] { "System.Byte", "1", i.ToString(CultureInfo.InvariantCulture), i.ToString(CultureInfo.InvariantCulture), i.ToString(CultureInfo.InvariantCulture), name, i == 3 ? "Hidden, Collapsed" : name, i.ToString(CultureInfo.InvariantCulture), i.ToString("X2", CultureInfo.InvariantCulture), (i <= 2).ToString(), "True", "True", i.ToString(CultureInfo.InvariantCulture), "Byte", Math.Sign(i - 1).ToString(CultureInfo.InvariantCulture), "True" };
    var actual = (string[])Invoke("Observe", value)!;
    Require(actual.SequenceEqual(expected), $"Canonical caller enum/boxing/format value {i}: {string.Join(',', actual)}");
    if (i > 2) Require((bool)Invoke("RejectsInvalid", value)!, $"UIElement rejects invalid byte {i}");
    observations.Add(new { value = i, actual });
}
Require((int)Invoke("PackedSize")! == 3, "Sequential enum-containing ABI size");
Require((int)Invoke("ValueOffset")! == 1 && (int)Invoke("TailOffset")! == 2, "Sequential enum-containing ABI offsets");
Require((bool)Invoke("FocusSmoke")!, "Actual UIElement visibility and focus eligibility smoke");
var afterHash = Convert.ToHexString(SHA256.HashData(File.ReadAllBytes(genuinePath)));
Require(beforeHash == afterHash, "Canonical-reference caller unchanged");
Console.WriteLine(JsonSerializer.Serialize(new { passed = true, canonicalReference = "Microsoft.WindowsDesktop.App.Ref 10.0.13", execution = "Unchanged canonical-reference-compiled caller executing against RPF candidate; official matching runtime enum execution blocked by native module initializer, so expected contract is metadata-derived", genuinePath, callerSha256 = beforeHash, candidateDirectory, candidatePresentationCoreSha256 = Convert.ToHexString(SHA256.HashData(File.ReadAllBytes(Path.Combine(candidateDirectory, "PresentationCore.dll")))) , values = observations.Count, checksPerValue = 16, invalidUIElementAssignments = 253, sequentialLayout = new { size = 3, valueOffset = 1, tailOffset = 2 }, uiElementFocusSmoke = true, coverage = new { executablePoints = 0, percentage = (double?)null, status = "N/A: enum declaration contains no executable points" }, observations }, new JsonSerializerOptions { WriteIndented = true }));

static void Require(bool condition, string message)
{
    if (!condition) throw new InvalidOperationException(message);
}
