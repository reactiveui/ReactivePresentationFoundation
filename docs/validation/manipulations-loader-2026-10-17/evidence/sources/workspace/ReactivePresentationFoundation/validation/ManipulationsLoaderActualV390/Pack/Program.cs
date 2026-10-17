using System.Diagnostics;
using System.Text.Json;

if (args.Length != 6) throw new ArgumentException("Pack REPOSITORY CALLER_OUTPUT COMPATIBILITY_OUTPUT FRAMEWORK_OUTPUT MANIPULATIONS_OUTPUT NEW_EXTERNAL_ROOT");
string repository = Path.GetFullPath(args[0]), caller = Path.GetFullPath(args[1]), compatibility = Path.GetFullPath(args[2]), framework = Path.GetFullPath(args[3]), manipulations = Path.GetFullPath(args[4]), root = Path.GetFullPath(args[5]);
string source = Path.Combine(repository, "validation/ManipulationsLoaderActualV390");
string self = System.Reflection.Assembly.GetExecutingAssembly().Location;
Proof.PairSources(self, Path.ChangeExtension(self, ".pdb"), repository, ["validation/ManipulationsLoaderActualV390/Pack/Program.cs", "validation/ManipulationsLoaderActualV390/Shared/Proof.cs", "validation/ManipulationsLoaderActualV390/Shared/Guard.cs"]);
Guard.Require(!Directory.Exists(root) && !Guard.Under(root, repository), "A fresh external root is required.");
Proof.FrozenSource(source, repository);
string Git(params string[] options)
{
    var start = new ProcessStartInfo("git") { WorkingDirectory = repository, RedirectStandardOutput = true, RedirectStandardError = true };
    foreach (string option in options) start.ArgumentList.Add(option);
    using var child = Process.Start(start)!;
    string value = child.StandardOutput.ReadToEnd();
    string error = child.StandardError.ReadToEnd();
    child.WaitForExit();
    Guard.Require(child.ExitCode == 0, "Read-only baseline verification failed: " + error);
    return value;
}
using var pin = JsonDocument.Parse(File.ReadAllText(Path.Combine(source, "SourceFreeze.json")));
string baseline = pin.RootElement.GetProperty("baseline").GetString()!;
string currentHead = Git("rev-parse", "HEAD").Trim();
string loader = Proof.CompatibilitySources[0];
string prior = Git("show", baseline + ":" + loader);
const string oldPredicate = "or \"System.Windows.Controls.Ribbon\" ||";
const string newPredicate = "or \"System.Windows.Controls.Ribbon\" or \"System.Windows.Input.Manipulations\" ||";
Guard.Require(Guard.TextHash(prior) == pin.RootElement.GetProperty("baselineLoaderSha256").GetString(), "Immutable baseline loader bytes differ.");
Guard.Require(prior.Split(oldPredicate, StringSplitOptions.None).Length == 2, "Exactly one reviewed insertion point is required.");
string expected = prior.Replace(oldPredicate, newPredicate, StringComparison.Ordinal);
string committed = Git("show", currentHead + ":" + loader);
Guard.Require(committed == prior || committed == expected, "Current HEAD's whole loader must equal either the immutable pinned baseline (including Ribbon) or its exact Manipulations addition.");
string final = File.ReadAllText(Path.Combine(repository, loader));
Guard.Require(final == expected, "The working loader must equal the whole pinned baseline with exactly the Manipulations predicate addition.");
Proof.PairSources(Path.Combine(compatibility, "RPF.Wpf.Compatibility.dll"), Path.Combine(compatibility, "RPF.Wpf.Compatibility.pdb"), repository, Proof.CompatibilitySources);
Proof.PairSources(Path.Combine(manipulations, Proof.Owner + ".dll"), Path.Combine(manipulations, Proof.Owner + ".pdb"), repository, Proof.OwnerSources);
Proof.PairSources(Path.Combine(caller, Proof.Caller + ".dll"), Path.Combine(caller, Proof.Caller + ".pdb"), repository, Proof.CallerSources);
Directory.CreateDirectory(root);
File.WriteAllText(Path.Combine(root, "loader-against-HEAD.diff"), Git("diff", "--no-ext-diff", "--unified=0", "HEAD", "--", loader));
File.Copy(Path.Combine(source, "ChangedSpan.json"), Path.Combine(root, "ChangedSpan.json"));
Guard.Save(Path.Combine(root, "predicate-pe-pdb-source.json"), Proof.PredicateScope(Path.Combine(compatibility, "RPF.Wpf.Compatibility.dll"), Path.Combine(compatibility, "RPF.Wpf.Compatibility.pdb")));
string actor = Path.Combine(root, "actor"), fixture = Path.Combine(root, "fixture");
Directory.CreateDirectory(actor);
Directory.CreateDirectory(fixture);
var originals = new Dictionary<string, string>(StringComparer.Ordinal);
void Copy(string input, string destination)
{
    Directory.CreateDirectory(Path.GetDirectoryName(destination)!);
    if (File.Exists(destination)) Guard.Require(Guard.Hash(input) == Guard.Hash(destination), "Actual product outputs disagree: " + destination);
    else File.Copy(input, destination);
    originals.TryAdd(input, Guard.Hash(input));
}
foreach (string extension in new[] { ".dll", ".pdb" })
{
    Copy(Path.Combine(compatibility, "RPF.Wpf.Compatibility" + extension), Path.Combine(actor, "RPF.Wpf.Compatibility" + extension));
    Copy(Path.Combine(caller, Proof.Caller + extension), Path.Combine(fixture, "caller", Proof.Caller + extension));
}
foreach (string directory in new[] { compatibility, framework, manipulations })
    foreach (string file in Directory.GetFiles(directory).Where(path => Path.GetExtension(path) is ".dll" or ".pdb"))
        if (!Path.GetFileName(file).StartsWith("RPF.Wpf.Compatibility.", StringComparison.Ordinal)) Copy(file, Path.Combine(fixture, "runtime", Path.GetFileName(file)));
foreach (string name in new[] { "WindowsBase", "PresentationCore", "PresentationFramework", "System.Xaml", "RPF.Core", "System.Windows.Controls.Ribbon", "System.Windows.Extensions", Proof.Owner })
    Guard.Require(File.Exists(Path.Combine(fixture, "runtime", name + ".dll")), "Actual closure missing: " + name);
foreach (var row in Proof.Sources(source, repository)) originals.TryAdd(row.Key, row.Value);
foreach (var row in Proof.PdbSourceFiles([Path.Combine(compatibility, "RPF.Wpf.Compatibility.pdb"), Path.Combine(manipulations, Proof.Owner + ".pdb"), Path.Combine(caller, Proof.Caller + ".pdb"), Path.ChangeExtension(self, ".pdb")])) originals.TryAdd(row.Key, row.Value);
var files = Guard.Inventory([fixture]).ToDictionary(row => Path.GetRelativePath(fixture, row.Key), row => row.Value);
Guard.Save(Path.Combine(fixture, "manifest.json"), new { baseline, currentHead, scope = "Public loader validation fixture. Actual product closure; no synthetic WPF assemblies or Windows runtime.", originals, files });
Proof.Fixture(fixture);
