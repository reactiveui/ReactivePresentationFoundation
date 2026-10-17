using System.Diagnostics;
using System.Reflection;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Xml.Linq;

Launcher.Run(args);

internal static class Launcher
{
    internal static void Run(string[] args)
    {
        var input = ParseInputs(args);
        ValidateOptions(input);
        ValidateDirectories(input);
        Frozen.Verify(input.Fixtures);
        var managed = ValidateActor(input.Actor);
        ValidatePrivateReferences(input.References, managed);
        ValidateReferencePins(input.References, managed);
        var bindings = BindRuntime(input);
        ValidateDependencies(input, managed);
        var before = Capture(input, bindings);
        var output = PrepareOutputs(input.Prefix);
        string manifestHash = SaveManifest(input, output.Manifest, before);
        var child = Collect(input, output);
        VerifyRestoration(input, output, before, child, manifestHash);
    }

    private static Inputs ParseInputs(string[] args)
    {
        if (args.Length < 8)
            throw new ArgumentException("Launcher ACTOR RUNNER FIXTURES HARNESS PRODUCT_REPO ACTOR_REFERENCES_PROPS FRESH_EXTERNAL_PREFIX FRESH_RESULTS_DIR [unfiltered coverage options]");
        return new Inputs(Path.GetFullPath(args[0]), Path.GetFullPath(args[1]),
            Path.GetFullPath(args[2]), Path.GetFullPath(args[3]), Path.GetFullPath(args[4]),
            Path.GetFullPath(args[5]), Path.GetFullPath(args[6]), Path.GetFullPath(args[7]), args.Skip(8).ToArray());
    }

    private static void ValidateOptions(Inputs input)
    {
        for (int i = 0; i < input.Options.Length; i++)
        {
            if (input.Options[i] == "--coverage") continue;
            Guard.Require(input.Options[i] is "--coverage-output-format" or "--coverage-output", "Only unfiltered coverage output options are permitted.");
            Guard.Require(++i < input.Options.Length, "Missing coverage option value.");
            if (input.Options[i - 1] == "--coverage-output-format")
                Guard.Require(input.Options[i] == "cobertura", "Only unfiltered Cobertura output supported.");
            else
                Guard.Require(Guard.Under(Path.GetFullPath(input.Options[i]), input.Results), "Coverage output must live in independent results.");
        }
    }

    private static void ValidateDirectories(Inputs input)
    {
        var roots = input.Roots;
        for (int i = 0; i < roots.Length; i++)
            for (int j = i + 1; j < roots.Length; j++)
                Guard.Require(!Guard.Under(roots[i], roots[j]) && !Guard.Under(roots[j], roots[i]), "Actor/runner/fixtures must be independent non-nested trees.");
        Guard.Require(!roots.Any(r => Guard.Under(r, input.Product) || Guard.Under(r, input.Harness)), "Actor/runner/fixtures must be external to source.");
        var allRoots = roots.Append(input.Product).Append(input.Harness).ToArray();
        Guard.Require(!allRoots.Any(r => Guard.Under(input.Prefix, r) || Guard.Under(input.Results, r)), "Receipts and results must be external.");
        Guard.Require(!allRoots.Any(r => Guard.Under(r, input.Results)), "Results must not contain actor/runner/fixtures/source trees.");
        Guard.Require(!Guard.Under(input.Prefix, input.Results) && !Guard.Under(input.Results, Path.GetDirectoryName(input.Prefix)!), "Results/receipt directories must be independent.");
        Guard.Require(!Directory.Exists(input.Results), "Fresh independent results directory required.");
    }

    private static string[] ValidateActor(string actor)
    {
        foreach (string name in Frozen.Actors)
            Guard.Require(File.Exists(Path.Combine(actor, name + ".dll")), "Missing actual actor dependency: " + name);
        Guard.Pair(Path.Combine(actor, "System.Xaml.dll"), Path.Combine(actor, "System.Xaml.pdb"));
        string extensions = Path.Combine(actor, "System.Windows.Extensions.dll");
        Guard.Require(AssemblyName.GetAssemblyName(extensions).FullName == Frozen.ExtensionsIdentity && Guard.Hash(extensions) == Frozen.ExtensionsSha, "Full genuine net10 Windows Extensions identity/hash required.");
        Guard.Require(!Directory.GetFiles(actor, Frozen.Name + "*").Any(), "Frozen caller belongs only in independent fixtures.");
        return Directory.GetFiles(actor, "*.dll", SearchOption.AllDirectories).Where(p => Guard.ManagedMvid(p) is not null).ToArray();
    }

