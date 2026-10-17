using System.Reflection;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

// Prepared, single-purpose retirement; --audit never deletes repository entries.
const string Repo = "/workspace/ReactivePresentationFoundation";
const string Target = Repo + "/artifacts/hourly-regression-v11/pinned";
const string V12 = Repo + "/artifacts/hourly-regression-v12/pinned";
const string V9 = Repo + "/artifacts/hourly-regression-v9/pinned";
const string Durable = Repo + "/docs/validation/hourly-regression-2026-10-17-0432";
const string V11Manifest = Repo + "/artifacts/hourly-regression-v11/pinned-before.sha256";
const string V12Manifest = Repo + "/artifacts/hourly-regression-v12/pinned-before.sha256";
const string V11ManifestSha = "0223ad94d7dcd64f8e09434a07c371ab7876fcc940d27e79b9a82177058c5d3b";
const string V12ManifestSha = "0b52a8722239e366d58a449ce1ce816ee70ced3dc9c414257bac14c1fe9bd19f";
const int TargetFiles = 1021;
const long TargetBytes = 1463208790L, V12Bytes = 1463887789L;
const string Limitation = "The two exact UID-0 platform daemons are verified only by PID, UID tuple, start ticks and exact command line. Their cwd/exe/open descriptors are unreadable under task UID 1000 and are NOT proven free of the retiring path. Every other live process requires full inspection. Process scans are snapshots, not a lock against new consumers; root must maintain the reviewed consumer exclusion while execution runs.";
PlatformDaemon[] platformAllowlist = [
    new(202, "0,0,0,0", 1197, string.Join('\0', new[] { "/usr/local/bin/dockerd", "--host=unix:///var/run/docker.sock", "--pidfile=/run/codex-docker/dockerd.pid", "--exec-root=/run/codex-docker/exec-tui5ixs3", "--storage-driver=vfs", "--group=agent", "" })),
    new(253, "0,0,0,0", 1220, string.Join('\0', new[] { "containerd", "--config", "/run/codex-docker/exec-tui5ixs3/containerd/containerd.toml", "" }))
];
bool started = false;
void Require(bool ok, string message)
{
    if (!ok) throw new InvalidOperationException(message + (started ? "; retirement started: inspect partial state; do not retry" : "; retirement deletion has not started"));
}
bool Within(string path, string root) => path == root || path.StartsWith(root + "/", StringComparison.Ordinal);
bool Retiring(string path) => Within(path, Target);
string Hash(string path)
{
    using var stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read);
    return Convert.ToHexString(SHA256.HashData(stream)).ToLowerInvariant();
}
bool Exists(string path)
{
    try { _ = File.GetAttributes(path); return true; }
    catch (FileNotFoundException) { return false; }
    catch (DirectoryNotFoundException) { return false; }
}
void NoLinks(string path)
{
    Require(Path.GetFullPath(path) == path && !path.Any(char.IsControl), "Noncanonical/control-character path: " + path);
    for (string? current = path; current != null; current = Path.GetDirectoryName(current))
        Require((File.GetAttributes(current) & FileAttributes.ReparsePoint) == 0, "Linked entry/ancestor: " + current);
}
Entry Describe(string path)
{
    NoLinks(path);
    if (Directory.Exists(path)) return new(path, true, 0, "");
    var info = new FileInfo(path); long length = info.Length; var stamp = info.LastWriteTimeUtc;
    var sha = Hash(path); info.Refresh();
    Require(info.Length == length && info.LastWriteTimeUtc == stamp, "File changed while hashing: " + path);
    return new(path, false, length, sha);
}
IEnumerable<Entry> Walk(string path)
{
    if (path == Target && !Exists(path)) yield break;
    var entry = Describe(path); yield return entry;
    if (!entry.Directory) yield break;
    foreach (var child in Directory.EnumerateFileSystemEntries(path).Order(StringComparer.Ordinal))
        foreach (var item in Walk(child)) yield return item;
}
string[] Scopes() => new[] {
    Repo + "/artifacts/hourly-regression-v11", Repo + "/artifacts/hourly-regression-v12", V9,
    Durable, Repo + "/docs/validation/hourly-regression-2026-10-17-0313",
    Repo + "/docs/validation/hourly-regression-2026-10-16-1620/records",
    Repo + "/validation/ContentFocus/records", Repo + "/validation/XamlReaderWriterExceptionsParity/records",
    Repo + "/validation/ExecutionRetirementV311",
    Repo + "/validation/XamlObjectWriterActualV198/Frozen",
    Repo + "/validation/XamlServicesActualV198/Frozen",
    Repo + "/validation/XamlXmlMarkupParityV263/FrozenV270",
    Repo + "/validation/DataGridLengthParityV239/FrozenV244",
    Repo + "/validation/VirtualizationCacheLengthParityV253/FrozenV264",
    "/workspace/scratch/writer-services-v289", "/workspace/scratch/xml-markup-v289",
    "/workspace/scratch/xml-markup-v292", "/workspace/scratch/int32-conversion-v302",
    "/workspace/scratch/int32-conversion-v304", "/workspace/scratch/int32-conversion-v306",
    "/workspace/scratch/datagrid-length-v272", "/workspace/scratch/virtualization-length-v284"
}
    .Distinct(StringComparer.Ordinal).Order(StringComparer.Ordinal).ToArray();
