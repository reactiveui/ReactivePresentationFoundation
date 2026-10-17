using System.Diagnostics;
using System.Text.Json;
using System.Text.Json.Nodes;

Launcher.Run(args);

internal static class Launcher
{
    internal static void Run(string[] args)
    {
        var input = ParseInputs(args);
        ValidateDirectories(input);
        ValidateOptions(input);
        Frozen.Verify(input.Fixtures);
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

    private static void ValidateDirectories(Inputs input)
    {
        Guard.Require(Path.GetFileNameWithoutExtension(Environment.ProcessPath) == "dotnet", "Invoke launcher with dotnet; apphost dispatch is forbidden.");
        var roots = input.Roots;
        for (int i = 0; i < roots.Length; i++)
            for (int j = i + 1; j < roots.Length; j++)
                Guard.Require(!Guard.Under(roots[i], roots[j]) && !Guard.Under(roots[j], roots[i]), "Actor/runner/fixture trees must be independent and non-nested.");
        Guard.Require(!roots.Any(r => Guard.Under(r, input.Product) || Guard.Under(r, input.Harness)), "Actor/runner/fixture trees must be external to product/harness.");
        External(input, input.Prefix);
        External(input, Path.GetDirectoryName(System.Reflection.Assembly.GetExecutingAssembly().Location)!);
    }

    private static void External(Inputs input, string path) => Guard.Require(Path.IsPathFullyQualified(path)
        && !input.Roots.Append(input.Product).Append(input.Harness).Any(r => Guard.Under(Path.GetFullPath(path), r)),
        "Results/receipts must use external absolute paths: " + path);

    private static void ValidateOptions(Inputs input)
    {
        for (int i = 0; i < input.Options.Length; i++)
        {
            string option = input.Options[i];
            if (option == "--coverage") continue;
            Guard.Require(option is "--results-directory" or "--coverage-output" or "--coverage-output-format", "Unsupported option; complete unfiltered collection required: " + option);
            Guard.Require(++i < input.Options.Length, "Missing option value: " + option);
            if (option == "--coverage-output-format")
                Guard.Require(input.Options[i] == "cobertura", "One unfiltered Cobertura report required.");
            else External(input, input.Options[i]);
        }
    }

    private static void ValidateActor(string actor)
    {
        foreach (string name in Frozen.Actors)
            Guard.Require(File.Exists(Path.Combine(actor, name + ".dll")), "Actual actor dependency required: " + name);
        Guard.Pair(Path.Combine(actor, "System.Xaml.dll"), Path.Combine(actor, "System.Xaml.pdb"));
        Guard.Require(Guard.Hash(Path.Combine(actor, "System.Xaml.dll")) != "dba0b135a53a2c7381bc36ad4d714ff4ecd88713127cdb2040b9d455ec921c48"
            && Guard.Hash(Path.Combine(actor, "WindowsBase.dll")) != "1bbb63072d40ee2c40792b20866742fed08283ef5484b1e344c4f24c3caac713", "Official genuine desktop assemblies cannot be actual actor implementations.");
        Guard.Require(!Directory.GetFiles(actor, "XamlServicesParity*.dll", SearchOption.AllDirectories).Any(), "Frozen caller must remain in separate fixtures.");
    }

    private static List<Binding> BindRuntime(Inputs input)
    {
        var bindings = new List<Binding>();
        foreach (string file in Directory.GetFiles(input.Actor, "*", SearchOption.AllDirectories))
            Bind(bindings, file, Path.Combine(input.Runner, Path.GetRelativePath(input.Actor, file)));
        foreach (string file in Frozen.CallerFiles)
            Bind(bindings, Path.Combine(input.Fixtures, "callers", file), Path.Combine(input.Runner, file));
        return bindings;
    }

    private static void Bind(List<Binding> bindings, string source, string runtime)
    {
        Guard.Require(File.Exists(runtime) && File.ReadAllBytes(source).AsSpan().SequenceEqual(File.ReadAllBytes(runtime))
            && Guard.Hash(source) == Guard.Hash(runtime), "Pre-collection complete bytes/SHA mismatch: " + runtime);
        string? mvid = Guard.ManagedMvid(source);
        Guard.Require(mvid is null || Guard.Mvid(runtime) == mvid, "Pre-collection MVID mismatch: " + runtime);
        Guard.Require(!bindings.Any(b => b.runtime == runtime), "Actor/fixture runtime file collision: " + runtime);
        bindings.Add(new(source, runtime, Guard.Hash(source), mvid));
    }

    private static void ValidateDependencies(Inputs input)
    {
        using var deps = JsonDocument.Parse(File.ReadAllText(Path.Combine(input.Runner, "XamlServicesFocusedV198.deps.json")));
        var assets = deps.RootElement.GetProperty("targets").EnumerateObject().SelectMany(t => t.Value.EnumerateObject())
            .Where(l => l.Value.TryGetProperty("runtime", out _)).SelectMany(l => l.Value.GetProperty("runtime").EnumerateObject())
            .Select(a => Path.GetFileName(a.Name)).ToHashSet(StringComparer.Ordinal);
        var managed = Directory.GetFiles(input.Actor, "*.dll", SearchOption.AllDirectories).Where(p => Guard.ManagedMvid(p) is not null);
        foreach (string dll in managed.Select(p => Path.GetFileName(p)!).Concat(Frozen.CallerFiles.Where(f => f.EndsWith(".dll", StringComparison.Ordinal))))
            Guard.Require(assets.Contains(dll), "Every actor/caller/helper DLL requires an explicit private Focused.deps runtime reference: " + dll);
    }

    private static Dictionary<string, string> Sources(Inputs input)
    {
        var sources = Directory.GetFiles(input.Harness, "*", SearchOption.AllDirectories).Where(p => !p.Contains("/bin/", StringComparison.Ordinal)
            && !p.Contains("/obj/", StringComparison.Ordinal) && !p.Contains("/records/", StringComparison.Ordinal));
        string[] required = [Path.Combine(input.Product, "src/RPF.System.Xaml/XamlServices.cs"), Path.Combine(input.Product, "src/RPF.System.Xaml/XamlWriter.cs")];
        Guard.Require(required.All(File.Exists), "Actual activated XamlServices/XamlWriter source files required. HOLD until the real ObjectWriter is ready.");
        var productSources = Directory.GetFiles(Path.Combine(input.Product, "src"), "*", SearchOption.AllDirectories)
            .Where(p => !p.Contains("/bin/", StringComparison.Ordinal) && !p.Contains("/obj/", StringComparison.Ordinal));
        return sources.Concat(productSources).Order(StringComparer.Ordinal).ToDictionary(p => p, Guard.Hash);
    }

    private static Snapshot Capture(Inputs input, List<Binding> bindings)
    {
        var assemblies = Directory.GetFiles(input.Runner, "*.dll", SearchOption.AllDirectories)
            .Select(p => (path: p, mvid: Guard.ManagedMvid(p))).Where(p => p.mvid is not null)
            .OrderBy(p => p.path, StringComparer.Ordinal).ToDictionary(p => p.path, p => p.mvid!);
        return new Snapshot(Sources(input), Guard.Inventory(input.Roots), assemblies, bindings);
    }

    private static Outputs PrepareOutputs(string prefix)
    {
        var output = new Outputs(prefix + "-manifest.json", prefix + "-audit.json", prefix + "-restoration.json",
            prefix + "-tunit.stdout.txt", prefix + "-tunit.stderr.txt", prefix + "-process-tree.json");
        string[] paths = [output.Manifest, output.Audit, output.Restoration, output.Stdout, output.Stderr,
            output.Audit + ".actual.json", output.Audit + ".comparison.json", output.Audit + ".collector.stdout.txt", output.ProcessTree];
        Guard.Require(!paths.Any(File.Exists), "Fresh external receipt prefix required.");
        Directory.CreateDirectory(Path.GetDirectoryName(prefix)!);
        return output;
    }

    private static string SaveManifest(Inputs input, string path, Snapshot before)
    {
        Guard.Save(path, new
        {
            scope = "Actual-product unchanged frozen public 151-row XamlServices collector; 87 successes and 64 expected failures. Five independent product coverage probes are separate.",
            actor = input.Actor, runner = input.Runner, fixtures = input.Fixtures, harness = input.Harness, product = input.Product,
            fixtureManifestSha256 = Frozen.ManifestSha, sourceFiles = before.Sources, bindings = before.Bindings,
            runtimeAssemblies = before.RuntimeAssemblies, files = before.Files
        });
        return Guard.Hash(path);
    }

    private static ProcessResult Collect(Inputs input, Outputs output)
    {
        Guard.Require(OperatingSystem.IsLinux(), "Independent live /proc process ownership capture requires Linux.");
        var start = CreateStartInfo(input, output);
        using var child = Process.Start(start)!;
        var stdout = child.StandardOutput.ReadToEndAsync();
        var stderr = child.StandardError.ReadToEndAsync();
        var processes = new Dictionary<(int, long), ProcessWitness>();
        var diagnostics = new Dictionary<int, string>();
        var watchdog = Stopwatch.StartNew();
        do { CaptureProcessTree(child.Id, processes, diagnostics); }
        while (!child.WaitForExit(10) && watchdog.ElapsedMilliseconds < 180000);
        bool timedOut = !child.HasExited;
        if (timedOut)
        {
            child.Kill(true);
            child.WaitForExit();
        }
        WriteText(output.Stdout, stdout.GetAwaiter().GetResult());
        WriteText(output.Stderr, stderr.GetAwaiter().GetResult());
        var artifacts = new[] { output.Audit, output.Audit + ".actual.json", output.Audit + ".comparison.json" }
            .Where(File.Exists).ToDictionary(p => p, Guard.Hash);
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
                Binding("XAML_SERVICES_V198_MANIFEST"), Binding("XAML_SERVICES_V198_OUTPUT"));
        }
        catch (IOException error) { diagnostics[id] = error.ToString(); return null; }
        catch (UnauthorizedAccessException error) { diagnostics[id] = error.ToString(); return null; }
    }

    private static ProcessStartInfo CreateStartInfo(Inputs input, Outputs output)
    {
        var start = new ProcessStartInfo(Environment.ProcessPath!) { WorkingDirectory = input.Product, RedirectStandardOutput = true, RedirectStandardError = true };
        start.ArgumentList.Add(Path.Combine(input.Runner, "XamlServicesFocusedV198.dll"));
        foreach (string option in input.Options) start.ArgumentList.Add(option);
        start.Environment["XAML_SERVICES_V198_MANIFEST"] = output.Manifest;
        start.Environment["XAML_SERVICES_V198_OUTPUT"] = output.Audit;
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

    private static bool BindingsRestored(IEnumerable<Binding> bindings) => bindings.All(b => File.Exists(b.runtime)
        && File.ReadAllBytes(b.source).AsSpan().SequenceEqual(File.ReadAllBytes(b.runtime)) && Guard.Hash(b.runtime) == b.sha256
        && (b.mvid is null || Guard.Mvid(b.runtime) == b.mvid));

    private static void VerifyRestoration(Inputs input, Outputs output, Snapshot before, ProcessResult child, string manifestHash)
    {
        var final = Guard.Inventory(input.Roots);
        var finalSources = Sources(input);
        bool unchanged = Guard.Same(before.Files, final), sourceUnchanged = Guard.Same(before.Sources, finalSources);
        bool manifestUnchanged = Guard.Hash(output.Manifest) == manifestHash, bindingsRestored = BindingsRestored(before.Bindings);
        bool runnerMvidRestored = before.RuntimeAssemblies.All(b => File.Exists(b.Key) && Guard.Mvid(b.Key) == b.Value);
        var proof = VerifyObservations(input, output, child, manifestHash);
        Guard.Save(output.Restoration, new
        {
            child.ExitCode, timedOut = child.TimedOut, unchanged, sourceUnchanged, manifestUnchanged, bindingsRestored,
            runnerMvidRestored, allObservations = proof.Passed, proofFailure = proof.Error, files = final, sourceFiles = finalSources,
            launchedProcessId = child.Id, collectorProcessId = proof.CollectorProcessId,
            processTreeReceipt = output.ProcessTree, processTreeSha256 = child.ProcessTreeSha256,
            restoredBindings = before.Bindings.Select(b => new { b.source, b.runtime, sha256 = Guard.Hash(b.runtime), mvid = b.mvid is null ? null : Guard.Mvid(b.runtime) })
        });
        Guard.Require(unchanged && sourceUnchanged && manifestUnchanged && bindingsRestored && runnerMvidRestored, "Full post-collection recursive file/source/manifest/complete-byte/SHA/MVID restoration failed.");
        Frozen.Verify(input.Fixtures);
        Guard.Require(!child.TimedOut, "180-second whole collector process-tree watchdog expired.");
        Guard.Require(proof.Passed, "Exact 151-case unique-ID/full recursive observation proof missing; process exit alone never establishes success.");
        Guard.Require(child.ExitCode == 0, "TUnit/collector failed.");
        Console.WriteLine("Restored every guarded file and source; all 151 unique canonical observations and five independent coverage probes passed.");
    }

    private static ObservationResult VerifyObservations(Inputs input, Outputs output, ProcessResult child, string manifestHash)
    {
        try
        {
            Guard.Require(child.Artifacts.Count == 3 && child.Artifacts.All(p => File.Exists(p.Key) && Guard.Hash(p.Key) == p.Value)
                && Guard.Hash(output.ProcessTree) == child.ProcessTreeSha256, "Parent-owned process receipt and all three observation file hashes required.");
            bool passed = CompareObservations(input, output, child, manifestHash, out int collectorProcessId);
            return new ObservationResult(passed, null, collectorProcessId);
        }
        catch (Exception error) { return new ObservationResult(false, error.ToString(), null); }
    }

    private static bool CompareObservations(Inputs input, Outputs output, ProcessResult child, string manifestHash, out int collectorProcessId)
    {
        using var audit = JsonDocument.Parse(File.ReadAllText(output.Audit));
        using var actual = JsonDocument.Parse(File.ReadAllText(output.Audit + ".actual.json"));
        Frozen.ValidateRows(input.Fixtures, actual.RootElement);
        using var comparison = JsonDocument.Parse(File.ReadAllText(output.Audit + ".comparison.json"));
        var a = audit.RootElement;
        var proof = a.GetProperty("replay");
        var c = comparison.RootElement;
        collectorProcessId = a.GetProperty("processId").GetInt32();
        Guard.Require(proof.GetProperty("processId").GetInt32() == collectorProcessId
            && JsonElement.DeepEquals(proof, c.GetProperty("proof")) && OwnsCollector(input, output, child, collectorProcessId),
            "Own audit/comparison PID must identify the exact independently observed runner in the launched process tree.");
        var ids = proof.GetProperty("ids").EnumerateArray().Select(i => i.GetString()!).ToArray();
        var observations = c.GetProperty("observations").EnumerateArray().ToArray();
        return a.GetProperty("passed").GetBoolean() && a.GetProperty("manifestSha256").GetString() == manifestHash
            && ExactCounts(proof, ids, input.Fixtures) && observations.Length == 151
            && observations.Select(o => o.GetProperty("Id").GetString()!).SequenceEqual(ids)
            && JsonNode.DeepEquals(JsonNode.Parse(c.GetProperty("observations").GetRawText()), JsonNode.Parse(actual.RootElement.GetProperty("Rows").GetRawText()))
            && c.GetProperty("stableDifferences").GetArrayLength() == 0 && c.GetProperty("proof").GetProperty("passed").GetBoolean()
            && ExactProbes(a.GetProperty("probes"));
    }

    private static bool ExactCounts(JsonElement proof, string[] ids, string fixtures) => proof.GetProperty("complete").GetBoolean()
        && proof.GetProperty("passed").GetBoolean() && proof.GetProperty("rows").GetInt32() == 151
        && proof.GetProperty("uniqueIds").GetInt32() == 151 && proof.GetProperty("success").GetInt32() == 87
        && proof.GetProperty("expectedFailure").GetInt32() == 64 && proof.GetProperty("stableDifferenceCount").GetInt32() == 0
        && ids.Length == 151 && ids.Distinct(StringComparer.Ordinal).Count() == 151 && ids.SequenceEqual(Frozen.ExpectedIds(fixtures));

    private static bool ExactProbes(JsonElement probes)
    {
        string[] expected = ["actual.save.empty-filename", "actual.transform.no-line-interfaces", "actual.transform.no-consumer-interface",
            "actual.transform.zero-line", "actual.transform.consumer-declines"];
        return probes.GetProperty("count").GetInt32() == 5 && probes.GetProperty("passed").GetBoolean()
            && probes.GetProperty("ids").EnumerateArray().Select(i => i.GetString()).SequenceEqual(expected);
    }

    private static bool OwnsCollector(Inputs input, Outputs output, ProcessResult child, int collectorProcessId)
    {
        var matches = child.Processes.Where(p => p.Id == collectorProcessId).ToArray();
        if (matches.Length != 1) return false;
        var process = matches[0];
        string host = File.ResolveLinkTarget(Environment.ProcessPath!, true)?.FullName ?? Path.GetFullPath(Environment.ProcessPath!);
        if (process.Manifest != output.Manifest || process.Output != output.Audit || process.Executable != host
            || process.Arguments.Count(a => a == Path.Combine(input.Runner, "XamlServicesFocusedV198.dll")) != 1) return false;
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
    private sealed record Snapshot(Dictionary<string, string> Sources, Dictionary<string, string> Files, Dictionary<string, string> RuntimeAssemblies, List<Binding> Bindings);
    private sealed record Outputs(string Manifest, string Audit, string Restoration, string Stdout, string Stderr, string ProcessTree);
    private sealed record ProcessWitness(int Id, int ParentId, long StartTicks, long? ParentStartTicks, DateTimeOffset ObservedUtc,
        string KernelStat, string[] Arguments, string? Executable, string? Manifest, string? Output);
    private sealed record ProcessResult(int Id, int ExitCode, bool TimedOut, ProcessWitness[] Processes,
        Dictionary<string, string> Artifacts, string ProcessTreeSha256);
    private sealed record ObservationResult(bool Passed, string? Error, int? CollectorProcessId);
}
