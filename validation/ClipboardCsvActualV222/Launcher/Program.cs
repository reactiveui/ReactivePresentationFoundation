using System.Diagnostics;
using System.Reflection;
using System.Text.Json;
using System.Xml.Linq;

Launcher.Run(args);

internal static class Launcher
{
    internal static void Run(string[] args)
    {
        var input = Parse(args);
        ValidateDirectories(input);
        Frozen.Verify(input.Fixtures);
        ValidateActor(input);
        var managed = ManagedFiles(input.Actor);
        ValidateReferences(input.References, managed);
        var bindings = BindRuntime(input);
        ValidateDependencies(input.Runner, managed);
        var before = Capture(input, bindings);
        var output = PrepareOutputs(input.Prefix);
        string manifestHash = SaveManifest(input, output.Manifest, before);
        var child = Collect(input, output);
        VerifyRestoration(input, output, before, child, manifestHash);
    }

    private static Inputs Parse(string[] args)
    {
        if (args.Length != 8)
            throw new ArgumentException("Launcher ACTOR RUNNER FIXTURE HARNESS PRODUCT_REPO REFERENCES_PROPS FRESH_RECEIPT_PREFIX FRESH_RESULTS_DIR");
        return new Inputs(Path.GetFullPath(args[0]), Path.GetFullPath(args[1]), Path.GetFullPath(args[2]), Path.GetFullPath(args[3]),
            Path.GetFullPath(args[4]), Path.GetFullPath(args[5]), Path.GetFullPath(args[6]), Path.GetFullPath(args[7]));
    }

    private static void ValidateDirectories(Inputs input)
    {
        var roots = input.Roots;
        foreach (string a in roots)
            foreach (string b in roots)
                Guard.Require(a == b || !Guard.Under(a, b), "Actor/runner/fixture must be independent non-nested trees.");
        Guard.Require(roots.Distinct().Count() == 3, "Three independent trees required.");
        foreach (string root in roots)
            Guard.Require(!Guard.Under(root, input.Product) && !Guard.Under(root, input.Harness), "Actor/runner/fixtures must be external to source.");
        foreach (string root in roots.Append(input.Product).Append(input.Harness))
            Guard.Require(!Guard.Under(input.Prefix, root) && !Guard.Under(input.Results, root) && !Guard.Under(root, input.Results), "Receipts/results must be external to immutable inputs.");
        Guard.Require(!Directory.Exists(input.Results), "Fresh results directory required.");
    }

    private static void ValidateActor(Inputs input)
    {
        foreach (string name in Frozen.Actors)
            Guard.Require(File.Exists(Path.Combine(input.Actor, name + ".dll")), "Fresh actual full actor closure missing " + name);
        foreach (string name in Frozen.Actors.Where(name => name != "System.Windows.Extensions"))
            Guard.PairSources(Path.Combine(input.Actor, name + ".dll"), Path.Combine(input.Actor, name + ".pdb"), input.Product);
        Guard.Require(!File.Exists(Path.Combine(input.Actor, Frozen.Name + ".dll")), "Frozen caller belongs in independent fixtures.");
        ValidateOwners(input.Actor);
        ValidateExecutableDocuments(input);
        ValidateNative(input);
    }

    private static void ValidateOwners(string actor)
    {
        Guard.Require(Guard.Hash(Path.Combine(actor, "System.Windows.Extensions.dll")) == "54163aef0b78412550c50ffe0826e53b6f39dd3cc718d1eb9d16b73c27fd75f9", "Exact genuine external net10 Extensions owner required.");
        Guard.Require(AssemblyName.GetAssemblyName(Path.Combine(actor, "PresentationCore.dll")).FullName == "PresentationCore, Version=10.0.0.0, Culture=neutral, PublicKeyToken=31bf3856ad364e35", "Actual PresentationCore full owner identity required.");
    }

    private static void ValidateExecutableDocuments(Inputs input)
    {
        Guard.PairSources(Path.Combine(input.Actor, "PresentationCore.dll"), Path.Combine(input.Actor, "PresentationCore.pdb"), input.Product, "src/RPF.PresentationFramework/Clipboard.cs", "src/RPF.PresentationFramework/DataFormats.cs");
        Guard.PairSources(Path.Combine(input.Actor, "PresentationFramework.dll"), Path.Combine(input.Actor, "PresentationFramework.pdb"), input.Product);
        Guard.PairSources(Path.Combine(input.Actor, "RPF.Platform.Rust.dll"), Path.Combine(input.Actor, "RPF.Platform.Rust.pdb"), input.Product, "src/RPF.Platform.Rust/RustClipboardBackend.cs");
    }

