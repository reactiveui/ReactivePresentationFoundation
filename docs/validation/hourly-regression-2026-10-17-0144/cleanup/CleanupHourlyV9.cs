using System.Diagnostics;
using System.Security.Cryptography;

// Deliberately specific to this completed run. Root reviews and executes this tool.
const string repo = "/workspace/ReactivePresentationFoundation";
const string evidenceCommit = "b765ed5705218b2f2fa9e2d70305d75f9e0932cd";
const string evidenceRelative = "docs/validation/hourly-regression-2026-10-17-0144";
var evidence = Path.Combine(repo, evidenceRelative);
var v9Root = Path.Combine(repo, "artifacts/hourly-regression-v9/pinned");
var v10Root = Path.Combine(repo, "artifacts/hourly-regression-v10/pinned");
var preservedPaths = new[]
{
    Path.Combine(v9Root, "RPF.WindowsBase.Tests/ReactiveUI.Primitives.dll"),
    Path.Combine(v9Root, "RPF.WindowsBase.Tests/ReactiveUI.Primitives.Core.dll"),
    Path.Combine(v9Root, "RPF.WindowsBase.Tests/ReactiveUI.Disposables.dll")
};
bool deletionStarted = false;
Require(args.Length == 1 && (args[0] == "--verify-only" || args[0] == "--delete"), "Specify --verify-only or --delete explicitly");

