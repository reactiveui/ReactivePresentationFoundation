using System.Reflection;
using System.Runtime.Loader;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Windows;
using System.Windows.Markup.Localizer;

public sealed class Contracts
{
    [Test]
    public void CanonicalCallerMatchesAllUnblockedGenuineRows()
    {
        var manifestPath = Environment.GetEnvironmentVariable("BAML_VALUES_MANIFEST") ?? throw new InvalidOperationException("Prebound manifest required.");
        var manifest = JsonNode.Parse(File.ReadAllText(manifestPath))!;
        var actor = typeof(BamlLocalizableResource).Assembly;
        var caller = typeof(Caller).Assembly;
        Require(actor.Location == manifest["runnerActor"]!["path"]!.GetValue<string>() && actor.ManifestModule.ModuleVersionId == manifest["runnerActor"]!["mvid"]!.GetValue<Guid>(), "Loaded candidate differs from prebound path/MVID.");
        Require(caller.Location == manifest["runnerCaller"]!["path"]!.GetValue<string>() && caller.ManifestModule.ModuleVersionId == manifest["runnerCaller"]!["mvid"]!.GetValue<Guid>(), "Loaded canonical caller differs from prebound path/MVID.");
        var context = new OracleContext(manifest["oracle"]!["path"]!.GetValue<string>());
        var oracleCaller = context.LoadFromAssemblyPath(manifest["caller"]!["path"]!.GetValue<string>());
        Require(oracleCaller.Location == manifest["caller"]!["path"]!.GetValue<string>() && oracleCaller.ManifestModule.ModuleVersionId == manifest["caller"]!["mvid"]!.GetValue<Guid>(), "Genuine caller path/MVID differs from prebound caller.");
        var oracleRows = JsonNode.Parse((string)oracleCaller.GetType("Caller")!.GetMethod("Observe")!.Invoke(null, null)!)!.AsArray();
        var oracle = context.Assemblies.Single(a => a.GetName().Name == "PresentationFramework");
        Require(oracle.Location == manifest["oracle"]!["path"]!.GetValue<string>() && oracle.ManifestModule.ModuleVersionId == manifest["oracle"]!["mvid"]!.GetValue<Guid>(), "Genuine runtime differs from prebound path/MVID.");
        var productRows = JsonNode.Parse(Caller.Observe())!.AsArray();
        var runtimeAssemblies = AssemblyLoadContext.Default.Assemblies.ToArray();
        foreach (var binding in manifest["runtimeBindings"]!.AsArray())
        {
            var expected = binding!["runner"]!;
            var name = Path.GetFileNameWithoutExtension(expected["path"]!.GetValue<string>());
            var loaded = runtimeAssemblies.SingleOrDefault(a => a.GetName().Name == name);
            if (loaded is not null) Require(loaded.Location == expected["path"]!.GetValue<string>() && loaded.ManifestModule.ModuleVersionId == expected["mvid"]!.GetValue<Guid>(), "Loaded dependency differs from prebound path/MVID: " + name);
        }
        var blocked = oracleRows.Where(r => r!["failure"] is not null).Select(r => r!["key"]!.GetValue<string>()).ToArray();
        File.WriteAllText(Path.Combine(AppContext.BaseDirectory, "runtime-evidence.json"), JsonSerializer.Serialize(new { manifestPath, actorPath = actor.Location, actorMvid = actor.ManifestModule.ModuleVersionId, callerPath = caller.Location, callerMvid = caller.ManifestModule.ModuleVersionId, oraclePath = oracle.Location, oracleMvid = oracle.ManifestModule.ModuleVersionId, runtimeAssemblies = runtimeAssemblies.Select(a => new { path = a.Location, mvid = a.ManifestModule.ModuleVersionId }), method = "Same process isolated ALCs; raw hashes retained. Native CRT failures retained and explicitly excluded from genuine equivalence, candidate outcomes are source-guided supplemental observations.", blockedGenuineRows = blocked, genuineRows = oracleRows, candidateRows = productRows }, new JsonSerializerOptions { WriteIndented = true }));
        Require(oracleRows.Count == 600 && productRows.Count == oracleRows.Count, "Canonical row count differs.");
        Require(blocked.SequenceEqual(new[] { "element-default", "element-null-null", "element-values", "element-derived", "resolver" }), "Unexpected blocked paths.");
        for (var i = 0; i < oracleRows.Count; i++)
        {
            Require(oracleRows[i]!["key"]!.GetValue<string>() == productRows[i]!["key"]!.GetValue<string>(), "Row identity differs.");
            if (oracleRows[i]!["failure"] is null) Require(JsonNode.DeepEquals(oracleRows[i], productRows[i]), "Genuine row differs: " + oracleRows[i]!["key"]);
            else Require(productRows[i]!["failure"] is null, "Supplemental candidate path failed.");
        }
    }

    [Test]
    public void SourceGuidedSupplementalElementAliasingAndMutableMetadata()
    {
        var e = new ElementLocalizability();
        Require(e.FormattingTag is null && e.Attribute is null, "Source-guided null defaults differ.");
        foreach (var tag in new string?[] { null, "", "b", "😀", "a\0b" })
        {
            var a = new LocalizabilityAttribute((LocalizationCategory)(-4));
            e = new ElementLocalizability(tag!, a);
            Require(e.FormattingTag == tag && ReferenceEquals(e.Attribute, a), "Constructor does not preserve supplied values.");
            a.Readability = Readability.Unreadable;
            a.Modifiability = Modifiability.Modifiable;
            Require(e.Attribute.Readability == Readability.Unreadable && e.Attribute.Modifiability == Modifiability.Modifiable, "Metadata alias was cloned.");
            var replacement = new LocalizabilityAttribute(LocalizationCategory.Label);
            e.Attribute = replacement;
            e.FormattingTag = "replacement";
            Require(ReferenceEquals(e.Attribute, replacement) && e.FormattingTag == "replacement", "Setters do not retain supplied values.");
            e.Attribute = null!;
            e.FormattingTag = null!;
            Require(e.Attribute is null && e.FormattingTag is null, "Setters reject null.");
        }
    }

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
