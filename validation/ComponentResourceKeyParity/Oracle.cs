using System.Reflection;
using System.Runtime.Loader;

if (args.Length != 2) throw new ArgumentException("Expected the official runtime directory and canonical caller DLL.");
var runtime = Path.GetFullPath(args[0]);
var callerPath = Path.GetFullPath(args[1]);
using var context = new IsolatedContext(runtime);
var caller = context.LoadFromAssemblyPath(callerPath);
using var scope = context.EnterContextualReflection();
var result = caller.GetType("Calls")!.GetMethod("Observe")!.Invoke(null, null)!;
Console.WriteLine($"runtime={context.Assemblies.Single(a => a.GetName().Name == "PresentationFramework").Location}");
Console.WriteLine($"caller={caller.Location}");
Console.WriteLine(System.Text.Json.JsonSerializer.Serialize(result, new System.Text.Json.JsonSerializerOptions { WriteIndented = true }));

sealed class IsolatedContext(string directory) : AssemblyLoadContext(isCollectible: true), IDisposable
{
    protected override Assembly? Load(AssemblyName name)
    {
        var path = Path.Combine(directory, name.Name + ".dll");
        return File.Exists(path) ? LoadFromAssemblyPath(path) : null;
    }
    public void Dispose() => Unload();
}
