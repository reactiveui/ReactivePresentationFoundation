using System.Diagnostics;
using System.Text.Json;

Launcher.Run(args);

internal static class Launcher
{
    internal static void Run(string[] args)
    {
        var input = ParseInputs(args);
        ValidateDirectories(input);
        ValidateOptions(input);
        Frozen.Verify(input.Harness, input.Fixtures);
        Guard.Sources(input.Actor, input.Product);
        var bindings = BindRuntime(input);
        ValidateDependencies(input);
        var before = Capture(input, bindings);
        var output = PrepareOutputs(input.Prefix);
        string manifestHash = SaveManifest(input, output.Manifest, before);
        var child = Collect(input, output);
        VerifyRestoration(input, output, before, child, manifestHash);
    }

    private static Inputs ParseInputs(string[] args)
    {
        if (args.Length < 6)
            throw new ArgumentException("Launcher ACTOR RUNNER FIXTURES HARNESS PRODUCT_REPO FRESH_EXTERNAL_PREFIX --coverage --coverage-settings ABSOLUTE_HARNESS/localCoverage.runsettings --coverage-output-format cobertura --coverage-output ABSOLUTE_PATH [--results-directory ABSOLUTE_PATH]");
        return new Inputs(Path.GetFullPath(args[0]), Path.GetFullPath(args[1]), Path.GetFullPath(args[2]),
            Path.GetFullPath(args[3]), Path.GetFullPath(args[4]), Path.GetFullPath(args[5]), args.Skip(6).ToArray());
    }

    private static bool External(Inputs input, string path) =>
        !input.Roots.Append(input.Product).Append(input.Harness).Any(r => Guard.Under(Path.GetFullPath(path), r));

    private static void ValidateDirectories(Inputs input)
    {
        Guard.Require(input.Roots.All(Directory.Exists) && Directory.Exists(input.Product) && Directory.Exists(input.Harness), "All independent input trees must exist.");
        for (int i = 0; i < input.Roots.Length; i++)
            for (int j = i + 1; j < input.Roots.Length; j++)
                Guard.Require(!Guard.Under(input.Roots[i], input.Roots[j]) && !Guard.Under(input.Roots[j], input.Roots[i]), "Actor, runner and Frozen must be independent non-nested trees.");
        Guard.Require(External(input, input.Prefix), "Receipt prefix must be outside guarded trees.");
        Guard.Require(!input.Roots.Any(r => Guard.Under(r, input.Product) || Guard.Under(r, input.Harness)), "Actor/runner must be external to source trees.");
        foreach (string name in Guard.Actors)
            Guard.Require(File.Exists(Path.Combine(input.Actor, name + ".dll")), "Missing actual actor dependency: " + name);
        Guard.Require(File.Exists(Path.Combine(input.Runner, Guard.Runner + ".dll")), "Fresh independently compiled runner required.");
        Guard.Require(!new[] { Frozen.Caller, ManipFrozen.Caller, ThirdFrozen.Caller }.Any(c => Directory.GetFiles(input.Actor, c + "*", SearchOption.AllDirectories).Any()), "Unchanged frozen caller belongs only in independent Frozen.");
    }

