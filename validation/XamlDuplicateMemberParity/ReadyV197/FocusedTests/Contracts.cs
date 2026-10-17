using System.Reflection;
using System.Runtime.ExceptionServices;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Xaml;

namespace XamlDuplicateMemberParityV197;

[NotInParallel]
public sealed class Contracts
{
    [Test]
    public Task FrozenCanonicalCallerMatchesAll45GenuineCases()
    {
        string manifestPath = Environment.GetEnvironmentVariable("XAML_DUPLICATE_MANIFEST") ?? throw new InvalidOperationException("Launch through Gate launch.");
        string manifestHash = Environment.GetEnvironmentVariable("XAML_DUPLICATE_MANIFEST_SHA256") ?? throw new InvalidOperationException("Independent manifest SHA required.");
        using var manifest = JsonDocument.Parse(File.ReadAllText(manifestPath));
        var root = manifest.RootElement;
        string actor = root.GetProperty("actor").GetString()!, fixtures = root.GetProperty("fixtures").GetString()!, harness = root.GetProperty("harness").GetString()!, product = root.GetProperty("product").GetString()!, focused = root.GetProperty("focused").GetString()!;
        var sourcePins = root.GetProperty("sourceFiles").EnumerateObject().ToDictionary(p => p.Name, p => p.Value.GetString()!);
        var immutablePins = root.GetProperty("immutableFiles").EnumerateObject().ToDictionary(p => p.Name, p => p.Value.GetString()!);
        var bindings = root.GetProperty("bindings").Deserialize<Binding[]>()!;
        void Audit()
        {
            Guard.Require(Guard.Hash(manifestPath) == manifestHash, "Immutable prelaunch manifest changed.");
            Guard.Frozen(fixtures);
            Guard.Require(Guard.Same(sourcePins, Guard.Sources(harness, product)), "Immutable product/harness/original source inventory changed.");
            // These are independent immutable source trees. Instrumented runner bytes are never hashed during collection.
            Guard.Require(Guard.Same(immutablePins, Guard.Inventory([actor, fixtures, focused])), "Immutable actor/fixture/focused build inventory changed.");
            var assemblies = AppDomain.CurrentDomain.GetAssemblies().Where(a => !a.IsDynamic).ToArray();
            foreach (var binding in bindings.Where(b => b.mvid is not null))
            {
                bool required = Guard.Under(binding.source, actor) || Guard.Under(binding.source, fixtures) || Path.GetFileName(binding.source) == "XamlDuplicateMemberParity.FocusedV197.dll";
                var loaded = assemblies.Where(a => Path.GetFullPath(a.Location) == binding.runtime).ToArray();
                if (required)
                {
                    loaded = assemblies.Where(a => Path.GetFileName(a.Location) == Path.GetFileName(binding.runtime)).ToArray();
                    Guard.Require(loaded.Length == 1, "Required actual actor/frozen caller/focused assembly must load exactly once: " + binding.runtime);
                }
                foreach (var assembly in loaded) Guard.Require(Path.GetFullPath(assembly.Location) == binding.runtime && assembly.ManifestModule.ModuleVersionId.ToString() == binding.mvid, "Loaded runner path/MVID mismatch: " + binding.runtime);
            }
        }
        bool passed = false;
        try
        {
            foreach (string source in Directory.GetFiles(actor, "*.dll", SearchOption.AllDirectories).Where(p => Guard.ManagedMvid(p) is not null)) _ = System.Reflection.Assembly.Load(new AssemblyName(AssemblyName.GetAssemblyName(source).FullName));
            var caller = System.Reflection.Assembly.Load(Guard.Caller + ", Version=1.0.0.0, Culture=neutral, PublicKeyToken=null");
            Audit();
            Guard.Require(typeof(XamlDuplicateMemberException).Assembly.GetName().FullName == "System.Xaml, Version=10.0.0.0, Culture=neutral, PublicKeyToken=b77a5c561934e089", "Canonical System.Xaml identity required.");
            string output = Environment.GetEnvironmentVariable("XAML_DUPLICATE_OUTPUT")!;
            Guard.Require(!File.Exists(output), "Fresh complete observation output required.");
            // Collect is unchanged authored fixture code containing all 45 typed public XAML calls.
            // Its nonpublic visibility is a fixture implementation detail; no private product APIs are called.
            try { caller.GetType("XamlDuplicateMemberParityV196.Program", true)!.GetMethod("Collect", BindingFlags.NonPublic | BindingFlags.Static)!.Invoke(null, [output]); }
            catch (TargetInvocationException error) when (error.InnerException is not null) { ExceptionDispatchInfo.Capture(error.InnerException).Throw(); }
            var expected = JsonNode.Parse(File.ReadAllText(Path.Combine(Path.GetDirectoryName(harness)!, "records/genuine.json")))!;
            var actual = JsonNode.Parse(File.ReadAllText(output))!;
            var expectedIds = expected["Rows"]!.AsArray().Select(r => r!["Id"]!.GetValue<string>()).ToArray();
            var actualIds = actual["Rows"]!.AsArray().Select(r => r!["Id"]!.GetValue<string>()).ToArray();
            Guard.Require(expectedIds.Length == 45 && actualIds.Length == 45 && expectedIds.Distinct(StringComparer.Ordinal).Count() == 45 && actualIds.Distinct(StringComparer.Ordinal).Count() == 45 && expectedIds.Order(StringComparer.Ordinal).SequenceEqual(actualIds.Order(StringComparer.Ordinal)), "Exactly 45 unique unchanged case IDs required.");
            foreach (string key in new[] { "Schema", "Culture", "NativeBlocks", "Rows" }) Guard.Require(JsonNode.DeepEquals(expected[key], actual[key]), "Complete genuine observation differs: " + key);
            Audit();
            passed = true;
        }
        finally
        {
            bool auditPass = false;
            try { Audit(); auditPass = true; }
            finally
            {
                Guard.Save(Environment.GetEnvironmentVariable("XAML_DUPLICATE_LOADED")!, new
                {
                    BindingPass = auditPass && passed,
                    ManifestSha256 = manifestHash,
                    CasesExpected = 45,
                    CasesPassed = passed ? 45 : 0,
                    Assemblies = AppDomain.CurrentDomain.GetAssemblies().Where(a => !a.IsDynamic).Select(a => new { Runtime = a.Location, Mvid = a.ManifestModule.ModuleVersionId }),
                    Audit = "During collection: immutable actor/fixture/build/source SHA and loaded runner path/MVID only; independent launcher proves full pre/post bytes and recursive inventories."
                });
            }
        }
        return Task.CompletedTask;
    }
}
