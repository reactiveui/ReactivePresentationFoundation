using System.Diagnostics;

if (args.Length < 5) throw new ArgumentException("Launcher ACTOR RUNNER FIXTURE REPOSITORY NEW_EXTERNAL_RESULT_PREFIX [TUnit options]");
string actor = Path.GetFullPath(args[0]), runner = Path.GetFullPath(args[1]), fixture = Path.GetFullPath(args[2]), repository = Path.GetFullPath(args[3]), prefix = Path.GetFullPath(args[4]);
string source = Path.Combine(repository, "validation/RibbonLoaderActualV320");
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
Proof.PairSources(Path.Combine(fixture, "runtime", "System.Windows.Controls.Ribbon.dll"), Path.Combine(fixture, "runtime", "System.Windows.Controls.Ribbon.pdb"), repository, Proof.RibbonSources);
Proof.PairSources(Path.Combine(runner, "RibbonLoaderFocusedV320.dll"), Path.Combine(runner, "RibbonLoaderFocusedV320.pdb"), repository, Proof.FocusedSources);
Proof.PairSources(Path.Combine(fixture, "caller", Proof.Caller + ".dll"), Path.Combine(fixture, "caller", Proof.Caller + ".pdb"), repository, Proof.CallerSources);
var predicateScope = Proof.PredicateScope(Path.Combine(actor, "RPF.Wpf.Compatibility.dll"), Path.Combine(actor, "RPF.Wpf.Compatibility.pdb"));
var harnessBindings = new[] { Path.Combine(runner, "RibbonLoaderFocusedV320.dll"), Path.Combine(fixture, "caller", Proof.Caller + ".dll") }.Select(path => new { path, sha256 = Guard.Hash(path), mvid = Guard.Mvid(path) }).ToArray();
var sources = Proof.Sources(source, repository);
var before = Guard.Inventory(roots);
string manifest = prefix + "-manifest.json", observations = prefix + "-observations.json", restoration = prefix + "-restoration.json";
Guard.Require(!Directory.Exists(observations + ".working") && !new[] { manifest, observations, observations + ".audit.json", restoration, prefix + "-stdout.txt", prefix + "-stderr.txt" }.Any(File.Exists), "Fresh external result prefix required.");
Directory.CreateDirectory(Path.GetDirectoryName(prefix)!);
Guard.Save(manifest, new { actor, runner, fixture, repository, source, sources, bindings, harnessBindings, predicateScope, files = before, fixtureManifestSha256 = Guard.Hash(Path.Combine(fixture, "manifest.json")) });
string manifestHash = Guard.Hash(manifest);
// The launcher is invoked using `dotnet Launcher.dll`, so this starts the same
// genuine dotnet host and executes the independently built focused runner.
var start = new ProcessStartInfo(Environment.ProcessPath!) { RedirectStandardOutput = true, RedirectStandardError = true };
start.ArgumentList.Add(Path.Combine(runner, "RibbonLoaderFocusedV320.dll"));
foreach (string option in options) start.ArgumentList.Add(option);
start.Environment["RIBBON_V320_MANIFEST"] = manifest;
start.Environment["RIBBON_V320_OUTPUT"] = observations;
start.Environment["COMPlus_ReadyToRun"] = "0";
start.Environment["DOTNET_PROCESSOR_COUNT"] = "2";
using var child = Process.Start(start)!;
var stdout = child.StandardOutput.ReadToEndAsync();
var stderr = child.StandardError.ReadToEndAsync();
bool timedOut = !child.WaitForExit(180000);
if (timedOut) { child.Kill(entireProcessTree: true); child.WaitForExit(); }
File.WriteAllText(prefix + "-stdout.txt", stdout.GetAwaiter().GetResult());
File.WriteAllText(prefix + "-stderr.txt", stderr.GetAwaiter().GetResult());
var after = Guard.Inventory(roots);
bool unchanged = Guard.Same(before, after), sourcesUnchanged = Guard.Same(sources, Proof.Sources(source, repository)), manifestUnchanged = Guard.Hash(manifest) == manifestHash;
bool restoredBindings = bindings.All(row => Guard.Hash(row.source) == row.sha256 && Guard.Hash(row.runtime) == row.sha256 && File.ReadAllBytes(row.source).AsSpan().SequenceEqual(File.ReadAllBytes(row.runtime)) && (row.mvid is null || Guard.Mvid(row.runtime) == row.mvid));
bool restoredHarness = harnessBindings.All(row => Guard.Hash(row.path) == row.sha256 && Guard.Mvid(row.path) == row.mvid);
Guard.Save(restoration, new { child.ExitCode, timedOut, unchanged, sourcesUnchanged, manifestUnchanged, restoredBindings, restoredHarness, files = after });
Proof.FrozenSource(source, repository);
Proof.Fixture(fixture);
Guard.Require(unchanged && sourcesUnchanged && manifestUnchanged && restoredBindings && restoredHarness, "Recursive post-restoration/source/manifest/bytes/SHA/MVID guard failed.");
Guard.Require(!timedOut, "180-second collector watchdog expired.");
Guard.Require(File.Exists(observations) && File.Exists(observations + ".audit.json"), "Public observations and in-flight actual-actor audit are required.");
Environment.ExitCode = child.ExitCode;

internal sealed record Binding(string source, string runtime, string sha256, string? mvid);
