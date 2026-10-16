using System.Reflection;
using System.Runtime.Loader;
using System.Security.Cryptography;
using System.Text.Json;

if (args is not [var runtime, var fixture, var method, var output, var measurement]) throw new ArgumentException("Use RUNTIME FIXTURE METHOD NEW_OUTPUT MEASUREMENT_OR_DASH");
var directory = Path.GetFullPath(runtime);
var context = new PrivateContext(directory);
var before = Guard(fixture);
object? result = null;
Exception? error = null;
try
{
    var assembly = context.LoadFromAssemblyPath(Path.GetFullPath(fixture));
    result = assembly.GetType("ResourceDictionaryEntryCalls", true)!.GetMethod(method)!.Invoke(null, measurement == "-" ? null : [measurement]);
}
catch (Exception exception) { error = exception is TargetInvocationException wrapped ? wrapped.InnerException! : exception; }
var loaded = context.Assemblies.Where(a => a.GetName().Name is "RPF.Core" or "RPF.WindowsBase" or "WindowsBase" or "PresentationCore" or "PresentationFramework" or "System.Xaml").OrderBy(a => a.GetName().Name).Select(a => new { name = a.GetName().Name, file = Guard(a.Location), privateContext = ReferenceEquals(AssemblyLoadContext.GetLoadContext(a), context) }).ToArray();
var pf = loaded.SingleOrDefault(a => a.name == "PresentationFramework");
var owns = pf is not null && pf.privateContext && pf.file.sha256 == Guard(Path.Combine(directory, "PresentationFramework.dll")).sha256;
if (File.Exists(output)) throw new IOException("Output must be new.");
File.WriteAllText(output, JsonSerializer.Serialize(new { method, measurement, fixtureBefore = before, fixtureAfter = Guard(fixture), result, error = error is null ? null : new { type = error.GetType().FullName, error.Message }, actualPrivateFramework = owns, loaded }, new JsonSerializerOptions { WriteIndented = true }) + "\n");
return error is not null ? 2 : !owns ? 3 : result is int marker && marker != 31 ? 1 : 0;

static FileGuard Guard(string path) => new(Path.GetFullPath(path), new FileInfo(path).Length, Convert.ToHexStringLower(SHA256.HashData(File.ReadAllBytes(path))));
internal sealed record FileGuard(string path, long bytes, string sha256);
internal sealed class PrivateContext(string directory) : AssemblyLoadContext("rd-entry-observer", isCollectible: true)
{
    protected override Assembly? Load(AssemblyName name)
    {
        var path = Path.Combine(directory, name.Name + ".dll");
        return File.Exists(path) ? LoadFromAssemblyPath(path) : null;
    }
}
