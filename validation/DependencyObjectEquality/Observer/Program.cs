using System.Reflection;
using System.Runtime.Loader;
using System.Security.Cryptography;
using System.Text.Json;

var runtime = Path.GetFullPath(args[0]);
var fixture = Path.GetFullPath(args[1]);
var context = new RuntimeContext(runtime);
context.LoadFromAssemblyPath(Path.Combine(runtime,"WindowsBase.dll"));
var assembly = context.LoadFromAssemblyPath(fixture);
var caller = assembly.GetType("DependencyObjectEqualityFixture.EqualityCalls",true)!;
var observations = new List<object>();
foreach (var method in new[]{"Identity","ForeignIdentity","Shape"}) observations.Add(new { method, result = caller.GetMethod(method)!.Invoke(null,null) });
foreach (var operation in new[]{"equality","hash","construction","positive"})
{
    var result = (long[])caller.GetMethod("Measure")!.Invoke(null,[operation,4096])!;
    observations.Add(new { operation, bytes = result[0], ticks = result[1], iterations = result[2], bytesPerIteration = (double)result[0]/result[2] });
}
Console.WriteLine(JsonSerializer.Serialize(new { fixture, fixtureSha256 = Convert.ToHexStringLower(SHA256.HashData(File.ReadAllBytes(fixture))), runtime, observations },new JsonSerializerOptions { WriteIndented=true }));
internal sealed class RuntimeContext(string directory) : AssemblyLoadContext("dependency-object-equality",isCollectible:true)
{
    protected override Assembly? Load(AssemblyName name)
    {
        var path = Path.Combine(directory,name.Name+".dll");
        return File.Exists(path)?LoadFromAssemblyPath(path):null;
    }
}