string Canonical(string path) => Path.GetFullPath(path);
void Require(bool condition, string message)
{
    if (!condition) throw new InvalidOperationException(message + (deletionStarted ? "; deletion phase has begun; inspect state" : "; no files deleted"));
}
string Hash(string path) => Convert.ToHexString(SHA256.HashData(File.ReadAllBytes(path)));
void NoLinks(string path)
{
    for (string? current = Canonical(path); current != null; current = Path.GetDirectoryName(current))
        Require((File.GetAttributes(current) & FileAttributes.ReparsePoint) == 0, $"Linked path or ancestor: {current}");
}
(string Hash, string Path)[] ReadManifest(string path, string root, bool relative = false)
{
    NoLinks(path);
    var prefix = Canonical(root) + Path.DirectorySeparatorChar;
    var entries = new List<(string Hash, string Path)>();
    foreach (var line in File.ReadAllLines(path))
    {
        Require(line.Length >= 67 && line[64..66] == "  " && line[..64].All(Uri.IsHexDigit), "Malformed SHA-256 manifest");
        var raw = line[66..];
        Require(relative ? raw.StartsWith("./", StringComparison.Ordinal) : Path.IsPathFullyQualified(raw), "Unexpected manifest path format");
        var full = Canonical(relative ? Path.Combine(root, raw) : raw);
        Require(full.StartsWith(prefix, StringComparison.Ordinal), "Manifest path escapes root");
        entries.Add((line[..64], full));
    }
    Require(entries.Select(e => e.Path).Distinct(StringComparer.Ordinal).Count() == entries.Count, "Duplicate manifest path");
    return entries.ToArray();
}
(string[] Files, string[] Directories) Inventory(string root)
{
    NoLinks(root);
    var files = new List<string>();
    var directories = new List<string>();
    var pending = new Stack<string>();
    pending.Push(Canonical(root));
    var prefix = Canonical(root) + Path.DirectorySeparatorChar;
    while (pending.Count != 0)
    {
        foreach (var item in Directory.EnumerateFileSystemEntries(pending.Pop()))
        {
            var path = Canonical(item);
            Require(path.StartsWith(prefix, StringComparison.Ordinal), "Inventory path escapes root");
            var attributes = File.GetAttributes(path);
            Require((attributes & FileAttributes.ReparsePoint) == 0, $"Linked inventory entry: {path}");
            if ((attributes & FileAttributes.Directory) != 0) { directories.Add(path); pending.Push(path); }
            else files.Add(path);
        }
    }
    return (files.Order(StringComparer.Ordinal).ToArray(), directories.Order(StringComparer.Ordinal).ToArray());
}
string[] ExpectedDirectories((string Hash, string Path)[] entries, string root)
{
    var dirs = new HashSet<string>(StringComparer.Ordinal);
    foreach (var entry in entries)
        for (var dir = Path.GetDirectoryName(entry.Path)!; dir != root; dir = Path.GetDirectoryName(dir)!)
        {
            Require(dir.StartsWith(root + Path.DirectorySeparatorChar, StringComparison.Ordinal), "Manifest directory escapes root");
            dirs.Add(dir);
        }
    // This known empty directory is present in both complete runtime inventories.
    dirs.Add(Path.Combine(root, "RPF.WindowsBase.Tests/artifacts"));
    return dirs.Order(StringComparer.Ordinal).ToArray();
}
void VerifyTree(string root, (string Hash, string Path)[] entries, string label)
{
    Require(entries.Length == 1009, $"Unexpected {label} manifest count");
    var inventory = Inventory(root);
    Require(inventory.Files.SequenceEqual(entries.Select(e => e.Path).Order(StringComparer.Ordinal), StringComparer.Ordinal), $"Unexpected {label} files");
    Require(inventory.Directories.SequenceEqual(ExpectedDirectories(entries, root), StringComparer.Ordinal), $"Unexpected {label} directories");
    foreach (var entry in entries)
        Require(Hash(entry.Path).Equals(entry.Hash, StringComparison.OrdinalIgnoreCase), $"Changed {label} bytes: {entry.Path}");
}
void VerifyRestoration(string path, (string Hash, string Path)[] entries)
{
    NoLinks(path);
    var lines = File.ReadAllLines(path);
    Require(lines.Length == 1009, "Unexpected restoration check count");
    var paths = lines.Select(line =>
    {
        Require(line.EndsWith(": OK", StringComparison.Ordinal), "Failed or malformed restoration check");
        return Canonical(line[..^4]);
    }).Order(StringComparer.Ordinal);
    Require(paths.SequenceEqual(entries.Select(e => e.Path).Order(StringComparer.Ordinal), StringComparer.Ordinal), "Restoration check inventory mismatch");
}
void VerifyCommitted(string path)
{
    NoLinks(path);
    var relative = Path.GetRelativePath(repo, path);
    Require(!relative.StartsWith("..", StringComparison.Ordinal), "Evidence path escapes repository");
    var start = new ProcessStartInfo("git") { WorkingDirectory = repo, RedirectStandardOutput = true, RedirectStandardError = true, UseShellExecute = false };
    start.ArgumentList.Add("show");
    start.ArgumentList.Add($"{evidenceCommit}:{relative}");
    using var process = Process.Start(start)!;
    using var committed = new MemoryStream();
    var errorTask = process.StandardError.ReadToEndAsync();
    process.StandardOutput.BaseStream.CopyTo(committed);
    process.WaitForExit();
    var error = errorTask.GetAwaiter().GetResult();
    Require(process.ExitCode == 0, $"Evidence is not present at accepted commit: {relative}: {error}");
    Require(File.ReadAllBytes(path).AsSpan().SequenceEqual(committed.ToArray()), $"Evidence differs from accepted commit: {relative}");
}

