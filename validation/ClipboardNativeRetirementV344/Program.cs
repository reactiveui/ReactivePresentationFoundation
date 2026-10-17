using System.Reflection;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

// Single literal target only. Root builds/reviews/runs; this preparation has not executed.
const string Repo = "/workspace/ReactivePresentationFoundation";
const string Base = "/workspace/scratch/clipboard-csv-v222-final";
const string Target = Base + "/native-build";
const string ToolSource = Repo + "/validation/ClipboardNativeRetirementV344";
const string TargetManifest = ToolSource + "/native-build-before.sha256";
const string TargetManifestSha = "57d83d3514f8150e10fd31f591aa5218f4c1de391baf72b309315b43875c2030";
const string AcceptedManifest = Base + "/receipts/run1-manifest.json";
const string AcceptedManifestSha = "9ba4faf93e632bf2db4409e559b754aab2882081b63dad18aa881006c15ae7b9";
const string Restoration = Base + "/receipts/run1-restoration.json";
const string RestorationSha = "e09bfd5a5c12d841045f600663f66be3dbe75f8244aca2d2bce450034f256b38";
const int TargetFiles = 85;
const long TargetBytes = 618239372L;
const string Limitation = "Only exact UID-0 daemons PID 202/start 1197 and PID 253/start 1220 have the documented cwd/exe/fd visibility exception. Their descriptors are NOT proven free of the target. All other live processes require UID/start/argv/cwd/exe/open-fd inspection. Sequential /proc snapshots are not an atomic global snapshot or a lock against new consumers; root must exclude concurrent target writers/consumers throughout audit, review and execution. Memory-mapped files without an open descriptor, namespaces and future consumers are not established by this guard.";
const string ReplayImpact = "Only redundant native-build staging paths disappear. Every one of its 85 payload files must match the accepted runner relative-path bytes, whose 224-file closure and the complete 81-file actor closure remain at their original accepted paths byte-for-byte, including all PDBs, deps/runtimeconfig files and native/RID assets. The accepted launcher freezes actor/runner/fixture and launches native children from runner; native-build is not an accepted runtime root. Historical build log paths remain historical provenance. The old build recipe would recreate native-build if run anew; executing directly from the redundant staging directory is no longer possible after retirement. This does not promise accepted replay against a changed current global source tree, reproduce Xorg :122, or establish genuine Windows Clipboard runtime parity.";
PlatformDaemon[] platformAllowlist = [
    new(202, "0,0,0,0", 1197, string.Join('\0', new[] { "/usr/local/bin/dockerd", "--host=unix:///var/run/docker.sock", "--pidfile=/run/codex-docker/dockerd.pid", "--exec-root=/run/codex-docker/exec-tui5ixs3", "--storage-driver=vfs", "--group=agent", "" })),
    new(253, "0,0,0,0", 1220, string.Join('\0', new[] { "containerd", "--config", "/run/codex-docker/exec-tui5ixs3/containerd/containerd.toml", "" }))
];
bool started = false;
void Require(bool ok, string message)
{
    if (!ok) throw new InvalidOperationException(message + (started ? "; deletion started: inspect partial state, do not retry" : "; no retirement deletion started"));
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
    if (ProcLinks.LStat(path, out _) == 0) return true;
    int error = Marshal.GetLastPInvokeError();
    Require(error is 2 or 20, "Cannot establish entry absence: " + path); return false;
}
LinuxStat Stat(string path)
{
    Require(ProcLinks.LStat(path, out var stat) == 0, "Cannot lstat: " + path); return stat;
}
void NoLinks(string path)
{
    Require(Path.GetFullPath(path) == path && !path.Any(char.IsControl), "Noncanonical/control path: " + path);
    for (string? current = path; current != null; current = Path.GetDirectoryName(current))
    {
        var stat = Stat(current); uint type = stat.Mode & 0xf000;
        Require(type is 0x4000 or 0x8000, "Linked/special entry or ancestor: " + current);
        if (current != path) Require(type == 0x4000, "Nondirectory ancestor: " + current);
    }
}
Entry Describe(string path)
{
    NoLinks(path); var stat = Stat(path); bool directory = (stat.Mode & 0xf000) == 0x4000;
    Require(!Retiring(path) || directory || stat.Links == 1, "Retiring file is hard-linked: " + path);
    string sha = directory ? "" : Hash(path);
    var after = Stat(path);
    Require(stat.Equals(after), "Entry changed during hashing: " + path);
    return new(path, directory, directory ? 0 : stat.Size, sha, stat.Mode, stat.Uid, stat.Gid);
}
IEnumerable<Entry> Walk(string path)
{
    if (path == Target && !Exists(path)) yield break;
    var entry = Describe(path); yield return entry;
    if (entry.Directory)
        foreach (var child in Directory.EnumerateFileSystemEntries(path).Order(StringComparer.Ordinal))
            foreach (var item in Walk(child)) yield return item;
}
string[] Scopes() => new[] {
    Base, ToolSource,
    Repo + "/validation/ClipboardCsvActualV222",
    Repo + "/validation/ClipboardCsvParityV214",
    Repo + "/docs/validation/clipboard-csv-2026-10-17",
    Repo + "/docs/clipboard-csv-contracts.md",
    Repo + "/artifacts/csv-actual-v224",
    Repo + "/artifacts/csv-closure-v222",
    Repo + "/artifacts/enum-csv-composed-v220"
}.Order(StringComparer.Ordinal).ToArray();
Entry[] Capture(string[] scopes) => scopes.SelectMany(Walk).DistinctBy(e => e.Path).OrderBy(e => e.Path, StringComparer.Ordinal).ToArray();
void Equal(IEnumerable<Entry> expected, IEnumerable<Entry> actual) => Require(expected.SequenceEqual(actual), "Full recursive path/type/mode/owner/length/SHA-256 inventory differs");
void Save(string path, object value)
{
    using var stream = new FileStream(path, FileMode.CreateNew, FileAccess.Write, FileShare.None);
    JsonSerializer.Serialize(stream, value, new JsonSerializerOptions { WriteIndented = true }); stream.Flush(true);
}
Dictionary<string, string> ReadTargetPins()
{
    Require(Hash(TargetManifest) == TargetManifestSha, "Frozen 85-file target manifest identity differs");
    var pins = new Dictionary<string, string>(StringComparer.Ordinal);
    foreach (var line in File.ReadAllLines(TargetManifest))
    {
        Require(line.Length > 66 && line[64..66] == "  " && line[..64].All(Uri.IsHexDigit), "Malformed target pin");
        var name = line[66..];
        Require(name != Target && Retiring(name) && Path.GetFullPath(name) == name && !name.Any(char.IsControl), "Target pin escaped literal subtree");
        Require(pins.TryAdd(name, line[..64]), "Duplicate target pin");
    }
    Require(pins.Count == TargetFiles, "Target pin count differs"); return pins;
}
CopyProof[] Guards(Entry[] entries, bool after)
{
    Require(Target == "/workspace/scratch/clipboard-csv-v222-final/native-build" && Target != Base, "Literal target guard differs");
    var pins = ReadTargetPins();
    Require(Hash(AcceptedManifest) == AcceptedManifestSha && Hash(Restoration) == RestorationSha, "Accepted provenance identity differs");
    using var accepted = JsonDocument.Parse(File.ReadAllText(AcceptedManifest));
    foreach (var pair in new[] { ("actor", Base + "/actor"), ("runner", Base + "/runner"), ("fixtures", Base + "/fixture") })
        Require(accepted.RootElement.GetProperty(pair.Item1).GetString() == pair.Item2, "Accepted root differs");
    var acceptedFiles = accepted.RootElement.GetProperty("files").EnumerateObject().ToDictionary(p => p.Name, p => p.Value.GetString()!, StringComparer.Ordinal);
    Require(acceptedFiles.Count == 307, "Accepted runtime manifest file count differs");
    foreach (var root in new[] { (Base + "/actor", 81), (Base + "/runner", 224), (Base + "/fixture", 2) })
    {
        var actual = entries.Where(e => !e.Directory && Within(e.Path, root.Item1)).ToArray();
        var expected = acceptedFiles.Where(e => Within(e.Key, root.Item1)).ToArray();
        Require(actual.Length == root.Item2 && expected.Length == root.Item2, "Accepted runtime complete membership differs: " + root.Item1);
        foreach (var entry in actual)
            Require(acceptedFiles.TryGetValue(entry.Path, out var sha) && sha == entry.Sha256, "Accepted runtime bytes differ: " + entry.Path);
    }
    using var restoration = JsonDocument.Parse(File.ReadAllText(Restoration));
    foreach (var name in new[] { "unchanged", "runnerRestored", "restored", "sourcesUnchanged", "manifestUnchanged", "observed" })
        Require(restoration.RootElement.GetProperty(name).GetBoolean(), "Historical restoration was not accepted: " + name);
    Require(restoration.RootElement.GetProperty("ExitCode").GetInt32() == 0 && !restoration.RootElement.GetProperty("timedOut").GetBoolean(), "Historical run failed/timed out");
    var proof = new List<CopyProof>();
    foreach (var pin in pins)
    {
        var relative = Path.GetRelativePath(Target, pin.Key);
        var retained = Base + "/runner/" + relative;
        var entry = entries.SingleOrDefault(e => e.Path == retained);
        Require(entry != null && !entry.Directory && entry.Sha256 == pin.Value && acceptedFiles.TryGetValue(retained, out var acceptedSha) && acceptedSha == pin.Value, "Target has no byte-identical accepted runner survivor: " + pin.Key);
        proof.Add(new(pin.Key, retained, pin.Value, entry!.Length));
        if (!after) Require(entries.Any(e => e.Path == pin.Key && !e.Directory && e.Length == entry.Length && e.Sha256 == pin.Value && e.Mode == entry.Mode), "Target exact bytes/type/mode differ from retained copy");
    }
    Require(proof.Sum(p => p.Length) == TargetBytes, "Copy-proof logical byte count differs");
    if (after) Require(!Exists(Target) && !entries.Any(e => Retiring(e.Path)), "Literal target remains");
    else Require(entries.Count(e => !e.Directory && Retiring(e.Path)) == TargetFiles && entries.Where(e => !e.Directory && Retiring(e.Path)).Sum(e => e.Length) == TargetBytes, "Exact target count/logical-byte total differs");
    // The historical accepted sourceFiles map remains provenance; later global source edits are not silently repinned.
    return proof.OrderBy(p => p.Target, StringComparer.Ordinal).ToArray();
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
ProcessScan ProcessGuard()
{
    Require(OperatingSystem.IsLinux() && Directory.Exists("/proc/self/fd"), "Linux /proc inspection required");
    var taskUids = ProcessUids("/proc/self"); Require(taskUids == "1000,1000,1000,1000", "Exception policy requires task UID 1000");
    var observed = new List<PlatformDaemon>(); var inspected = new List<InspectedProcess>(); var began = DateTime.UtcNow;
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
            var identityBefore = PlatformIdentity(proc, uids, cmd); var links = new List<ProcessLink>();
            var cwd = new FileInfo(proc + "/cwd").LinkTarget;
            if (cwd == null && ProcessGone(proc)) continue;
            Require(cwd != null, "Unreadable live process cwd: " + proc);
            if (cwd!.StartsWith('/'))
                foreach (var argument in cmd.Split('\0', StringSplitOptions.RemoveEmptyEntries))
                {
                    var value = argument.Contains('=') ? argument[(argument.IndexOf('=') + 1)..] : argument;
                    if (value.Contains('/') || value is "dotnet" or "native-build")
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
                    var value = Encoding.UTF8.GetString(buffer, 0, checked((int)length));
                    Require(!ReferencesTarget(value), "Active candidate exe/cwd/open fd: " + link); links.Add(new(link, value));
                }
                catch (FileNotFoundException) { Require(link.StartsWith(proc + "/fd/", StringComparison.Ordinal) || ProcessGone(proc), "Missing live process cwd/exe: " + proc); }
                catch (DirectoryNotFoundException) { Require(ProcessGone(proc), "Process inspection raced: " + proc); }
            }
            if (!ProcessGone(proc))
            {
                Require(PlatformIdentity(proc, ProcessUids(proc), Encoding.UTF8.GetString(File.ReadAllBytes(proc + "/cmdline"))) == identityBefore, "Process identity changed during inspection");
                inspected.Add(new(identityBefore, links.ToArray()));
            }
        }
        catch (IOException) { Require(ProcessGone(proc), "Unable to inspect live process: " + proc); }
        catch (UnauthorizedAccessException) { Require(ProcessGone(proc), "Cannot inspect live process: " + proc); }
    }
    var identities = observed.OrderBy(p => p.Pid).ToArray();
    Require(identities.SequenceEqual(platformAllowlist), "Required platform daemon identities missing or changed"); return new(began, DateTime.UtcNow, identities, inspected.OrderBy(p => p.Identity.Pid).ToArray());
}