    private static void ValidateOptions(Inputs input)
    {
        string settings = CoverageConfiguration.Verify(input.Harness);
        var seen = new HashSet<string>(StringComparer.Ordinal);
        for (int i = 0; i < input.Options.Length; i++)
        {
            string key = input.Options[i];
            Guard.Require(seen.Add(key), "Duplicate collector option forbidden: " + key);
            if (key == "--coverage") continue;
            Guard.Require(key is "--results-directory" or "--coverage-output-format" or "--coverage-output" or "--coverage-settings", "Only unfiltered results/Cobertura and the exact pinned harness-caller configuration accepted: " + key);
            Guard.Require(++i < input.Options.Length, "Collector option requires value: " + key);
            if (key == "--coverage-output-format")
                Guard.Require(input.Options[i] == "cobertura", "Single unfiltered Cobertura output required.");
            else if (key == "--coverage-settings")
                Guard.Require(Path.IsPathFullyQualified(input.Options[i]) && input.Options[i] == settings, "Only the absolute exact pinned harness localCoverage.runsettings path is authorized.");
            else
            {
                Guard.Require(Path.IsPathFullyQualified(input.Options[i]) && External(input, input.Options[i]), "Result/coverage paths must be absolute and external to guarded trees.");
                if (key == "--coverage-output") Guard.Require(!File.Exists(input.Options[i]), "Fresh raw coverage output required.");
            }
        }
        Guard.Require(seen.Contains("--coverage") && seen.Contains("--coverage-settings") && seen.Contains("--coverage-output-format") && seen.Contains("--coverage-output"), "Coverage requires one explicit Cobertura output and the pinned caller-only configuration.");
    }

    private static List<Binding> BindRuntime(Inputs input)
    {
        var bindings = Directory.GetFiles(input.Actor, "*", SearchOption.AllDirectories)
            .Order(StringComparer.Ordinal).Select(source => Bind(source, Path.Combine(input.Runner, Path.GetRelativePath(input.Actor, source)))).ToList();
        foreach (string extension in new[] { ".dll", ".pdb" })
            bindings.Add(Bind(Path.Combine(input.Fixtures, Path.ChangeExtension(Frozen.CallerRelative, extension)), Path.Combine(input.Runner, Frozen.Caller + extension)));
        foreach (string extension in new[] { ".dll", ".pdb" })
            bindings.Add(Bind(Path.Combine(input.Fixtures, Path.ChangeExtension(ManipFrozen.CallerRelative, extension)), Path.Combine(input.Runner, ManipFrozen.Caller + extension)));
        foreach (string extension in new[] { ".dll", ".pdb" })
            bindings.Add(Bind(Path.Combine(input.Fixtures, Path.ChangeExtension(ThirdFrozen.CallerRelative, extension)), Path.Combine(input.Runner, ThirdFrozen.Caller + extension)));
        return bindings;
    }

    private static Binding Bind(string source, string runtime)
    {
        Guard.Require(File.Exists(runtime) && File.ReadAllBytes(source).AsSpan().SequenceEqual(File.ReadAllBytes(runtime)) && Guard.Hash(source) == Guard.Hash(runtime), "Prelaunch full bytes/SHA mismatch: " + runtime);
        string? mvid = Guard.ManagedMvid(source);
        Guard.Require(mvid is null || Guard.Mvid(runtime) == mvid, "Prelaunch MVID mismatch: " + runtime);
        return new Binding(source, runtime, Guard.Hash(source), mvid);
    }

    private static void ValidateDependencies(Inputs input)
    {
        using var deps = JsonDocument.Parse(File.ReadAllText(Path.Combine(input.Runner, Guard.Runner + ".deps.json")));
        var assets = deps.RootElement.GetProperty("targets").EnumerateObject().SelectMany(t => t.Value.EnumerateObject())
            .Where(l => l.Value.TryGetProperty("runtime", out _)).SelectMany(l => l.Value.GetProperty("runtime").EnumerateObject())
            .Select(a => Path.GetFileName(a.Name)).ToHashSet(StringComparer.Ordinal);
        foreach (string dll in Directory.GetFiles(input.Actor, "*.dll", SearchOption.AllDirectories).Select(p => Path.GetFileName(p)!).Append(Frozen.Caller + ".dll").Append(ManipFrozen.Caller + ".dll").Append(ThirdFrozen.Caller + ".dll"))
            Guard.Require(assets.Contains(dll), "Actual dependency absent from explicit Focused.deps runtime assets: " + dll);
    }

