using System.Reflection;
using System.Runtime.Loader;
using System.Security.Cryptography;
using System.Text.Json;

if (args.Length != 2) throw new ArgumentException("Use <actual-producer-directory> <genuine-reference-caller.dll>.");
var directory = Path.GetFullPath(args[0]);
var actorPath = Path.Combine(directory, "System.Windows.Controls.Ribbon.dll");
var context = new ActorContext(directory);
var actor = context.LoadFromAssemblyPath(actorPath);
var caller = context.LoadFromAssemblyPath(Path.GetFullPath(args[1]));
using var scope = context.EnterContextualReflection();
var result = caller.GetType("Scenarios", true)!.GetMethod("Run")!.Invoke(null, null);
if (!Equals(result, "ribbon-string-collection-contract-ok")) throw new InvalidOperationException("Reference caller failed.");
Console.WriteLine(JsonSerializer.Serialize(new { passed = true, result, actor = Identity(actor), caller = Identity(caller), bindings = context.Assemblies.Select(Identity) }));
static object Identity(Assembly assembly) => new { assembly.FullName, path = assembly.Location, sha256 = Convert.ToHexString(SHA256.HashData(File.ReadAllBytes(assembly.Location))), mvid = assembly.ManifestModule.ModuleVersionId };
sealed class ActorContext(string directory) : AssemblyLoadContext("RibbonStringCollectionActor", true)
{
    protected override Assembly? Load(AssemblyName name)
    {
        var path = Path.Combine(directory, name.Name + ".dll");
        if (File.Exists(path)) return LoadFromAssemblyPath(path);
        if (name.Name is "System.Windows.Controls.Ribbon" or "PresentationFramework" or "PresentationCore" or "WindowsBase" or "System.Xaml")
            throw new FileNotFoundException("Actual producer dependency missing.", path);
        return null;
    }
}