// ALL guards complete before the first deletion. This tool never writes evidence.
var v9Manifest = Path.Combine(repo, "artifacts/hourly-regression-v9/pinned-before.sha256");
var durableV9Manifest = Path.Combine(repo, "docs/validation/hourly-regression-2026-10-16-2356/pinned-after.sha256");
VerifyCommitted(durableV9Manifest);
NoLinks(v9Manifest);
Require(File.ReadAllBytes(v9Manifest).AsSpan().SequenceEqual(File.ReadAllBytes(durableV9Manifest)), "v9 source manifest differs from committed durable inventory");
var v9 = ReadManifest(v9Manifest, v9Root);
VerifyTree(v9Root, v9, "v9");
var v10 = ReadManifest(Path.Combine(evidence, "pinned-after.sha256"), v10Root);
VerifyTree(v10Root, v10, "v10");
Require(File.ReadAllBytes(Path.Combine(evidence, "pinned-before.sha256")).AsSpan().SequenceEqual(File.ReadAllBytes(Path.Combine(evidence, "pinned-after.sha256"))), "v10 before/after manifests differ");
var recordsPath = Path.Combine(evidence, "records.sha256");
VerifyCommitted(recordsPath);
var records = ReadManifest(recordsPath, evidence, relative: true);
Require(records.Length == 53, "Unexpected durable evidence count");
Require(records.Count(e => Path.GetDirectoryName(e.Path) == Path.Combine(evidence, "logs") && e.Path.EndsWith(".log.gz", StringComparison.Ordinal)) == 16, "Unexpected durable consumer log count");
foreach (var entry in records)
{
    VerifyCommitted(entry.Path);
    Require(Hash(entry.Path).Equals(entry.Hash, StringComparison.OrdinalIgnoreCase), $"Durable evidence checksum mismatch: {entry.Path}");
}
Require(records.Any(e => e.Path == Path.Combine(evidence, "report.md")) && new FileInfo(Path.Combine(evidence, "report.md")).Length > 0, "Durable report missing");
foreach (var name in new[] { "pinned-after-check.txt", "pinned-root-after-check.txt" })
{
    VerifyRestoration(Path.Combine(evidence, name), v10);
    VerifyRestoration(Path.Combine(repo, "artifacts/hourly-regression-v10", name), v10);
}
var preserved = v9.Where(e => preservedPaths.Contains(e.Path, StringComparer.Ordinal)).ToArray();
Require(preserved.Length == 3, "Exact three active host dependencies are not in v9 manifest");
var retiring = v9.Where(e => !preservedPaths.Contains(e.Path, StringComparer.Ordinal)).ToArray();
Require(retiring.Length == 1006, "Unexpected retiring file count");
long bytes = retiring.Sum(e => new FileInfo(e.Path).Length);
long preservedBytes = preserved.Sum(e => new FileInfo(e.Path).Length);
Console.WriteLine($"Prechecks passed: retire {retiring.Length} files ({bytes} bytes); preserve {preserved.Length} files ({preservedBytes} bytes); v10 1009 files intact.");
foreach (var entry in preserved) Console.WriteLine($"PRESERVED {entry.Hash.ToLowerInvariant()}  {entry.Path}");
if (args[0] == "--verify-only") { Console.WriteLine("Verification only; no files deleted."); return; }

deletionStarted = true;
foreach (var entry in retiring) File.Delete(entry.Path);
foreach (var directory in Inventory(v9Root).Directories.OrderByDescending(p => p.Length))
    if (!Directory.EnumerateFileSystemEntries(directory).Any()) Directory.Delete(directory, recursive: false);
var remaining = Inventory(v9Root);
Require(remaining.Files.SequenceEqual(preservedPaths.Order(StringComparer.Ordinal), StringComparer.Ordinal), "Unexpected post-cleanup v9 inventory");
Require(remaining.Directories.SequenceEqual(new[] { Path.Combine(v9Root, "RPF.WindowsBase.Tests") }, StringComparer.Ordinal), "Unexpected post-cleanup v9 directories");
foreach (var entry in preserved) Require(Hash(entry.Path).Equals(entry.Hash, StringComparison.OrdinalIgnoreCase), $"Preserved dependency changed: {entry.Path}");
VerifyTree(v10Root, v10, "v10 post-cleanup");
Console.WriteLine($"Retired exactly {retiring.Length} v9 generated runtime files ({bytes} bytes). Preserved exact three active host dependencies unchanged; all 1009 v10 files unchanged. v9 logs/results/manifests retained.");
