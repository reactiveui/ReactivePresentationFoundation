using System.Reflection;
using System.Runtime.Loader;
using System.Security.Cryptography;
using System.Text.Json;
var path = Path.GetFullPath(args[0]);
var context = new AssemblyLoadContext("PublicDurationProbe", true);
context.Resolving += (_, name) => File.Exists(Path.Combine(Path.GetDirectoryName(path)!, name.Name + ".dll")) ? context.LoadFromAssemblyPath(Path.Combine(Path.GetDirectoryName(path)!, name.Name + ".dll")) : null;
var observations = new List<object>();
try
{
    var assembly = context.LoadFromAssemblyPath(path);
    var type = assembly.GetType("System.Windows.Duration", true)!;
    Probe("default", () => Activator.CreateInstance(type));
    Probe("finite", () => Activator.CreateInstance(type, [TimeSpan.FromTicks(7)]));
    Probe("automatic", () => type.GetProperty("Automatic")!.GetValue(null));
    Probe("converter", () => Activator.CreateInstance(assembly.GetType("System.Windows.DurationConverter", true)!));
    void Probe(string name, Func<object?> action)
    {
        try { var value = action(); observations.Add(new { name, value = value?.ToString() }); }
        catch (Exception error) { observations.Add(new { name, failure = error.ToString() }); }
    }
}
catch (Exception error) { observations.Add(new { loadFailure = error.ToString() }); }
Console.WriteLine(JsonSerializer.Serialize(new { path, sha256 = Convert.ToHexStringLower(SHA256.HashData(File.ReadAllBytes(path))), scope = "Unmodified official public API probe; failures retained; no injection", observations }, new JsonSerializerOptions { WriteIndented = true }));
