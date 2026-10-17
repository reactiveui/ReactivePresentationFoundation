using System.Globalization;
using System.Reflection;
using System.Runtime.Loader;
using System.Text.Json;
using System.Windows.Input.Manipulations;

internal sealed class ManipulationProcessorContracts
{
    internal void Run()
    {
        string manifest = Environment.GetEnvironmentVariable("MANIPULATIONS_PROCESSORS_V495_MANIFEST") ?? throw new InvalidOperationException("Independent launcher required.");
        string output = Environment.GetEnvironmentVariable("MANIPULATIONS_PROCESSORS_V495_OUTPUT") ?? throw new InvalidOperationException("External receipt required.");
        output += ".manipulation";
        string candidate = output + ".candidate.json", hash = Guard.Hash(manifest);
        using var document = JsonDocument.Parse(File.ReadAllText(manifest)); var root = document.RootElement;
        string harness = root.GetProperty("harness").GetString()!, fixtures = root.GetProperty("fixtures").GetString()!;
        string callerPath = Path.Combine(root.GetProperty("runner").GetString()!, ManipFrozen.Caller + ".dll");
        string callerContextName = "ManipulationProcessorFrozenCallerV495-" + Guid.NewGuid().ToString("N");
        FrozenCallerContext? callerContext = null; Assembly? callerAssembly = null, actualAssembly = null;
        void Audit(bool full)
        {
            Guard.Require(Guard.Hash(manifest) == hash, "Immutable parent manifest changed.");
            string settings = CoverageConfiguration.Verify(harness);
            var configuration = root.GetProperty("coverageConfiguration");
            Guard.Require(!configuration.GetProperty("skipAutoProperties").GetBoolean()
                && configuration.GetProperty("path").GetString() == settings
                && configuration.GetProperty("sha256").GetString() == CoverageConfiguration.Sha256
                && configuration.GetProperty("modulePathExclusion").GetString() == CoverageConfiguration.Exclusion
                && configuration.GetProperty("manipulationModulePathExclusion").GetString() == CoverageConfiguration.ManipExclusion
                && configuration.GetProperty("supplementModulePathExclusion").GetString() == CoverageConfiguration.ThirdExclusion
                && configuration.GetProperty("excludedHarnessModules").GetInt32() == 3
                && configuration.GetProperty("excludedActualProductActors").GetInt32() == 0, "Immutable parent caller-only configuration/actor-selection proof required.");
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
            foreach (string name in Guard.Actors.Append(ManipFrozen.Caller))
                Guard.Require(AppDomain.CurrentDomain.GetAssemblies().Count(a => !a.IsDynamic && a.GetName().Name == name && Path.GetFullPath(a.Location) == Path.Combine(root.GetProperty("runner").GetString()!, name + ".dll")) == 1, "Actual colocated loaded actor/caller required: " + name);
            var callers = AppDomain.CurrentDomain.GetAssemblies().Where(a => !a.IsDynamic && a.GetName().Name == ManipFrozen.Caller).ToArray();
            Guard.Require(callers.Length == 1 && ReferenceEquals(callers[0], callerAssembly) && Path.GetFullPath(callers[0].Location) == callerPath
                && root.GetProperty("runnerManaged").GetProperty(callerPath).GetString() == callers[0].ManifestModule.ModuleVersionId.ToString(), "Exactly one original runner caller with parent-bound MVID required.");
            Guard.Require(callerContext is not null && callerContext.IsCollectible && callerContext.Name == callerContextName
                && callerAssembly!.IsCollectible && ReferenceEquals(AssemblyLoadContext.GetLoadContext(callerAssembly!), callerContext)
                && AssemblyLoadContext.All.Count(c => c.Name == callerContextName) == 1
                && !AssemblyLoadContext.Default.Assemblies.Any(a => a.GetName().Name == ManipFrozen.Caller), "Unique collectible caller context and zero Default callers required.");
            Guard.Require(actualAssembly is not null && !actualAssembly.IsCollectible && ReferenceEquals(AssemblyLoadContext.GetLoadContext(actualAssembly), AssemblyLoadContext.Default), "Actual measured canonical actor must remain in Default context.");
        }
        static void CheckLoaded(string runtime, string mvid)
        {
            var loaded = AppDomain.CurrentDomain.GetAssemblies().Where(a => !a.IsDynamic && Path.GetFileName(a.Location) == Path.GetFileName(runtime)).ToArray();
            Guard.Require(loaded.Length == 0 || loaded.Length == 1 && Path.GetFullPath(loaded[0].Location) == runtime && loaded[0].ManifestModule.ModuleVersionId.ToString() == mvid, "Loaded runner path/MVID mismatch: " + runtime);
        }
        bool passed = false; ManipProjection.Result? comparison = null; string? failure = null;
        using var stop = new CancellationTokenSource(); using var monitorReady = new ManualResetEventSlim(); Task? monitor = null; int inFlightSamples = 0;
        try
        {
            string compiledActor = typeof(ManipulationProcessorContracts).Assembly.GetCustomAttributes<AssemblyMetadataAttribute>().Single(a => a.Key == "InertiaProcessorCandidateDirectory").Value!;
            Guard.Require(compiledActor == root.GetProperty("actor").GetString(), "Compiled candidate directory must match immutable parent actor tree.");
            Guard.Require(root.GetProperty("runnerManaged").TryGetProperty(typeof(ManipulationProcessorContracts).Assembly.Location, out _), "Actual runner must belong to parent-bound managed manifest.");
            foreach (string name in Guard.Actors) _ = System.Reflection.Assembly.Load(new AssemblyName(name));
            actualAssembly = typeof(ManipulationParameters2D).Assembly;
            var actualOwner = actualAssembly.GetName();
            Guard.Require(actualOwner.Name == "System.Windows.Input.Manipulations" && actualOwner.Version == new Version(10, 0, 0, 0) && Convert.ToHexStringLower(actualOwner.GetPublicKey() ?? []) == "00000000000000000400000000000000", "Actual canonical assembly name/version/ECMA public key required.");
            callerContext = new FrozenCallerContext(actualAssembly, callerContextName);
            callerAssembly = callerContext.LoadFromAssemblyPath(callerPath);
            Audit(true);
            monitor = Task.Run(() =>
            {
                do { Audit(false); Interlocked.Increment(ref inFlightSamples); monitorReady.Set(); }
                while (!stop.Token.WaitHandle.WaitOne(100));
            });
            Guard.Require(monitorReady.Wait(10000), "Live immutable-input/path/MVID monitor did not establish its initial witness.");
            string raw;
            using (callerContext.EnterContextualReflection())
            {
                var callerType = callerAssembly.GetType("ManipulationProcessorReferenceCalls", throwOnError: true, ignoreCase: false)!;
                var run = callerType.GetMethod("Run", BindingFlags.Public | BindingFlags.Static | BindingFlags.DeclaredOnly, binder: null, types: Type.EmptyTypes, modifiers: null);
                Guard.Require(callerType.IsPublic && run is not null && run.ReturnType == typeof(string) && !run.ContainsGenericParameters && run.GetParameters().Length == 0, "Original caller public static string Run() required.");
                raw = run!.Invoke(null, null) as string ?? throw new InvalidOperationException("Original caller Run must return a non-null string.");
            }
            using (var file = new FileStream(candidate, FileMode.CreateNew)) using (var writer = new StreamWriter(file)) writer.Write(raw);
            ManipSnapshotDecoder.DecodeResult(raw, candidate + ".expanded.inline.json");
            Audit(true);
            comparison = ManipProjection.Evaluate(Path.Combine(fixtures, "manipulation/derived/genuine-full.rows.json"), candidate + ".expanded.inline.json", Path.Combine(fixtures, "manipulation/derived/ordered-ids.json"));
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
                try
                {
                    Guard.Save(output, new { passed, processId = Environment.ProcessId, processStartTicks = startTicks, manifestSha256 = hash, inFlightSamples, comparison, failure, callerContextName,
                        coverageConfiguration = root.GetProperty("coverageConfiguration"),
                        loaded = AppDomain.CurrentDomain.GetAssemblies().Where(a => !a.IsDynamic).Select(a => new { path = a.Location, mvid = a.ManifestModule.ModuleVersionId,
                            context = AssemblyLoadContext.GetLoadContext(a)?.Name, collectible = a.IsCollectible }) });
                }
                finally { GC.KeepAlive(callerAssembly); GC.KeepAlive(callerContext); callerContext?.Unload(); }
            }
        }
    }

    private sealed class FrozenCallerContext(Assembly actor, string name) : AssemblyLoadContext(name, isCollectible: true)
    {
        protected override Assembly? Load(AssemblyName requested)
        {
            if (requested.Name == actor.GetName().Name)
            {
                Guard.Require(requested.FullName == actor.FullName, "Frozen caller actor reference must exactly match the actual canonical actor identity.");
                return actor;
            }
            return null;
        }
    }
}
