using System.Reflection;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

// Single bounded recovery of the pinned, failed v284 execution. There is no audit/retry mode.
const string Scratch = "/workspace/scratch";
const string OriginalBundle = "/workspace/ReactivePresentationFoundation/artifacts/scratch-runner-retirement-v284/evidence";
const string OriginalInventorySha = "7a53c2f893acf5e8a79203c2d786fdf91325a07b0f0ebd0a9a76cd519798a2d4";
const string OriginalFailureSha = "8e40196ad788bcfdda181942740294caf02b3bdd64f785464a7259c97d597430";
const string OriginalStartedSha = "49ce630bee2261cfc07af8ecea1dcc7f4b347b7b1819b76fa45d7dac4ad0b11f";
const string OriginalToolSha = "7511239e067c6760e65018b6b3691729a0bec37b16a292207e7417bd5c3c0f96";
const string OriginalTool = "/workspace/scratch/retirement-tool-v293/ScratchRunnerRetirementV284.dll";
const int OriginalFiles = 1134, ExpectedPreviouslyDeletedFiles = 842, ExpectedRemainingFiles = 292;
const long OriginalBytes = 429017855L;
const string FailureHistory = "The original v284 execution started 2026-10-17T04:16:20.796468Z and failed 2026-10-17T04:16:47.8531729Z during per-file process inspection at /proc/448071/fd/19. It deleted only the first 842 files in the frozen ordinal file order, leaving 292 files and all original candidate directories. This recovery is separately identified and does not turn the original failed run into a successful receipt.";
const string PlatformLimitation = "These two exact UID-0 platform daemons have unreadable cwd/exe/fd under the task UID. Only their UID, PID, start ticks and exact command line are verified. Their cwd/exe/open descriptors are NOT proven free of retiring paths; all other live processes require full inspection.";
string[] targets = [
    Scratch + "/writer-services-v245/writer-runner", Scratch + "/writer-services-v245/services-runner",
    Scratch + "/writer-services-v251/writer-runner", Scratch + "/writer-services-v251/services-runner",
    Scratch + "/writer-services-v255/writer-runner", Scratch + "/writer-services-v257/services-runner",
    Scratch + "/writer-services-v269/writer-runner", Scratch + "/writer-services-v271/writer-runner"
];
PlatformDaemon[] platformAllowlist = [
    new(202, "0,0,0,0", 1197, string.Join('\0', new[] { "/usr/local/bin/dockerd", "--host=unix:///var/run/docker.sock", "--pidfile=/run/codex-docker/dockerd.pid", "--exec-root=/run/codex-docker/exec-tui5ixs3", "--storage-driver=vfs", "--group=agent", "" })),
    new(253, "0,0,0,0", 1220, string.Join('\0', new[] { "containerd", "--config", "/run/codex-docker/exec-tui5ixs3/containerd/containerd.toml", "" }))
];
bool started = false;
void Require(bool condition, string message)
{
    if (!condition) throw new InvalidOperationException(message + (started ? "; recovery started: inspect partial state and new evidence; do not retry" : "; recovery deletion has not started"));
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
void Equal(Entry[] expected, Entry[] actual) => Require(expected.SequenceEqual(actual), "Recursive paths/types/lengths/SHA-256 differ");
void OriginalCandidateGuard(Entry[] entries)
{
    foreach (var target in targets)
    {
        Require(entries.Any(e => e.Path == target && e.Directory), "Original target directory missing: " + target);
        var files = entries.Where(e => Within(e.Path, target) && !e.Directory).ToArray();
        Require(files.Length == (target.Contains("/writer-services-v269/", StringComparison.Ordinal) ? 0 : 162), "Original target file count differs: " + target);
        if (target.Contains("/writer-services-v269/", StringComparison.Ordinal))
            Require(entries.Count(e => Within(e.Path, target)) == 1, "Original v269 target was not empty");
    }
    var candidates = entries.Where(e => Retiring(e.Path) && !e.Directory).ToArray();
    Require(candidates.Length == OriginalFiles && candidates.Sum(e => e.Length) == OriginalBytes, "Original candidate totals differ");
}
Entry[] ValidateResume(Inventory frozen, Entry[] current)
{
    Require(frozen.Scopes.SequenceEqual(Scopes()), "Original scope membership changed");
    // This equality also rejects every addition and every missing/changed preserved entry.
    Equal(frozen.Entries.Where(e => !Retiring(e.Path)).ToArray(), current.Where(e => !Retiring(e.Path)).ToArray());
    var originalCandidates = frozen.Entries.Where(e => Retiring(e.Path)).ToArray();
    var actualCandidates = current.Where(e => Retiring(e.Path)).ToArray();
    Equal(originalCandidates.Where(e => e.Directory).ToArray(), actualCandidates.Where(e => e.Directory).ToArray());
    var fileOrder = originalCandidates.Where(e => !e.Directory).ToArray();
    Require(fileOrder.SequenceEqual(fileOrder.OrderBy(e => e.Path, StringComparer.Ordinal)), "Original file order is not ordinal");
    var remaining = actualCandidates.Where(e => !e.Directory).ToArray();
    Require(remaining.Length == ExpectedRemainingFiles, "Recovery requires exactly the observed 292 remaining files");
    Equal(fileOrder.Skip(ExpectedPreviouslyDeletedFiles).ToArray(), remaining);
    // Verify the missing prefix using lstat-style attributes too, so a dangling link cannot count as absent.
    foreach (var entry in fileOrder.Take(ExpectedPreviouslyDeletedFiles))
        Require(!EntryExists(entry.Path), "Previously deleted prefix entry reappeared: " + entry.Path);
    return remaining;
}
bool EntryExists(string path)
{
    try { _ = File.GetAttributes(path); return true; }
    catch (FileNotFoundException) { return false; }
    catch (DirectoryNotFoundException) { return false; }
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
bool ProcessGone(string proc)
{
    if (!Directory.Exists(proc)) return true;
    try
    {
        var state = File.ReadAllLines(proc + "/status").FirstOrDefault(l => l.StartsWith("State:", StringComparison.Ordinal));
        return state != null && (state.Contains("Z (", StringComparison.Ordinal) || state.Contains("X (", StringComparison.Ordinal));
    }
    catch (FileNotFoundException) { return !Directory.Exists(proc); }
    catch (DirectoryNotFoundException) { return !Directory.Exists(proc); }
}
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
PlatformDaemon[] ProcessGuard(PlatformDaemon[] expected)
{
    Require(OperatingSystem.IsLinux() && Directory.Exists("/proc/self/fd"), "Linux /proc inspection required");
    var taskUids = ProcessUids("/proc/self");
    Require(taskUids == "1000,1000,1000,1000", "Exception policy requires audited task UID 1000");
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
                Require(platformAllowlist.Contains(identity) && expected.Contains(identity), "Unapproved foreign-UID process or changed platform daemon: " + proc);
                // Explicit limitation: these exact two daemon identities do not pass cwd/exe/fd inspection.
                observed.Add(identity);
                Require(PlatformIdentity(proc, ProcessUids(proc), Encoding.UTF8.GetString(File.ReadAllBytes(proc + "/cmdline"))) == identity,
                    "Platform daemon identity changed during inspection: " + proc);
                continue;
            }
            var workingDirectory = new FileInfo(proc + "/cwd").LinkTarget;
            if (workingDirectory == null && ProcessGone(proc)) continue;
            Require(workingDirectory != null, "Unreadable live process cwd: " + proc);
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
                    var buffer = new byte[65536];
                    long length = ProcLinks.ReadLink(link, buffer, (nuint)buffer.Length);
                    int error = Marshal.GetLastPInvokeError();
                    // readlink reports -1/errno rather than throwing when a process exits mid-inspection.
                    // A proven exited/zombie process has closed its fds. No live UID process is ignored.
                    if (length < 0 && ProcessGone(proc)) continue;
                    if (length < 0 && error == 2 && link.StartsWith(proc + "/fd/", StringComparison.Ordinal))
                        continue; // ENOENT: a single descriptor closed after enumeration.
                    Require(length > 0 && length < buffer.Length,
                        $"Unreadable or truncated live process link: {link}; readlink length={length}; errno={error}; buffer={buffer.Length}");
                    var destination = Encoding.UTF8.GetString(buffer, 0, checked((int)length));
                    Require(!ReferencesTarget(destination), "Active candidate executable/cwd/open fd: " + link);
                }
                catch (FileNotFoundException)
                {
                    Require(link.StartsWith(proc + "/fd/", StringComparison.Ordinal) || ProcessGone(proc), "Missing live process executable/cwd: " + proc);
                }
                catch (DirectoryNotFoundException) { Require(ProcessGone(proc), "Process inspection raced: " + proc); }
            }
        }
        catch (IOException) { Require(ProcessGone(proc), "Unable to inspect live process: " + proc); }
        catch (UnauthorizedAccessException) { Require(ProcessGone(proc), "Cannot inspect live process: " + proc); }
    }
    var identities = observed.OrderBy(p => p.Pid).ToArray();
    Require(identities.SequenceEqual(platformAllowlist) && identities.SequenceEqual(expected), "Required platform daemon identities missing or changed");
    return identities;
}
void Save(string path, object value)
{
    using var stream = new FileStream(path, FileMode.CreateNew, FileAccess.Write, FileShare.None);
    JsonSerializer.Serialize(stream, value, new JsonSerializerOptions { WriteIndented = true }); stream.Flush(true);
}
void OriginalEvidenceGuard()
{
    NoLinks(OriginalBundle);
    foreach (var pair in new[] { ("inventory.json", OriginalInventorySha), ("failure.json", OriginalFailureSha), ("deletion-started.json", OriginalStartedSha) })
    {
        var path = Path.Combine(OriginalBundle, pair.Item1); NoLinks(path);
        Require(Hash(path) == pair.Item2, "Pinned original evidence changed: " + path);
    }
    NoLinks(OriginalTool); Require(Hash(OriginalTool) == OriginalToolSha, "Pinned original tool changed");
    Require(!EntryExists(Path.Combine(OriginalBundle, "receipt.json")) && !EntryExists(Path.Combine(OriginalBundle, "after.json")), "Original run has unexpected completion evidence");
}

