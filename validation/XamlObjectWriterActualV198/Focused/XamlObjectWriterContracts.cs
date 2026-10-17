using System.Reflection;
using System.Text.Json;
using FrozenProgram = XamlObjectWriterParityV186.Program;

[NotInParallel]
public sealed class XamlObjectWriterContracts
{
    [Test]
    public void All200FrozenPublicCasesAgainstActualDlls() => RunFrozenPublicCases();

    private static void RunFrozenPublicCases()
    {
        string manifest = Environment.GetEnvironmentVariable("XAMLOBJECTWRITER_V198_MANIFEST") ?? throw new InvalidOperationException("Independent launcher required.");
        string output = Environment.GetEnvironmentVariable("XAMLOBJECTWRITER_V198_OUTPUT") ?? throw new InvalidOperationException("External audit required.");
        string candidate = output + ".candidate.json", frozenVerification = output + ".frozen-verification.json";
        string hash = Guard.Hash(manifest);
        using var document = JsonDocument.Parse(File.ReadAllText(manifest));
        var root = document.RootElement;
        string harness = root.GetProperty("harness").GetString()!, fixtures = root.GetProperty("fixtures").GetString()!;
        void Audit()
        {
            Guard.Require(Guard.Hash(manifest) == hash, "Immutable prelaunch manifest changed.");
            Frozen.Verify(harness, fixtures);
            foreach (var source in root.GetProperty("sourceFiles").EnumerateObject())
                Guard.Require(Guard.Hash(source.Name) == source.Value.GetString(), "Immutable source changed: " + source.Name);
            foreach (var binding in root.GetProperty("bindings").EnumerateArray())
            {
                string source = binding.GetProperty("source").GetString()!;
                Guard.Require(Guard.Hash(source) == binding.GetProperty("sha256").GetString(), "Immutable actor/fixture source changed: " + source);
                if (binding.GetProperty("mvid").ValueKind != JsonValueKind.String) continue;
                string runtime = binding.GetProperty("runtime").GetString()!;
                var loaded = AppDomain.CurrentDomain.GetAssemblies().Where(a => !a.IsDynamic && Path.GetFileName(a.Location) == Path.GetFileName(runtime)).ToArray();
                if (loaded.Length != 0) Guard.Require(loaded.Length == 1 && Path.GetFullPath(loaded[0].Location) == runtime && loaded[0].ManifestModule.ModuleVersionId.ToString() == binding.GetProperty("mvid").GetString(), "Loaded runner path/MVID mismatch: " + runtime);
            }
            foreach (var runtime in root.GetProperty("runnerManaged").EnumerateObject())
            {
                var loaded = AppDomain.CurrentDomain.GetAssemblies().Where(a => !a.IsDynamic && Path.GetFileName(a.Location) == Path.GetFileName(runtime.Name)).ToArray();
                if (loaded.Length != 0) Guard.Require(loaded.Length == 1 && Path.GetFullPath(loaded[0].Location) == runtime.Name && loaded[0].ManifestModule.ModuleVersionId.ToString() == runtime.Value.GetString(), "Loaded runner assembly path/MVID mismatch: " + runtime.Name);
            }
        }
        bool passed = false;
        Projection.Result? comparison = null;
        string? failure = null;
        try
        {
            foreach (string name in Frozen.Actors) _ = System.Reflection.Assembly.Load(new AssemblyName(name));
            Audit();
            // Authored public fixture entrypoint. Genuine-only Main guards remain untouched.
            FrozenProgram.Collect(candidate);
            Audit();
            string expected = Path.Combine(fixtures, "genuine-final.json.gz");
            FrozenProgram.Main(["verify", expected, candidate, frozenVerification]);
            comparison = Projection.Evaluate(expected, candidate, Path.Combine(fixtures, "expected-case-ids.json"));
            using var receipt = JsonDocument.Parse(File.ReadAllText(frozenVerification));
            Guard.Require(receipt.RootElement.GetProperty("Pass").GetBoolean() && comparison.pass, "Exact frozen verifier rejected candidate. See full external candidate, verifier differences and whole case details.");
            Console.WriteLine($"writer: expected=200; rows={comparison.rowCount}; unique={comparison.uniqueIds}; successes={comparison.successfulOperations}; expected-api-failures={comparison.expectedApiFailures}; exact={comparison.pass}");
            WriterServicesSupplement.Run();
            WriterValuesSupplement.Run();
            WriterCoverageSupplement.Run();
            Console.WriteLine("writer: separate source-guided service and value assertions passed.");
            passed = true;
        }
        catch (Exception error) { failure = error.ToString(); throw; }
        finally
        {
            try { Audit(); }
            finally
            {
                Guard.Save(output, new { passed, processId = Environment.ProcessId, manifestSha256 = hash, candidate, frozenVerification, comparison, failure,
                    loaded = AppDomain.CurrentDomain.GetAssemblies().Where(a => !a.IsDynamic).Select(a => new { path = a.Location, mvid = a.ManifestModule.ModuleVersionId }),
                    policy = "Exact unchanged 200-row frozen public corpus and frozen verifier; only canonical Error.Raw/Inner.Raw fields excluded from comparison; all complete raw diagnostics retained. During collection immutable actor/fixture/source SHA plus loaded runner paths/MVIDs only; never instrumented runner SHA." });
            }
        }
    }
}
