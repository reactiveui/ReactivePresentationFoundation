using System.Reflection;
using System.Runtime.Loader;
using System.Security.Cryptography;
using System.Text.Json;

var directory = Path.GetFullPath(args[0]);
var callerPath = Path.GetFullPath(args[1]);
var expected = JsonSerializer.Deserialize<Dictionary<string, string>>(File.ReadAllText(args[2]))!;
foreach (var pair in expected)
{
    var hash = Convert.ToHexStringLower(SHA256.HashData(File.ReadAllBytes(pair.Key)));
    if (hash != pair.Value) throw new InvalidOperationException("Prelaunch byte pin mismatch: " + pair.Key);
}
var context = new HostContext(directory);
var caller = context.LoadFromAssemblyPath(callerPath);
var result = (int)caller.GetType("Contract", true)!.GetMethod("Run")!.Invoke(null, null)!;
var owners = context.Assemblies.Select(assembly => new { assembly.FullName, assembly.Location, mvid = assembly.ManifestModule.ModuleVersionId, sha256 = Convert.ToHexStringLower(SHA256.HashData(File.ReadAllBytes(assembly.Location))), privateContext = AssemblyLoadContext.GetLoadContext(assembly) == context }).ToArray();
Console.WriteLine(JsonSerializer.Serialize(new { result, owners }));
if (result != 41) throw new InvalidOperationException("Unexpected caller result.");
sealed class HostContext(string directory) : AssemblyLoadContext(isCollectible: true)
{
    protected override Assembly? Load(AssemblyName name)
    {
        var path = Path.Combine(directory, name.Name + ".dll");
        return File.Exists(path) ? LoadFromAssemblyPath(path) : null;
    }
}