    private static Dictionary<string, string> Sources(Inputs input) =>
        Directory.GetFiles(Path.Combine(input.Product, "src"), "*", SearchOption.AllDirectories)
            .Concat(Directory.GetFiles(input.Product, "*", SearchOption.TopDirectoryOnly))
            .Concat(Directory.GetFiles(input.Harness, "*", SearchOption.AllDirectories))
            .Concat(new[] { "GeometryValueContracts.cs", "README.md" }.Select(name => Path.Combine(input.Product, "validation/ManipulationsGeometryTestsV556", name)))
            .Concat(new[] { "OrientationUnwrapContracts.cs", "README.md" }.Select(name => Path.Combine(input.Product, "validation/ManipulationSequenceLastBranchV605", name)))
            .Concat(Directory.GetFiles(Path.Combine(input.Product, "validation/ManipulationsFullIntegrationV482"), "*", SearchOption.AllDirectories))
            .Where(p => !p.Split(Path.DirectorySeparatorChar).Any(s => s is "bin" or "obj"))
            .Concat(Guard.Sources(input.Actor, input.Product).Select(p => p.source))
            .Distinct(StringComparer.Ordinal).Order(StringComparer.Ordinal).ToDictionary(p => p, Guard.Hash);

    private static Snapshot Capture(Inputs input, List<Binding> bindings)
    {
        var files = Guard.Inventory(input.Roots);
        var sources = Sources(input);
        string snapshotRoot = input.Prefix + "-original-full-bytes";
        Guard.Require(External(input, snapshotRoot) && !Directory.Exists(snapshotRoot) && !File.Exists(snapshotRoot), "Fresh external original full-byte snapshot tree required.");
        Directory.CreateDirectory(snapshotRoot);
        var bytes = new Dictionary<string, string>(); int index = 0;
        foreach (string file in files.Keys.Concat(sources.Keys).Distinct(StringComparer.Ordinal).Order(StringComparer.Ordinal))
        {
            string snapshot = Path.Combine(snapshotRoot, (index++).ToString("D6", System.Globalization.CultureInfo.InvariantCulture));
            File.Copy(file, snapshot, false);
            Guard.Require(Guard.SameBytes(file, snapshot) && Guard.Hash(snapshot) == (files.TryGetValue(file, out var hash) ? hash : sources[file]), "Original full-byte snapshot mismatch: " + file);
            bytes.Add(file, snapshot);
        }
        return new(sources, files, files.Keys.Select(p => (path: p, mvid: Guard.ManagedMvid(p))).Where(p => p.mvid is not null)
            .ToDictionary(p => p.path, p => p.mvid!), bytes, bindings);
    }

    private static Outputs PrepareOutputs(string prefix)
    {
        var output = new Outputs(prefix + "-manifest.json", prefix + "-audit.json", prefix + "-restoration.json", prefix + "-tunit.stdout.txt", prefix + "-tunit.stderr.txt", prefix + "-process-tree.json");
        string[] receipts = new[] { output.Manifest, output.Audit, output.Restoration, output.Stdout, output.Stderr, output.ProcessTree }
            .Concat(new[] { ".inertia", ".manipulation", ".supplement" }.SelectMany(o => new[] { output.Audit + o, output.Audit + o + ".candidate.json", output.Audit + o + ".comparison.json", output.Audit + o + ".candidate.json.expanded.inline.json", output.Audit + o + ".candidate.json.parent-expanded.inline.json" })).ToArray();
        Guard.Require(!receipts.Any(File.Exists), "Fresh complete receipt prefix required.");
        Directory.CreateDirectory(Path.GetDirectoryName(prefix)!);
        return output;
    }

