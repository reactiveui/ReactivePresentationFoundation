using System.Reflection;
using System.Runtime.Loader;
using System.Security.Cryptography;
using System.Text.Json;

using var context = new IsolatedContext(Path.GetFullPath(args[0]));
var caller = context.LoadFromAssemblyPath(Path.GetFullPath(args[1]));
using var reflectionScope = context.EnterContextualReflection();
var rows = caller.GetType("Calls")!.GetMethod("Observe")!.Invoke(null, null);
var assembly = context.Assemblies.Single(a => a.GetName().Name == (context.Assemblies.Any(a => a.GetName().Name == "RPF.WindowsBase") ? "RPF.WindowsBase" : "WindowsBase"));
File.WriteAllText(args[2], JsonSerializer.Serialize(new { path = assembly.Location, sha256 = Convert.ToHexStringLower(SHA256.HashData(File.ReadAllBytes(assembly.Location))), mvid = assembly.ManifestModule.ModuleVersionId, callerPath = caller.Location, callerSha256 = Convert.ToHexStringLower(SHA256.HashData(File.ReadAllBytes(caller.Location))), rows }, new JsonSerializerOptions { WriteIndented = true }));

sealed class IsolatedContext(string directory) : AssemblyLoadContext(isCollectible: true), IDisposable
{
    protected override Assembly? Load(AssemblyName name)
    {
        var file = Path.Combine(directory, name.Name + ".dll");
        return File.Exists(file) ? LoadFromAssemblyPath(file) : null;
    }
    public void Dispose() => Unload();
}
