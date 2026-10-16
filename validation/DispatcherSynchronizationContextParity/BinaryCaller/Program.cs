using System.Reflection;
using System.Runtime.Loader;
using System.Security.Cryptography;
using System.Text.Json;

var runtime = Path.GetFullPath(args[0]);
var fixture = Path.GetFullPath(args[1]);
var before = Hash(fixture);
var inputs = Directory.GetFiles(runtime).Where(p => Path.GetExtension(p) is ".dll" or ".pdb" or ".json").ToDictionary(p => p, Hash);
var context = new ProductContext(runtime);
var facade = context.LoadFromAssemblyPath(Path.Combine(runtime, "WindowsBase.dll"));
var genuine = context.LoadFromAssemblyPath(fixture);
var caller = genuine.GetType("RPF.Validation.DispatcherSynchronizationContextParity.CanonicalCaller", true)!.GetMethod("Exercise")!;
var dispatcherType = facade.GetType("System.Windows.Threading.Dispatcher", true)!;
if (dispatcherType.Assembly.GetName().Name != "RPF.WindowsBase" || caller.GetParameters()[0].ParameterType != dispatcherType) throw new InvalidOperationException("Caller does not bind actual product through facade.");
var dispatcher = dispatcherType.GetProperty("CurrentDispatcher", BindingFlags.Public | BindingFlags.Static)!.GetValue(null)!;
var trace = (string)caller.Invoke(null, [dispatcher])!;
if (trace != "send,post,copy,barrier,wait-any/all") throw new InvalidOperationException("Unexpected genuine trace: " + trace);
if (before != Hash(fixture) || inputs.Any(p => p.Value != Hash(p.Key))) throw new InvalidOperationException("Input changed during execution.");
Console.WriteLine(JsonSerializer.Serialize(new { passed = true, fixture, fixtureSha256Before = before, fixtureSha256After = Hash(fixture), trace, facade = facade.Location, facadeSha256 = Hash(facade.Location), product = dispatcherType.Assembly.Location, productSha256 = Hash(dispatcherType.Assembly.Location), runtimeInputs = inputs, callerReferences = genuine.GetReferencedAssemblies().Select(a => a.FullName) }, new JsonSerializerOptions { WriteIndented = true }));
context.Unload();
static string Hash(string path) => Convert.ToHexStringLower(SHA256.HashData(File.ReadAllBytes(path)));
sealed class ProductContext(string directory) : AssemblyLoadContext("UnchangedGenuineSynchronizationContextCaller", isCollectible: true)
{
    protected override Assembly? Load(AssemblyName name)
    {
        var path = Path.Combine(directory, name.Name + ".dll");
        return File.Exists(path) ? LoadFromAssemblyPath(path) : null;
    }
}