    private static string SaveManifest(Inputs input, string path, Snapshot before)
    {
        string settings = CoverageConfiguration.Verify(input.Harness);
        var selection = CoverageConfiguration.Selection(input.Actor, input.Runner, before.Managed.Keys);
        Guard.Save(path, new
        {
            scope = "Single collector, one combined oracle test: ordered complete inertia 7476, manipulation 4128, supplement 80 genuine frozen public caller rows; 11684 total. Four additional RPF-owned internal geometry unit cases share the runner and measured profile; they establish no genuine API goldens. No merged profiles. Preparation establishes no acceptance.",
            actor = input.Actor, runner = input.Runner, fixtures = input.Fixtures, harness = input.Harness, product = input.Product,
            fixedFileListSha256 = Frozen.FileListHash,
            coverageConfiguration = new { skipAutoProperties = false, path = settings, sha256 = CoverageConfiguration.Sha256, modulePathExclusion = CoverageConfiguration.Exclusion, manipulationModulePathExclusion = CoverageConfiguration.ManipExclusion, supplementModulePathExclusion = CoverageConfiguration.ThirdExclusion,
                selection, excludedHarnessModules = selection.Count(p => p.excluded), excludedActualProductActors = selection.Count(p => p.excluded && p.actualProductActor) },
            pairedProductDocuments = Guard.Sources(input.Actor, input.Product),
            sourceFiles = before.Sources, bindings = before.Bindings, runnerManaged = before.Managed.Where(p => Guard.Under(p.Key, input.Runner)).ToDictionary(p => p.Key, p => p.Value), files = before.Files,
            managedMvids = before.Managed, fullByteLengths = before.Bytes.ToDictionary(p => p.Key, p => new FileInfo(p.Value).Length), fullByteSnapshots = before.Bytes
        });
        return Guard.Hash(path);
    }

    private static ProcessResult Collect(Inputs input, Outputs output)
    {
        Guard.Require(OperatingSystem.IsLinux(), "Independent live /proc process ownership capture requires Linux.");
        using var child = Process.Start(CreateStartInfo(input, output))!;
        var stdout = child.StandardOutput.ReadToEndAsync();
        var stderr = child.StandardError.ReadToEndAsync();
        var processes = new Dictionary<(int, long), ProcessWitness>();
        var diagnostics = new Dictionary<int, string>();
        var launcherWitness = ReadProcess(Environment.ProcessId, diagnostics) ?? throw new InvalidOperationException("Live launcher kernel identity required.");
        var watchdog = Stopwatch.StartNew();
        do
        {
            CaptureProcessTree(child.Id, launcherWitness.StartTicks, processes, diagnostics);
            if (child.HasExited && stdout.IsCompleted && stderr.IsCompleted) break;
            Thread.Sleep(10);
        }
        while (watchdog.ElapsedMilliseconds < 600000);
        bool timedOut = !child.HasExited || !stdout.IsCompleted || !stderr.IsCompleted;
        if (timedOut)
        {
            foreach (var witness in processes.Values.Reverse())
            {
                try
                {
                    var live = ReadProcess(witness.Id, diagnostics);
                    if (live?.StartTicks == witness.StartTicks) Process.GetProcessById(witness.Id).Kill(true);
                }
                catch (ArgumentException) { }
                catch (InvalidOperationException) { }
            }
            if (!child.HasExited) child.Kill(true);
            child.WaitForExit(5000);
        }
        WriteText(output.Stdout, stdout.IsCompletedSuccessfully ? stdout.Result : "Output unavailable at watchdog termination.");
        WriteText(output.Stderr, stderr.IsCompletedSuccessfully ? stderr.Result : "Output unavailable at watchdog termination.");
        var artifacts = new[] { output.Audit }.Concat(new[] { ".inertia", ".manipulation", ".supplement" }.SelectMany(o => new[] { output.Audit + o, output.Audit + o + ".candidate.json", output.Audit + o + ".comparison.json", output.Audit + o + ".candidate.json.expanded.inline.json" })).Where(File.Exists).ToDictionary(p => p, Guard.Hash);
        Guard.Save(output.ProcessTree, new
        {
            launcher = launcherWitness, launcherProcessId = Environment.ProcessId, launchedProcessId = child.Id,
            bootId = File.ReadAllText("/proc/sys/kernel/random/boot_id").Trim(),
            manifestSha256 = Guard.Hash(output.Manifest), processes = processes.Values.ToArray(), artifacts, diagnostics,
            scope = "Launcher captured live kernel PID/PPID/start-time chains, command arguments and only the two receipt environment bindings. Missing or reused process identities fail closed."
        });
        return new ProcessResult(child.Id, child.ExitCode, timedOut, launcherWitness, processes.Values.ToArray(), artifacts, Guard.Hash(output.ProcessTree));
    }