Require(args.Length == 3 && args[0] == "--execute", "Usage: --execute FRESH-RECOVERY-EVIDENCE-DIR REVIEWED-RECOVERY-DLL-SHA256");
NoLinks(Scratch); OriginalEvidenceGuard();
var binarySha = Hash(Assembly.GetExecutingAssembly().Location);
Require(args[2].Length == 64 && args[2].All(Uri.IsHexDigit) && binarySha == args[2].ToLowerInvariant(), "Externally reviewed recovery binary SHA-256 mismatch");
var frozen = JsonSerializer.Deserialize<Inventory>(File.ReadAllText(Path.Combine(OriginalBundle, "inventory.json"))) ?? throw new InvalidOperationException("Empty original inventory");
Require(frozen.Version == 2 && frozen.Root == Scratch && frozen.Targets.SequenceEqual(targets) && frozen.ToolSha256 == OriginalToolSha, "Original tool/target identity differs");
Require(frozen.PlatformDaemonsBefore.SequenceEqual(platformAllowlist) && frozen.PlatformDaemonsAfter.SequenceEqual(platformAllowlist) && frozen.ProcessInspectionLimitation == PlatformLimitation, "Original exception policy differs");
OriginalCandidateGuard(frozen.Entries);
var bundle = Path.GetFullPath(args[1]);
Require(!Within(bundle, Scratch) && !Within(Scratch, bundle) && !Within(bundle, OriginalBundle) && !Within(OriginalBundle, bundle), "Recovery evidence overlaps scratch/original evidence");
Require(!frozen.Scopes.Any(s => Within(bundle, s) || Within(s, bundle)), "Recovery evidence overlaps frozen preservation scope");
NoLinks(Path.GetDirectoryName(bundle)!);
Require(!EntryExists(bundle), "Recovery requires a fresh evidence directory; do not retry a failed execution");
Directory.CreateDirectory(bundle); NoLinks(bundle);
try
{
    Save(Path.Combine(bundle, "recovery-identity.json"), new { Recovery = "ScratchRunnerRetirementRecoveryV296", RecoveryToolSha256 = binarySha, OriginalInventorySha256 = OriginalInventorySha, OriginalFailureSha256 = OriginalFailureSha, OriginalDeletionStartedSha256 = OriginalStartedSha, OriginalToolSha256 = OriginalToolSha, OriginalEvidenceDirectory = OriginalBundle, OriginalReceiptPresent = false, FailureHistory, ProcessInspectionLimitation = PlatformLimitation, Targets = targets, ExpectedPreviouslyDeletedFiles, ExpectedRemainingFiles, RecordedUtc = DateTime.UtcNow });
    var platformBefore = ProcessGuard(frozen.PlatformDaemonsBefore);
    var before = Capture(frozen.Scopes);
    Save(Path.Combine(bundle, "before.json"), before);
    Save(Path.Combine(bundle, "before-candidates.json"), before.Where(e => Retiring(e.Path)).ToArray());
    Save(Path.Combine(bundle, "before-preserved.json"), before.Where(e => !Retiring(e.Path)).ToArray());
    var remaining = ValidateResume(frozen, before);
    Equal(before, Capture(frozen.Scopes));
    OriginalEvidenceGuard();
    Equal(before.Where(e => Retiring(e.Path)).ToArray(), targets.SelectMany(Walk).OrderBy(e => e.Path, StringComparer.Ordinal).ToArray());
    ProcessGuard(platformBefore);
    Save(Path.Combine(bundle, "recovery-started.json"), new { StartedUtc = DateTime.UtcNow, RecoveryToolSha256 = binarySha, OriginalInventorySha256 = OriginalInventorySha, OriginalFailureSha256 = OriginalFailureSha, OriginalDeletionStartedSha256 = OriginalStartedSha, OriginalToolSha256 = OriginalToolSha, BeforeSha256 = Hash(Path.Combine(bundle, "before.json")), BeforeCandidatesSha256 = Hash(Path.Combine(bundle, "before-candidates.json")), BeforePreservedSha256 = Hash(Path.Combine(bundle, "before-preserved.json")), PreviouslyDeletedFiles = ExpectedPreviouslyDeletedFiles, RemainingFiles = remaining.Length, RemainingLogicalBytes = remaining.Sum(e => e.Length), PlatformDaemonsBefore = platformBefore, FailureHistory, ProcessInspectionLimitation = PlatformLimitation });
    started = true;
    foreach (var entry in remaining)
    {
        ProcessGuard(platformBefore); Equal([entry], [Describe(entry.Path)]);
        Require(Retiring(entry.Path), "Deletion path escaped exact allowlist"); File.Delete(entry.Path);
    }
    foreach (var entry in frozen.Entries.Where(e => Retiring(e.Path) && e.Directory).OrderByDescending(e => e.Path.Length))
    {
        ProcessGuard(platformBefore); NoLinks(entry.Path);
        Require(!Directory.EnumerateFileSystemEntries(entry.Path).Any(), "Unexpected directory content: " + entry.Path);
        Directory.Delete(entry.Path, false);
    }
    var platformAfter = ProcessGuard(platformBefore);
    var after = Capture(frozen.Scopes);
    Save(Path.Combine(bundle, "after.json"), after);
    Save(Path.Combine(bundle, "after-candidates.json"), after.Where(e => Retiring(e.Path)).ToArray());
    Save(Path.Combine(bundle, "after-preserved.json"), after.Where(e => !Retiring(e.Path)).ToArray());
    Equal(frozen.Entries.Where(e => !Retiring(e.Path)).ToArray(), after);
    Require(targets.All(t => !EntryExists(t)), "Candidate root still exists");
    OriginalEvidenceGuard();
    var platformAtReceipt = ProcessGuard(platformAfter);
    Save(Path.Combine(bundle, "receipt.json"), new { Recovery = "ScratchRunnerRetirementRecoveryV296", RecoveryToolSha256 = binarySha, OriginalInventorySha256 = OriginalInventorySha, OriginalFailureSha256 = OriginalFailureSha, OriginalDeletionStartedSha256 = OriginalStartedSha, OriginalToolSha256 = OriginalToolSha, OriginalReceiptPresent = false, OriginalEvidenceDirectory = OriginalBundle, RecoveryIdentitySha256 = Hash(Path.Combine(bundle, "recovery-identity.json")), BeforeSha256 = Hash(Path.Combine(bundle, "before.json")), BeforeCandidatesSha256 = Hash(Path.Combine(bundle, "before-candidates.json")), BeforePreservedSha256 = Hash(Path.Combine(bundle, "before-preserved.json")), AfterSha256 = Hash(Path.Combine(bundle, "after.json")), AfterCandidatesSha256 = Hash(Path.Combine(bundle, "after-candidates.json")), AfterPreservedSha256 = Hash(Path.Combine(bundle, "after-preserved.json")), CompletedUtc = DateTime.UtcNow, Targets = targets, PreviouslyDeletedFiles = ExpectedPreviouslyDeletedFiles, RecoveryDeletedFiles = remaining.Length, RecoveryDeletedDirectories = frozen.Entries.Count(e => Retiring(e.Path) && e.Directory), RecoveryLogicalBytes = remaining.Sum(e => e.Length), OriginalTotalFiles = OriginalFiles, OriginalTotalLogicalBytes = OriginalBytes, PlatformDaemonsBefore = platformBefore, PlatformDaemonsAfter = platformAtReceipt, FailureHistory, ProcessInspectionLimitation = PlatformLimitation, Preservation = "Every original preserved entry has identical path, type, file length and SHA-256; all original affected parents/siblings, actors, results, receipts, frozen inputs, fixtures, launchers, v275, xml-markup*, datagrid*, complete v11 pinned tree and three required v9 ReactiveUI DLLs survived. All eight literal obsolete runner trees are absent. Logical bytes do not establish physical reclaimed space." });
    Console.WriteLine("COMPLETE: recovery retired 292 remaining files and finalized all eight exact original runner trees. The original failed execution evidence remains unchanged; separate recovery receipt saved.");
}
catch (Exception error)
{
    Save(Path.Combine(bundle, "recovery-failure.json"), new { FailedUtc = DateTime.UtcNow, RecoveryToolSha256 = binarySha, OriginalInventorySha256 = OriginalInventorySha, OriginalFailureSha256 = OriginalFailureSha, OriginalToolSha256 = OriginalToolSha, RecoveryDeletionStarted = started, Error = error.ToString(), FailureHistory, ProcessInspectionLimitation = PlatformLimitation, Warning = "Recovery may be partial if recovery-started.json exists. Original evidence is unchanged. Preserve this evidence and inspect actual state; do not retry or create a fresh audit blindly." });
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
