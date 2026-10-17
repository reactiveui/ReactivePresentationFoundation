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
        ValidateActor(input.Actor);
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
            throw new ArgumentException("Launcher ACTOR RUNNER FIXTURES HARNESS PRODUCT_REPO FRESH_EXTERNAL_PREFIX [TUnit options]");
        return new Inputs(Path.GetFullPath(args[0]), Path.GetFullPath(args[1]), Path.GetFullPath(args[2]),
            Path.GetFullPath(args[3]), Path.GetFullPath(args[4]), Path.GetFullPath(args[5]), args.Skip(6).ToArray());
    }

    private static bool External(Inputs input, string path) =>
        !input.Roots.Append(input.Product).Append(input.Harness).Any(r => Guard.Under(Path.GetFullPath(path), r));

    private static void ValidateDirectories(Inputs input)
    {
        string[] roots = input.Roots;
        for (int i = 0; i < roots.Length; i++)
            for (int j = i + 1; j < roots.Length; j++)
                Guard.Require(!Guard.Under(roots[i], roots[j]) && !Guard.Under(roots[j], roots[i]), "Actor, runner and fixtures must be independent non-nested trees.");
        Guard.Require(External(input, input.Prefix), "Receipt prefix must be outside guarded trees.");
        Guard.Require(!roots.Any(r => Guard.Under(r, input.Product) || Guard.Under(r, input.Harness)), "Actor/runner/fixtures must be external to source trees.");
    }

    private static void ValidateOptions(Inputs input)
    {
        var seen = new HashSet<string>(StringComparer.Ordinal);
        for (int i = 0; i < input.Options.Length; i++)
        {
            string key = input.Options[i];
            Guard.Require(seen.Add(key), "Duplicate collector option forbidden: " + key);
            if (key == "--coverage") continue;
            Guard.Require(key is "--results-directory" or "--coverage-output-format" or "--coverage-output", "Only unfiltered results and Cobertura coverage options accepted: " + key);
            Guard.Require(++i < input.Options.Length, "Collector option requires value: " + key);
            if (key == "--coverage-output-format")
                Guard.Require(input.Options[i] == "cobertura", "Single unfiltered Cobertura output required.");
            else
                Guard.Require(Path.IsPathFullyQualified(input.Options[i]) && External(input, input.Options[i]), "Result/coverage paths must be absolute and external to guarded trees.");
        }
        Guard.Require(!seen.Contains("--coverage") || seen.Contains("--coverage-output-format") && seen.Contains("--coverage-output"), "Coverage requires one explicit Cobertura output.");
    }

    private static void ValidateActor(string actor)
    {
        Guard.Pair(Path.Combine(actor, "System.Xaml.dll"), Path.Combine(actor, "System.Xaml.pdb"));
        foreach (string name in Frozen.Actors)
            Guard.Require(File.Exists(Path.Combine(actor, name + ".dll")), "Missing actor dependency: " + name);
        Guard.Require(Guard.Hash(Path.Combine(actor, "System.Reflection.MetadataLoadContext.dll")) == "ae8ac235eb36ca5e9cf58fc846eef850bd443632e9f972698094ae146f93523c", "Frozen public verifier's original MetadataLoadContext helper dependency required.");
        Guard.Require(!Directory.GetFiles(actor, Frozen.Caller + "*", SearchOption.AllDirectories).Any(), "Frozen caller belongs only in independent fixtures.");
    }

    private static List<Binding> BindRuntime(Inputs input)
    {
        var bindings = new List<Binding>();
        foreach (string source in Directory.GetFiles(input.Actor, "*", SearchOption.AllDirectories))
            bindings.Add(Bind(source, Path.Combine(input.Runner, Path.GetRelativePath(input.Actor, source))));
        bindings.Add(Bind(Path.Combine(input.Fixtures, Frozen.CallerRelative), Path.Combine(input.Runner, Frozen.Caller + ".dll")));
        bindings.Add(Bind(Path.Combine(input.Fixtures, Path.ChangeExtension(Frozen.CallerRelative, ".pdb")), Path.Combine(input.Runner, Frozen.Caller + ".pdb")));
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
        using var deps = JsonDocument.Parse(File.ReadAllText(Path.Combine(input.Runner, "XamlObjectWriterFocusedV198.deps.json")));
        var assets = deps.RootElement.GetProperty("targets").EnumerateObject().SelectMany(t => t.Value.EnumerateObject())
            .Where(l => l.Value.TryGetProperty("runtime", out _)).SelectMany(l => l.Value.GetProperty("runtime").EnumerateObject())
            .Select(a => Path.GetFileName(a.Name)).ToHashSet(StringComparer.Ordinal);
        foreach (string dll in Directory.GetFiles(input.Actor, "*.dll", SearchOption.AllDirectories).Select(p => Path.GetFileName(p)!).Append(Frozen.Caller + ".dll"))
            Guard.Require(assets.Contains(dll), "Actual dependency/caller absent from explicit Focused.deps runtime assets: " + dll);
    }

    private static Dictionary<string, string> Sources(Inputs input, bool initialRead)
    {
        var ownerFiles = File.ReadAllLines(Path.Combine(input.Harness, "records/product-source-owners.txt")).Select(p => Path.Combine(input.Product, p)).ToArray();
        if (initialRead)
            Guard.Require(ownerFiles.Length == 17 && ownerFiles.All(File.Exists), "All fixed 16 new writer/factory/settings source owners and existing XamlException source required.");
        var productFiles = Directory.GetFiles(Path.Combine(input.Product, "src/RPF.System.Xaml"), "XamlObjectWriter*.cs").Concat(ownerFiles.Where(File.Exists));
        var harnessFiles = Directory.GetFiles(input.Harness, "*", SearchOption.AllDirectories)
            .Where(p => !p.Contains("/bin/", StringComparison.Ordinal) && !p.Contains("/obj/", StringComparison.Ordinal));
        return harnessFiles.Concat(productFiles).Distinct(StringComparer.Ordinal).Order(StringComparer.Ordinal).ToDictionary(p => p, Guard.Hash);
    }

    private static Snapshot Capture(Inputs input, List<Binding> bindings)
    {
        var sources = Sources(input, true);
        var files = Guard.Inventory(input.Roots);
        var runnerManaged = Directory.GetFiles(input.Runner, "*.dll", SearchOption.AllDirectories)
            .Select(p => (path: p, mvid: Guard.ManagedMvid(p))).Where(p => p.mvid is not null)
            .ToDictionary(p => p.path, p => p.mvid!);
        return new Snapshot(sources, files, runnerManaged, bindings);
    }

    private static Outputs PrepareOutputs(string prefix)
    {
        var output = new Outputs(prefix + "-manifest.json", prefix + "-audit.json", prefix + "-restoration.json", prefix + "-tunit.stdout.txt", prefix + "-tunit.stderr.txt", prefix + "-process-tree.json");
        string[] receipts = [output.Manifest, output.Audit, output.Restoration, output.Stdout, output.Stderr, output.ProcessTree,
            output.Audit + ".candidate.json", output.Audit + ".candidate.json.provenance.json", output.Audit + ".frozen-verification.json"];
        Guard.Require(!receipts.Any(File.Exists), "Fresh complete receipt prefix required.");
        Directory.CreateDirectory(Path.GetDirectoryName(prefix)!);
        return output;
    }

    private static string SaveManifest(Inputs input, string path, Snapshot before)
    {
        Guard.Save(path, new
        {
            scope = "Actual product unchanged frozen 200-case public observation replay; canonical genuine corpus is 110 successes/90 observed API failures.",
            actor = input.Actor, runner = input.Runner, fixtures = input.Fixtures, harness = input.Harness, product = input.Product,
            fixedFileListSha256 = Frozen.FileListHash, fixedOwnerListSha256 = Frozen.OwnerListHash,
            sourceFiles = before.Sources, bindings = before.Bindings, runnerManaged = before.RunnerManaged, files = before.Files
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
        var watchdog = Stopwatch.StartNew();
        do { CaptureProcessTree(child.Id, processes, diagnostics); }
        while (!child.WaitForExit(10) && watchdog.ElapsedMilliseconds < 180000);
        bool timedOut = !child.HasExited;
        if (timedOut) { child.Kill(true); child.WaitForExit(); }
        WriteText(output.Stdout, stdout.GetAwaiter().GetResult());
        WriteText(output.Stderr, stderr.GetAwaiter().GetResult());
        var artifacts = ObservationFiles(output).Where(File.Exists).ToDictionary(p => p, Guard.Hash);
        Guard.Save(output.ProcessTree, new
        {
            launcherProcessId = Environment.ProcessId, launchedProcessId = child.Id,
            bootId = File.ReadAllText("/proc/sys/kernel/random/boot_id").Trim(),
            manifestSha256 = Guard.Hash(output.Manifest), processes = processes.Values.ToArray(), artifacts, diagnostics,
            scope = "Launcher captured live kernel PID/PPID/start-time chains, command arguments and only the two receipt environment bindings. Missing or reused process identities fail closed."
        });
        return new ProcessResult(child.Id, child.ExitCode, timedOut, processes.Values.ToArray(), artifacts, Guard.Hash(output.ProcessTree));
    }

    private static void CaptureProcessTree(int rootId, Dictionary<(int, long), ProcessWitness> processes, Dictionary<int, string> diagnostics)
    {
        // Enumerate kernel PPIDs directly: task/children discovery can miss a child when its creating thread exits.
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
            if (process is null)
            {
                diagnostics[id] = diagnostics.GetValueOrDefault(id) + " kernelStat=" + candidate.Stat.Trim();
                return;
            }
            if (process.ParentId != candidate.ParentId || process.StartTicks != candidate.StartTicks
                || processes.Keys.Any(k => k.Item1 == id && k.Item2 != process.StartTicks)) return;
            processes[(id, process.StartTicks)] = process with { ParentStartTicks = parentStartTicks };
            foreach (var descendant in candidates.Where(p => p.Value.ParentId == id))
                Capture(descendant.Key, id, process.StartTicks);
        }
        Capture(rootId, Environment.ProcessId, null);
    }

    private static ProcessWitness? ReadProcess(int id, Dictionary<int, string> diagnostics)
    {
        try
        {
            string stat = File.ReadAllText($"/proc/{id}/stat");
            string[] fields = stat[(stat.LastIndexOf(')') + 2)..].Split(' ', StringSplitOptions.RemoveEmptyEntries);
            int parentId = int.Parse(fields[1]);
            long startTicks = long.Parse(fields[19]);
            string[] arguments = File.ReadAllText($"/proc/{id}/cmdline").Split('\0', StringSplitOptions.RemoveEmptyEntries);
            string[] environment = File.ReadAllText($"/proc/{id}/environ").Split('\0', StringSplitOptions.RemoveEmptyEntries);
            string? Binding(string key) => environment.SingleOrDefault(e => e.StartsWith(key + "=", StringComparison.Ordinal))?[(key.Length + 1)..];
            string? executable = File.ResolveLinkTarget($"/proc/{id}/exe", true)?.FullName;
            string verify = File.ReadAllText($"/proc/{id}/stat");
            string[] final = verify[(verify.LastIndexOf(')') + 2)..].Split(' ', StringSplitOptions.RemoveEmptyEntries);
            if (int.Parse(final[1]) != parentId || long.Parse(final[19]) != startTicks) return null;
            return new ProcessWitness(id, parentId, startTicks, null, DateTimeOffset.UtcNow, stat, arguments, executable,
                Binding("XAMLOBJECTWRITER_V198_MANIFEST"), Binding("XAMLOBJECTWRITER_V198_OUTPUT"));
        }
        catch (IOException error) { diagnostics[id] = error.ToString(); return null; }
        catch (UnauthorizedAccessException error) { diagnostics[id] = error.ToString(); return null; }
    }

    private static ProcessStartInfo CreateStartInfo(Inputs input, Outputs output)
    {
        var start = new ProcessStartInfo(Environment.ProcessPath!) { WorkingDirectory = input.Product, RedirectStandardOutput = true, RedirectStandardError = true };
        start.ArgumentList.Add(Path.Combine(input.Runner, "XamlObjectWriterFocusedV198.dll"));
        foreach (string option in input.Options) start.ArgumentList.Add(option);
        start.Environment["XAMLOBJECTWRITER_V198_MANIFEST"] = output.Manifest;
        start.Environment["XAMLOBJECTWRITER_V198_OUTPUT"] = output.Audit;
        start.Environment["COMPlus_ReadyToRun"] = "0";
        start.Environment["DOTNET_PROCESSOR_COUNT"] = "2";
        return start;
    }

    private static void WriteText(string path, string text)
    {
        using var stream = new FileStream(path, FileMode.CreateNew);
        using var writer = new StreamWriter(stream);
        writer.Write(text);
    }

    private static bool BindingsRestored(IEnumerable<Binding> bindings) => bindings.All(b =>
        File.Exists(b.runtime) && File.ReadAllBytes(b.source).AsSpan().SequenceEqual(File.ReadAllBytes(b.runtime))
        && Guard.Hash(b.runtime) == b.sha256 && (b.mvid is null || Guard.Mvid(b.runtime) == b.mvid));

    private static void VerifyRestoration(Inputs input, Outputs output, Snapshot before, ProcessResult child, string manifestHash)
    {
        var final = Guard.Inventory(input.Roots);
        var finalSources = Sources(input, false);
        bool unchanged = Guard.Same(before.Files, final), sourceUnchanged = Guard.Same(before.Sources, finalSources);
        bool manifestUnchanged = Guard.Hash(output.Manifest) == manifestHash, bindingsRestored = BindingsRestored(before.Bindings);
        bool runnerRestored = before.RunnerManaged.All(p => File.Exists(p.Key) && Guard.Mvid(p.Key) == p.Value);
        var observations = VerifyObservations(input, output, child, manifestHash);
        Guard.Save(output.Restoration, new
        {
            child.ExitCode, timedOut = child.TimedOut, unchanged, sourceUnchanged, manifestUnchanged, bindingsRestored, runnerRestored,
            allObservations = observations.Passed, comparison = observations.Comparison, auditError = observations.Error,
            launchedProcessId = child.Id, collectorProcessId = observations.CollectorProcessId,
            processTreeReceipt = output.ProcessTree, processTreeSha256 = child.ProcessTreeSha256,
            files = final, sourceFiles = finalSources,
            restoredBindings = before.Bindings.Select(b => new { b.runtime, exists = File.Exists(b.runtime), sha256 = File.Exists(b.runtime) ? Guard.Hash(b.runtime) : null, mvid = File.Exists(b.runtime) && b.mvid is not null ? Guard.Mvid(b.runtime) : null })
        });
        Guard.Require(unchanged && sourceUnchanged && manifestUnchanged && bindingsRestored && runnerRestored, "Post-collection full recursive inventory/source/manifest/full byte/SHA/MVID restoration failed.");
        Guard.Require(!child.TimedOut, "180-second whole collector process-tree watchdog expired.");
        Guard.Require(observations.Passed, "Exact 200 unique ordered observations with all structured values matching and 110 successes/90 expected API failures required; process exit alone insufficient.");
        Guard.Require(child.ExitCode == 0, "TUnit/collector failed.");
        Console.WriteLine("200 unique ordered cases; 110 successes; 90 expected API failures; frozen and independent projections exact; process lineage proven; all bytes restored.");
    }

    private static string[] ObservationFiles(Outputs output) =>
        [output.Audit, output.Audit + ".candidate.json", output.Audit + ".candidate.json.provenance.json", output.Audit + ".frozen-verification.json"];

    private static ObservationResult VerifyObservations(Inputs input, Outputs output, ProcessResult child, string manifestHash)
    {
        Projection.Result? comparison = null;
        int? collectorProcessId = null;
        try
        {
            Guard.Require(child.Artifacts.Count == 4 && child.Artifacts.All(p => File.Exists(p.Key) && Guard.Hash(p.Key) == p.Value)
                && Guard.Hash(output.ProcessTree) == child.ProcessTreeSha256, "Parent-owned process receipt and all four complete observation file hashes required.");
            using var audit = JsonDocument.Parse(File.ReadAllText(output.Audit));
            using var frozenResult = JsonDocument.Parse(File.ReadAllText(output.Audit + ".frozen-verification.json"));
            comparison = Projection.Evaluate(Path.Combine(input.Fixtures, "genuine-final.json.gz"), output.Audit + ".candidate.json", Path.Combine(input.Fixtures, "expected-case-ids.json"));
            collectorProcessId = audit.RootElement.GetProperty("processId").GetInt32();
            Guard.Require(OwnsCollector(input, output, child, collectorProcessId.Value), "Audit PID must identify the independently observed actual runner in the launched process tree.");
            bool passed = audit.RootElement.GetProperty("passed").GetBoolean() && audit.RootElement.GetProperty("manifestSha256").GetString() == manifestHash
                && frozenResult.RootElement.GetProperty("Pass").GetBoolean() && comparison.pass && comparison.countProof;
            return new ObservationResult(passed, comparison, null, collectorProcessId);
        }
        catch (Exception error) { return new ObservationResult(false, comparison, error.ToString(), collectorProcessId); }
    }

    private static bool OwnsCollector(Inputs input, Outputs output, ProcessResult child, int collectorProcessId)
    {
        var matches = child.Processes.Where(p => p.Id == collectorProcessId).ToArray();
        if (matches.Length != 1) return false;
        var process = matches[0];
        string host = File.ResolveLinkTarget(Environment.ProcessPath!, true)?.FullName ?? Path.GetFullPath(Environment.ProcessPath!);
        if (process.Manifest != output.Manifest || process.Output != output.Audit || process.Executable != host
            || process.Arguments.Count(a => a == Path.Combine(input.Runner, "XamlObjectWriterFocusedV198.dll")) != 1) return false;
        var seen = new HashSet<int>();
        while (seen.Add(process.Id))
        {
            if (process.Id == child.Id) return process.ParentId == Environment.ProcessId && process.ParentStartTicks is null;
            var parents = child.Processes.Where(p => p.Id == process.ParentId && p.StartTicks == process.ParentStartTicks).ToArray();
            if (parents.Length != 1 || parents[0].StartTicks > process.StartTicks) return false;
            process = parents[0];
        }
        return false;
    }

    private sealed record Inputs(string Actor, string Runner, string Fixtures, string Harness, string Product, string Prefix, string[] Options)
    {
        internal string[] Roots => [Actor, Runner, Fixtures];
    }
    private sealed record Binding(string source, string runtime, string sha256, string? mvid);
    private sealed record Snapshot(Dictionary<string, string> Sources, Dictionary<string, string> Files, Dictionary<string, string> RunnerManaged, List<Binding> Bindings);
    private sealed record Outputs(string Manifest, string Audit, string Restoration, string Stdout, string Stderr, string ProcessTree);
    private sealed record ProcessWitness(int Id, int ParentId, long StartTicks, long? ParentStartTicks, DateTimeOffset ObservedUtc,
        string KernelStat, string[] Arguments, string? Executable, string? Manifest, string? Output);
    private sealed record ProcessResult(int Id, int ExitCode, bool TimedOut, ProcessWitness[] Processes, Dictionary<string, string> Artifacts, string ProcessTreeSha256);
    private sealed record ObservationResult(bool Passed, Projection.Result? Comparison, string? Error, int? CollectorProcessId);
}