    private static void CaptureProcessTree(int rootId, long launcherStartTicks, Dictionary<(int, long), ProcessWitness> processes, Dictionary<int, string> diagnostics)
    {
        var candidates = new Dictionary<int, (int ParentId, long StartTicks, string Stat)>();
        foreach (string directory in Directory.GetDirectories("/proc"))
        {
            if (!int.TryParse(Path.GetFileName(directory), out int id)) continue;
            try
            {
                string stat = File.ReadAllText(Path.Combine(directory, "stat"));
                string[] fields = stat[(stat.LastIndexOf(')') + 2)..].Split(' ', StringSplitOptions.RemoveEmptyEntries);
                candidates[id] = (int.Parse(fields[1]), long.Parse(fields[19]), stat);
            }
            catch (IOException) { }
            catch (UnauthorizedAccessException) { }
        }
        void Capture(int id, int parentId, long? parentStartTicks)
        {
            if (!candidates.TryGetValue(id, out var candidate) || candidate.ParentId != parentId
                || parentStartTicks is not null && candidate.StartTicks < parentStartTicks.Value) return;
            var process = ReadProcess(id, diagnostics);
            if (process is null) { diagnostics[id] = diagnostics.GetValueOrDefault(id) + " kernelStat=" + candidate.Stat.Trim(); return; }
            if (process.ParentId != candidate.ParentId || process.StartTicks != candidate.StartTicks
                || processes.Keys.Any(k => k.Item1 == id && k.Item2 != process.StartTicks)) return;
            processes[(id, process.StartTicks)] = process with { ParentStartTicks = parentStartTicks };
            foreach (var descendant in candidates.Where(p => p.Value.ParentId == id)) Capture(descendant.Key, id, process.StartTicks);
        }
        Capture(rootId, Environment.ProcessId, launcherStartTicks);
    }

    private static ProcessWitness? ReadProcess(int id, Dictionary<int, string> diagnostics)
    {
        try
        {
            string stat = File.ReadAllText($"/proc/{id}/stat");
            string[] fields = stat[(stat.LastIndexOf(')') + 2)..].Split(' ', StringSplitOptions.RemoveEmptyEntries);
            int parentId = int.Parse(fields[1]); long startTicks = long.Parse(fields[19]);
            string[] arguments = File.ReadAllText($"/proc/{id}/cmdline").Split('\0', StringSplitOptions.RemoveEmptyEntries);
            string[] environment = File.ReadAllText($"/proc/{id}/environ").Split('\0', StringSplitOptions.RemoveEmptyEntries);
            string? Binding(string key) => environment.SingleOrDefault(e => e.StartsWith(key + "=", StringComparison.Ordinal))?[(key.Length + 1)..];
            string? executable = File.ResolveLinkTarget($"/proc/{id}/exe", true)?.FullName;
            string verify = File.ReadAllText($"/proc/{id}/stat");
            string[] final = verify[(verify.LastIndexOf(')') + 2)..].Split(' ', StringSplitOptions.RemoveEmptyEntries);
            if (int.Parse(final[1]) != parentId || long.Parse(final[19]) != startTicks) return null;
            return new ProcessWitness(id, parentId, startTicks, null, DateTimeOffset.UtcNow, stat, arguments, executable,
                Binding("MANIPULATIONS_PROCESSORS_V495_MANIFEST"), Binding("MANIPULATIONS_PROCESSORS_V495_OUTPUT"));
        }
        catch (IOException error) { diagnostics[id] = error.ToString(); return null; }
        catch (UnauthorizedAccessException error) { diagnostics[id] = error.ToString(); return null; }
    }

