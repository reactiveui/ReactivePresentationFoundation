using System.Reflection;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

// Bounded one-time retirement. Audit writes evidence only; execution requires its externally pinned SHA.
const string Scratch = "/workspace/scratch";
string[] targets = [
    Scratch + "/writer-services-v245/writer-runner", Scratch + "/writer-services-v245/services-runner",
    Scratch + "/writer-services-v251/writer-runner", Scratch + "/writer-services-v251/services-runner",
    Scratch + "/writer-services-v255/writer-runner", Scratch + "/writer-services-v257/services-runner",
    Scratch + "/writer-services-v269/writer-runner", Scratch + "/writer-services-v271/writer-runner"
];
const string PlatformLimitation = "These two exact UID-0 platform daemons have unreadable cwd/exe/fd under the task UID. Only their UID, PID, start ticks and exact command line are verified. Their cwd/exe/open descriptors are NOT proven free of retiring paths; all other live processes require full inspection.";
PlatformDaemon[] platformAllowlist = [
    new(202, "0,0,0,0", 1197, string.Join('\0', new[] { "/usr/local/bin/dockerd", "--host=unix:///var/run/docker.sock", "--pidfile=/run/codex-docker/dockerd.pid", "--exec-root=/run/codex-docker/exec-tui5ixs3", "--storage-driver=vfs", "--group=agent", "" })),
    new(253, "0,0,0,0", 1220, string.Join('\0', new[] { "containerd", "--config", "/run/codex-docker/exec-tui5ixs3/containerd/containerd.toml", "" }))
];
bool started = false;
void Require(bool condition, string message)
{
    if (!condition) throw new InvalidOperationException(message + (started ? "; retirement started: inspect partial state and evidence" : "; no deletion performed"));
}
bool Within(string path, string root) => path == root || path.StartsWith(root + "/", StringComparison.Ordinal);
bool Retiring(string path) => targets.Any(t => Within(path, t));
string Hash(string path)
{
    using var stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read);
    return Convert.ToHexString(SHA256.HashData(stream)).ToLowerInvariant();
}
void NoLinks(string path)
{
    Require(Path.GetFullPath(path) == path, "Noncanonical path: " + path);
    for (string? current = path; current != null; current = Path.GetDirectoryName(current))
        Require((File.GetAttributes(current) & FileAttributes.ReparsePoint) == 0, "Linked entry/ancestor: " + current);
}
Entry Describe(string path)
{
    Require(!path.Any(char.IsControl), "Control character in inventory path");
    NoLinks(path);
    if (Directory.Exists(path)) return new(path, true, 0, "");
    var info = new FileInfo(path); long length = info.Length; var stamp = info.LastWriteTimeUtc;
    var sha = Hash(path); info.Refresh();
    Require(info.Length == length && info.LastWriteTimeUtc == stamp, "File changed while hashing: " + path);
    return new(path, false, length, sha);
}
IEnumerable<Entry> Walk(string path)
{
    var entry = Describe(path); yield return entry;
    if (!entry.Directory) yield break;
    foreach (var child in Directory.EnumerateFileSystemEntries(path).Order(StringComparer.Ordinal))
        foreach (var item in Walk(child)) yield return item;
}
string[] Scopes() => targets.Select(Path.GetDirectoryName).Select(p => p!)
    .Append(Scratch + "/writer-services-v275")
    .Append("/workspace/ReactivePresentationFoundation/artifacts/hourly-regression-v11/pinned")
    .Concat(new[] { "ReactiveUI.Primitives.dll", "ReactiveUI.Primitives.Core.dll", "ReactiveUI.Disposables.dll" }
        .Select(name => "/workspace/ReactivePresentationFoundation/artifacts/hourly-regression-v9/pinned/RPF.WindowsBase.Tests/" + name))
    .Concat(Directory.EnumerateFileSystemEntries(Scratch).Where(p => Path.GetFileName(p).StartsWith("xml-markup", StringComparison.Ordinal) || Path.GetFileName(p).StartsWith("datagrid", StringComparison.Ordinal)))
    .Distinct(StringComparer.Ordinal).Order(StringComparer.Ordinal).ToArray();
