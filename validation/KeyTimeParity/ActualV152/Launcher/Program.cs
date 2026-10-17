using System.Diagnostics;

if (args.Length < 4) throw new ArgumentException("Launcher ACTOR RUNNER REPO_ROOT FRESH_EXTERNAL_PREFIX [TUnit options]");
string actor = Path.GetFullPath(args[0]), runner = Path.GetFullPath(args[1]), repo = Path.GetFullPath(args[2]), prefix = Path.GetFullPath(args[3]);
string harness = Path.Combine(repo, "validation/KeyTimeParity/ActualV152");
string[] roots = [actor, runner];
string[] options = args.Skip(4).ToArray();
Guard.Require(!options.Any(a => a.Contains("filter", StringComparison.OrdinalIgnoreCase) || a.Contains("settings", StringComparison.OrdinalIgnoreCase)), "Unfiltered cases and coverage required; filter/settings arguments forbidden.");
Guard.Require(actor != runner && !Guard.Under(actor, runner) && !Guard.Under(runner, actor), "Independent non-nested actor and runner trees required.");
Guard.Require(!roots.Append(repo).Any(r => Guard.Under(prefix, r)), "Receipts must be external to actor, runner and repository.");
Guard.Pair(Path.Combine(actor, "PresentationCore.dll"), Path.Combine(actor, "PresentationCore.pdb"));
var bindings = new List<Binding>();
foreach (string source in Directory.GetFiles(actor, "*", SearchOption.AllDirectories))
{
    string runtime = Path.Combine(runner, Path.GetRelativePath(actor, source));
    Guard.Require(File.Exists(runtime) && File.ReadAllBytes(source).AsSpan().SequenceEqual(File.ReadAllBytes(runtime)) && Guard.Hash(source) == Guard.Hash(runtime), "Prelaunch recursive actor/runtime bytes or SHA mismatch: " + runtime);
    string? mvid = Path.GetExtension(source) == ".dll" ? Guard.Mvid(source) : null;
    Guard.Require(mvid is null || mvid == Guard.Mvid(runtime), "Prelaunch actor/runtime MVID mismatch: " + runtime);
    bindings.Add(new(source, runtime, Guard.Hash(source), mvid));
}
foreach (string name in new[] { "PresentationCore", "WindowsBase", "RPF.WindowsBase", "System.Xaml", "RPF.Core" }) Guard.Require(bindings.Any(b => Path.GetFileName(b.runtime) == name + ".dll"), "Missing actor DLL: " + name);
Dictionary<string, string> Sources()
{
    string[] additional = [Path.Combine(repo, "validation/KeyTimeParity/SourceGuidedTests/Program.cs"), Path.Combine(repo, "validation/KeyTimeParity/SourceGuidedTests/SourceGuidedTests.csproj"), .. new[] { "KeyTime.cs", "KeyTimeType.cs", "KeyTimeConverter.cs" }.Select(n => Path.Combine(repo, "src/RPF.PresentationCore", n))];
    return Directory.GetFiles(harness, "*", SearchOption.AllDirectories).Where(p => !p.Contains("/bin/", StringComparison.Ordinal) && !p.Contains("/obj/", StringComparison.Ordinal) && !p.Contains("/out/", StringComparison.Ordinal) && !p.Contains("/records/", StringComparison.Ordinal)).Concat(additional).Order(StringComparer.Ordinal).ToDictionary(p => p, Guard.Hash);
}
var sources = Sources();
var initial = Guard.Inventory(roots);
string manifest = prefix + "-manifest.json", output = prefix + "-audit.json", restoration = prefix + "-restoration.json", stdout = prefix + "-tunit.stdout.txt", stderr = prefix + "-tunit.stderr.txt";
Guard.Require(!new[] { manifest, output, restoration, stdout, stderr }.Any(File.Exists), "Fresh receipt prefix required.");
Directory.CreateDirectory(Path.GetDirectoryName(prefix)!);
Guard.Save(manifest, new { scope = "Actual DLL complete source-guided verification; all 254 canonical cases native-blocked; no genuine parity claim.", actor, runner, sourcesRoot = repo, sourceFiles = sources, bindings, files = initial });
string manifestHash = Guard.Hash(manifest);
var start = new ProcessStartInfo(Environment.ProcessPath!) { WorkingDirectory = repo, RedirectStandardOutput = true, RedirectStandardError = true };
start.ArgumentList.Add(Path.Combine(runner, "KeyTimeFocusedV152.dll"));
foreach (string option in options) start.ArgumentList.Add(option);
start.Environment["KEYTIME_V152_MANIFEST"] = manifest;
start.Environment["KEYTIME_V152_OUTPUT"] = output;
start.Environment["COMPlus_ReadyToRun"] = "0";
start.Environment["DOTNET_PROCESSOR_COUNT"] = "2";
using var child = Process.Start(start)!;
var outTask = child.StandardOutput.ReadToEndAsync();
var errTask = child.StandardError.ReadToEndAsync();
bool timedOut = !child.WaitForExit(180000);
if (timedOut) { child.Kill(true); child.WaitForExit(); }
using (var file = new FileStream(stdout, FileMode.CreateNew)) using (var writer = new StreamWriter(file)) writer.Write(outTask.GetAwaiter().GetResult());
using (var file = new FileStream(stderr, FileMode.CreateNew)) using (var writer = new StreamWriter(file)) writer.Write(errTask.GetAwaiter().GetResult());
var final = Guard.Inventory(roots);
var finalSources = Sources();
bool unchanged = Guard.Same(initial, final), sourceUnchanged = Guard.Same(sources, finalSources), manifestUnchanged = Guard.Hash(manifest) == manifestHash;
bool bindingsRestored = bindings.All(b => File.Exists(b.runtime) && File.ReadAllBytes(b.source).AsSpan().SequenceEqual(File.ReadAllBytes(b.runtime)) && Guard.Hash(b.runtime) == b.sha256 && (b.mvid is null || Guard.Mvid(b.runtime) == b.mvid));
Guard.Save(restoration, new { child.ExitCode, timedOut, unchanged, sourceUnchanged, manifestUnchanged, bindingsRestored, auditPresent = File.Exists(output), files = final, sourceFiles = finalSources });
Guard.Require(unchanged && sourceUnchanged && manifestUnchanged && bindingsRestored, "Post-collection full recursive inventory/source/manifest/byte/MVID restoration failed.");
Guard.Require(!timedOut, "180-second collector watchdog expired.");
Guard.Require(File.Exists(output), "Actual test execution audit receipt missing.");
Environment.ExitCode = child.ExitCode;
record Binding(string source, string runtime, string sha256, string? mvid);
