using System.Reflection;
using System.Runtime.Loader;
using System.Text.Json;

if (args.Length < 3) throw new ArgumentException("Use <runtime-directory> <genuine-fixture.dll> <method> [measurement].");
var context = new RuntimeContext(Path.GetFullPath(args[0]));
try
{
    var assembly = context.LoadFromAssemblyPath(Path.GetFullPath(args[1]));
    var method = assembly.GetType("RegistryCalls", true)!.GetMethod(args[2])
        ?? assembly.GetType("RegistrySnapshotCalls", true)!.GetMethod(args[2])!;
    var result = method.Invoke(null, args.Length == 4 ? [args[3]] : null);
    Console.WriteLine(JsonSerializer.Serialize(new { method = args[2], result }));
    return result is int marker && marker != 31 ? 1 : 0;
}
catch (Exception failure)
{
    var exception = failure is TargetInvocationException wrapped ? wrapped.InnerException! : failure;
    Console.WriteLine(JsonSerializer.Serialize(new { method = args[2], exception = exception.GetType().FullName, exception.Message }));
    return 2;
}

internal sealed class RuntimeContext(string directory) : AssemblyLoadContext("registry-observation", isCollectible: true)
{
    protected override Assembly? Load(AssemblyName assemblyName)
    {
        var path = Path.Combine(directory, assemblyName.Name + ".dll");
        return File.Exists(path) ? LoadFromAssemblyPath(path) : null;
    }
}