Entry[] Capture(string[] scopes) => scopes.SelectMany(Walk).DistinctBy(e => e.Path).OrderBy(e => e.Path, StringComparer.Ordinal).ToArray();
void Equal(IEnumerable<Entry> expected, IEnumerable<Entry> actual) => Require(expected.SequenceEqual(actual), "Recursive membership/type/length/SHA-256 inventory differs");
void Save(string path, object value)
{
    using var stream = new FileStream(path, FileMode.CreateNew, FileAccess.Write, FileShare.None);
    JsonSerializer.Serialize(stream, value, new JsonSerializerOptions { WriteIndented = true }); stream.Flush(true);
}
void Manifest(string path, string root, int count, Entry[] entries)
{
    NoLinks(path);
    var lines = File.ReadAllLines(path); Require(lines.Length == count, "Unexpected manifest count: " + path);
    var seen = new HashSet<string>(StringComparer.Ordinal);
    foreach (var line in lines)
    {
        Require(line.Length > 66 && line[64..66] == "  " && line[..64].All(Uri.IsHexDigit), "Malformed SHA-256 manifest: " + path);
        var name = line[66..];
        Require(Path.IsPathFullyQualified(name) && Path.GetFullPath(name) == name && Within(name, root) && name != root, "Manifest path outside exact root");
        Require(seen.Add(name), "Duplicate manifest member");
        Require(entries.Any(e => e.Path == name && !e.Directory && e.Sha256 == line[..64].ToLowerInvariant()), "Manifest bytes differ: " + name);
    }
    Require(entries.Count(e => !e.Directory && Within(e.Path, root)) == count, "Manifest is not complete for exact root");
}
void Guards(Entry[] entries, bool after)
{
    Require(Target == Repo + "/artifacts/hourly-regression-v11/pinned" && Target != Repo + "/artifacts/hourly-regression-v11", "Literal target guard failed");
    Require(Hash(V11Manifest) == V11ManifestSha && Hash(V12Manifest) == V12ManifestSha, "Pinned manifest identity differs");
    if (!after)
    {
        var files = entries.Where(e => !e.Directory && Retiring(e.Path)).ToArray();
        Require(files.Length == TargetFiles && files.Sum(e => e.Length) == TargetBytes, "v11 exact 1021-file/logical-byte total differs");
        Manifest(V11Manifest, Target, TargetFiles, entries);
    }
    else Require(!Exists(Target) && !entries.Any(e => Retiring(e.Path)), "Exact target still exists");
    Manifest(V12Manifest, V12, 1021, entries);
    Require(entries.Where(e => !e.Directory && Within(e.Path, V12)).Sum(e => e.Length) == V12Bytes, "v12 logical bytes differ");
    string[] names = ["ReactiveUI.Primitives.dll", "ReactiveUI.Primitives.Core.dll", "ReactiveUI.Disposables.dll"];
    Require(entries.Where(e => !e.Directory && Within(e.Path, V9)).Select(e => e.Path).Order(StringComparer.Ordinal)
        .SequenceEqual(names.Select(n => V9 + "/RPF.WindowsBase.Tests/" + n).Order(StringComparer.Ordinal)), "Required exact three v9 DLL membership differs");
    foreach (var name in new[] { "report.md", "receipt.json", "records.sha256" })
        Require(entries.Any(e => e.Path == Durable + "/" + name && !e.Directory && e.Length > 0), "Missing durable v12 evidence: " + name);
    var manifestLines = File.ReadAllLines(Durable + "/records.sha256");
    Require(manifestLines.Length > 0, "Empty durable records manifest");
    var seen = new HashSet<string>(StringComparer.Ordinal);
    foreach (var line in manifestLines)
    {
        Require(line.Length > 66 && line[64..66] == "  " && line[..64].All(Uri.IsHexDigit), "Malformed durable records manifest");
        var path = Path.GetFullPath(Path.Combine(Durable, line[66..]));
        Require(Within(path, Durable) && path != Durable && seen.Add(path), "Invalid/duplicate durable record path");
        Require(entries.Any(e => e.Path == path && !e.Directory && e.Sha256 == line[..64].ToLowerInvariant()), "Durable record checksum differs: " + path);
    }
}
bool ReferencesTarget(string value)
{
    int offset = 0;
    while ((offset = value.IndexOf(Target, offset, StringComparison.Ordinal)) >= 0)
    {
        int end = offset + Target.Length;
        if ((offset == 0 || !char.IsLetterOrDigit(value[offset - 1]) && value[offset - 1] != '_' && value[offset - 1] != '/' && value[offset - 1] != '-') &&
            (end == value.Length || value[end] == '/' || value[end] == '\0' || char.IsWhiteSpace(value[end]) || "\"')]:;,".Contains(value[end]))) return true;
        offset = end;
    }
    return false;
}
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
PlatformDaemon[] ProcessGuard()
{
    Require(OperatingSystem.IsLinux() && Directory.Exists("/proc/self/fd"), "Linux /proc inspection required");
    var taskUids = ProcessUids("/proc/self"); Require(taskUids == "1000,1000,1000,1000", "Exception policy requires task UID 1000");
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
                Require(platformAllowlist.Contains(identity), "Unapproved foreign-UID process or changed daemon: " + proc);
                observed.Add(identity);
                Require(PlatformIdentity(proc, ProcessUids(proc), Encoding.UTF8.GetString(File.ReadAllBytes(proc + "/cmdline"))) == identity, "Daemon identity changed during inspection");
                continue; // Exact documented limitation: no cwd/exe/fd proof for these two daemons.
            }
            var cwd = new FileInfo(proc + "/cwd").LinkTarget;
            if (cwd == null && ProcessGone(proc)) continue;
            Require(cwd != null, "Unreadable live process cwd: " + proc);
            if (cwd!.StartsWith('/'))
                foreach (var argument in cmd.Split('\0', StringSplitOptions.RemoveEmptyEntries))
                {
                    var value = argument.Contains('=') ? argument[(argument.IndexOf('=') + 1)..] : argument;
                    if (value.Contains('/') || value is "dotnet" or "pinned")
                        Require(!Retiring(Path.GetFullPath(value, cwd)), "Active relative candidate argument: " + proc);
                }
            foreach (var link in new[] { proc + "/exe", proc + "/cwd" }.Concat(Directory.GetFileSystemEntries(proc + "/fd")))
            {
                try
                {
                    var buffer = new byte[65536]; long length = ProcLinks.ReadLink(link, buffer, (nuint)buffer.Length);
                    int error = Marshal.GetLastPInvokeError();
                    if (length < 0 && ProcessGone(proc)) continue;
                    if (length < 0 && error == 2 && link.StartsWith(proc + "/fd/", StringComparison.Ordinal)) continue; // Descriptor closed after enumeration.
                    Require(length > 0 && length < buffer.Length, $"Unreadable/truncated live process link: {link}; readlink={length}; errno={error}");
                    Require(!ReferencesTarget(Encoding.UTF8.GetString(buffer, 0, checked((int)length))), "Active candidate exe/cwd/open fd: " + link);
                }
                catch (FileNotFoundException) { Require(link.StartsWith(proc + "/fd/", StringComparison.Ordinal) || ProcessGone(proc), "Missing live process cwd/exe: " + proc); }
                catch (DirectoryNotFoundException) { Require(ProcessGone(proc), "Process inspection raced: " + proc); }
            }
        }
        catch (IOException) { Require(ProcessGone(proc), "Unable to inspect live process: " + proc); }
        catch (UnauthorizedAccessException) { Require(ProcessGone(proc), "Cannot inspect live process: " + proc); }
    }
    var identities = observed.OrderBy(p => p.Pid).ToArray();
    Require(identities.SequenceEqual(platformAllowlist), "Required platform daemon identities missing or changed"); return identities;
}