    private static ProcessStartInfo CreateStartInfo(Inputs input, Outputs output)
    {
        var start = new ProcessStartInfo(Environment.ProcessPath!) { WorkingDirectory = input.Product, RedirectStandardOutput = true, RedirectStandardError = true };
        start.ArgumentList.Add(Path.Combine(input.Runner, Guard.Runner + ".dll"));
        foreach (string option in input.Options) start.ArgumentList.Add(option);
        start.Environment["MANIPULATIONS_PROCESSORS_V495_MANIFEST"] = output.Manifest;
        start.Environment["MANIPULATIONS_PROCESSORS_V495_OUTPUT"] = output.Audit;
        start.Environment["COMPlus_ReadyToRun"] = "0";
        start.Environment["DOTNET_PROCESSOR_COUNT"] = "2";
        return start;
    }

    private static void WriteText(string path, string text)
    {
        using var stream = new FileStream(path, FileMode.CreateNew); using var writer = new StreamWriter(stream); writer.Write(text);
    }

    private static void VerifyRestoration(Inputs input, Outputs output, Snapshot before, ProcessResult child, string manifestHash)
    {
        var restorationErrors = new Dictionary<string, string>();
        bool Check(string name, Func<bool> check)
        {
            try { return check(); }
            catch (Exception error) { restorationErrors[name] = error.ToString(); return false; }
        }
        Dictionary<string, string> ReadInventory(string name, Func<Dictionary<string, string>> read)
        {
            try { return read(); }
            catch (Exception error) { restorationErrors[name] = error.ToString(); return []; }
        }
        bool pairedSourcesRestored = Check("pairedSources", () => { Guard.Sources(input.Actor, input.Product); return true; });
        bool frozenRestored = Check("frozen", () => { Frozen.Verify(input.Harness, input.Fixtures); return true; });
        bool coverageSettingsRestored = Check("coverageSettings", () => { CoverageConfiguration.Verify(input.Harness); return true; });
        object? callerCoverage = null;
        bool callerUninstrumented = Check("callerCoverage", () =>
        {
            string raw = input.Options[Array.IndexOf(input.Options, "--coverage-output") + 1];
            callerCoverage = CoverageConfiguration.VerifyRaw(raw); return true;
        });
        var final = ReadInventory("finalFiles", () => Guard.Inventory(input.Roots));
        var finalSources = ReadInventory("finalSources", () => Sources(input));
        bool unchanged = Guard.Same(before.Files, final), sourceUnchanged = Guard.Same(before.Sources, finalSources);
        bool fullBytesRestored = Check("fullBytes", () => unchanged && before.Bytes.All(p => Guard.SameBytes(p.Key, p.Value)));
        bool manifestUnchanged = Check("manifest", () => Guard.Hash(output.Manifest) == manifestHash);
        bool bindingsRestored = Check("bindings", () => before.Bindings.All(b => File.Exists(b.runtime) && File.ReadAllBytes(b.source).AsSpan().SequenceEqual(File.ReadAllBytes(b.runtime)) && Guard.Hash(b.runtime) == b.sha256 && (b.mvid is null || Guard.Mvid(b.runtime) == b.mvid)));
        var finalManaged = new Dictionary<string, string?>();
        foreach (string path in before.Managed.Keys)
        {
            try { finalManaged[path] = File.Exists(path) ? Guard.Mvid(path) : null; }
            catch (Exception error) { finalManaged[path] = null; restorationErrors[path] = error.ToString(); }
        }
        bool managedRestored = before.Managed.All(p => finalManaged[p.Key] == p.Value);
        bool passed = false; string? auditError = null; int? actualTestPid = null; Projection.Result? comparison = null; ManipProjection.Result? manipulationComparison = null; ThirdProjection.Result? supplementComparison = null;
        try
        {
            using var audit = JsonDocument.Parse(File.ReadAllText(output.Audit)); var root = audit.RootElement;
            actualTestPid = root.GetProperty("processId").GetInt32();
            Guard.Require(OwnsCollector(input, output, child, actualTestPid.Value, root.GetProperty("processStartTicks").GetInt64()), "Actual test PID/start ticks must have live parent-owned kernel lineage.");
            try
            {
                SnapshotDecoder.DecodeResult(File.ReadAllText(output.Audit + ".inertia.candidate.json"), output.Audit + ".inertia.candidate.json.parent-expanded.inline.json");
                comparison = Projection.Evaluate(Path.Combine(input.Fixtures, "inertia/derived/genuine-full.rows.json"), output.Audit + ".inertia.candidate.json.parent-expanded.inline.json", Path.Combine(input.Fixtures, "inertia/derived/ordered-ids.json"));
            }
            catch (Exception error) { auditError = "Inertia parent comparison: " + error; }
            try
            {
                ManipSnapshotDecoder.DecodeResult(File.ReadAllText(output.Audit + ".manipulation.candidate.json"), output.Audit + ".manipulation.candidate.json.parent-expanded.inline.json");
                manipulationComparison = ManipProjection.Evaluate(Path.Combine(input.Fixtures, "manipulation/derived/genuine-full.rows.json"), output.Audit + ".manipulation.candidate.json.parent-expanded.inline.json", Path.Combine(input.Fixtures, "manipulation/derived/ordered-ids.json"));
            }
            catch (Exception error) { auditError = (auditError ?? "") + "\nManipulation parent comparison: " + error; }
            try
            {
                ThirdSnapshotDecoder.DecodeResult(File.ReadAllText(output.Audit + ".supplement.candidate.json"), output.Audit + ".supplement.candidate.json.parent-expanded.inline.json");
                supplementComparison = ThirdProjection.Evaluate(Path.Combine(input.Fixtures, "supplement/derived/genuine-full.rows.json"), output.Audit + ".supplement.candidate.json.parent-expanded.inline.json", Path.Combine(input.Fixtures, "supplement/derived/ordered-ids.json"));
            }
            catch (Exception error) { auditError = (auditError ?? "") + "\nSupplement parent comparison: " + error; }
            foreach (string oracle in new[] { "inertia", "manipulation", "supplement" })
            {
                try
                {
                using var oracleAudit = JsonDocument.Parse(File.ReadAllText(output.Audit + "." + oracle));
                var witness = oracleAudit.RootElement;
                Guard.Require(witness.GetProperty("passed").GetBoolean() && witness.GetProperty("processId").GetInt32() == actualTestPid && witness.GetProperty("processStartTicks").GetInt64() == root.GetProperty("processStartTicks").GetInt64() && witness.GetProperty("manifestSha256").GetString() == manifestHash && witness.GetProperty("inFlightSamples").GetInt32() > 0, "All three complete oracle receipts must belong to the identical kernel process and immutable manifest.");
                }
                catch (Exception error) { auditError = (auditError ?? "") + "\n" + oracle + " receipt audit: " + error; }
            }
            Guard.Require(child.Artifacts.Count == 13 && child.Artifacts.All(p => File.Exists(p.Key) && Guard.Hash(p.Key) == p.Value) && Guard.Hash(output.ProcessTree) == child.ProcessTreeSha256, "Parent-owned complete audit/comparison/candidate/process receipt hashes required.");
            Guard.Require(root.GetProperty("rows").GetInt32() == 11684 && root.GetProperty("invocationOrder").EnumerateArray().Select(v => v.GetString()).SequenceEqual(new[] { Frozen.Caller, ManipFrozen.Caller, ThirdFrozen.Caller }), "Exact combined count and ordered invocation receipt required.");
            passed = auditError is null && root.GetProperty("passed").GetBoolean() && root.GetProperty("manifestSha256").GetString() == manifestHash
                && root.GetProperty("inFlightSamples").GetInt32() > 0 && comparison?.pass == true && comparison.countProof && manipulationComparison?.pass == true && manipulationComparison.countProof && supplementComparison?.pass == true && supplementComparison.countProof && comparison.rows + manipulationComparison.rows + supplementComparison.rows == 11684;
        }
        catch (Exception error) { auditError = (auditError ?? "") + "\n" + error; }
        Guard.Save(output.Restoration, new
        {
            child.ExitCode, timedOut = child.TimedOut, unchanged, fullBytesRestored, sourceUnchanged, manifestUnchanged, bindingsRestored, managedRestored, pairedSourcesRestored, frozenRestored, coverageSettingsRestored, callerUninstrumented, callerCoverage, restorationErrors,
            exactFrozenReplayPassed = passed, comparison, manipulationComparison, supplementComparison, actualTestPid, auditError, launchedProcessId = child.Id,
            processTreeReceipt = output.ProcessTree, processTreeSha256 = child.ProcessTreeSha256, files = final, sourceFiles = finalSources,
            managedMvids = finalManaged
        });
        Guard.Require(unchanged && fullBytesRestored && sourceUnchanged && manifestUnchanged && bindingsRestored && managedRestored && pairedSourcesRestored && frozenRestored && restorationErrors.Count == 0, "Post-collection full recursive inventory/source/manifest/full byte/SHA/MVID restoration failed; full available receipt retained.");
        Guard.Require(!child.TimedOut, "600-second whole collector process-tree watchdog expired.");
        Guard.Require(coverageSettingsRestored && callerUninstrumented, "Pinned caller-only configuration and ZERO instrumented frozen-caller entries/lines required.");
        Guard.Require(passed, "Complete exact ordered genuine replay and live actual-test lineage required; process exit alone insufficient. " + auditError);
        Guard.Require(child.ExitCode == 0, "TUnit/collector failed.");
        Console.WriteLine("PASS: complete exact ordered frozen genuine replay; live actual test process lineage; full recursive bytes/SHA/MVID restored.");
    }