    private static void ValidatePrivateReferences(string references, string[] managed)
    {
        var items = XDocument.Load(references).Descendants("Reference").ToArray();
        Guard.Require(items.Length == managed.Length, "ALL managed actor DLLs require one explicit private reference each.");
        foreach (string path in managed)
        {
            var matches = items.Where(r => r.Element("HintPath")?.Value == path).ToArray();
            Guard.Require(matches.Length == 1 && matches[0].Attribute("Include")?.Value == AssemblyName.GetAssemblyName(path).FullName && matches[0].Element("Private")?.Value == "true", "Explicit full-identity Private reference missing: " + path);
        }
    }

    private static void ValidateReferencePins(string references, string[] managed)
    {
        using var identity = JsonDocument.Parse(File.ReadAllText(references + ".identities.json"));
        var pins = identity.RootElement.EnumerateArray().ToArray();
        Guard.Require(pins.Length == managed.Length, "Reference identity pin count mismatch.");
        foreach (string path in managed)
        {
            var pin = pins.Single(p => p.GetProperty("path").GetString() == path);
            Guard.Require(pin.GetProperty("identity").GetString() == AssemblyName.GetAssemblyName(path).FullName && pin.GetProperty("sha256").GetString() == Guard.Hash(path) && pin.GetProperty("mvid").GetString() == Guard.Mvid(path), "Actor reference identity/hash/MVID changed.");
        }
    }

    private static List<Binding> BindRuntime(Inputs input)
    {
        var bindings = new List<Binding>();
        foreach (string source in Directory.GetFiles(input.Actor, "*", SearchOption.AllDirectories))
            bindings.Add(Bind(source, Path.Combine(input.Runner, Path.GetRelativePath(input.Actor, source))));
        foreach (string file in Frozen.CallerFiles)
            bindings.Add(Bind(Path.Combine(input.Fixtures, "callers", file), Path.Combine(input.Runner, file)));
        return bindings;
    }

    private static Binding Bind(string source, string runtime)
    {
        Guard.Require(File.Exists(runtime) && File.ReadAllBytes(source).AsSpan().SequenceEqual(File.ReadAllBytes(runtime)) && Guard.Hash(source) == Guard.Hash(runtime), "Prelaunch complete byte/SHA mismatch: " + runtime);
        string? mvid = Guard.ManagedMvid(source);
        Guard.Require(mvid is null || Guard.Mvid(runtime) == mvid, "Prelaunch managed MVID mismatch.");
        return new Binding(source, runtime, Guard.Hash(source), mvid);
    }

    private static void ValidateDependencies(Inputs input, string[] managed)
    {
        using var deps = JsonDocument.Parse(File.ReadAllText(Path.Combine(input.Runner, "XamlAmbientAccessFocusedV208.deps.json")));
        var assets = deps.RootElement.GetProperty("targets").EnumerateObject()
            .SelectMany(t => t.Value.EnumerateObject()).Where(l => l.Value.TryGetProperty("runtime", out _))
            .SelectMany(l => l.Value.GetProperty("runtime").EnumerateObject())
            .Select(a => Path.GetFileName(a.Name)).ToHashSet(StringComparer.Ordinal);
        foreach (string path in managed.Append(Path.Combine(input.Fixtures, "callers", Frozen.Name + ".dll")))
            Guard.Require(assets.Contains(Path.GetFileName(path)), "Managed actor/caller missing from explicit Focused.deps runtime assets: " + path);
    }

    private static Dictionary<string, string> Sources(Inputs input)
    {
        var productSources = Directory.GetFiles(Path.Combine(input.Product, "src/RPF.System.Xaml"), "*.cs", SearchOption.AllDirectories)
            .Where(p => !p.Contains("/bin/", StringComparison.Ordinal) && !p.Contains("/obj/", StringComparison.Ordinal)).ToArray();
        foreach (string name in new[] { "AmbientPropertyValue.cs", "IAmbientProvider.cs", "XamlAccessLevel.Forwarder.cs" })
            Guard.Require(productSources.Any(p => Path.GetFileName(p) == name), "Actual source file required: " + name);
        var harnessSources = Directory.GetFiles(input.Harness, "*", SearchOption.AllDirectories)
            .Where(p => !p.Contains("/bin/", StringComparison.Ordinal) && !p.Contains("/obj/", StringComparison.Ordinal) && !p.Contains("/records/", StringComparison.Ordinal));
        return harnessSources.Concat(productSources).Append(input.References).Append(input.References + ".identities.json")
            .Distinct().Order(StringComparer.Ordinal).ToDictionary(p => p, Guard.Hash);
    }