Require(args.Length >= 2 && args[0] is "--audit" or "--verify" or "--execute", "Usage: --audit FRESH-EXTERNAL-BUNDLE ROOT-REVIEW | --verify/--execute BUNDLE EXTERNALLY-PINNED-INVENTORY-SHA256");
Require(args.Length == 3, "Exactly three arguments required");
var bundle = Path.GetFullPath(args[1]);
Require(!Within(bundle, Repo) && !Within(Repo, bundle), "Evidence must be outside repository and cannot contain repository");
var scopes = Scopes();
Require(!scopes.Any(s => Within(bundle, s) || Within(s, bundle)), "Evidence overlaps a preserved scope");
var toolSha = Hash(Assembly.GetExecutingAssembly().Location);
if (args[0] == "--audit")
{
    Require(!Exists(bundle), "Audit requires fresh external evidence directory"); NoLinks(Path.GetDirectoryName(bundle)!);
    var review = Path.GetFullPath(args[2]); NoLinks(review); Require(new FileInfo(review).Length > 0, "Root consumer review is empty");
    var processBefore = ProcessGuard(); var before = Capture(scopes); Guards(before, false);
    Equal(before, Capture(scopes)); Require(scopes.SequenceEqual(Scopes()), "Preservation scope membership changed during audit");
    var processAfter = ProcessGuard();
    Directory.CreateDirectory(bundle); NoLinks(bundle);
    using (var output = new FileStream(Path.Combine(bundle, "root-review.txt"), FileMode.CreateNew, FileAccess.Write))
    { using var input = File.OpenRead(review); input.CopyTo(output); output.Flush(true); }
    Save(Path.Combine(bundle, "inventory.json"), new Inventory(311, Repo, Target, scopes, toolSha, Hash(Path.Combine(bundle, "root-review.txt")), DateTime.UtcNow, before, processBefore, processAfter, Limitation));
    Console.WriteLine($"AUDIT ONLY: {TargetFiles} files; {TargetBytes} logical bytes; no retirement deletion. Review full frozen inventory and root review.");
    Console.WriteLine("INVENTORY_SHA256=" + Hash(Path.Combine(bundle, "inventory.json"))); return;
}
NoLinks(bundle); var inventoryPath = Path.Combine(bundle, "inventory.json"); NoLinks(inventoryPath);
Require(args[2].Length == 64 && args[2].All(Uri.IsHexDigit) && Hash(inventoryPath) == args[2].ToLowerInvariant(), "Externally supplied inventory SHA-256 mismatch");
var frozen = JsonSerializer.Deserialize<Inventory>(File.ReadAllText(inventoryPath)) ?? throw new InvalidOperationException("Empty frozen inventory");
Require(frozen.Version == 311 && frozen.Repo == Repo && frozen.Target == Target && frozen.Scopes.SequenceEqual(scopes) && frozen.ToolSha256 == toolSha, "Frozen tool/path/scope identity differs");
Require(frozen.PlatformDaemonsBefore.SequenceEqual(platformAllowlist) && frozen.PlatformDaemonsAfter.SequenceEqual(platformAllowlist) && frozen.ProcessInspectionLimitation == Limitation, "Frozen process inspection policy differs");
NoLinks(Path.Combine(bundle, "root-review.txt")); Require(frozen.RootReviewSha256 == Hash(Path.Combine(bundle, "root-review.txt")), "Root review changed");
foreach (var name in new[] { "deletion-started.json", "failure.json", "after.json", "receipt.json" }) Require(!Exists(Path.Combine(bundle, name)), "Already started/failed/completed; preserve evidence and inspect partial state");
ProcessGuard(); Equal(frozen.Entries, Capture(scopes)); Guards(frozen.Entries, false);
Console.WriteLine($"GUARDS PASS: exact v11 pinned only; {TargetFiles} files; {TargetBytes} logical bytes; v12/v9/actors/Frozen and old v11 siblings unchanged.");
if (args[0] == "--verify") { Console.WriteLine("Verification only; no retirement deletion."); return; }
try
{
    // One final full target pass and process scan precede mutation. Batch scans bound scan overhead.
    Equal(frozen.Entries.Where(e => Retiring(e.Path)), Walk(Target).OrderBy(e => e.Path, StringComparer.Ordinal));
    Require(scopes.SequenceEqual(Scopes()), "Protected scope membership changed before deletion"); ProcessGuard();
    Save(Path.Combine(bundle, "deletion-started.json"), new { StartedUtc = DateTime.UtcNow, InventorySha256 = args[2], ToolSha256 = toolSha, Target, Files = TargetFiles, LogicalBytes = TargetBytes, ProcessInspectionLimitation = Limitation });
    started = true; int deleted = 0;
    foreach (var entry in frozen.Entries.Where(e => !e.Directory && Retiring(e.Path)))
    {
        if (deleted > 0 && deleted % 64 == 0) ProcessGuard();
        Require(Retiring(entry.Path) && entry.Path != Target && Path.GetFullPath(entry.Path) == entry.Path, "File deletion escaped literal target");
        Equal([entry], [Describe(entry.Path)]); File.Delete(entry.Path); deleted++;
    }
    ProcessGuard();
    foreach (var entry in frozen.Entries.Where(e => e.Directory && Retiring(e.Path)).OrderByDescending(e => e.Path.Length))
    {
        Require(Retiring(entry.Path), "Directory deletion escaped literal target"); NoLinks(entry.Path);
        Require(!Directory.EnumerateFileSystemEntries(entry.Path).Any(), "Unexpected directory member; refuse recursive deletion"); Directory.Delete(entry.Path, false);
    }
    var processAfter = ProcessGuard(); var after = Capture(scopes); Save(Path.Combine(bundle, "after.json"), after);
    Equal(frozen.Entries.Where(e => !Retiring(e.Path)), after); Guards(after, true);
    Require(scopes.SequenceEqual(Scopes()), "Preserved scope membership changed after deletion");
    Save(Path.Combine(bundle, "receipt.json"), new { Version = 311, CompletedUtc = DateTime.UtcNow, InventorySha256 = args[2], AfterSha256 = Hash(Path.Combine(bundle, "after.json")), ToolSha256 = toolSha, Target, DeletedFiles = deleted, LogicalBytes = TargetBytes, RetainedV12Files = 1021, PlatformDaemonsAfter = processAfter, ProcessInspectionLimitation = Limitation, Preservation = "Every frozen preserved path/type/length/SHA-256 is identical; all non-pinned v11 evidence, complete v12, three v9 DLLs and scoped actors/Frozen survive. Only exact v11 pinned is absent. Logical bytes do not establish physical reclaimed space.", HistoricalStatus = "Supersedes only v11 pinned-retention protection; exact historical v11 binary replay is retired. Prior raw results, provenance, source hashes and all other protection remain." });
    Console.WriteLine($"COMPLETE: retired only exact v11 pinned, {deleted} files ({TargetBytes} logical bytes); full frozen survivor inventory verified.");
    Console.WriteLine("AFTER_SHA256=" + Hash(Path.Combine(bundle, "after.json")));
}
catch (Exception error)
{
    Save(Path.Combine(bundle, "failure.json"), new { FailedUtc = DateTime.UtcNow, InventorySha256 = args[2], ToolSha256 = toolSha, DeletionStarted = started, Error = error.ToString(), ProcessInspectionLimitation = Limitation, Warning = "Preserve evidence. If deletion-started.json exists, retirement may be partial; inspect state and prepare separately reviewed recovery. Do not retry or overwrite inventory." }); throw;
}

record Entry(string Path, bool Directory, long Length, string Sha256);
record Inventory(int Version, string Repo, string Target, string[] Scopes, string ToolSha256, string RootReviewSha256, DateTime AuditedUtc, Entry[] Entries, PlatformDaemon[] PlatformDaemonsBefore, PlatformDaemon[] PlatformDaemonsAfter, string ProcessInspectionLimitation);
record PlatformDaemon(int Pid, string Uids, ulong StartTimeTicks, string CommandLine);
internal static partial class ProcLinks
{
    [LibraryImport("libc", EntryPoint = "readlink", SetLastError = true, StringMarshalling = StringMarshalling.Utf8)]
    internal static partial long ReadLink(string path, [Out] byte[] buffer, nuint bufferLength);
}
