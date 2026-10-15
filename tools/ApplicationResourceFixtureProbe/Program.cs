using System.Reflection;
using System.Runtime.Loader;
using System.Security.Cryptography;
using System.Text.Json;

if (args.Length != 2 || args[1] is not ("original" or "proposed")) throw new ArgumentException("Supply the exact WPF fixture DLL and original/proposed label.");
var fixture = Path.GetFullPath(args[0]);
var before = Hash(fixture);
Exception? failure = null;
int? actual = null;
try { actual = RPF.Wpf.Compatibility.WpfCompatibilityHost.Run(fixture, "WpfApplicationResources.Entry", "Run"); }
catch (Exception error) { failure = error; }
var after = Hash(fixture);
var passed = before == after && (args[1] == "original" ? failure is MissingMethodException && failure.Message.Contains("set_Resources", StringComparison.Ordinal) : failure is null && actual == 29);
Console.WriteLine(JsonSerializer.Serialize(new
{
    label = args[1], passed, fixture, fixtureSha256Before = before, fixtureSha256After = after, actualReturn = actual,
    actualFailure = failure?.ToString(),
    loadedAssemblies = AssemblyLoadContext.All.SelectMany(context => context.Assemblies)
        .Where(assembly => !assembly.IsDynamic && !string.IsNullOrEmpty(assembly.Location)).OrderBy(assembly => assembly.Location, StringComparer.Ordinal)
        .Select(assembly => new { name = assembly.GetName().FullName, path = assembly.Location, loadContext = AssemblyLoadContext.GetLoadContext(assembly)?.GetType().FullName, sha256 = Hash(assembly.Location) }).ToArray(),
    scope = "Identical Microsoft-WPF-reference fixture through the genuine portable loader. No fixture rewriting or Windows implementation execution."
}, new JsonSerializerOptions { WriteIndented = true }));
return passed ? 0 : 1;

static string Hash(string path) => Convert.ToHexStringLower(SHA256.HashData(File.ReadAllBytes(path)));
