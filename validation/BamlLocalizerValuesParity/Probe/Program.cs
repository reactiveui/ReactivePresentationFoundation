using System.Reflection;
using System.Runtime.Loader;
using System.Security.Cryptography;
using System.Text.Json;
using System.Text.Json.Nodes;
var caller = Path.GetFullPath(args[0]);
var observations = new List<JsonNode>();
foreach (var input in args.Skip(2))
{
    var path = Path.GetFullPath(input);
    var context = new Isolated(path);
    var loadedCaller = context.LoadFromAssemblyPath(caller);
    var json = (string)loadedCaller.GetType("Caller")!.GetMethod("Observe")!.Invoke(null, null)!;
    var actors = context.Assemblies.Select(a => new { path = a.Location, mvid = a.ManifestModule.ModuleVersionId }).ToArray();
    observations.Add(JsonSerializer.SerializeToNode(new { path, sha256 = Hash(path), caller, callerSha256 = Hash(caller), callerMvid = loadedCaller.ManifestModule.ModuleVersionId, actors, rows = JsonNode.Parse(json) })!);
}
File.WriteAllText(args[1], JsonSerializer.Serialize(new { method = "Genuine public managed runtime first; failures retained including inner exceptions. Same-process ALC comparison when candidate supplied.", observations }, new JsonSerializerOptions { WriteIndented = true }));
if (observations.Count == 2)
{
    var genuine = observations[0]["rows"]!.AsArray();
    var candidate = observations[1]["rows"]!.AsArray();
    if (genuine.Count != 600 || candidate.Count != genuine.Count) throw new InvalidOperationException("Row count differs.");
    for (var i = 0; i < genuine.Count; i++)
    {
        if (genuine[i]!["key"]!.ToString() != candidate[i]!["key"]!.ToString()) throw new InvalidOperationException("Row identity differs.");
        if (genuine[i]!["failure"] is null && !JsonNode.DeepEquals(genuine[i], candidate[i])) throw new InvalidOperationException("Unblocked genuine behavior differs: " + genuine[i]!["key"]);
    }
}
Console.WriteLine($"Recorded {observations.Count} actor(s), {observations[0]["rows"]!.AsArray().Count} rows.");
static string Hash(string path) => Convert.ToHexStringLower(SHA256.HashData(File.ReadAllBytes(path)));
sealed class Isolated(string actor) : AssemblyLoadContext(true)
{
    protected override Assembly? Load(AssemblyName name)
    {
        var path = Path.Combine(Path.GetDirectoryName(actor)!, name.Name + ".dll");
        return File.Exists(path) ? LoadFromAssemblyPath(path) : null;
    }
}