Require(OperatingSystem.IsLinux() && RuntimeInformation.ProcessArchitecture == Architecture.X64, "This lstat layout requires Linux x64");
Require(args.Length == 3 && args[0] is "--audit" or "--verify" or "--execute", "Usage: --audit FRESH-EXTERNAL-BUNDLE ROOT-REVIEW | --verify/--execute BUNDLE EXTERNALLY-REVIEWED-INVENTORY-SHA256");
var bundle = Path.GetFullPath(args[1]); var scopes = Scopes();
Require(!Within(bundle, Repo) && !Within(Repo, bundle) && !scopes.Any(s => Within(bundle, s) || Within(s, bundle)), "External evidence overlaps repo or preserved scope");
var toolSha = Hash(Assembly.GetExecutingAssembly().Location);
if (args[0] == "--audit")
{
    Require(!Exists(bundle), "Audit requires fresh external evidence"); NoLinks(Path.GetDirectoryName(bundle)!);
    var review = Path.GetFullPath(args[2]); NoLinks(review);
    Require(!Within(review, Target) && new FileInfo(review).Length > 0, "Root review is empty or retiring");
    var reviewEntry = Describe(review); var reviewText = File.ReadAllText(review);
    foreach (var required in new[] { "V344 consumer exclusion maintained", "V344 replay impact reviewed", "V344 UID-0 visibility limitation accepted" })
        Require(reviewText.Contains(required, StringComparison.Ordinal), "Root review lacks explicit attestation: " + required);
    var beforeProcesses = ProcessGuard(); var before = Capture(scopes); var copies = Guards(before, false);
    Equal(before, Capture(scopes)); Equal([reviewEntry], [Describe(review)]); var afterProcesses = ProcessGuard();
    Directory.CreateDirectory(bundle); NoLinks(bundle);
    using (var output = new FileStream(Path.Combine(bundle, "root-review.txt"), FileMode.CreateNew, FileAccess.Write))
    { using var input = File.OpenRead(review); input.CopyTo(output); output.Flush(true); }
    Require(Hash(Path.Combine(bundle, "root-review.txt")) == reviewEntry.Sha256, "Copied review differs");
    Save(Path.Combine(bundle, "inventory.json"), new Inventory(344, Repo, Target, scopes, toolSha, TargetManifestSha, Hash(Path.Combine(bundle, "root-review.txt")), DateTime.UtcNow, before, copies, beforeProcesses, afterProcesses, Limitation, ReplayImpact));
    Console.WriteLine("AUDIT ONLY: 85 files / 618239372 logical bytes; full accepted runtime and survivor inventory frozen; no deletion.");
    Console.WriteLine("INVENTORY_SHA256=" + Hash(Path.Combine(bundle, "inventory.json"))); return;
}
NoLinks(bundle); var inventoryPath = Path.Combine(bundle, "inventory.json"); NoLinks(inventoryPath);
Require(args[2].Length == 64 && args[2].All(Uri.IsHexDigit) && Hash(inventoryPath) == args[2].ToLowerInvariant(), "Externally pinned inventory SHA-256 differs");
var frozen = JsonSerializer.Deserialize<Inventory>(File.ReadAllText(inventoryPath)) ?? throw new InvalidOperationException("Empty inventory");
Require(frozen.Version == 344 && frozen.Repo == Repo && frozen.Target == Target && frozen.Scopes.SequenceEqual(scopes) && frozen.ToolSha256 == toolSha && frozen.TargetManifestSha256 == TargetManifestSha, "Frozen tool/path/scope/pin identity differs");
Require(frozen.ProcessesBefore.PlatformDaemons.SequenceEqual(platformAllowlist) && frozen.ProcessesAfter.PlatformDaemons.SequenceEqual(platformAllowlist) && frozen.ProcessInspectionLimitation == Limitation && frozen.ReplayImpact == ReplayImpact, "Frozen process/replay policy differs");
NoLinks(Path.Combine(bundle, "root-review.txt")); Require(Hash(Path.Combine(bundle, "root-review.txt")) == frozen.RootReviewSha256, "Root review changed");
foreach (var name in new[] { "deletion-started.json", "failure.json", "pre.json", "post.json", "receipt.json" })
    Require(!Exists(Path.Combine(bundle, name)), "Bundle already started/failed/completed; preserve partial-state evidence, do not retry");
