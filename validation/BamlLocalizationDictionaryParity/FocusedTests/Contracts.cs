using System.Reflection;
using System.Runtime.Loader;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Collections;
using System.Windows.Markup.Localizer;

public sealed class Contracts
{
    [Test]
    public void FrozenCanonicalCallerMatchesGenuineRuntime()
    {
        var manifestPath = Environment.GetEnvironmentVariable("BAML_DICTIONARY_MANIFEST") ?? throw new InvalidOperationException("Prebound manifest required.");
        var manifest = JsonNode.Parse(File.ReadAllText(manifestPath))!;
        var actor = typeof(BamlLocalizationDictionary).Assembly;
        var caller = typeof(Caller).Assembly;
        Bound(actor, manifest["runnerActor"]!);
        Bound(caller, manifest["runnerCaller"]!);
        var context = new OracleContext(manifest["oracle"]!["path"]!.GetValue<string>());
        var oracleCaller = context.LoadFromAssemblyPath(manifest["caller"]!["path"]!.GetValue<string>());
        Bound(oracleCaller, manifest["caller"]!);
        var oracleRows = JsonNode.Parse((string)oracleCaller.GetType("Caller")!.GetMethod("Observe")!.Invoke(null, null)!)!.AsArray();
        var oracle = context.Assemblies.Single(a => a.GetName().Name == "PresentationFramework");
        Bound(oracle, manifest["oracle"]!);
        var productRows = JsonNode.Parse(Caller.Observe())!.AsArray();
        var runtimeAssemblies = AssemblyLoadContext.Default.Assemblies.ToArray();
        foreach (var binding in manifest["runtimeBindings"]!.AsArray())
        {
            var expected = binding!["runner"]!;
            var name = Path.GetFileNameWithoutExtension(expected["path"]!.GetValue<string>());
            var loaded = runtimeAssemblies.SingleOrDefault(a => a.GetName().Name == name);
            if (loaded is not null) Bound(loaded, expected);
        }
        File.WriteAllText(Path.Combine(AppContext.BaseDirectory, "runtime-evidence.json"), JsonSerializer.Serialize(new { manifestPath, actorPath = actor.Location, actorMvid = actor.ManifestModule.ModuleVersionId, callerPath = caller.Location, callerMvid = caller.ManifestModule.ModuleVersionId, oraclePath = oracle.Location, oracleMvid = oracle.ManifestModule.ModuleVersionId, runtimeAssemblies = runtimeAssemblies.Select(a => new { path = a.Location, mvid = a.ManifestModule.ModuleVersionId }), method = "Same process isolated ALCs; raw hashes and all expected exception observations retained; no excluded rows.", genuineRows = oracleRows, candidateRows = productRows }, new JsonSerializerOptions { WriteIndented = true }));
        Require(oracleRows.Count == 443 && productRows.Count == oracleRows.Count, "Canonical row count differs.");
        for (var i = 0; i < oracleRows.Count; i++) Require(JsonNode.DeepEquals(oracleRows[i], productRows[i]), "Genuine row differs: " + oracleRows[i]!["key"]);
    }

    [Test]
    public void ConsumerCanEditAndCopyLocalizationResources()
    {
        var d = new BamlLocalizationDictionary();
        IDictionary untyped = d;
        for (var i = 0; i < 20; i++) untyped.Add(new BamlLocalizableResourceKey(i.ToString(), "Window", "Content"), new BamlLocalizableResource("Text " + i, "Comment", System.Windows.LocalizationCategory.Text, true, true));
        Require(((ICollection)d).Count == 20 && !untyped.IsFixedSize && !untyped.IsReadOnly, "Collection contract differs.");
        var e = d.GetEnumerator();
        Require(e.MoveNext(), "Missing first entry.");
        Require(ReferenceEquals(e.Key, e.Current.Key) && ReferenceEquals(e.Value, e.Current.Value), "Typed enumerator loses identity.");
        var output = new DictionaryEntry[25];
        d.CopyTo(output, 3);
        foreach (var entry in output.Skip(3).Take(20)) ((BamlLocalizableResource)entry.Value!).Content += " translated";
        Require(d.Values.Cast<BamlLocalizableResource>().All(v => v.Content.EndsWith(" translated", StringComparison.Ordinal)), "Copied resource lost identity.");
        untyped.Clear();
        Require(d.Count == 0, "Clear failed.");
    }
    private static void Bound(Assembly assembly, JsonNode pin) => Require(assembly.Location == pin["path"]!.GetValue<string>() && assembly.ManifestModule.ModuleVersionId == pin["mvid"]!.GetValue<Guid>(), "Loaded assembly differs from prebound path/MVID: " + assembly.FullName);
    private static void Require(bool condition, string message) { if (!condition) throw new InvalidOperationException(message); }
    private sealed class OracleContext(string actor) : AssemblyLoadContext(true)
    {
        protected override Assembly? Load(AssemblyName name)
        {
            var path = Path.Combine(Path.GetDirectoryName(actor)!, name.Name + ".dll");
            return File.Exists(path) ? LoadFromAssemblyPath(path) : null;
        }
    }
}