Entry[] Capture(string[] scopes) => scopes.SelectMany(Walk).OrderBy(e => e.Path, StringComparer.Ordinal).ToArray();
void Equal(Entry[] expected, Entry[] actual) => Require(expected.SequenceEqual(actual), "Frozen recursive paths/types/lengths/SHA-256 differ");
void CandidateGuard(Entry[] entries)
{
    foreach (var target in targets)
    {
        Require(target.StartsWith(Scratch + "/writer-services-v", StringComparison.Ordinal) && Path.GetFullPath(target) == target, "Exact target path guard failed");
        Require(entries.Any(e => e.Path == target && e.Directory), "Missing target directory: " + target);
        var files = entries.Where(e => Within(e.Path, target) && !e.Directory).ToArray();
        Require(files.Length == (target.Contains("/writer-services-v269/", StringComparison.Ordinal) ? 0 : 162), "Target file count differs: " + target);
        if (target.Contains("/writer-services-v269/", StringComparison.Ordinal))
            Require(entries.Count(e => Within(e.Path, target)) == 1, "v269 target must be completely empty");
    }
    var candidates = entries.Where(e => Retiring(e.Path) && !e.Directory).ToArray();
    Require(candidates.Length == 1134 && candidates.Sum(e => e.Length) == 429017855L, "Pinned 1,134-file / 429,017,855-logical-byte audit differs");
}
bool ReferencesTarget(string value) => targets.Any(t =>
{
    int offset = 0;
    while ((offset = value.IndexOf(t, offset, StringComparison.Ordinal)) >= 0)
    {
        int end = offset + t.Length;
        if ((offset == 0 || !char.IsLetterOrDigit(value[offset - 1]) && value[offset - 1] != '_' && value[offset - 1] != '/' && value[offset - 1] != '-') &&
            (end == value.Length || value[end] == '/' || value[end] == '\0' || char.IsWhiteSpace(value[end]) || "\"')]:;,".Contains(value[end]))) return true;
        offset = end;
    }
    return false;
});
bool ProcessGone(string proc) => !Directory.Exists(proc) ||
    (File.ReadAllLines(proc + "/status").FirstOrDefault(l => l.StartsWith("State:", StringComparison.Ordinal)) is string state && (state.Contains("Z (", StringComparison.Ordinal) || state.Contains("X (", StringComparison.Ordinal)));