    private static void ValidateNative(Inputs input)
    {
        Guard.Require(File.Exists(Path.Combine(input.Actor, "librpf_window.so")) && File.Exists(Path.Combine(input.Actor, "native-manifest.json")), "Actual native library and original native provenance manifest required.");
        RPF.BuildTools.NativeAssetProvenance.Validate(input.Actor, "linux-x64", RPF.BuildTools.NativeAssetProvenance.ComputeSourceFingerprint(input.Product));
        using var native = JsonDocument.Parse(File.ReadAllText(Path.Combine(input.Actor, "native-manifest.json")));
        Guard.Require(native.RootElement.GetProperty("rid").GetString() == "linux-x64", "This bounded actual native session uses linux-x64.");
        foreach (var file in native.RootElement.GetProperty("files").EnumerateArray())
            Guard.Require(Guard.Hash(Path.Combine(input.Actor, file.GetProperty("name").GetString()!)) == file.GetProperty("sha256").GetString()!.ToLowerInvariant(), "Native manifest/binary digest mismatch.");
    }

    private static string[] ManagedFiles(string directory) => Directory.GetFiles(directory, "*.dll", SearchOption.AllDirectories)
        .Where(path => Guard.ManagedMvid(path) is not null).ToArray();

    private static void ValidateReferences(string references, string[] managed)
    {
        var items = XDocument.Load(references).Descendants("Reference").ToArray();
        using var pins = JsonDocument.Parse(File.ReadAllText(references + ".identities.json"));
        Guard.Require(items.Length == managed.Length && pins.RootElement.GetArrayLength() == managed.Length, "All managed actor DLLs need explicit private full-identity references and SHA/MVID pins.");
        foreach (string file in managed)
        {
            var item = items.Single(r => r.Element("HintPath")?.Value == file);
            var pin = pins.RootElement.EnumerateArray().Single(row => row.GetProperty("path").GetString() == file);
            ValidateReference(file, item, pin);
        }
    }

    private static void ValidateReference(string file, XElement item, JsonElement pin)
    {
        Guard.Require(item.Attribute("Include")?.Value == AssemblyName.GetAssemblyName(file).FullName && item.Element("Private")?.Value == "true"
            && pin.GetProperty("identity").GetString() == AssemblyName.GetAssemblyName(file).FullName
            && pin.GetProperty("sha256").GetString() == Guard.Hash(file) && pin.GetProperty("mvid").GetString() == Guard.ManagedMvid(file), "Actor explicit reference/pin mismatch: " + file);
    }

    private static Binding[] BindRuntime(Inputs input) => Directory.GetFiles(input.Actor, "*", SearchOption.AllDirectories)
        .Select(path => Bind(path, Path.Combine(input.Runner, Path.GetRelativePath(input.Actor, path))))
        .Concat(Frozen.Files.Select(file => Bind(Path.Combine(input.Fixtures, file), Path.Combine(input.Runner, file)))).ToArray();

    private static Binding Bind(string source, string runtime)
    {
        Guard.Require(File.Exists(runtime) && File.ReadAllBytes(source).AsSpan().SequenceEqual(File.ReadAllBytes(runtime))
            && Guard.Hash(source) == Guard.Hash(runtime) && Guard.ManagedMvid(source) == Guard.ManagedMvid(runtime), "Actor/runtime prelaunch bytes/SHA/MVID mismatch: " + runtime);
        return new Binding(source, runtime, Guard.Hash(source), Guard.ManagedMvid(source));
    }

    private static void ValidateDependencies(string runner, string[] managed)
    {
        foreach (string app in new[] { "ClipboardCsvFocusedV222", "ClipboardCsvNativeV222" })
        {
            using var deps = JsonDocument.Parse(File.ReadAllText(Path.Combine(runner, app + ".deps.json")));
            var assets = RuntimeAssets(deps.RootElement);
            foreach (string file in managed)
                Guard.Require(assets.Contains(Path.GetFileName(file)), app + ": actor missing from explicit runtime deps: " + file);
            if (app == "ClipboardCsvFocusedV222")
                Guard.Require(assets.Contains(Frozen.Name + ".dll"), "Frozen public caller must be explicit runtime dependency.");
        }
    }

    private static HashSet<string> RuntimeAssets(JsonElement deps) => deps.GetProperty("targets").EnumerateObject()
        .SelectMany(target => target.Value.EnumerateObject()).Where(library => library.Value.TryGetProperty("runtime", out _))
        .SelectMany(library => library.Value.GetProperty("runtime").EnumerateObject()).Select(asset => Path.GetFileName(asset.Name)).ToHashSet(StringComparer.Ordinal);

