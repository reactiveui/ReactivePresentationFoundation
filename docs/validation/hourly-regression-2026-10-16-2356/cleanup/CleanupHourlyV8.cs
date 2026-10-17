using System.Security.Cryptography;

const string repo = "/workspace/ReactivePresentationFoundation";
var v8Root = Path.Combine(repo, "artifacts/hourly-regression-v8/pinned");
var v8Manifest = Path.Combine(repo, "artifacts/hourly-regression-v8/pinned-before.sha256");
var v9Root = Path.Combine(repo, "artifacts/hourly-regression-v9/pinned");
var v9Manifest = Path.Combine(repo, "docs/validation/hourly-regression-2026-10-16-2356/pinned-after.sha256");
var v9Restoration = Path.Combine(repo, "artifacts/hourly-regression-v9/pinned-after-check.txt");
var v9Report = Path.Combine(repo, "docs/validation/hourly-regression-2026-10-16-2356/report.md");

static string Canonical(string path) => Path.GetFullPath(path);
static string ReadHash(string path)
{
    var hash = Convert.ToHexString(SHA256.HashData(File.ReadAllBytes(path)));
    return hash;
}
static bool IsReparsePoint(string path) => (File.GetAttributes(path) & FileAttributes.ReparsePoint) != 0;
static void Require(bool condition, string message)
{
    if (!condition) throw new InvalidOperationException(message + "; no files deleted");
}
static (string Hash, string Path)[] ReadManifest(string path, string root)
{
    var rootPrefix = Canonical(root) + Path.DirectorySeparatorChar;
    var lines = File.ReadAllLines(path);
    var entries = new List<(string Hash, string Path)>(lines.Length);
    foreach (var line in lines)
    {
        Require(line.Length >= 67 && line[64] == ' ', "Malformed SHA-256 manifest");
        var hash = line[..64];
        Require(hash.All(Uri.IsHexDigit), "Malformed SHA-256 value");
        var fullPath = Canonical(line[66..]);
        Require(fullPath.StartsWith(rootPrefix, StringComparison.Ordinal), "Manifest path escapes pinned root");
        entries.Add((hash, fullPath));
    }
    Require(entries.Select(e => e.Path).Distinct(StringComparer.Ordinal).Count() == entries.Count, "Duplicate manifest path");
    return entries.ToArray();
}
static (string[] Files, string[] Directories) Inventory(string root)
{
    var files = new List<string>();
    var directories = new List<string>();
    var pending = new Stack<string>();
    pending.Push(Canonical(root));
    while (pending.Count > 0)
    {
        var parent = pending.Pop();
        foreach (var entry in Directory.EnumerateFileSystemEntries(parent))
        {
            var path = Canonical(entry);
            var attributes = File.GetAttributes(path);
            Require((attributes & FileAttributes.ReparsePoint) == 0, $"Reparse point in pinned tree: {path}");
            if ((attributes & FileAttributes.Directory) != 0)
            {
                directories.Add(path);
                pending.Push(path);
            }
            else files.Add(path);
        }
    }
    return (files.Order(StringComparer.Ordinal).ToArray(), directories.Order(StringComparer.Ordinal).ToArray());
}
static string[] ExpectedDirectories(IEnumerable<(string Hash, string Path)> entries, string root)
{
    var canonicalRoot = Canonical(root);
    return entries.SelectMany(e =>
    {
        var result = new List<string>();
        var directory = Path.GetDirectoryName(e.Path)!;
        while (!string.IsNullOrEmpty(directory) && !directory.Equals(canonicalRoot, StringComparison.Ordinal))
        {
            Require(directory.StartsWith(canonicalRoot + Path.DirectorySeparatorChar, StringComparison.Ordinal), "Manifest directory escapes pinned root");
            result.Add(directory);
            directory = Path.GetDirectoryName(directory)!;
        }
        return result;
    }).Append(Path.Combine(canonicalRoot, "RPF.WindowsBase.Tests/artifacts")).Distinct(StringComparer.Ordinal).Order(StringComparer.Ordinal).ToArray();
}
static void VerifyTree(string root, (string Hash, string Path)[] entries, int expectedCount, string label)
{
    Require(entries.Length == expectedCount, $"Unexpected {label} manifest entry count");
    Require(Directory.Exists(root) && !IsReparsePoint(root), $"Missing or linked {label} root");
    var inventory = Inventory(root);
    var files = inventory.Files;
    var expectedFiles = entries.Select(e => e.Path).Order(StringComparer.Ordinal).ToArray();
    Require(files.SequenceEqual(expectedFiles, StringComparer.Ordinal), $"Unexpected {label} recursive file inventory");
    var dirs = inventory.Directories;
    Require(dirs.SequenceEqual(ExpectedDirectories(entries, root), StringComparer.Ordinal), $"Unexpected {label} recursive directory inventory");
    foreach (var directory in dirs) Require(!IsReparsePoint(directory), $"Linked directory in {label} tree: {directory}");
    foreach (var entry in entries)
    {
        Require(!IsReparsePoint(entry.Path), $"Linked file in {label} tree: {entry.Path}");
        Require(ReadHash(entry.Path).Equals(entry.Hash, StringComparison.OrdinalIgnoreCase), $"Hash mismatch in {label} tree: {entry.Path}");
    }
}

// Complete every guard, including v9 preservation, before the first deletion.
var v8 = ReadManifest(v8Manifest, v8Root);
VerifyTree(v8Root, v8, 1009, "v8");

var v9 = ReadManifest(v9Manifest, v9Root);
VerifyTree(v9Root, v9, 1009, "v9 restored");
Require(File.Exists(v9Report) && new FileInfo(v9Report).Length > 0 && !IsReparsePoint(v9Report), "Accepted v9 report missing or linked");
Require(File.Exists(v9Restoration) && !IsReparsePoint(v9Restoration), "Accepted v9 restoration check missing or linked");
var restorationLines = File.ReadAllLines(v9Restoration);
Require(restorationLines.Length == 1009, "Unexpected v9 restoration check entry count");
var restorationPaths = restorationLines.Select(line =>
{
    const string suffix = ": OK";
    Require(line.EndsWith(suffix, StringComparison.Ordinal), "Malformed v9 restoration check");
    return Canonical(line[..^suffix.Length]);
}).Order(StringComparer.Ordinal).ToArray();
Require(restorationPaths.SequenceEqual(v9.Select(e => e.Path).Order(StringComparer.Ordinal), StringComparer.Ordinal), "v9 restoration check inventory mismatch");

long bytes = v8.Sum(entry => new FileInfo(entry.Path).Length);
foreach (var entry in v8) File.Delete(entry.Path);
foreach (var directory in Inventory(v8Root).Directories.OrderByDescending(path => path.Length)) Directory.Delete(directory, recursive: false);
Directory.Delete(v8Root, recursive: false);
Console.WriteLine($"Retired {v8.Length} hash-verified generated v8 files ({bytes} bytes) and their now-empty directories. Preserved v8 logs/results/manifests and verified v9 restoration/report.");
