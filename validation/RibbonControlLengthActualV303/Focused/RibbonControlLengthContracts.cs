using System.Reflection;
using System.Text.Json;
[NotInParallel]
public sealed class RibbonControlLengthContracts
{
    [Test]
    public void All8682FrozenPublicCasesAgainstActualRibbon()
    {
        string manifest = Environment.GetEnvironmentVariable("RIBBONCONTROLLENGTH_V303_MANIFEST") ?? throw new InvalidOperationException("Independent launcher required.");
        string output = Environment.GetEnvironmentVariable("RIBBONCONTROLLENGTH_V303_OUTPUT") ?? throw new InvalidOperationException("External receipt required.");
        string candidate = output + ".candidate.json", hash = Guard.Hash(manifest);
        using var document = JsonDocument.Parse(File.ReadAllText(manifest)); var root = document.RootElement;
        string harness = root.GetProperty("harness").GetString()!, fixtures = root.GetProperty("fixtures").GetString()!;
        void Audit(bool full)
        {
            Guard.Require(Guard.Hash(manifest) == hash, "Immutable prelaunch manifest changed.");
            if (full) Frozen.Verify(harness, fixtures);
            foreach (var source in root.GetProperty("sourceFiles").EnumerateObject())
                Guard.Require(Guard.Hash(source.Name) == source.Value.GetString(), "Immutable source changed: " + source.Name);
            // These are immutable fixture/actor SOURCE files. Instrumented runner bytes are never hashed in flight.
            foreach (var file in root.GetProperty("files").EnumerateObject().Where(p => Guard.Under(p.Name, fixtures)))
                Guard.Require(Guard.Hash(file.Name) == file.Value.GetString(), "Immutable frozen file changed in flight: " + file.Name);
            foreach (var binding in root.GetProperty("bindings").EnumerateArray())
            {
                string source = binding.GetProperty("source").GetString()!;
                Guard.Require(Guard.Hash(source) == binding.GetProperty("sha256").GetString(), "Immutable actor/fixture source changed: " + source);
                if (binding.GetProperty("mvid").ValueKind != JsonValueKind.String) continue;
                string runtime = binding.GetProperty("runtime").GetString()!;
                var loaded = AppDomain.CurrentDomain.GetAssemblies().Where(a => !a.IsDynamic && Path.GetFileName(a.Location) == Path.GetFileName(runtime)).ToArray();
                bool required = Frozen.Actors.Append(Frozen.Caller).Contains(Path.GetFileNameWithoutExtension(runtime), StringComparer.Ordinal);
                Guard.Require(!required || loaded.Length == 1, "Required actual actor/caller not loaded: " + runtime);
                if (loaded.Length != 0) Guard.Require(loaded.Length == 1 && Path.GetFullPath(loaded[0].Location) == runtime && loaded[0].ManifestModule.ModuleVersionId.ToString() == binding.GetProperty("mvid").GetString(), "Loaded runner path/MVID mismatch: " + runtime);
            }
            foreach (var runtime in root.GetProperty("runnerManaged").EnumerateObject())
            {
                var loaded = AppDomain.CurrentDomain.GetAssemblies().Where(a => !a.IsDynamic && Path.GetFileName(a.Location) == Path.GetFileName(runtime.Name)).ToArray();
                if (loaded.Length != 0) Guard.Require(loaded.Length == 1 && Path.GetFullPath(loaded[0].Location) == runtime.Name && loaded[0].ManifestModule.ModuleVersionId.ToString() == runtime.Value.GetString(), "Loaded runner assembly path/MVID mismatch: " + runtime.Name);
            }
        }
        bool passed = false; Projection.Result? comparison = null; string? failure = null;
        using var stop = new CancellationTokenSource(); using var monitorReady = new ManualResetEventSlim(); Task? monitor = null; int inFlightSamples = 0;
        try
        {
            foreach (string name in Frozen.Actors.Append(Frozen.Caller)) _ = System.Reflection.Assembly.Load(new AssemblyName(name));
            Audit(true);
            monitor = Task.Run(() =>
            {
                do { Audit(false); Interlocked.Increment(ref inFlightSamples); monitorReady.Set(); }
                while (!stop.Token.WaitHandle.WaitOne(100));
            });
            Guard.Require(monitorReady.Wait(10000), "Live immutable-input/path/MVID monitor did not establish its initial witness.");
            string raw = RibbonControlLengthReferenceCalls.Run();
            using (var file = new FileStream(candidate, FileMode.CreateNew)) using (var writer = new StreamWriter(file)) writer.Write(raw);
            Audit(true);
            comparison = Projection.Evaluate(Path.Combine(fixtures, "derived/genuine-full.rows.json"), candidate, Path.Combine(fixtures, "derived/ordered-ids.json"));
            Guard.Save(output + ".comparison.json", comparison);
            Guard.Require(comparison.pass, "Frozen exact replay failed; full raw and differences retained."); passed = true;
        }
        catch (Exception error) { failure = error.ToString(); throw; }
        finally
        {
            stop.Cancel();
            try { monitor?.GetAwaiter().GetResult(); Guard.Require(inFlightSamples > 0, "Live monitor witness required."); Audit(true); }
            catch (Exception error) { passed = false; failure = (failure ?? "") + "\nFinal/in-flight audit: " + error; throw; }
            finally
            {
                Guard.Save(output, new { passed, processId = Environment.ProcessId, manifestSha256 = hash, inFlightSamples, comparison, failure,
                    loaded = AppDomain.CurrentDomain.GetAssemblies().Where(a => !a.IsDynamic).Select(a => new { path = a.Location, mvid = a.ManifestModule.ModuleVersionId }) });
            }
        }
    }
}