    private static Snapshot Capture(Inputs input, List<Binding> bindings)
    {
        var sources = Sources(input);
        var files = Guard.Inventory(input.Roots);
        var runnerManaged = Directory.GetFiles(input.Runner, "*.dll", SearchOption.AllDirectories)
            .Select(p => (path: p, mvid: Guard.ManagedMvid(p))).Where(p => p.mvid is not null)
            .ToDictionary(p => p.path, p => p.mvid!);
        return new Snapshot(sources, files, runnerManaged, bindings);
    }

    private static Outputs PrepareOutputs(string prefix)
    {
        var output = new Outputs(prefix + "-manifest.json", prefix + "-audit.json", prefix + "-restoration.json", prefix + "-tunit.stdout.txt", prefix + "-tunit.stderr.txt", prefix + "-process-tree.json");
        Guard.Require(!new[] { output.Manifest, output.Audit, output.Audit + ".actual.json", output.Audit + ".comparison.json", output.Restoration, output.Stdout, output.Stderr, output.ProcessTree }.Any(File.Exists), "Fresh receipt prefix required.");
        Directory.CreateDirectory(Path.GetDirectoryName(prefix)!);
        return output;
    }

    private static string SaveManifest(Inputs input, string path, Snapshot before)
    {
        Guard.Save(path, new
        {
            actor = input.Actor, runner = input.Runner, fixtures = input.Fixtures, harness = input.Harness,
            product = input.Product, references = input.References, results = input.Results,
            sourceFiles = before.Sources, bindings = before.Bindings, runnerManaged = before.RunnerManaged, files = before.Files,
            scope = "Full exact 41 genuine rows, 26 returns/15 throws; actual System.Xaml declarations and genuine forwarded external AccessLevel."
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
                Binding("AMBIENT_ACCESS_V208_MANIFEST"), Binding("AMBIENT_ACCESS_V208_OUTPUT"));
        }
        catch (IOException error) { diagnostics[id] = error.ToString(); return null; }
        catch (UnauthorizedAccessException error) { diagnostics[id] = error.ToString(); return null; }
    }

    private static ProcessStartInfo CreateStartInfo(Inputs input, Outputs output)
    {
        var start = new ProcessStartInfo(Environment.ProcessPath!) { WorkingDirectory = input.Product, RedirectStandardOutput = true, RedirectStandardError = true };
        start.ArgumentList.Add(Path.Combine(input.Runner, "XamlAmbientAccessFocusedV208.dll"));
        start.ArgumentList.Add("--results-directory");
        start.ArgumentList.Add(input.Results);
        foreach (string option in input.Options) start.ArgumentList.Add(option);
        start.Environment["AMBIENT_ACCESS_V208_MANIFEST"] = output.Manifest;
        start.Environment["AMBIENT_ACCESS_V208_OUTPUT"] = output.Audit;
        start.Environment["DOTNET_PROCESSOR_COUNT"] = "2";
        start.Environment.Remove("COMPlus_ReadyToRun");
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
        var finalSources = Sources(input);
        bool unchanged = Guard.Same(before.Files, final), sourceUnchanged = Guard.Same(before.Sources, finalSources);
        bool manifestUnchanged = Guard.Hash(output.Manifest) == manifestHash, bindingsRestored = BindingsRestored(before.Bindings);
        bool runnerRestored = before.RunnerManaged.All(p => Guard.Mvid(p.Key) == p.Value);
        var observations = VerifyObservations(input, output, child, manifestHash);
        bool allObservations = observations.Passed;
        string? observationError = observations.Error;
        Guard.Save(output.Restoration, new
        {
            child.ExitCode, timedOut = child.TimedOut, unchanged, sourceUnchanged, manifestUnchanged,
            bindingsRestored, runnerRestored, allObservations, observationError,
            launchedProcessId = child.Id, collectorProcessId = observations.CollectorProcessId,
            processTreeReceipt = output.ProcessTree, processTreeSha256 = child.ProcessTreeSha256,
            files = final, sourceFiles = finalSources
        });
        Guard.Require(unchanged && sourceUnchanged && manifestUnchanged && bindingsRestored && runnerRestored, "Full post-collection inventories/source/manifest/restored bytes/MVID failed.");
        Guard.Require(!child.TimedOut, "180-second process-tree watchdog expired.");
        Guard.Require(allObservations && child.ExitCode == 0, "All exact unique canonical observations and passing TUnit process required.");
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
        catch (Exception error)
        {
            return new ObservationResult(false, error.ToString(), null);
        }
    }

