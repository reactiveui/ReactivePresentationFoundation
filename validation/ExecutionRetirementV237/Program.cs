using System.Reflection;
using System.Security.Cryptography;
using System.Text.Json;

// Specific, bounded retirement. Freeze and verification are read-only outside the evidence bundle.
const string Repo = "/workspace/ReactivePresentationFoundation";
const string Durable = "docs/validation/hourly-regression-2026-10-17-0313";
const string V11 = "artifacts/hourly-regression-v11/pinned";
const string V9 = "artifacts/hourly-regression-v9/pinned";
string[] targets = ["artifacts/hourly-regression-v10/pinned"];
string[] scopes = ["artifacts/hourly-regression-v10", "artifacts/hourly-regression-v11", V9, Durable, "docs/validation/hourly-regression-2026-10-16-1620/records", "validation/ContentFocus/records", "validation/XamlReaderWriterExceptionsParity/records"];
bool started = false;
void Require(bool ok, string message) { if (!ok) throw new InvalidOperationException(message + (started ? "; deletion has begun: inspect partial state" : "; no deletion performed")); }
string Full(string relative) => Path.GetFullPath(Path.Combine(Repo, relative));
bool Within(string p, string root) => p == root || p.StartsWith(root + "/", StringComparison.Ordinal);
bool Retiring(string p) => targets.Any(t => Within(p, t));
string Hash(string path) { using var stream = File.OpenRead(path); return Convert.ToHexString(SHA256.HashData(stream)).ToLowerInvariant(); }
void NoLinks(string path)
{
    for (string? p = Path.GetFullPath(path); p != null; p = Path.GetDirectoryName(p))
        Require((File.GetAttributes(p) & FileAttributes.ReparsePoint) == 0, "Linked entry or ancestor: " + p);
}
Entry Describe(string relative)
{
    Require(!relative.Contains('\n') && !relative.Contains('\r') && !relative.Contains('\t'), "Unsupported inventory path");
    var path = Full(relative); Require(Within(path, Repo), "Inventory escapes repository"); NoLinks(path);
    var attr = File.GetAttributes(path);
    if ((attr & FileAttributes.Directory) != 0) return new(relative, true, 0, "");
    long length = new FileInfo(path).Length; var hash = Hash(path);
    Require(new FileInfo(path).Length == length, "Length changed during hashing: " + path);
    return new(relative, false, length, hash);
}
IEnumerable<string> Walk(string relative)
{
    if (targets.Contains(relative) && !Directory.Exists(Full(relative))) yield break;
    NoLinks(Full(relative)); yield return relative;
    foreach (var p in Directory.EnumerateFileSystemEntries(Full(relative)).Order(StringComparer.Ordinal))
    {
        var rel = Path.GetRelativePath(Repo, p); NoLinks(p);
        if (Directory.Exists(p)) { foreach (var child in Walk(rel)) yield return child; }
        else yield return rel;
    }
}
Snapshot Capture()
{
    var paths = scopes.SelectMany(Walk).Distinct(StringComparer.Ordinal).Order(StringComparer.Ordinal);
    return new(paths.Select(Describe).ToArray());
}
void Save(string path, object value)
{
    Require(!File.Exists(path), "Refusing to overwrite evidence: " + path);
    using var stream = new FileStream(path, FileMode.CreateNew, FileAccess.Write, FileShare.None);
    JsonSerializer.Serialize(stream, value, new JsonSerializerOptions { WriteIndented = true }); stream.Flush(true);
}
void Compare(Snapshot expected, Snapshot actual, bool after)
{
    var wanted = after ? expected.Entries.Where(e => !Retiring(e.Path)).ToArray() : expected.Entries;
    Require(wanted.SequenceEqual(actual.Entries), "Recursive path/length/SHA-256 inventory changed (addition, removal, link, or bytes)");
}
void CheckManifest(string manifest, string baseDirectory, string allowedRoot, int count, Snapshot snapshot)
{
    NoLinks(Full(manifest));
    var lines = File.ReadAllLines(Full(manifest));
    Require(lines.Length == count, "Unexpected manifest count: " + manifest);
    var seen = new HashSet<string>(StringComparer.Ordinal);
    foreach (var line in lines)
    {
        Require(line.Length > 66 && line[64..66] == "  " && line[..64].All(Uri.IsHexDigit), "Malformed SHA-256 manifest: " + manifest);
        var path = Path.GetFullPath(Path.Combine(Full(baseDirectory), line[66..]));
        Require(Within(path, Full(allowedRoot)) && path != Full(allowedRoot), "Manifest path outside exact retained root");
        var relative = Path.GetRelativePath(Repo, path);
        Require(seen.Add(relative), "Duplicate manifest path");
        var entry = snapshot.Entries.SingleOrDefault(e => e.Path == relative && !e.Directory);
        Require(entry != null && entry.Sha256 == line[..64].ToLowerInvariant(), "Manifest checksum mismatch: " + relative);
    }
    if (allowedRoot == V11)
        Require(snapshot.Entries.Count(e => !e.Directory && Within(e.Path, V11)) == count, "v11 must retain full 1021 files");
}
void Guards(Snapshot before)
{
    var targetFiles = before.Entries.Where(e => !e.Directory && Retiring(e.Path)).ToArray();
    Require(targetFiles.Length == 1009 && targetFiles.Sum(e => e.Length) == 1462253677L, "v10 exact file count/logical bytes differ");
    string[] names = ["ReactiveUI.Primitives.dll", "ReactiveUI.Primitives.Core.dll", "ReactiveUI.Disposables.dll"];
    Require(before.Entries.Where(e => !e.Directory && Within(e.Path, V9)).Select(e => e.Path).Order(StringComparer.Ordinal).SequenceEqual(names.Select(n => V9 + "/RPF.WindowsBase.Tests/" + n).Order(StringComparer.Ordinal)), "Unexpected v9 host dependencies");
    CheckManifest("artifacts/hourly-regression-v11/pinned-before.sha256", ".", V11, 1021, before);
    CheckManifest(Durable + "/records.sha256", Durable, Durable, 50, before);
    Require(before.Entries.Any(e => e.Path == Durable + "/receipt.json" && e.Length > 0), "Missing durable receipt");
}
Require(args.Length >= 2 && args[0] is "freeze" or "verify" or "delete", "Usage: freeze BUNDLE CONSUMER-EVIDENCE | verify/delete BUNDLE BEFORE-SHA256");
var bundle = Path.GetFullPath(args[1]);
Require(!Within(bundle, Repo) && !Within(Repo, bundle), "Evidence bundle must be outside repository and cannot contain repository");
Require(!Within(bundle, Full("validation/ExecutionRetirementV237")), "Keep evidence external to helper build/source folder");
Require(args.Length == 3, "Exactly three arguments required");
foreach (var target in targets) Require(Full(target) == Repo + "/" + target && scopes.Any(s => Within(target, s)), "Exact full-target path guard failed");
if (args[0] == "freeze")
{
    Require(!Directory.Exists(bundle) && !File.Exists(bundle), "Freeze requires a fresh evidence directory");
    NoLinks(Path.GetDirectoryName(bundle)!);
    var consumer = Path.GetFullPath(args[2]); NoLinks(consumer); Require(new FileInfo(consumer).Length > 0, "Consumer review evidence is empty");
    var before = Capture();
    foreach (var target in targets)
    {
        var files = before.Entries.Where(e => !e.Directory && Within(e.Path, target)).ToArray(); Require(files.Length > 0, "Missing/empty exact retirement target: " + target);
        Console.WriteLine($"TARGET {target}: {files.Length} files; {files.Sum(e => e.Length)} logical bytes");
    }
    Guards(before);
    Directory.CreateDirectory(bundle); NoLinks(bundle);
    using (var output = new FileStream(Path.Combine(bundle, "consumer-review.txt"), FileMode.CreateNew, FileAccess.Write)) { using var input = File.OpenRead(consumer); input.CopyTo(output); output.Flush(true); }
    Save(Path.Combine(bundle, "before.json"), new Freeze(1, Repo, targets, scopes, Hash(Assembly.GetExecutingAssembly().Location), Hash(Path.Combine(bundle, "consumer-review.txt")), before));
    Console.WriteLine("BEFORE_SHA256=" + Hash(Path.Combine(bundle, "before.json")));
    Console.WriteLine("Frozen immutable expectations; exact historical binary replay will be retired. Review consumer evidence and this manifest before delete."); return;
}
NoLinks(bundle); var beforePath = Path.Combine(bundle, "before.json"); NoLinks(beforePath);
Require(args[2].Length == 64 && Hash(beforePath) == args[2].ToLowerInvariant(), "Before manifest SHA-256 does not match externally supplied immutable expectation");
var frozen = JsonSerializer.Deserialize<Freeze>(File.ReadAllText(beforePath))!;
Require(frozen.Version == 1 && frozen.Repo == Repo && frozen.Targets.SequenceEqual(targets) && frozen.Scopes.SequenceEqual(scopes), "Frozen exact path guards differ");
Require(frozen.ToolSha256 == Hash(Assembly.GetExecutingAssembly().Location), "Tool binary changed since freeze");
NoLinks(Path.Combine(bundle, "consumer-review.txt")); Require(frozen.ConsumerSha256 == Hash(Path.Combine(bundle, "consumer-review.txt")), "Consumer evidence changed");
Require(!File.Exists(Path.Combine(bundle, "after.json")) && !File.Exists(Path.Combine(bundle, "deletion-started.json")), "Already started/completed; inspect evidence and partial state");
Compare(frozen.Before, Capture(), false);
Guards(frozen.Before);
long count = frozen.Before.Entries.LongCount(e => !e.Directory && Retiring(e.Path));
long bytes = frozen.Before.Entries.Where(e => !e.Directory && Retiring(e.Path)).Sum(e => e.Length);
Console.WriteLine($"All guards passed: retire {count} files; {bytes} logical bytes. Durable records, retained siblings and v9/v11 checksums unchanged.");
if (args[0] == "verify") { Console.WriteLine("Verification only: no deletion performed."); return; }
// Durable complete pre-inventory and consumer evidence already verified; all checks precede mutation.
Save(Path.Combine(bundle, "deletion-started.json"), new { BeforeSha256 = args[2], Files = count, LogicalBytes = bytes, StartedUtc = DateTime.UtcNow });
started = true;
foreach (var e in frozen.Before.Entries.Where(e => !e.Directory && Retiring(e.Path)))
{
    Require(targets.Any(t => Within(e.Path, t)) && Full(e.Path).StartsWith(Repo + "/artifacts/", StringComparison.Ordinal), "Deletion full-path guard");
    NoLinks(Full(e.Path)); Require(Hash(Full(e.Path)) == e.Sha256 && new FileInfo(Full(e.Path)).Length == e.Length, "Target changed immediately before deletion");
    File.Delete(Full(e.Path));
}
foreach (var e in frozen.Before.Entries.Where(e => e.Directory && Retiring(e.Path)).OrderByDescending(e => e.Path.Length))
{
    NoLinks(Full(e.Path)); Require(!Directory.EnumerateFileSystemEntries(Full(e.Path)).Any(), "Unexpected added entry; refuse directory deletion"); Directory.Delete(Full(e.Path), false);
}
var after = Capture(); Save(Path.Combine(bundle, "after.json"), after); Compare(frozen.Before, after, true);
CheckManifest("artifacts/hourly-regression-v11/pinned-before.sha256", ".", V11, 1021, after);
CheckManifest(Durable + "/records.sha256", Durable, Durable, 50, after);
Require(!Directory.Exists(Full(targets[0])) && !File.Exists(Full(targets[0])), "Retirement target still exists");
Save(Path.Combine(bundle, "receipt.json"), new { BeforeSha256 = args[2], AfterSha256 = Hash(Path.Combine(bundle, "after.json")), Target = targets[0], Files = count, LogicalBytes = bytes, CompletedUtc = DateTime.UtcNow, RetainedV11Files = 1021, DurableManifestChecks = 50, HistoricalProtection = "Supersedes only historical v10 pinned retention; earlier historical documents and all other protections remain unchanged", Replay = "Exact historical v10 binary replay retired" });
Console.WriteLine($"Retired exactly {count} generated files ({bytes} logical bytes). All recorded survivors unchanged. Exact historical binary replay is retired; source, metadata, coverage, results and consumer evidence remain.");
Console.WriteLine("AFTER_SHA256=" + Hash(Path.Combine(bundle, "after.json")));

record Entry(string Path, bool Directory, long Length, string Sha256);
record Snapshot(Entry[] Entries);
record Freeze(int Version, string Repo, string[] Targets, string[] Scopes, string ToolSha256, string ConsumerSha256, Snapshot Before);
