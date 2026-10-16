using System.Reflection;
using System.Runtime.Loader;
using System.Security.Cryptography;
using System.Text.Json;
var root = Path.GetFullPath(args[0]);
var originalPaths = new[] { Path.Combine(root, "WindowsBase.dll"), Path.GetFullPath(args[1]), Path.ChangeExtension(Path.GetFullPath(args[1]), ".pdb") };
var originalHashes = originalPaths.ToDictionary(path => path, Hash);
var loader = new AssemblyLoadContext("genuine", true);
loader.Resolving += (_, name) => File.Exists(Path.Combine(root, name.Name + ".dll")) ? loader.LoadFromAssemblyPath(Path.Combine(root, name.Name + ".dll")) : null;
var caller = loader.LoadFromAssemblyPath(Path.GetFullPath(args[1]));
try
{
    Console.WriteLine(caller.GetType("Calls", true)!.GetMethod("Run")!.Invoke(null, null));
    if (originalHashes.Any(pair => Hash(pair.Key) != pair.Value)) throw new InvalidOperationException("Genuine oracle input changed.");
    if (args.Length > 2) File.WriteAllText(args[2], JsonSerializer.Serialize(new { scope = "Public typed caller against genuine WindowsDesktop 10.0.12 WindowsBase on Linux, ReadyToRun disabled; no private implementation inspected.", runtime = System.Runtime.InteropServices.RuntimeInformation.FrameworkDescription, readyToRun = Environment.GetEnvironmentVariable("COMPlus_ReadyToRun"), originalsUnchanged = true, originalHashes, loaded = loader.Assemblies.Select(assembly => new { assembly.FullName, assembly.Location, mvid = assembly.ManifestModule.ModuleVersionId, sha256 = Hash(assembly.Location) }).ToArray() }, new JsonSerializerOptions { WriteIndented = true }));
}
catch (Exception error) { Console.Error.WriteLine(error); Environment.ExitCode = 1; }
static string Hash(string path) => Convert.ToHexStringLower(SHA256.HashData(File.ReadAllBytes(path)));
