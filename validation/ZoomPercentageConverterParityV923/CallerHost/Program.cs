using System.Reflection;
using System.Runtime.Loader;
using System.Security.Cryptography;
using System.Text.Json;

if (args.Length != 2) throw new ArgumentException("Usage: actor.dll genuine-reference-caller.dll");
var actorPath = Path.GetFullPath(args[0]);
var callerPath = Path.GetFullPath(args[1]);
var context = new ActorContext(Path.GetDirectoryName(actorPath)!);
var actor = context.LoadFromAssemblyPath(actorPath);
var caller = context.LoadFromAssemblyPath(callerPath);
using var scope = context.EnterContextualReflection();
var result = caller.GetType("ZoomPercentageConverterReferenceCalls", true)!.GetMethod("Run")!.Invoke(null, null);
if (!Equals(result, "reference-converter-and-unset-identity-preserved")) throw new InvalidOperationException("Unexpected dispatch result.");
Console.WriteLine(JsonSerializer.Serialize(new { passed = true, result, actor = Identity(actor), caller = Identity(caller), bindings = context.Assemblies.Select(Identity) }));
static object Identity(Assembly assembly) => new { assembly.FullName, path = assembly.Location, sha256 = Convert.ToHexString(SHA256.HashData(File.ReadAllBytes(assembly.Location))), mvid = assembly.ManifestModule.ModuleVersionId };
sealed class ActorContext(string directory) : AssemblyLoadContext("ZoomPercentageConverterActor", true)
{
    protected override Assembly? Load(AssemblyName name)
    {
        var path = Path.Combine(directory, name.Name + ".dll");
        if (File.Exists(path)) return LoadFromAssemblyPath(path);
        if (name.Name is "PresentationFramework" or "PresentationCore" or "WindowsBase" or "System.Xaml")
            throw new FileNotFoundException("Actor dependency missing; framework fallback forbidden.", path);
        return null;
    }
}