    private static Snapshot Capture(Inputs input, Binding[] bindings)
    {
        var sources = Sources(input);
        var files = Guard.Inventory(input.Roots);
        var runnerManaged = Directory.GetFiles(input.Runner, "*.dll", SearchOption.AllDirectories)
            .Select(path => (path, mvid: Guard.ManagedMvid(path))).Where(row => row.mvid is not null).ToDictionary(row => row.path, row => row.mvid!);
        return new Snapshot(sources, files, runnerManaged, bindings);
    }

    private static Outputs PrepareOutputs(string prefix)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(prefix)!);
        var output = new Outputs(prefix + "-manifest.json", prefix + "-audit.json", prefix + "-restoration.json", prefix + "-stdout.txt", prefix + "-stderr.txt");
        Guard.Require(!new[] { output.Manifest, output.Audit, output.Restoration, output.Stdout, output.Stderr, output.Audit + ".native-write.json", output.Audit + ".native-read.json" }.Any(File.Exists), "Fresh external receipt prefix required.");
        return output;
    }

    private static string SaveManifest(Inputs input, string path, Snapshot before)
    {
        Guard.Save(path, new
        {
            actor = input.Actor, runner = input.Runner, fixtures = input.Fixtures, harness = input.Harness, product = input.Product,
            references = input.References, results = input.Results, launcherProcessId = Environment.ProcessId,
            sourceFiles = before.Sources, bindings = before.Bindings, runnerManaged = before.RunnerManaged, files = before.Files,
            scope = "Actual source CSV and real native OS transport; source-guided expectations, no genuine Clipboard runtime pass."
        });
        return Guard.Hash(path);
    }

    private static ProcessResult Collect(Inputs input, Outputs output)
    {
        var start = CreateStartInfo(input, output);
        using var child = Process.Start(start)!;
        var stdout = child.StandardOutput.ReadToEndAsync();
        var stderr = child.StandardError.ReadToEndAsync();
        bool timedOut = !child.WaitForExit(180000);
        if (timedOut) { child.Kill(true); child.WaitForExit(); }
        File.WriteAllText(output.Stdout, stdout.GetAwaiter().GetResult());
        File.WriteAllText(output.Stderr, stderr.GetAwaiter().GetResult());
        return new ProcessResult(child.Id, child.ExitCode, timedOut);
    }

    private static ProcessStartInfo CreateStartInfo(Inputs input, Outputs output)
    {
        var start = new ProcessStartInfo(Environment.ProcessPath!) { WorkingDirectory = input.Product, RedirectStandardOutput = true, RedirectStandardError = true, UseShellExecute = false };
        start.ArgumentList.Add(Path.Combine(input.Runner, "ClipboardCsvFocusedV222.dll"));
        foreach (string option in new[] { "--coverage", "--coverage-output-format", "cobertura", "--coverage-output", Path.Combine(input.Results, "coverage.cobertura.xml"), "--results-directory", input.Results })
            start.ArgumentList.Add(option);
        start.Environment["CSV_V222_MANIFEST"] = output.Manifest;
        start.Environment["CSV_V222_OUTPUT"] = output.Audit;
        start.Environment["DOTNET_PROCESSOR_COUNT"] = "2";
        return start;
    }

    private static void VerifyRestoration(Inputs input, Outputs output, Snapshot before, ProcessResult child, string manifestHash)
    {
        var after = Guard.Inventory(input.Roots);
        var sourcesAfter = Sources(input);
        bool unchanged = Guard.Same(before.Files, after), sourcesUnchanged = Guard.Same(before.Sources, sourcesAfter);
        bool manifestUnchanged = Guard.Hash(output.Manifest) == manifestHash;
        bool restored = BindingsRestored(before.Bindings), runnerRestored = before.RunnerManaged.All(row => Guard.ManagedMvid(row.Key) == row.Value);
        var observations = VerifyObservations(output.Audit, child.Id, manifestHash);
        bool observed = observations.Passed;
        string? observationError = observations.Error;
        Guard.Save(output.Restoration, new { child.Id, child.ExitCode, timedOut = child.TimedOut, unchanged, sourcesUnchanged, manifestUnchanged, restored, runnerRestored, observed, observationError, files = after, sourceFiles = sourcesAfter });
        Guard.Require(unchanged && sourcesUnchanged && manifestUnchanged && restored && runnerRestored, "Full recursive inventory/source/restored byte/SHA/MVID guard failed.");
        Guard.Require(!child.TimedOut && child.ExitCode == 0 && observed, "Native/source actual checks blocked or failed; inspect receipts. No acceptance without all passing observations.");
        Guard.Require(File.Exists(Path.Combine(input.Results, "coverage.cobertura.xml")), "One actual unfiltered collector report required.");
    }

    private static bool BindingsRestored(IEnumerable<Binding> bindings) => bindings.All(binding => File.Exists(binding.runtime)
        && File.ReadAllBytes(binding.source).AsSpan().SequenceEqual(File.ReadAllBytes(binding.runtime))
        && Guard.Hash(binding.runtime) == binding.sha256 && Guard.ManagedMvid(binding.runtime) == binding.mvid);

    private static ObservationResult VerifyObservations(string output, int childPid, string manifestHash)
    {
        try
        {
            using var audit = JsonDocument.Parse(File.ReadAllText(output));
            var actual = audit.RootElement;
            int actualPid = actual.GetProperty("processId").GetInt32();
            int[] lineage = actual.GetProperty("lineage").EnumerateArray().Select(pid => pid.GetInt32()).ToArray();
            // The audit records its own PID; TUnit may introduce a host. Both the
            // parent-owned collector and this launcher must occur in /proc ancestry.
            bool passed = actual.GetProperty("passed").GetBoolean() && actual.GetProperty("manifestSha256").GetString() == manifestHash
                && lineage[0] == actualPid && lineage.Contains(childPid) && lineage.Contains(Environment.ProcessId);
            foreach (string mode in new[] { "write", "read" }) passed &= VerifyNativeObservation(output, mode, actualPid, manifestHash);
            return new ObservationResult(passed, null);
        }
        catch (Exception error) { return new ObservationResult(false, error.ToString()); }
    }

    private static bool VerifyNativeObservation(string output, string mode, int actualPid, string manifestHash)
    {
        using var receipt = JsonDocument.Parse(File.ReadAllText(output + ".native-" + mode + ".json"));
        var actual = receipt.RootElement;
        return actual.GetProperty("passed").GetBoolean() && actual.GetProperty("manifestSha256").GetString() == manifestHash
            && actual.GetProperty("lineage").EnumerateArray().Any(pid => pid.GetInt32() == actualPid)
            && actual.GetProperty("observations").GetProperty("parentProcessId").GetString() == actualPid.ToString();
    }

    private static Dictionary<string, string> Sources(Inputs input) => ProductSources(input.Product)
        .Concat(Directory.GetFiles(input.Harness, "*", SearchOption.AllDirectories).Where(Authored))
        .Concat(Directory.GetFiles(Path.Combine(input.Product, "validation/ClipboardCsvParityV214"), "*", SearchOption.AllDirectories).Where(Authored))
        .Concat(NativeSources(input.Product)).Concat(BuildInputs(input.Product))
        .Append(input.References).Append(input.References + ".identities.json").Distinct().Order(StringComparer.Ordinal).ToDictionary(path => path, Guard.Hash);

    private static IEnumerable<string> ProductSources(string product) => Directory.GetFiles(Path.Combine(product, "src"), "*", SearchOption.AllDirectories).Where(Authored);

    private static IEnumerable<string> NativeSources(string product) => new[] { "native/rpf-native", "native/rpf-window" }
        .SelectMany(path => Directory.GetFiles(Path.Combine(product, path), "*", SearchOption.AllDirectories))
        .Where(path => Authored(path) && !path.Contains("/target/", StringComparison.Ordinal));

    private static IEnumerable<string> BuildInputs(string product) => new[]
    {
        ".editorconfig", "Directory.Build.props", "Directory.Build.targets", "Directory.Packages.props", "build/WpfAssemblyIdentity.props",
        "tools/GenerateWpfEventApi.cs", "schema/wpf-events.json", "tools/RPF.BuildTools/NativeAssetProvenance.cs"
    }.Select(path => Path.Combine(product, path));

    private static bool Authored(string path) => !path.Contains("/bin/", StringComparison.Ordinal)
        && !path.Contains("/obj/", StringComparison.Ordinal) && !path.Contains("/records/", StringComparison.Ordinal);

    private sealed record Inputs(string Actor, string Runner, string Fixtures, string Harness, string Product, string References, string Prefix, string Results)
    {
        internal string[] Roots => [Actor, Runner, Fixtures];
    }
    private sealed record Binding(string source, string runtime, string sha256, string? mvid);
    private sealed record Snapshot(Dictionary<string, string> Sources, Dictionary<string, string> Files, Dictionary<string, string> RunnerManaged, Binding[] Bindings);
    private sealed record Outputs(string Manifest, string Audit, string Restoration, string Stdout, string Stderr);
    private sealed record ProcessResult(int Id, int ExitCode, bool TimedOut);
    private sealed record ObservationResult(bool Passed, string? Error);
}
