using System.Diagnostics;

if (args.Length < 5) throw new ArgumentException("Launcher ACTOR RUNNER FIXTURE REPOSITORY NEW_EXTERNAL_RESULT_PREFIX [TUnit options]");
string actor = Path.GetFullPath(args[0]), runner = Path.GetFullPath(args[1]), fixture = Path.GetFullPath(args[2]), repository = Path.GetFullPath(args[3]), prefix = Path.GetFullPath(args[4]);
string source = Path.Combine(repository, "validation/ManipulationsLoaderActualV390");
string self = System.Reflection.Assembly.GetExecutingAssembly().Location;
Proof.PairSources(self, Path.ChangeExtension(self, ".pdb"), repository, ["validation/ManipulationsLoaderActualV390/Launcher/Program.cs", "validation/ManipulationsLoaderActualV390/Shared/Proof.cs", "validation/ManipulationsLoaderActualV390/Shared/Guard.cs", "validation/ManipulationsLoaderActualV390/Shared/ProcessLineage.cs"]);
string[] roots = [actor, runner, fixture];
Guard.Require(roots.Distinct(StringComparer.Ordinal).Count() == 3 && !roots.Any(a => roots.Any(b => a != b && Guard.Under(a, b))), "Actor, runner and fixture must be independent non-nested trees.");
Guard.Require(!roots.Append(repository).Any(root => Guard.Under(prefix, root)), "Results must be external to all immutable trees and repository.");
string[] options = args.Skip(5).ToArray();
Guard.Require(!options.Any(option => option.Contains("filter", StringComparison.OrdinalIgnoreCase) || option.Contains("settings", StringComparison.OrdinalIgnoreCase)), "One unfiltered collection is required; settings/filter options are forbidden.");
Guard.Require(options.Contains("--coverage") && options.Contains("cobertura"), "One unfiltered Cobertura collection is required.");
Proof.FrozenSource(source, repository);
Proof.Fixture(fixture);
var bindings = new List<Binding>();
foreach (string input in Directory.GetFiles(actor, "*", SearchOption.AllDirectories))
{
    string runtime = Path.Combine(runner, Path.GetRelativePath(actor, input));
    Guard.Require(File.Exists(runtime) && Guard.Hash(input) == Guard.Hash(runtime) && File.ReadAllBytes(input).AsSpan().SequenceEqual(File.ReadAllBytes(runtime)), "Prelaunch actual actor/runtime bytes differ: " + runtime);
    string? mvid = Path.GetExtension(input) == ".dll" ? Guard.Mvid(input) : null;
    Guard.Require(mvid is null || mvid == Guard.Mvid(runtime), "Prelaunch actor/runtime MVID mismatch.");
    bindings.Add(new(input, runtime, Guard.Hash(input), mvid));
}
foreach (string extension in new[] { ".dll", ".pdb" }) Guard.Require(bindings.Any(row => Path.GetFileName(row.runtime) == "RPF.Wpf.Compatibility" + extension), "Actual actor and portable symbols required.");
Proof.PairSources(Path.Combine(actor, "RPF.Wpf.Compatibility.dll"), Path.Combine(actor, "RPF.Wpf.Compatibility.pdb"), repository, Proof.CompatibilitySources);
Proof.PairSources(Path.Combine(fixture, "runtime", Proof.Owner + ".dll"), Path.Combine(fixture, "runtime", Proof.Owner + ".pdb"), repository, Proof.OwnerSources);
Proof.PairSources(Path.Combine(runner, "ManipulationsLoaderFocusedV390.dll"), Path.Combine(runner, "ManipulationsLoaderFocusedV390.pdb"), repository, Proof.FocusedSources);
Proof.PairSources(Path.Combine(fixture, "caller", Proof.Caller + ".dll"), Path.Combine(fixture, "caller", Proof.Caller + ".pdb"), repository, Proof.CallerSources);
var predicateScope = Proof.PredicateScope(Path.Combine(actor, "RPF.Wpf.Compatibility.dll"), Path.Combine(actor, "RPF.Wpf.Compatibility.pdb"));
var harnessBindings = new[] { Path.Combine(runner, "ManipulationsLoaderFocusedV390.dll"), Path.Combine(fixture, "caller", Proof.Caller + ".dll") }.Select(path => new { path, sha256 = Guard.Hash(path), mvid = Guard.Mvid(path) }).ToArray();
var sources = Proof.Sources(source, repository);
foreach (var row in Proof.PdbSourceFiles([Path.Combine(actor, "RPF.Wpf.Compatibility.pdb"), Path.Combine(fixture, "runtime", Proof.Owner + ".pdb"), Path.Combine(runner, "ManipulationsLoaderFocusedV390.pdb"), Path.Combine(fixture, "caller", Proof.Caller + ".pdb"), Path.ChangeExtension(self, ".pdb")])) sources.TryAdd(row.Key, row.Value);
var before = Guard.Inventory(roots);
string manifest = prefix + "-manifest.json", observations = prefix + "-observations.json", restoration = prefix + "-restoration.json";
Guard.Require(!Directory.Exists(observations + ".working") && !new[] { manifest, observations, observations + ".audit.json", observations + ".lineage.json", observations + ".lineage.json.pending", observations + ".lineage-accepted.json", observations + ".lineage-accepted.json.pending", restoration, prefix + "-stdout.txt", prefix + "-stderr.txt" }.Any(File.Exists), "Fresh external result prefix required.");
Directory.CreateDirectory(Path.GetDirectoryName(prefix)!);
string kernelBootId = ProcessLineage.BootId();
var launcherIdentity = ProcessLineage.Read(Environment.ProcessId);
Guard.Save(manifest, new { launcherProcessId = Environment.ProcessId, kernelBootId, launcherIdentity, dotnetHost = Environment.ProcessPath, actor, runner, fixture, repository, source, sources, bindings, harnessBindings, predicateScope, ownerSourceScope = Proof.DocumentScope(Path.Combine(fixture, "runtime", Proof.Owner + ".pdb")), files = before, fixtureManifestSha256 = Guard.Hash(Path.Combine(fixture, "manifest.json")) });
string manifestHash = Guard.Hash(manifest);
// The launcher is invoked using `dotnet Launcher.dll`, so this starts the same
// genuine dotnet host and executes the independently built focused runner.
var start = new ProcessStartInfo(Environment.ProcessPath!) { RedirectStandardOutput = true, RedirectStandardError = true };
start.ArgumentList.Add(Path.Combine(runner, "ManipulationsLoaderFocusedV390.dll"));
foreach (string option in options) start.ArgumentList.Add(option);
start.Environment["MANIPULATIONS_V390_MANIFEST"] = manifest;
start.Environment["MANIPULATIONS_V390_OUTPUT"] = observations;
start.Environment["MANIPULATIONS_V390_LAUNCHER_PID"] = Environment.ProcessId.ToString(System.Globalization.CultureInfo.InvariantCulture);
start.Environment["COMPlus_ReadyToRun"] = "0";
start.Environment["DOTNET_PROCESSOR_COUNT"] = "2";
using var child = Process.Start(start)!;
var stdout = child.StandardOutput.ReadToEndAsync();
var stderr = child.StandardError.ReadToEndAsync();
ProcessLineage.Acceptance? lineageAcceptance = null;
string? lineageFailure = null;
ProcessLineage.ProcessIdentity? collectorIdentity = null;
try { collectorIdentity = ProcessLineage.Read(child.Id); }
catch (Exception error) { lineageFailure = error.ToString(); }
var watchdog = Stopwatch.StartNew();
while (!child.WaitForExit(25) && watchdog.Elapsed < TimeSpan.FromSeconds(180))
{
    if (lineageAcceptance is not null || lineageFailure is not null || !File.Exists(observations + ".lineage.json")) continue;
    try { lineageAcceptance = ProcessLineage.Verify(observations, collectorIdentity!, launcherIdentity, kernelBootId, Path.Combine(runner, "ManipulationsLoaderFocusedV390.dll")); }
    catch (Exception error) { lineageFailure = error.ToString(); }
}
bool timedOut = !child.HasExited;
if (timedOut) { child.Kill(entireProcessTree: true); child.WaitForExit(); }
File.WriteAllText(prefix + "-stdout.txt", stdout.GetAwaiter().GetResult());
File.WriteAllText(prefix + "-stderr.txt", stderr.GetAwaiter().GetResult());
var after = Guard.Inventory(roots);
bool unchanged = Guard.Same(before, after), sourcesUnchanged = sources.All(row => File.Exists(row.Key) && Guard.Hash(row.Key) == row.Value) && Proof.Sources(source, repository).All(row => sources.TryGetValue(row.Key, out string? hash) && hash == row.Value), manifestUnchanged = Guard.Hash(manifest) == manifestHash;
bool restoredBindings = bindings.All(row => Guard.Hash(row.source) == row.sha256 && Guard.Hash(row.runtime) == row.sha256 && File.ReadAllBytes(row.source).AsSpan().SequenceEqual(File.ReadAllBytes(row.runtime)) && (row.mvid is null || Guard.Mvid(row.runtime) == row.mvid));
bool restoredHarness = harnessBindings.All(row => Guard.Hash(row.path) == row.sha256 && Guard.Mvid(row.path) == row.mvid);
bool lineageUnchanged = lineageAcceptance is not null && File.Exists(observations + ".lineage.json") && File.Exists(observations + ".lineage-accepted.json") && Guard.Hash(observations + ".lineage.json") == lineageAcceptance.evidenceSha256 && System.Text.Json.JsonSerializer.Deserialize<ProcessLineage.Acceptance>(File.ReadAllText(observations + ".lineage-accepted.json")) == lineageAcceptance;
Guard.Save(restoration, new { launcherProcessId = Environment.ProcessId, collectorProcessId = child.Id, collectorIdentity, lineageAcceptance, lineageFailure, lineageUnchanged, child.ExitCode, timedOut, unchanged, sourcesUnchanged, manifestUnchanged, restoredBindings, restoredHarness, files = after });
Proof.FrozenSource(source, repository);
Proof.Fixture(fixture);
Guard.Require(unchanged && sourcesUnchanged && manifestUnchanged && restoredBindings && restoredHarness, "Recursive post-restoration/source/manifest/bytes/SHA/MVID guard failed.");
Guard.Require(!timedOut, "180-second collector watchdog expired.");
Guard.Require(lineageUnchanged, "Independent live kernel producer/collector/launcher lineage verification failed: " + lineageFailure);
Guard.Require(File.Exists(observations) && File.Exists(observations + ".audit.json"), "Public observations and in-flight actual-actor audit are required.");
using (var observed = System.Text.Json.JsonDocument.Parse(File.ReadAllText(observations))) Guard.Require(observed.RootElement.GetProperty("processId").GetInt32() == lineageAcceptance!.producerProcessId, "Observation producer differs from the independently verified live kernel descendant of the launched collector.");
Environment.ExitCode = child.ExitCode;

internal sealed record Binding(string source, string runtime, string sha256, string? mvid);