ProcessGuard(); var pre = Capture(scopes); Equal(frozen.Entries, pre);
Require(frozen.Copies.SequenceEqual(Guards(pre, false)), "Frozen copy proofs differ");
Console.WriteLine("GUARDS PASS: exact native-build only; all 307 accepted runtime files retain original accepted bytes and paths; all 85 target files have accepted runner copies.");
if (args[0] == "--verify") { Console.WriteLine("Verification only; no retirement deletion."); return; }
try
{
    Equal(frozen.Entries.Where(e => Retiring(e.Path)), Walk(Target).OrderBy(e => e.Path, StringComparer.Ordinal));
    var finalProcesses = ProcessGuard(); Save(Path.Combine(bundle, "pre.json"), new { CapturedUtc = DateTime.UtcNow, Entries = pre, Processes = finalProcesses });
    Save(Path.Combine(bundle, "deletion-started.json"), new { StartedUtc = DateTime.UtcNow, InventorySha256 = args[2], ToolSha256 = toolSha, Target, TargetFiles, TargetBytes, Limitation, ReplayImpact });
    started = true; int deleted = 0;
    foreach (var entry in frozen.Entries.Where(e => !e.Directory && Retiring(e.Path)))
    {
        if (deleted > 0 && deleted % 16 == 0) ProcessGuard();
        Require(Retiring(entry.Path) && entry.Path != Target, "Delete escaped literal target");
        Equal([entry], [Describe(entry.Path)]); File.Delete(entry.Path); deleted++;
    }
    ProcessGuard();
    foreach (var entry in frozen.Entries.Where(e => e.Directory && Retiring(e.Path)).OrderByDescending(e => e.Path.Length))
    {
        Require(Retiring(entry.Path), "Directory delete escaped literal target"); NoLinks(entry.Path);
        Require(!Directory.EnumerateFileSystemEntries(entry.Path).Any(), "Unexpected member; recursive deletion prohibited");
        Directory.Delete(entry.Path, false);
    }
    var afterProcesses = ProcessGuard(); var after = Capture(scopes);
    Save(Path.Combine(bundle, "post.json"), new { CapturedUtc = DateTime.UtcNow, Entries = after, Processes = afterProcesses });
    Equal(frozen.Entries.Where(e => !Retiring(e.Path)), after);
    Require(frozen.Copies.SequenceEqual(Guards(after, true)), "Post-retirement copy proofs differ");
    Save(Path.Combine(bundle, "receipt.json"), new { Version = 344, CompletedUtc = DateTime.UtcNow, Target, DeletedFiles = deleted, LogicalBytes = TargetBytes, InventorySha256 = args[2], ToolSha256 = toolSha, PreSha256 = Hash(Path.Combine(bundle, "pre.json")), PostSha256 = Hash(Path.Combine(bundle, "post.json")), RootReviewSha256 = frozen.RootReviewSha256, TargetManifestSha256 = TargetManifestSha, CopyProofs = frozen.Copies, ProcessesAfter = afterProcesses, ProcessInspectionLimitation = Limitation, ReplayImpact, Preservation = "Every frozen survivor path/type/mode/owner/length/SHA-256 matches; complete original actor/runner/fixture, all other final-root siblings and scoped CSV provenance/evidence survive unchanged. Logical bytes do not establish physically reclaimed space." });
    Console.WriteLine("COMPLETE: retired only 85 duplicate native-build files / 618239372 logical bytes; full survivor inventory verified.");
}
catch (Exception error)
{
    Save(Path.Combine(bundle, "failure.json"), new { FailedUtc = DateTime.UtcNow, InventorySha256 = args[2], ToolSha256 = toolSha, DeletionStarted = started, Error = error.ToString(), ProcessInspectionLimitation = Limitation, Warning = "Preserve this evidence; do not retry or overwrite inventory. A started retirement requires a separately reviewed recovery." }); throw;
}