    private static bool CompareObservations(Inputs input, Outputs output, ProcessResult child, string manifestHash, out int collectorProcessId)
    {
        using var audit = JsonDocument.Parse(File.ReadAllText(output.Audit));
        using var actual = JsonDocument.Parse(File.ReadAllText(output.Audit + ".actual.json"));
        Frozen.ValidateRows(input.Fixtures, actual.RootElement);
        using var expected = JsonDocument.Parse(File.ReadAllText(Path.Combine(input.Fixtures, "expected.json")));
        using var comparison = JsonDocument.Parse(File.ReadAllText(output.Audit + ".comparison.json"));
        var a = audit.RootElement;
        var proof = comparison.RootElement.GetProperty("proof");
        bool passed = a.GetProperty("passed").GetBoolean() && a.GetProperty("manifestSha256").GetString() == manifestHash;
        collectorProcessId = proof.GetProperty("processId").GetInt32();
        bool sameProcess = a.GetProperty("proof").GetProperty("processId").GetInt32() == collectorProcessId
            && JsonElement.DeepEquals(a.GetProperty("proof"), proof);
        Guard.Require(sameProcess && OwnsCollector(input, output, child, collectorProcessId), "Audit/comparison PID must identify the exact independently observed runner in the launched process tree.");
        var rows = JsonNode.Parse(actual.RootElement.GetProperty("Rows").GetRawText());
        bool sameRows = JsonNode.DeepEquals(JsonNode.Parse(expected.RootElement.GetProperty("Rows").GetRawText()), rows)
            && JsonNode.DeepEquals(JsonNode.Parse(comparison.RootElement.GetProperty("observations").GetRawText()), rows);
        return passed && sameProcess && proof.GetProperty("passed").GetBoolean() && sameRows;
    }

    private static bool OwnsCollector(Inputs input, Outputs output, ProcessResult child, int collectorProcessId)
    {
        var matches = child.Processes.Where(p => p.Id == collectorProcessId).ToArray();
        if (matches.Length != 1) return false;
        var process = matches[0];
        string host = File.ResolveLinkTarget(Environment.ProcessPath!, true)?.FullName ?? Path.GetFullPath(Environment.ProcessPath!);
        if (process.Manifest != output.Manifest || process.Output != output.Audit || process.Executable != host
            || process.Arguments.Count(a => a == Path.Combine(input.Runner, "XamlAmbientAccessFocusedV208.dll")) != 1) return false;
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

    private sealed record Inputs(string Actor, string Runner, string Fixtures, string Harness, string Product, string References, string Prefix, string Results, string[] Options)
    {
        internal string[] Roots => [Actor, Runner, Fixtures];
    }

    private sealed record Binding(string source, string runtime, string sha256, string? mvid);
    private sealed record Snapshot(Dictionary<string, string> Sources, Dictionary<string, string> Files, Dictionary<string, string> RunnerManaged, List<Binding> Bindings);
    private sealed record Outputs(string Manifest, string Audit, string Restoration, string Stdout, string Stderr, string ProcessTree);
    private sealed record ProcessWitness(int Id, int ParentId, long StartTicks, long? ParentStartTicks, DateTimeOffset ObservedUtc,
        string KernelStat, string[] Arguments, string? Executable, string? Manifest, string? Output);
    private sealed record ProcessResult(int Id, int ExitCode, bool TimedOut, ProcessWitness[] Processes,
        Dictionary<string, string> Artifacts, string ProcessTreeSha256);
    private sealed record ObservationResult(bool Passed, string? Error, int? CollectorProcessId);
}
