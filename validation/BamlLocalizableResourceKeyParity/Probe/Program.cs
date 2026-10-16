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
    var product = context.Assemblies.Single(a => a.GetName().Name == "PresentationFramework");
    if (product.Location != path) throw new InvalidOperationException("Unexpected actor path.");
    observations.Add(JsonSerializer.SerializeToNode(new { path, sha256 = Hash(path), mvid = product.ManifestModule.ModuleVersionId, caller, callerSha256 = Hash(caller), callerMvid = loadedCaller.ManifestModule.ModuleVersionId, rows = JsonNode.Parse(json) })!);
}
File.WriteAllText(args[1], JsonSerializer.Serialize(new { method = "All raw string hashes and behavioral rows retained. Genuine and candidate run in separate AssemblyLoadContexts inside one process, sharing the process string-hash seed; no normalization or dropped hash columns.", observations }, new JsonSerializerOptions { WriteIndented = true }));
if (observations.Count == 2 && !JsonNode.DeepEquals(observations[0]["rows"], observations[1]["rows"])) throw new InvalidOperationException("Genuine/candidate observations differ.");
Console.WriteLine($"PASS {observations.Count} actor(s), {observations[0]["rows"]!.AsArray().Count} complete rows.");
static string Hash(string path) => Convert.ToHexStringLower(SHA256.HashData(File.ReadAllBytes(path)));
sealed class Isolated(string actor) : AssemblyLoadContext(true)
{
    protected override Assembly? Load(AssemblyName name) => name.Name == "PresentationFramework" ? LoadFromAssemblyPath(actor) : null;
}