    private static bool OwnsCollector(Inputs input, Outputs output, ProcessResult child, int actualTestPid, long startTicks)
    {
        var matches = child.Processes.Where(p => p.Id == actualTestPid && p.StartTicks == startTicks).ToArray();
        if (matches.Length != 1) return false;
        var process = matches[0];
        string host = File.ResolveLinkTarget(Environment.ProcessPath!, true)?.FullName ?? Path.GetFullPath(Environment.ProcessPath!);
        if (process.Manifest != output.Manifest || process.Output != output.Audit || process.Executable != host
            || process.Arguments.Count(a => a == Path.Combine(input.Runner, Guard.Runner + ".dll")) != 1) return false;
        var seen = new HashSet<int>();
        while (seen.Add(process.Id))
        {
            if (process.Id == child.Id) return process.ParentId == child.Launcher.Id && process.ParentStartTicks == child.Launcher.StartTicks;
            var parents = child.Processes.Where(p => p.Id == process.ParentId && p.StartTicks == process.ParentStartTicks).ToArray();
            if (parents.Length != 1 || parents[0].StartTicks > process.StartTicks) return false;
            process = parents[0];
        }
        return false;
    }

    private sealed record Inputs(string Actor, string Runner, string Fixtures, string Harness, string Product, string Prefix, string[] Options) { internal string[] Roots => [Actor, Runner, Fixtures]; }
    private sealed record Binding(string source, string runtime, string sha256, string? mvid);
    private sealed record Snapshot(Dictionary<string, string> Sources, Dictionary<string, string> Files, Dictionary<string, string> Managed, Dictionary<string, string> Bytes, List<Binding> Bindings);
    private sealed record Outputs(string Manifest, string Audit, string Restoration, string Stdout, string Stderr, string ProcessTree);
    private sealed record ProcessWitness(int Id, int ParentId, long StartTicks, long? ParentStartTicks, DateTimeOffset ObservedUtc, string KernelStat, string[] Arguments, string? Executable, string? Manifest, string? Output);
    private sealed record ProcessResult(int Id, int ExitCode, bool TimedOut, ProcessWitness Launcher, ProcessWitness[] Processes, Dictionary<string, string> Artifacts, string ProcessTreeSha256);
}
