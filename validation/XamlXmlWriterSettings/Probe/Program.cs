using System.Reflection;
using System.Runtime.Loader;
using System.Security.Cryptography;
using System.Text.Json;

var actorPath = Path.GetFullPath(args[0]);
var callerPath = Path.GetFullPath(args[1]);
var actor = AssemblyLoadContext.Default.LoadFromAssemblyPath(actorPath);
var caller = AssemblyLoadContext.Default.LoadFromAssemblyPath(callerPath);
var rows = (string)caller.GetType("Calls", true)!.GetMethod("Observe")!.Invoke(null, null)!;
File.WriteAllText(args[2], JsonSerializer.Serialize(new
{
    assembly = actor.FullName,
    identity = new { path = actor.Location, mvid = actor.ManifestModule.ModuleVersionId },
    sha256 = Convert.ToHexStringLower(SHA256.HashData(File.ReadAllBytes(actorPath))),
    callerSha256 = Convert.ToHexStringLower(SHA256.HashData(File.ReadAllBytes(callerPath))),
    rows = JsonSerializer.Deserialize<JsonElement>(rows),
}, new JsonSerializerOptions { WriteIndented = true }));
