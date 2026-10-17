using System.Reflection;
using System.Runtime.Loader;
using System.Security.Cryptography;
using System.Text.Json;

if (args.Length != 2) throw new ArgumentException("Usage: <actual-candidate-directory> <genuine-compiled-caller.dll>");
var directory = Path.GetFullPath(args[0]);
foreach (var name in new[] { "WindowsBase", "RPF.WindowsBase", "RPF.Core" })
    if (!File.Exists(Path.Combine(directory, name + ".dll"))) throw new FileNotFoundException("Actual candidate closure required: " + name);
var context = new CandidateContext(directory);
var facade = context.LoadFromAssemblyPath(Path.Combine(directory, "WindowsBase.dll"));
var caller = context.LoadFromAssemblyPath(Path.GetFullPath(args[1]));
using var scope = context.EnterContextualReflection();
caller.GetType("KeyInteropReferenceCalls", true)!.GetMethod("Run")!.Invoke(null, null);
var implementation = facade.GetType("System.Windows.Input.KeyInterop", true)!.Assembly;
if (implementation.GetName().Name != "RPF.WindowsBase") throw new InvalidOperationException("Canonical WindowsBase facade must forward to RPF.WindowsBase.");
Console.WriteLine(JsonSerializer.Serialize(new { passed = true, bindings = context.Assemblies.Select(a => new { a.FullName, path = a.Location, sha256 = Convert.ToHexStringLower(SHA256.HashData(File.ReadAllBytes(a.Location))), mvid = a.ManifestModule.ModuleVersionId }) }));
sealed class CandidateContext(string directory) : AssemblyLoadContext("KeyInteropActualCandidate", true)
{
    protected override Assembly? Load(AssemblyName name)
    {
        var path = Path.Combine(directory, name.Name + ".dll");
        if (File.Exists(path)) return LoadFromAssemblyPath(path);
        if (name.Name is "WindowsBase" or "RPF.WindowsBase" or "RPF.Core" or "System.Xaml" or "RPF.System.Xaml" or "PresentationCore" or "PresentationFramework")
            throw new FileNotFoundException("Candidate dependency missing; framework fallback forbidden.", path);
        return null;
    }
}