record Entry(string Path, bool Directory, long Length, string Sha256, uint Mode, uint Uid, uint Gid);
record CopyProof(string Target, string Retained, string Sha256, long Length);
record ProcessLink(string Path, string Value);
record InspectedProcess(PlatformDaemon Identity, ProcessLink[] Links);
record ProcessScan(DateTime BeganUtc, DateTime EndedUtc, PlatformDaemon[] PlatformDaemons, InspectedProcess[] SameUidProcesses);
record Inventory(int Version, string Repo, string Target, string[] Scopes, string ToolSha256, string TargetManifestSha256, string RootReviewSha256, DateTime AuditedUtc, Entry[] Entries, CopyProof[] Copies, ProcessScan ProcessesBefore, ProcessScan ProcessesAfter, string ProcessInspectionLimitation, string ReplayImpact);
record PlatformDaemon(int Pid, string Uids, ulong StartTimeTicks, string CommandLine);
[StructLayout(LayoutKind.Explicit, Size = 144)]
internal struct LinuxStat
{
    [FieldOffset(0)] internal ulong Device;
    [FieldOffset(8)] internal ulong Inode;
    [FieldOffset(16)] internal ulong Links;
    [FieldOffset(24)] internal uint Mode;
    [FieldOffset(28)] internal uint Uid;
    [FieldOffset(32)] internal uint Gid;
    [FieldOffset(48)] internal long Size;
    [FieldOffset(88)] internal long MtimeSeconds;
    [FieldOffset(96)] internal long MtimeNanoseconds;
}
internal static partial class ProcLinks
{
    [LibraryImport("libc", EntryPoint = "readlink", SetLastError = true, StringMarshalling = StringMarshalling.Utf8)]
    internal static partial long ReadLink(string path, [Out] byte[] buffer, nuint bufferLength);
    [LibraryImport("libc", EntryPoint = "lstat", SetLastError = true, StringMarshalling = StringMarshalling.Utf8)]
    internal static partial int LStat(string path, out LinuxStat stat);
}

