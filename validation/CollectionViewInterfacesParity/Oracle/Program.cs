using System.Reflection;
using System.Runtime.Loader;
using System.Security.Cryptography;
using System.Text.Json;
var root = Path.GetFullPath(args[0]);
var loader = new AssemblyLoadContext("genuine", true);
loader.Resolving += (_, name) => File.Exists(Path.Combine(root, name.Name + ".dll")) ? loader.LoadFromAssemblyPath(Path.Combine(root, name.Name + ".dll")) : null;
var caller = loader.LoadFromAssemblyPath(Path.GetFullPath(args[1]));
try
{
    Console.WriteLine(caller.GetType("Calls", true)!.GetMethod("Run")!.Invoke(null, null));
    if(args.Length>2)
        File.WriteAllText(args[2],JsonSerializer.Serialize(loader.Assemblies.Select(assembly=>new { assembly.FullName, assembly.Location, mvid=assembly.ManifestModule.ModuleVersionId, sha256=Convert.ToHexStringLower(SHA256.HashData(File.ReadAllBytes(assembly.Location))) }),new JsonSerializerOptions { WriteIndented=true }));
}
catch (Exception error) { Console.WriteLine(error); Environment.ExitCode = 1; }
