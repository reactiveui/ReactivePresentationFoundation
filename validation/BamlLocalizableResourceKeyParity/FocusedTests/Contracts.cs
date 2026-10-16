using System.Reflection;
using System.Runtime.Loader;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Windows.Markup.Localizer;

public sealed class Contracts
{
    [Test]
    public void CanonicalCallerMatchesGenuineRawHashesAndBehavior()
    {
        var manifestPath = Environment.GetEnvironmentVariable("BAML_KEY_MANIFEST") ?? throw new InvalidOperationException("Prebound manifest required.");
        var manifest = JsonNode.Parse(File.ReadAllText(manifestPath))!;
        var actor = typeof(BamlLocalizableResourceKey).Assembly;
        var caller = typeof(Caller).Assembly;
        Require(actor.Location == manifest["runnerActor"]!["path"]!.GetValue<string>() && actor.ManifestModule.ModuleVersionId == manifest["runnerActor"]!["mvid"]!.GetValue<Guid>(), "Loaded candidate differs from prebound path/MVID.");
        Require(caller.Location == manifest["runnerCaller"]!["path"]!.GetValue<string>() && caller.ManifestModule.ModuleVersionId == manifest["runnerCaller"]!["mvid"]!.GetValue<Guid>(), "Loaded canonical caller differs from prebound path/MVID.");
        var context = new OracleContext(manifest["oracle"]!["path"]!.GetValue<string>());
        var oracleCaller = context.LoadFromAssemblyPath(manifest["caller"]!["path"]!.GetValue<string>());
        Require(oracleCaller.Location == manifest["caller"]!["path"]!.GetValue<string>() && oracleCaller.ManifestModule.ModuleVersionId == manifest["caller"]!["mvid"]!.GetValue<Guid>(), "Genuine caller path/MVID differs from prebound caller.");
        var oracleRows = JsonNode.Parse((string)oracleCaller.GetType("Caller")!.GetMethod("Observe")!.Invoke(null, null)!)!;
        var oracle = context.Assemblies.Single(a => a.GetName().Name == "PresentationFramework");
        Require(oracle.Location == manifest["oracle"]!["path"]!.GetValue<string>() && oracle.ManifestModule.ModuleVersionId == manifest["oracle"]!["mvid"]!.GetValue<Guid>(), "Genuine runtime differs from prebound path/MVID.");
        var productRows = JsonNode.Parse(Caller.Observe())!;
        File.WriteAllText(Path.Combine(AppContext.BaseDirectory, "runtime-evidence.json"), JsonSerializer.Serialize(new { manifestPath, actorPath = actor.Location, actorMvid = actor.ManifestModule.ModuleVersionId, callerPath = caller.Location, callerMvid = caller.ManifestModule.ModuleVersionId, oraclePath = oracle.Location, oracleMvid = oracle.ManifestModule.ModuleVersionId, method = "Same process; separate AssemblyLoadContexts; all raw hashes retained without normalization.", genuineRows = oracleRows, candidateRows = productRows }, new JsonSerializerOptions { WriteIndented = true }));
        Require(JsonNode.DeepEquals(oracleRows, productRows), "Canonical public caller differs from genuine managed oracle.");
    }

    private static void Require(bool condition, string message) { if (!condition) throw new InvalidOperationException(message); }
    private sealed class OracleContext(string path) : AssemblyLoadContext(true)
    {
        protected override Assembly? Load(AssemblyName name) => name.Name == "PresentationFramework" ? LoadFromAssemblyPath(path) : null;
    }
}
