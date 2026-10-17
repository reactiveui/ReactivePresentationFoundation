using System.Reflection;
using System.Runtime.Loader;
using System.Security.Cryptography;
using System.Text.Json;

if (args.Length != 2) throw new ArgumentException("Usage: <exact-CandidateDir> <official-reference-compiled-caller.dll>");
var directory = Path.GetFullPath(args[0]);
string[] actors = ["System.Xaml", "WindowsBase", "RPF.WindowsBase", "RPF.Core", "PresentationCore", "PresentationFramework"];
foreach (var actor in actors)
    if (!File.Exists(Path.Combine(directory, actor + ".dll"))) throw new FileNotFoundException("Six physical actual candidate assemblies required: " + actor);
var context = new CandidateContext(directory, actors);
foreach (var actor in actors)
{
    var assembly = context.LoadFromAssemblyPath(Path.Combine(directory, actor + ".dll"));
    if (Path.GetFullPath(assembly.Location) != Path.Combine(directory, actor + ".dll") || assembly.GetName().Name != actor)
        throw new InvalidOperationException("Exact candidate path/identity mismatch: " + actor);
}
var caller = context.LoadFromAssemblyPath(Path.GetFullPath(args[1]));
var reference = caller.GetReferencedAssemblies().Single(a => a.Name == "System.Xaml");
if (reference.Version != new Version(10, 0, 0, 0) || Convert.ToHexStringLower(reference.GetPublicKeyToken()!) != "b77a5c561934e089")
    throw new InvalidOperationException("Caller must reference genuine System.Xaml 10 identity.");
using var scope = context.EnterContextualReflection();
caller.GetType("ReceiverCalls", true)!.GetMethod("Run")!.Invoke(null, null);
Console.WriteLine(JsonSerializer.Serialize(new { passed = true, bindings = context.Assemblies.Select(a => new { a.FullName, path = a.Location, sha256 = Convert.ToHexStringLower(SHA256.HashData(File.ReadAllBytes(a.Location))), mvid = a.ManifestModule.ModuleVersionId }) }));
sealed class CandidateContext(string directory, string[] actors) : AssemblyLoadContext("XamlTypeConverterReceiverActualCandidate", true)
{
    protected override Assembly? Load(AssemblyName name)
    {
        var path = Path.Combine(directory, name.Name + ".dll");
        if (File.Exists(path)) return LoadFromAssemblyPath(path);
        if (actors.Contains(name.Name) || name.Name == "RPF.System.Xaml") throw new FileNotFoundException("Candidate closure fallback forbidden", path);
        return null;
    }
}
