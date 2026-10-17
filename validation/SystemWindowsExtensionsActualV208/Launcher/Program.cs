using System.Diagnostics;
using System.Text.Json;

if (args.Length < 5) throw new ArgumentException("Launcher ACTOR RUNNER FIXTURE HARNESS_SOURCE_ROOT NEW_EXTERNAL_RESULT_PREFIX [TUnit options]");
string actor = Path.GetFullPath(args[0]), runner = Path.GetFullPath(args[1]), fixture = Path.GetFullPath(args[2]), source = Path.GetFullPath(args[3]), prefix = Path.GetFullPath(args[4]);
string[] roots = [actor, runner, fixture];
Guard.Require(roots.Distinct().Count() == roots.Length && !roots.Any(a => roots.Any(b => a != b && Guard.Under(a, b))), "Actor, runner and fixture must be independent non-nested trees.");
Guard.Require(!roots.Append(source).Any(root => Guard.Under(prefix, root)), "Result prefix must be external to all immutable trees.");
Guard.Require(!args.Skip(5).Any(option => option.Contains("filter", StringComparison.OrdinalIgnoreCase) || option.Contains("settings", StringComparison.OrdinalIgnoreCase)), "All files and cases require unfiltered coverage; settings/filter options are forbidden.");
Guard.Require(args.Skip(5).Contains("--coverage") && args.Skip(5).Contains("cobertura"), "One unfiltered Cobertura collection is required.");
Guard.Fixture(fixture);
var bindings = new List<Binding>();
foreach (string input in Directory.GetFiles(actor, "*", SearchOption.AllDirectories))
{
    string runtime = Path.Combine(runner, Path.GetRelativePath(actor, input));
    Guard.Require(File.Exists(runtime) && File.ReadAllBytes(input).AsSpan().SequenceEqual(File.ReadAllBytes(runtime)) && Guard.Hash(input) == Guard.Hash(runtime), "Prelaunch actor/runtime bytes differ: " + runtime);
    string? mvid = Path.GetExtension(input) == ".dll" ? Guard.Mvid(input) : null;
    Guard.Require(mvid is null || mvid == Guard.Mvid(runtime), "Prelaunch MVID mismatch.");
    bindings.Add(new(input, runtime, Guard.Hash(input), mvid));
}
foreach (string name in new[] { "RPF.Wpf.Compatibility", "RPF.System.Xaml.Build" })
{
    Guard.Require(bindings.Any(binding => Path.GetFileName(binding.runtime) == name + ".dll"), "Actual actor missing: " + name);
    Guard.Require(bindings.Any(binding => Path.GetFileName(binding.runtime) == name + ".pdb"), "Actual actor portable symbols missing: " + name);
}
string repository = Directory.GetParent(Directory.GetParent(source)!.FullName)!.FullName;
string msBuildRuntime = Path.GetFullPath(Environment.GetEnvironmentVariable("EXTENSIONS_V208_MSBUILD_RUNTIME") ?? throw new InvalidOperationException("Select the same genuine SDK10 MSBuild runtime directory used to build Focused."));
string[] msBuildNames = ["Microsoft.Build.Framework", "Microsoft.Build.Utilities.Core", "Microsoft.NET.StringTools", "System.Configuration.ConfigurationManager", "System.Diagnostics.EventLog", "System.Security.Cryptography.ProtectedData"];
var msBuildClosure = Guard.RuntimeClosure(Path.Combine(actor, "RPF.System.Xaml.Build.dll"), runner, msBuildRuntime, msBuildNames);
string[] compatibilitySources = ["src/RPF.Wpf.Compatibility/ExtensionsOwnerPolicy.cs", "src/RPF.Wpf.Compatibility/CompatibilityLoadContext.cs", "src/RPF.Wpf.Compatibility/WpfCompatibilityHost.cs"];
string[] taskSources = ["build/tasks/SystemWindowsExtensionsOwner/ValidateExtensionsOwner.cs"];
Guard.PairSources(Path.Combine(actor, "RPF.Wpf.Compatibility.dll"), Path.Combine(actor, "RPF.Wpf.Compatibility.pdb"), repository, compatibilitySources);
Guard.PairSources(Path.Combine(actor, "RPF.System.Xaml.Build.dll"), Path.Combine(actor, "RPF.System.Xaml.Build.pdb"), repository, taskSources);
Dictionary<string, string> Sources() => Directory.GetFiles(source, "*", SearchOption.AllDirectories)
    .Where(path => !path.Contains("/bin/", StringComparison.Ordinal) && !path.Contains("/obj/", StringComparison.Ordinal))
    .Concat(compatibilitySources.Concat(taskSources).Select(relative => Path.Combine(repository, relative)))
    .Concat(msBuildNames.Select(name => Path.Combine(msBuildRuntime, name + ".dll")))
    .Order(StringComparer.Ordinal).ToDictionary(path => path, Guard.Hash);
var sourceFiles = Sources();
var before = Guard.Inventory(roots);
string manifest = prefix + "-manifest.json", observations = prefix + "-observations.json", restoration = prefix + "-restoration.json";
Guard.Require(!new[] { manifest, observations, restoration, prefix + "-stdout.txt", prefix + "-stderr.txt" }.Any(File.Exists), "Fresh external result prefix required.");
Directory.CreateDirectory(Path.GetDirectoryName(prefix)!);
Guard.Save(manifest, new { actor, runner, fixture, source, sourceFiles, bindings, msBuildRuntime, msBuildClosure, files = before, fixtureManifestSha256 = Guard.Hash(Path.Combine(fixture, "manifest.json")) });
string manifestHash = Guard.Hash(manifest);
var start = new ProcessStartInfo(Environment.ProcessPath!) { RedirectStandardOutput = true, RedirectStandardError = true };
start.ArgumentList.Add(Path.Combine(runner, "ExtensionsFocusedV208.dll"));
foreach (string option in args.Skip(5)) start.ArgumentList.Add(option);
start.Environment["EXTENSIONS_V208_MANIFEST"] = manifest;
start.Environment["EXTENSIONS_V208_OUTPUT"] = observations;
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
bool unchanged = Guard.Same(before, after), sourcesUnchanged = Guard.Same(sourceFiles, Sources()), manifestUnchanged = Guard.Hash(manifest) == manifestHash;
bool restoredBindings = bindings.All(binding => File.Exists(binding.runtime) && File.ReadAllBytes(binding.source).AsSpan().SequenceEqual(File.ReadAllBytes(binding.runtime)) && Guard.Hash(binding.runtime) == binding.sha256 && (binding.mvid is null || Guard.Mvid(binding.runtime) == binding.mvid));
Guard.Save(restoration, new { child.ExitCode, timedOut, unchanged, sourcesUnchanged, manifestUnchanged, restoredBindings, files = after });
Guard.Fixture(fixture);
Guard.Require(unchanged && sourcesUnchanged && manifestUnchanged && restoredBindings, "Recursive post-restoration/source/manifest/byte/SHA/MVID guard failed.");
Guard.Require(!timedOut, "180-second collector watchdog expired.");
Guard.Require(File.Exists(observations) && File.Exists(observations + ".audit.json"), "Public observations and in-flight actor audit required.");
Environment.ExitCode = child.ExitCode;

internal sealed record Binding(string source, string runtime, string sha256, string? mvid);
