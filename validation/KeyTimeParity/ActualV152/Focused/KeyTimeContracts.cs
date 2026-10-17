using System.Reflection;
using System.Text.Json;

[NotInParallel]
public sealed class KeyTimeContracts
{
    [Test]
    public void CompletePreservedSourceGuidedVerificationAgainstActualProduct()
    {
        string manifest = Environment.GetEnvironmentVariable("KEYTIME_V152_MANIFEST") ?? throw new InvalidOperationException("Independent launcher required.");
        string output = Environment.GetEnvironmentVariable("KEYTIME_V152_OUTPUT") ?? throw new InvalidOperationException("External output required.");
        string manifestHash = Guard.Hash(manifest);
        using var document = JsonDocument.Parse(File.ReadAllText(manifest));
        var root = document.RootElement;
        void Audit()
        {
            Guard.Require(Guard.Hash(manifest) == manifestHash, "Immutable prelaunch manifest changed.");
            foreach (var p in root.GetProperty("sourceFiles").EnumerateObject()) Guard.Require(Guard.Hash(p.Name) == p.Value.GetString(), "Full test/product/harness source changed during collection: " + p.Name);
            foreach (var binding in root.GetProperty("bindings").EnumerateArray())
            {
                string source = binding.GetProperty("source").GetString()!;
                Guard.Require(Guard.Hash(source) == binding.GetProperty("sha256").GetString(), "Immutable actor source changed: " + source);
                if (binding.GetProperty("mvid").ValueKind != JsonValueKind.String) continue;
                string runtime = binding.GetProperty("runtime").GetString()!;
                var loaded = AppDomain.CurrentDomain.GetAssemblies().Where(a => !a.IsDynamic && Path.GetFileName(a.Location) == Path.GetFileName(runtime)).ToArray();
                if (loaded.Length > 0) Guard.Require(loaded.Length == 1 && Path.GetFullPath(loaded[0].Location) == runtime && loaded[0].ManifestModule.ModuleVersionId.ToString() == binding.GetProperty("mvid").GetString(), "Loaded actor runtime path/MVID mismatch: " + runtime);
            }
        }
        foreach (string name in new[] { "WindowsBase", "RPF.WindowsBase", "RPF.Core", "System.Xaml", "PresentationCore" }) _ = System.Reflection.Assembly.LoadFrom(Path.Combine(AppContext.BaseDirectory, name + ".dll"));
        Audit();
        int? result = null;
        try
        {
            // Reflection reaches only the unchanged validation program, never product internals.
            var entry = typeof(Program).GetMethod("Main", BindingFlags.Static | BindingFlags.NonPublic) ?? throw new InvalidOperationException("Preserved validation entry missing.");
            result = (int)entry.Invoke(null, null)!;
            Guard.Require(result == 0, "The preserved complete source-guided verification failed. See captured TUnit output.");
        }
        finally
        {
            try { Audit(); }
            finally
            {
                Guard.Save(output, new
                {
                    scope = "SOURCE-GUIDED assertions and BCL counterchecks only; all 254 canonical native runtime cases remain blocked; no genuine parity claim.",
                    result,
                    manifestSha256 = manifestHash,
                    loaded = AppDomain.CurrentDomain.GetAssemblies().Where(a => !a.IsDynamic).Select(a => new { path = a.Location, mvid = a.ManifestModule.ModuleVersionId }),
                    audit = "In-flight immutable actor/source SHA and loaded runtime path/MVID only. Collector runner bytes are checked independently before instrumentation and after restoration."
                });
            }
        }
    }
}
