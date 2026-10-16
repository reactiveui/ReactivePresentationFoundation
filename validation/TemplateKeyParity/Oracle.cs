using System.Reflection;
using System.Runtime.Loader;

if (args.Length != 2) throw new ArgumentException("Expected the official runtime directory and canonical caller DLL.");
var runtime = Path.GetFullPath(args[0]);
var callerPath = Path.GetFullPath(args[1]);
using var context = new IsolatedContext(runtime);
var caller = context.LoadFromAssemblyPath(callerPath);
using var scope = context.EnterContextualReflection();
var official = context.LoadFromAssemblyName(new AssemblyName("PresentationFramework"));
Console.WriteLine($"officialMvid={official.ManifestModule.ModuleVersionId}");
Console.WriteLine($"officialSha256={Convert.ToHexStringLower(System.Security.Cryptography.SHA256.HashData(File.ReadAllBytes(official.Location)))}");
Console.WriteLine($"officialFileVersion={System.Diagnostics.FileVersionInfo.GetVersionInfo(official.Location).FileVersion}");
Console.WriteLine($"callerMvid={caller.ManifestModule.ModuleVersionId}");
Console.WriteLine($"callerSha256={Convert.ToHexStringLower(System.Security.Cryptography.SHA256.HashData(File.ReadAllBytes(caller.Location)))}");
var result = caller.GetType("Calls")!.GetMethod("Observe")!.Invoke(null, null)!;
Console.WriteLine($"runtime={context.Assemblies.Single(a => a.GetName().Name == "PresentationFramework").Location}");
Console.WriteLine($"caller={caller.Location}");
Console.WriteLine(System.Text.Json.JsonSerializer.Serialize(result));

sealed class IsolatedContext(string directory) : AssemblyLoadContext(isCollectible: true), IDisposable
{
    protected override Assembly? Load(AssemblyName name)
    {
        var path = Path.Combine(directory, name.Name + ".dll");
        return File.Exists(path) ? LoadFromAssemblyPath(path) : null;
    }
    public void Dispose() => Unload();
}
