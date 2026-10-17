using System.Diagnostics;
using System.Text.Json;
using System.Text.Json.Nodes;

internal static class Launch
{
    internal static void Run(string[] args)
    {
        Guard.Require(args.Length >= 7, "launch ACTOR RUNNER CALLER HARNESS PRODUCT FRESH_EXTERNAL_PREFIX [MTP_OPTIONS]");
        string actor = Path.TrimEndingDirectorySeparator(Path.GetFullPath(args[1])), runner = Path.TrimEndingDirectorySeparator(Path.GetFullPath(args[2])), fixtures = Path.TrimEndingDirectorySeparator(Path.GetFullPath(args[3])), harness = Path.TrimEndingDirectorySeparator(Path.GetFullPath(args[4])), product = Path.TrimEndingDirectorySeparator(Path.GetFullPath(args[5])), prefix = Path.GetFullPath(args[6]);
        string focused = Path.Combine(harness, "FocusedTests/bin/Release/net10.0");
        string[] roots = [actor, runner, fixtures];
        string[] guarded = [actor, runner, fixtures, harness];
        for (int i = 0; i < roots.Length; i++)
            for (int j = i + 1; j < roots.Length; j++)
                Guard.Require(!Guard.Under(roots[i], roots[j]) && !Guard.Under(roots[j], roots[i]), "Actor, runner and fixture directories must be independent non-nested trees.");
        Guard.Require(!roots.Any(r => Guard.Under(r, harness) || Guard.Under(harness, r)), "Actor, runner and fixture trees must be independent of harness source/build tree.");
        Guard.Require(!guarded.Any(r => Guard.Under(prefix, r)), "Receipt prefix must be outside all guarded trees.");
        string[] options = args.Skip(7).ToArray();
        Guard.Require(!options.Any(a => a.Contains("filter", StringComparison.OrdinalIgnoreCase) || a.Contains("settings", StringComparison.OrdinalIgnoreCase) || a.Contains("list", StringComparison.OrdinalIgnoreCase) || a.Contains("exclude", StringComparison.OrdinalIgnoreCase)), "Complete unfiltered execution required; filter/settings/list/exclusion arguments forbidden.");
        string? results = null, coverageFile = null;
        var seen = new HashSet<string>(StringComparer.Ordinal);
        for (int i = 0; i < options.Length; i++)
        {
            string option = options[i];
            Guard.Require(seen.Add(option), "Duplicate option: " + option);
            if (option == "--coverage") continue;
            Guard.Require(option is "--results-directory" or "--coverage-output" or "--coverage-output-format", "Unsupported execution/output option: " + option);
            Guard.Require(++i < options.Length && !options[i].StartsWith("--", StringComparison.Ordinal), "Missing option value: " + option);
            string value = options[i];
            if (option == "--results-directory")
            {
                Guard.Require(Path.IsPathFullyQualified(value), "Explicit absolute results directory required.");
                results = Path.TrimEndingDirectorySeparator(Path.GetFullPath(value));
                Guard.Require(!guarded.Any(r => Guard.Under(results, r) || Guard.Under(r, results)), "Results must be outside all guarded trees and cannot contain them.");
            }
            if (option == "--coverage-output")
            {
                Guard.Require(value == Path.GetFileName(value) && value is not "." and not "..", "Coverage output must be a plain filename inside external results directory.");
                coverageFile = value;
            }
            if (option == "--coverage-output-format") Guard.Require(value == "cobertura", "Retain a complete Cobertura report.");
        }
        Guard.Require(results is not null, "Explicit external --results-directory required, including plain runs.");
        Guard.Require(!seen.Contains("--coverage") || (coverageFile is not null && seen.Contains("--coverage-output-format")), "Coverage requires explicit Cobertura filename/format.");
        Guard.Require(!Directory.Exists(results) || !Directory.EnumerateFileSystemEntries(results).Any(), "Fresh external results directory required.");
        Guard.Frozen(fixtures);
        string[] receiptPaths = [prefix + "-manifest.json", prefix + "-actual.json", prefix + "-loaded.json", prefix + "-restoration.json", prefix + "-tunit.stdout.txt", prefix + "-tunit.stderr.txt", prefix + "-product-source-proof.json", prefix + "-caller-cases-proof.json", prefix + "-caller-program-proof.json", prefix + "-focused-source-proof.json", prefix + "-focused-guard-proof.json"];
        Guard.Require(!receiptPaths.Any(File.Exists), "Fresh receipt prefix required.");
        Directory.CreateDirectory(Path.GetDirectoryName(prefix)!);
        Directory.CreateDirectory(results!);
        string baseline = Path.GetDirectoryName(harness)!;
        SourceProof.Run(Path.Combine(actor, "System.Xaml.dll"), Path.Combine(actor, "System.Xaml.pdb"), Path.Combine(product, "src/RPF.System.Xaml/XamlDuplicateMemberException.cs"), prefix + "-product-source-proof.json");
        foreach (string file in new[] { "Cases", "Program" }) SourceProof.Run(Path.Combine(fixtures, Guard.Caller + ".dll"), Path.Combine(fixtures, Guard.Caller + ".pdb"), Path.Combine(baseline, "Oracle/" + file + ".cs"), prefix + "-caller-" + file.ToLowerInvariant() + "-proof.json");
        SourceProof.Run(Path.Combine(focused, "XamlDuplicateMemberParity.FocusedV197.dll"), Path.Combine(focused, "XamlDuplicateMemberParity.FocusedV197.pdb"), Path.Combine(harness, "FocusedTests/Contracts.cs"), prefix + "-focused-source-proof.json");
        SourceProof.Run(Path.Combine(focused, "XamlDuplicateMemberParity.FocusedV197.dll"), Path.Combine(focused, "XamlDuplicateMemberParity.FocusedV197.pdb"), Path.Combine(harness, "Guard.cs"), prefix + "-focused-guard-proof.json");
        var bindings = new List<Binding>();
        void Bind(string source, string runtime)
        {
            Guard.Require(File.Exists(runtime) && File.ReadAllBytes(source).AsSpan().SequenceEqual(File.ReadAllBytes(runtime)) && Guard.Hash(source) == Guard.Hash(runtime), "Prelaunch complete bytes/SHA mismatch: " + runtime);
            // Native coverage helpers remain byte/SHA bound, without managed metadata/load checks.
            string? mvid = Path.GetExtension(source) == ".dll" ? Guard.ManagedMvid(source) : null;
            Guard.Require(mvid is null || Guard.Mvid(runtime) == mvid, "Prelaunch MVID mismatch: " + runtime);
            if (!bindings.Any(b => b.runtime == runtime)) bindings.Add(new(source, runtime, Guard.Hash(source), mvid));
        }
        foreach (string tree in new[] { actor, fixtures, focused })
            foreach (string source in Directory.GetFiles(tree, "*", SearchOption.AllDirectories)) Bind(source, Path.Combine(runner, Path.GetRelativePath(tree, source)));
        using (var deps = JsonDocument.Parse(File.ReadAllText(Path.Combine(runner, "XamlDuplicateMemberParity.FocusedV197.deps.json"))))
        {
            var assets = deps.RootElement.GetProperty("targets").EnumerateObject().SelectMany(t => t.Value.EnumerateObject()).Where(l => l.Value.TryGetProperty("runtime", out _)).SelectMany(l => l.Value.GetProperty("runtime").EnumerateObject()).Select(a => Path.GetFileName(a.Name)).ToHashSet(StringComparer.Ordinal);
            foreach (string dll in Directory.GetFiles(actor, "*.dll", SearchOption.AllDirectories).Select(p => Path.GetFileName(p)!).Append(Guard.Caller + ".dll")) Guard.Require(assets.Contains(dll), "Actual actor/frozen caller absent from explicit Focused.deps runtime assets: " + dll);
        }
        var sources = Guard.Sources(harness, product);
        var immutableFiles = Guard.Inventory([actor, fixtures, focused]);
        var initial = Guard.Inventory(roots);
        string manifest = prefix + "-manifest.json", output = prefix + "-actual.json", loaded = prefix + "-loaded.json";
        Guard.Save(manifest, new { actor, runner, fixtures, harness, product, focused, sourceFiles = sources, immutableFiles, bindings, files = initial });
        string manifestHash = Guard.Hash(manifest);
        var start = new ProcessStartInfo("/workspace/toolchains/dotnet/dotnet") { WorkingDirectory = results!, RedirectStandardOutput = true, RedirectStandardError = true };
        start.ArgumentList.Add(Path.Combine(runner, "XamlDuplicateMemberParity.FocusedV197.dll"));
        foreach (string option in options) start.ArgumentList.Add(option);
        start.Environment["XAML_DUPLICATE_MANIFEST"] = manifest;
        start.Environment["XAML_DUPLICATE_MANIFEST_SHA256"] = manifestHash;
        start.Environment["XAML_DUPLICATE_OUTPUT"] = output;
        start.Environment["XAML_DUPLICATE_LOADED"] = loaded;
        start.Environment["COMPlus_ReadyToRun"] = "0";
        start.Environment["DOTNET_PROCESSOR_COUNT"] = "2";
        using var child = Process.Start(start)!;
        var stdout = child.StandardOutput.ReadToEndAsync();
        var stderr = child.StandardError.ReadToEndAsync();
        bool timedOut = !child.WaitForExit(180000);
        if (timedOut) { child.Kill(true); child.WaitForExit(); }
        using (var file = new FileStream(prefix + "-tunit.stdout.txt", FileMode.CreateNew)) using (var writer = new StreamWriter(file)) writer.Write(stdout.GetAwaiter().GetResult());
        using (var file = new FileStream(prefix + "-tunit.stderr.txt", FileMode.CreateNew)) using (var writer = new StreamWriter(file)) writer.Write(stderr.GetAwaiter().GetResult());
        var final = Guard.Inventory(roots);
        var finalImmutable = Guard.Inventory([actor, fixtures, focused]);
        Dictionary<string, string> finalSources = [];
        string? sourceError = null;
        try { finalSources = Guard.Sources(harness, product); } catch (Exception error) { sourceError = error.ToString(); }
        bool sourcesUnchanged = sourceError is null && Guard.Same(sources, finalSources), immutableUnchanged = Guard.Same(immutableFiles, finalImmutable), restored = Guard.Same(initial, final), manifestUnchanged = File.Exists(manifest) && Guard.Hash(manifest) == manifestHash;
        bool bindingsRestored = bindings.All(b => File.Exists(b.source) && File.Exists(b.runtime) && File.ReadAllBytes(b.source).AsSpan().SequenceEqual(File.ReadAllBytes(b.runtime)) && Guard.Hash(b.runtime) == b.sha256 && (b.mvid is null || Guard.Mvid(b.runtime) == b.mvid));
        bool allObservations = false, bindingPass = false;
        string? observationError = null;
        if (File.Exists(output) && File.Exists(loaded))
        {
            try
            {
                var expected = JsonNode.Parse(File.ReadAllText(Path.Combine(baseline, "records/genuine.json")))!;
                var actual = JsonNode.Parse(File.ReadAllText(output))!;
                var audit = JsonNode.Parse(File.ReadAllText(loaded))!;
                var ids = actual["Rows"]!.AsArray().Select(r => r!["Id"]!.GetValue<string>()).ToArray();
                allObservations = ids.Length == 45 && ids.Distinct(StringComparer.Ordinal).Count() == 45 && new[] { "Schema", "Culture", "NativeBlocks", "Rows" }.All(k => JsonNode.DeepEquals(expected[k], actual[k]));
                bindingPass = audit["BindingPass"]!.GetValue<bool>() && audit["ManifestSha256"]!.GetValue<string>() == manifestHash && audit["CasesPassed"]!.GetValue<int>() == 45;
            }
            catch (Exception error) { observationError = error.ToString(); }
        }
        Guard.Save(prefix + "-restoration.json", new { child.ExitCode, TimedOut = timedOut, Restored = restored, SourcesUnchanged = sourcesUnchanged, ImmutableFilesUnchanged = immutableUnchanged, ManifestUnchanged = manifestUnchanged, BindingsRestored = bindingsRestored, AllObservations = allObservations, BindingPass = bindingPass, SourceError = sourceError, ObservationError = observationError, Files = final, SourceFiles = finalSources, ImmutableFiles = finalImmutable });
        Guard.Require(restored && sourcesUnchanged && immutableUnchanged && manifestUnchanged && bindingsRestored, "Full recursive inventory/source/manifest/byte/MVID restoration failed.");
        Guard.Require(!timedOut, "180-second collector watchdog expired.");
        Guard.Require(allObservations && bindingPass, "All 45 exact observations and complete loaded binding proof required.");
        Guard.Require(child.ExitCode == 0, "TUnit/collector failed; inspect external stdout/stderr.");
    }
}
