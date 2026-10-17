using System.Globalization;
using System.Reflection;
using System.Text.Json;
using System.Windows.Input.Manipulations;

[NotInParallel]
public sealed class ManipulatorContracts
{
    [Test]
    public void AllFrozenPublicCasesAgainstActualManipulations()
    {
        string manifest = Environment.GetEnvironmentVariable("MANIPULATOR_V377_MANIFEST") ?? throw new InvalidOperationException("Independent launcher required.");
        string output = Environment.GetEnvironmentVariable("MANIPULATOR_V377_OUTPUT") ?? throw new InvalidOperationException("External receipt required.");
        string candidate = output + ".candidate.json", hash = Guard.Hash(manifest);
        using var document = JsonDocument.Parse(File.ReadAllText(manifest)); var root = document.RootElement;
        string harness = root.GetProperty("harness").GetString()!, fixtures = root.GetProperty("fixtures").GetString()!;
        void Audit(bool full)
        {
            Guard.Require(Guard.Hash(manifest) == hash, "Immutable parent manifest changed.");
            if (full) Frozen.Verify(harness, fixtures);
            foreach (var source in root.GetProperty("sourceFiles").EnumerateObject())
                Guard.Require(Guard.Hash(source.Name) == source.Value.GetString(), "Immutable product/harness source changed: " + source.Name);
            foreach (var file in root.GetProperty("files").EnumerateObject().Where(p => Guard.Under(p.Name, fixtures)))
                Guard.Require(Guard.Hash(file.Name) == file.Value.GetString(), "Immutable complete frozen source changed: " + file.Name);
            foreach (var binding in root.GetProperty("bindings").EnumerateArray())
            {
                string source = binding.GetProperty("source").GetString()!;
                Guard.Require(Guard.Hash(source) == binding.GetProperty("sha256").GetString(), "Immutable independent actor/caller source changed: " + source);
                if (binding.GetProperty("mvid").ValueKind == JsonValueKind.String)
                    CheckLoaded(binding.GetProperty("runtime").GetString()!, binding.GetProperty("mvid").GetString()!);
            }
            foreach (var runtime in root.GetProperty("runnerManaged").EnumerateObject()) CheckLoaded(runtime.Name, runtime.Value.GetString()!);
            foreach (string name in Guard.Actors.Append(Frozen.Caller))
                Guard.Require(AppDomain.CurrentDomain.GetAssemblies().Count(a => !a.IsDynamic && a.GetName().Name == name && Path.GetFullPath(a.Location) == Path.Combine(root.GetProperty("runner").GetString()!, name + ".dll")) == 1, "Actual colocated loaded actor/caller required: " + name);
        }
        static void CheckLoaded(string runtime, string mvid)
        {
            var loaded = AppDomain.CurrentDomain.GetAssemblies().Where(a => !a.IsDynamic && Path.GetFileName(a.Location) == Path.GetFileName(runtime)).ToArray();
            Guard.Require(loaded.Length == 0 || loaded.Length == 1 && Path.GetFullPath(loaded[0].Location) == runtime && loaded[0].ManifestModule.ModuleVersionId.ToString() == mvid, "Loaded runner path/MVID mismatch: " + runtime);
        }
        bool passed = false; Projection.Result? comparison = null; string? failure = null;
        using var stop = new CancellationTokenSource(); using var monitorReady = new ManualResetEventSlim(); Task? monitor = null; int inFlightSamples = 0;
        try
        {
            string compiledActor = typeof(ManipulatorContracts).Assembly.GetCustomAttributes<AssemblyMetadataAttribute>().Single(a => a.Key == "ManipulatorCandidateDirectory").Value!;
            Guard.Require(compiledActor == root.GetProperty("actor").GetString(), "Compiled candidate directory must match immutable parent actor tree.");
            Guard.Require(root.GetProperty("runnerManaged").TryGetProperty(typeof(ManipulatorContracts).Assembly.Location, out _), "Actual runner must belong to parent-bound managed manifest.");
            foreach (string name in Guard.Actors.Append(Frozen.Caller)) _ = System.Reflection.Assembly.Load(new AssemblyName(name));
            var actualOwner = typeof(Manipulator2D).Assembly.GetName();
            Guard.Require(actualOwner.Name == "System.Windows.Input.Manipulations" && actualOwner.Version == new Version(10, 0, 0, 0) && Convert.ToHexStringLower(actualOwner.GetPublicKey() ?? []) == "00000000000000000400000000000000", "Actual canonical assembly name/version/ECMA public key required.");
            Audit(true);
            monitor = Task.Run(() =>
            {
                do { Audit(false); Interlocked.Increment(ref inFlightSamples); monitorReady.Set(); }
                while (!stop.Token.WaitHandle.WaitOne(100));
            });
            Guard.Require(monitorReady.Wait(10000), "Live immutable-input/path/MVID monitor did not establish its initial witness.");
            string raw = ManipulatorReferenceCalls.Run();
            using (var file = new FileStream(candidate, FileMode.CreateNew)) using (var writer = new StreamWriter(file)) writer.Write(raw);
            Audit(true);
            comparison = Projection.Evaluate(Path.Combine(fixtures, "derived/genuine-full.rows.json"), candidate, Path.Combine(fixtures, "derived/ordered-ids.json"));
            Guard.Save(output + ".comparison.json", comparison);
            Guard.Require(comparison.pass, "Complete frozen ordered replay failed; full raw and per-field differences retained.");
            passed = true;
        }
        catch (Exception error) { failure = error.ToString(); throw; }
        finally
        {
            stop.Cancel();
            try { monitor?.GetAwaiter().GetResult(); Guard.Require(inFlightSamples > 0, "Live monitor witness required."); Audit(true); }
            catch (Exception error) { passed = false; failure = (failure ?? "") + "\nFinal/in-flight audit: " + error; throw; }
            finally
            {
                string stat = File.ReadAllText($"/proc/{Environment.ProcessId}/stat");
                long startTicks = long.Parse(stat[(stat.LastIndexOf(')') + 2)..].Split(' ', StringSplitOptions.RemoveEmptyEntries)[19], CultureInfo.InvariantCulture);
                Guard.Save(output, new { passed, processId = Environment.ProcessId, processStartTicks = startTicks, manifestSha256 = hash, inFlightSamples, comparison, failure,
                    loaded = AppDomain.CurrentDomain.GetAssemblies().Where(a => !a.IsDynamic).Select(a => new { path = a.Location, mvid = a.ManifestModule.ModuleVersionId }) });
            }
        }
    }
}
