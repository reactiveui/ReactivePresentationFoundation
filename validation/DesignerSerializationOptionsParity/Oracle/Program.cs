using System.Reflection;
using System.Runtime.Loader;
var root = Path.GetFullPath(args[0]);
var loader = new AssemblyLoadContext("genuine", true);
loader.Resolving += (_, name) => File.Exists(Path.Combine(root, name.Name + ".dll")) ? loader.LoadFromAssemblyPath(Path.Combine(root, name.Name + ".dll")) : null;
var caller = loader.LoadFromAssemblyPath(Path.GetFullPath(args[1]));
var before = System.Security.Cryptography.SHA256.HashData(File.ReadAllBytes(caller.Location));
try
{
    Console.WriteLine(caller.GetType("Calls", true)!.GetMethod("Run")!.Invoke(null, null));
    var after = System.Security.Cryptography.SHA256.HashData(File.ReadAllBytes(caller.Location));
    if (!before.SequenceEqual(after)) throw new InvalidOperationException("Canonical caller changed during oracle run.");
    if (args.Length > 2)
        File.WriteAllText(args[2], System.Text.Json.JsonSerializer.Serialize(loader.Assemblies.Select(assembly => new { assembly.FullName, assembly.Location, mvid = assembly.ManifestModule.ModuleVersionId, sha256 = Convert.ToHexStringLower(System.Security.Cryptography.SHA256.HashData(File.ReadAllBytes(assembly.Location))) }), new System.Text.Json.JsonSerializerOptions { WriteIndented = true }));
}
catch (Exception error) { Console.WriteLine(error); Environment.ExitCode = 1; }