string ProcessUids(string proc)
{
    var fields = File.ReadAllLines(proc + "/status").Single(l => l.StartsWith("Uid:", StringComparison.Ordinal))
        .Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries).Skip(1).ToArray();
    Require(fields.Length == 4 && fields.All(f => uint.TryParse(f, out _)), "Malformed process UID: " + proc);
    return string.Join(',', fields);
}
PlatformDaemon PlatformIdentity(string proc, string uids, string cmd)
{
    var stat = File.ReadAllText(proc + "/stat");
    var fields = stat[(stat.LastIndexOf(')') + 1)..].Split(' ', StringSplitOptions.RemoveEmptyEntries);
    Require(fields.Length > 19 && ulong.TryParse(fields[19], out _), "Unreadable process start ticks: " + proc);
    return new(int.Parse(Path.GetFileName(proc)), uids, ulong.Parse(fields[19]), cmd);
}
PlatformDaemon[] ProcessGuard(PlatformDaemon[]? expected = null)
{
    Require(OperatingSystem.IsLinux() && Directory.Exists("/proc/self/fd"), "Linux /proc inspection required");
    var taskUids = ProcessUids("/proc/self");
    Require(taskUids == "1000,1000,1000,1000", "Exception policy requires the audited task UID 1000");
    var observed = new List<PlatformDaemon>();
    foreach (var proc in Directory.EnumerateDirectories("/proc").Where(p => int.TryParse(Path.GetFileName(p), out _)))
    {
        try
        {
            if (ProcessGone(proc)) continue;
            var cmd = Encoding.UTF8.GetString(File.ReadAllBytes(proc + "/cmdline"));
            Require(!ReferencesTarget(cmd), "Active candidate command line: " + proc);
            var uids = ProcessUids(proc);
            if (uids != taskUids)
            {
                var identity = PlatformIdentity(proc, uids, cmd);
                Require(platformAllowlist.Contains(identity), "Unapproved foreign-UID process or changed platform daemon: " + proc);
                Require(expected == null || expected.Contains(identity), "Platform daemon differs from frozen audit: " + proc);
                // Narrow explicit exception: cwd/exe/fd are inaccessible at UID 1000.
                // Never represent these daemons as having passed those inspections.
                observed.Add(identity);
                Require(PlatformIdentity(proc, ProcessUids(proc), Encoding.UTF8.GetString(File.ReadAllBytes(proc + "/cmdline"))) == identity,
                    "Platform daemon identity changed during inspection: " + proc);
                continue;
            }
            var workingDirectory = new FileInfo(proc + "/cwd").LinkTarget;
            Require(workingDirectory != null, "Unreadable process cwd: " + proc);
            // A dotnet host can close its assembly fd. Resolve relative command arguments too.
            if (workingDirectory!.StartsWith('/'))
                foreach (var argument in cmd.Split('\0', StringSplitOptions.RemoveEmptyEntries))
                {
                    var pathArgument = argument.Contains('=') ? argument[(argument.IndexOf('=') + 1)..] : argument;
                    if (pathArgument.Contains('/') || pathArgument is "writer-runner" or "services-runner")
                        Require(!Retiring(Path.GetFullPath(pathArgument, workingDirectory)), "Active relative candidate command argument: " + proc);
                }
            foreach (var link in new[] { proc + "/exe", proc + "/cwd" }.Concat(Directory.GetFileSystemEntries(proc + "/fd")))
            {
                try
                {
                    // /proc links are intentionally read, never traversed as cleanup inputs.
                    var buffer = new byte[65536];
                    long length = ProcLinks.ReadLink(link, buffer, (nuint)buffer.Length);
                    int error = Marshal.GetLastPInvokeError();
                    if (length < 0 && error == 2 && link.StartsWith(proc + "/fd/", StringComparison.Ordinal))
                        continue; // ENOENT: descriptor closed after enumeration.
                    Require(length > 0 && length < buffer.Length, "Unreadable or truncated process link: " + link);
                    var destination = Encoding.UTF8.GetString(buffer, 0, checked((int)length));
                    Require(!ReferencesTarget(destination), "Active candidate executable/cwd/open fd: " + link);
                }
                catch (FileNotFoundException)
                {
                    // fd enumeration races are normal; missing exe/cwd is allowed only after exit.
                    Require(link.StartsWith(proc + "/fd/", StringComparison.Ordinal) || ProcessGone(proc), "Missing live process executable/cwd: " + proc);
                }
                catch (DirectoryNotFoundException) { Require(ProcessGone(proc), "Process inspection raced: " + proc); }
            }
        }
        catch (IOException) { Require(ProcessGone(proc), "Unable to inspect live process: " + proc); }
        catch (UnauthorizedAccessException) { Require(ProcessGone(proc), "Cannot inspect live process: " + proc); }
    }
    var identities = observed.OrderBy(p => p.Pid).ToArray();
    Require(identities.SequenceEqual(platformAllowlist), "Required platform daemon identities missing or changed");
    Require(expected == null || identities.SequenceEqual(expected), "Platform daemon identity set changed since audit");
    return identities;
}
void Save(string path, object value)
{
    using var stream = new FileStream(path, FileMode.CreateNew, FileAccess.Write, FileShare.None);
    JsonSerializer.Serialize(stream, value, new JsonSerializerOptions { WriteIndented = true }); stream.Flush(true);
}
Require(args.Length is 2 or 3 && args[0] is "audit" or "--execute", "Usage: audit NEW-EVIDENCE-DIR | --execute EVIDENCE-DIR INVENTORY-SHA256");
Require(args[0] == "audit" ? args.Length == 2 : args.Length == 3, "Unexpected argument count");
NoLinks(Scratch);
var bundle = Path.GetFullPath(args[1]);
Require(!Within(bundle, Scratch) && !Within(Scratch, bundle), "Evidence must be outside scratch and cannot contain scratch");
NoLinks(Path.GetDirectoryName(bundle)!);
var manifest = Path.Combine(bundle, "inventory.json");
string binarySha = Hash(Assembly.GetExecutingAssembly().Location);
if (args[0] == "audit")
{
    Require(!Directory.Exists(bundle) && !File.Exists(bundle), "Audit requires a fresh evidence directory");
    var scopes = Scopes(); var platformBefore = ProcessGuard(); var entries = Capture(scopes); CandidateGuard(entries);
    Equal(entries, Capture(scopes)); var platformAfter = ProcessGuard(platformBefore);
    Directory.CreateDirectory(bundle); NoLinks(bundle);
    Save(manifest, new Inventory(2, Scratch, targets, scopes, binarySha, DateTime.UtcNow, entries, platformBefore, platformAfter, PlatformLimitation));
    Console.WriteLine("INVENTORY_SHA256=" + Hash(manifest));
    Console.WriteLine("READY: audit frozen; execution pending. 1,134 files / 429,017,855 logical bytes; eight exact directories including empty v269. No deletion performed.");
    return;
}
NoLinks(bundle); NoLinks(manifest);
Require(args[2].Length == 64 && args[2].All(Uri.IsHexDigit) && Hash(manifest) == args[2].ToLowerInvariant(), "Externally pinned inventory SHA-256 mismatch");
var frozen = JsonSerializer.Deserialize<Inventory>(File.ReadAllText(manifest)) ?? throw new InvalidOperationException("Empty inventory");
Require(frozen.Version == 2 && frozen.Root == Scratch && frozen.Targets.SequenceEqual(targets) && frozen.ToolSha256 == binarySha, "Frozen tool/target identity differs");
Require(frozen.PlatformDaemonsBefore.SequenceEqual(platformAllowlist) && frozen.PlatformDaemonsAfter.SequenceEqual(platformAllowlist) && frozen.ProcessInspectionLimitation == PlatformLimitation, "Frozen platform exception policy differs");
Require(frozen.Scopes.SequenceEqual(Scopes()), "Preserved scope membership changed");
Require(!File.Exists(Path.Combine(bundle, "deletion-started.json")) && !File.Exists(Path.Combine(bundle, "receipt.json")), "Prior execution detected; inspect evidence");
CandidateGuard(frozen.Entries); Equal(frozen.Entries, Capture(frozen.Scopes)); ProcessGuard(frozen.PlatformDaemonsBefore);
// Repeat after potentially slow preservation hashing so candidate/process checks are fresh.
Equal(frozen.Entries.Where(e => Retiring(e.Path)).ToArray(), targets.SelectMany(Walk).OrderBy(e => e.Path, StringComparer.Ordinal).ToArray());
ProcessGuard(frozen.PlatformDaemonsBefore);
Save(Path.Combine(bundle, "deletion-started.json"), new { InventorySha256 = args[2].ToLowerInvariant(), StartedUtc = DateTime.UtcNow, frozen.Targets, PlatformDaemonsBefore = frozen.PlatformDaemonsBefore, ProcessInspectionLimitation = PlatformLimitation, Files = 1134, LogicalBytes = 429017855L });
started = true;
try
{
    foreach (var entry in frozen.Entries.Where(e => Retiring(e.Path) && !e.Directory))
    {
        ProcessGuard(frozen.PlatformDaemonsBefore); Equal([entry], [Describe(entry.Path)]);
        Require(Retiring(entry.Path), "Deletion path escaped allowlist"); File.Delete(entry.Path);
    }
    foreach (var entry in frozen.Entries.Where(e => Retiring(e.Path) && e.Directory).OrderByDescending(e => e.Path.Length))
    {
        ProcessGuard(frozen.PlatformDaemonsBefore); NoLinks(entry.Path);
        Require(!Directory.EnumerateFileSystemEntries(entry.Path).Any(), "Unexpected directory content: " + entry.Path);
        Directory.Delete(entry.Path, false);
    }
    var platformAfter = ProcessGuard(frozen.PlatformDaemonsBefore);
    var after = Capture(frozen.Scopes); Save(Path.Combine(bundle, "after.json"), after);
    Equal(frozen.Entries.Where(e => !Retiring(e.Path)).ToArray(), after);
    Require(targets.All(t => !Path.Exists(t)), "Candidate still exists");
    var platformAtReceipt = ProcessGuard(platformAfter);
    Save(Path.Combine(bundle, "receipt.json"), new { PlatformDaemonsBefore = frozen.PlatformDaemonsBefore, PlatformDaemonsAfter = platformAtReceipt, ProcessInspectionLimitation = PlatformLimitation, InventorySha256 = args[2].ToLowerInvariant(), AfterSha256 = Hash(Path.Combine(bundle, "after.json")), CompletedUtc = DateTime.UtcNow, Targets = targets, DeletedFiles = 1134, DeletedDirectories = frozen.Entries.Count(e => Retiring(e.Path) && e.Directory), LogicalBytes = 429017855L, Preservation = "All captured parents/siblings, actors, results, receipts, frozen inputs, fixtures, launchers, v275, xml-markup*, datagrid*, hourly-regression-v11/pinned, and three required v9 WindowsBase.Tests ReactiveUI DLL paths/types/file lengths/SHA-256 unchanged." });
    Console.WriteLine("COMPLETE: retired exactly eight obsolete runner trees, 1,134 files / 429,017,855 logical bytes. Preservation inventory verified; receipt saved.");
}
catch (Exception error)
{
    Save(Path.Combine(bundle, "failure.json"), new { FailedUtc = DateTime.UtcNow, Error = error.ToString(), Warning = "Partial retirement possible. Original inventory and deletion-started evidence retained. Do not re-audit and resume blindly." });
    throw;
}

record Entry(string Path, bool Directory, long Length, string Sha256);
record Inventory(int Version, string Root, string[] Targets, string[] Scopes, string ToolSha256, DateTime AuditedUtc, Entry[] Entries, PlatformDaemon[] PlatformDaemonsBefore, PlatformDaemon[] PlatformDaemonsAfter, string ProcessInspectionLimitation);
record PlatformDaemon(int Pid, string Uids, ulong StartTimeTicks, string CommandLine);

internal static partial class ProcLinks
{
    [LibraryImport("libc", EntryPoint = "readlink", SetLastError = true, StringMarshalling = StringMarshalling.Utf8)]
    internal static partial long ReadLink(string path, [Out] byte[] buffer, nuint length);
}
