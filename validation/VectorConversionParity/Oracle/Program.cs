using System.Reflection;
using System.Runtime.Loader;
using System.Text.Json;
var context = new ProbeContext(Path.GetFullPath(args[0]));
var caller = context.LoadFromAssemblyPath(Path.GetFullPath(args[1]));
using var contextualReflection = context.EnterContextualReflection();
var rows = (string[])caller.GetType("Calls")!.GetMethod("Run")!.Invoke(null, null)!;
Console.WriteLine(JsonSerializer.Serialize(rows, new JsonSerializerOptions { WriteIndented = true }));
sealed class ProbeContext(string root) : AssemblyLoadContext(true)
{
    protected override Assembly? Load(AssemblyName name)
    {
        var path = Path.Combine(root, name.Name + ".dll");
        return File.Exists(path) ? LoadFromAssemblyPath(path) : null;
    }
}
