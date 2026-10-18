using System.Reflection;
using System.Runtime.Loader;
using System.Security.Cryptography;

if (args.Length != 2) throw new ArgumentException("<official-runtime-directory> <sealed-genuine-caller.dll>");
var directory = Path.GetFullPath(args[0]);
AssemblyLoadContext.Default.Resolving += (_, name) =>
{
    var path = Path.Combine(directory, name.Name + ".dll");
    return File.Exists(path) ? AssemblyLoadContext.Default.LoadFromAssemblyPath(path) : null;
};
var official = AssemblyLoadContext.Default.LoadFromAssemblyPath(Path.Combine(directory, "WindowsBase.dll"));
if (Path.GetFullPath(official.Location) != Path.Combine(directory, "WindowsBase.dll")) throw new InvalidDataException("Official runtime path fallback");
if (official.GetType("System.ComponentModel.ICollectionViewLiveShaping", true)!.Assembly != official) throw new InvalidDataException("Official interface is forwarded");
var caller = AssemblyLoadContext.Default.LoadFromAssemblyPath(Path.GetFullPath(args[1]));
Console.Error.WriteLine(System.Text.Json.JsonSerializer.Serialize(new { windowsBase = official.Location, identity = official.FullName, mvid = official.ManifestModule.ModuleVersionId, sha256 = Convert.ToHexStringLower(SHA256.HashData(File.ReadAllBytes(official.Location))), caller = caller.Location, callerSha256 = Convert.ToHexStringLower(SHA256.HashData(File.ReadAllBytes(caller.Location))) }));
Console.WriteLine((string)caller.GetType("LiveShapingReferenceCallerV1855", true)!.GetMethod("Run")!.Invoke(null, null)!);
