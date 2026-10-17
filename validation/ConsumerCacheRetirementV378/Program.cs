using System.Reflection;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

// SOURCE PREPARATION ONLY. Root reviews, builds and executes separately.
const string Repo = "/workspace/ReactivePresentationFoundation";
const string Run02 = "/workspace/scratch/ribbon-consumer-v350-run02";
const string Run03 = "/workspace/scratch/ribbon-consumer-v350-run03";
const string Run04 = "/workspace/scratch/ribbon-consumer-v350-run04";
const string Keeper = Run04 + "/packages";
const string ToolSource = Repo + "/validation/ConsumerCacheRetirementV378";
const string Completion = Run04 + "/post-inputs.json";
const string CompletionSha = "e4021c0ebeafee63cb655088f9520aef4e6640c66873c7ca633c0e2e120fb726";
const int FilesPerTarget = 1026;
const long BytesPerTarget = 184447309L;
const string Limitation = "Only exact UID-0 daemons PID 202/start 1197 and PID 253/start 1220 have the documented cwd/exe/fd/environ visibility exception. Those fields are UNPROVEN free of target references. Every other live process must have matching task UID and readable start/argv/cwd/exe/fd/environ; inaccessible live processes fail closed. Environment values are checked but only their digest is retained. Sequential /proc observations are not an atomic snapshot or a lock; root must exclude concurrent writers/consumers throughout review and execution. Memory mappings without open descriptors, alternate namespaces/path aliases and future consumers are outside this proof.";
const string ReplayImpact = "Retire only run02/packages and run03/packages. Every cache file must have a byte-identical same-relative-path run04/packages copy, and each cached nupkg must match a preserved original source archive. Preserve the complete run04 tree and all run02/run03 source, bin, publish, logs, receipts and other siblings. Historical manifests continue naming retired cache paths: direct replay using those exact cached paths is retired. Original archives permit a separately prepared restore, not a claim of identical cached replay or extraction state. Run04 COMPLETE_28_CASE_PROFILE/IMMUTABLE_INPUTS_PASS does not change ProductAcceptance HOLD or establish native Windows/signature/release acceptance. Logical byte counts do not establish physical storage recovered.";
string[] targets = [Run02 + "/packages", Run03 + "/packages"];
string[] originalArchives = [
    Repo + "/artifacts/packages/RPF.Core.0.1.0-preview.0.515.nupkg",
    Repo + "/artifacts/packages/RPF.PresentationCore.0.1.0-preview.0.515.nupkg",
    Repo + "/artifacts/packages/RPF.Ribbon.0.1.0-preview.0.515.nupkg",
    Repo + "/artifacts/packages/RPF.System.Xaml.0.1.0-preview.0.515.nupkg",
    Repo + "/artifacts/packages/RPF.WindowsBase.0.1.0-preview.0.515.nupkg",
    Repo + "/artifacts/packages/RPF.WindowsBase.Facade.0.1.0-preview.0.515.nupkg",
    Repo + "/artifacts/packages/RPF.Wpf.Compatibility.0.1.0-preview.0.515.nupkg",
    "/workspace/toolchains/nuget/microsoft.aspnetcore.app.ref/8.0.32/microsoft.aspnetcore.app.ref.8.0.32.nupkg",
    "/workspace/toolchains/nuget/microsoft.netcore.app.ref/8.0.32/microsoft.netcore.app.ref.8.0.32.nupkg",
    "/workspace/toolchains/nuget/microsoft.windowsdesktop.app.ref/8.0.32/microsoft.windowsdesktop.app.ref.8.0.32.nupkg",
    "/workspace/toolchains/nuget/reactiveui.disposables/9.0.0/reactiveui.disposables.9.0.0.nupkg",
    "/workspace/toolchains/nuget/reactiveui.primitives/9.0.0/reactiveui.primitives.9.0.0.nupkg",
    "/workspace/toolchains/nuget/reactiveui.primitives.core/9.0.0/reactiveui.primitives.core.9.0.0.nupkg"
];
PlatformDaemon[] platformAllowlist = [
    new(202, "0,0,0,0", 1197, string.Join('\0', new[] { "/usr/local/bin/dockerd", "--host=unix:///var/run/docker.sock", "--pidfile=/run/codex-docker/dockerd.pid", "--exec-root=/run/codex-docker/exec-tui5ixs3", "--storage-driver=vfs", "--group=agent", "" })),
    new(253, "0,0,0,0", 1220, string.Join('\0', new[] { "containerd", "--config", "/run/codex-docker/exec-tui5ixs3/containerd/containerd.toml", "" }))
];
bool started = false;
void Require(bool ok, string message)
{
    if (!ok) throw new InvalidOperationException(message + (started ? "; deletion started: preserve partial state; do not retry" : "; no retirement deletion started"));
}
bool Within(string path, string root) => path == root || path.StartsWith(root + "/", StringComparison.Ordinal);
bool Retiring(string path) => targets.Any(t => Within(path, t));
string Hash(string path)
{
    using var stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read);
    return Convert.ToHexString(SHA256.HashData(stream)).ToLowerInvariant();
}
string TextHash(string value) => Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(value))).ToLowerInvariant();
bool Exists(string path)
{
    if (Native.LStat(path, out _) == 0) return true;
    int error = Marshal.GetLastPInvokeError(); Require(error is 2 or 20, "Cannot establish absence: " + path); return false;
}
LinuxStat Stat(string path)
{
    Require(Native.LStat(path, out var stat) == 0, "Cannot lstat: " + path); return stat;
}
void NoLinks(string path)
{
    Require(Path.GetFullPath(path) == path && !path.Any(char.IsControl), "Noncanonical/control path: " + path);
    for (string? current = path; current != null; current = Path.GetDirectoryName(current))
    {
        uint type = Stat(current).Mode & 0xf000;
        Require(type is 0x4000 or 0x8000, "Linked/special entry or ancestor: " + current);
        if (current != path) Require(type == 0x4000, "Nondirectory ancestor: " + current);
    }
}
Entry Describe(string path)
{
    NoLinks(path); var stat = Stat(path); bool directory = (stat.Mode & 0xf000) == 0x4000;
    Require(!Retiring(path) || directory || stat.Links == 1, "Retiring hard link: " + path);
    string sha = directory ? "" : Hash(path);
    Require(stat.Equals(Stat(path)), "Changed during hashing: " + path);
    return new(path, directory, directory ? 0 : stat.Size, sha, stat.Mode, stat.Uid, stat.Gid);
}
IEnumerable<Entry> Walk(string path)
{
    if (targets.Contains(path) && !Exists(path)) yield break;
    var entry = Describe(path); yield return entry;
    if (entry.Directory)
        foreach (var child in Directory.EnumerateFileSystemEntries(path).Order(StringComparer.Ordinal))
            foreach (var item in Walk(child)) yield return item;
}
string[] Scopes() => new[] {
    Run02, Run03, Run04, ToolSource,
    Repo + "/validation/RibbonConsumerV350",
    Repo + "/validation/ScratchDuplicateAuditV373",
    Repo + "/artifacts/ribbon-consumer-v350",
    Repo + "/artifacts/packages"
}.Concat(originalArchives.Where(p => !Within(p, Repo + "/artifacts/packages"))).Order(StringComparer.Ordinal).ToArray();
Entry[] Capture(string[] scopes) => scopes.SelectMany(Walk).DistinctBy(e => e.Path).OrderBy(e => e.Path, StringComparer.Ordinal).ToArray();
void Equal(IEnumerable<Entry> expected, IEnumerable<Entry> actual) => Require(expected.SequenceEqual(actual), "Full path/type/mode/owner/length/SHA-256 inventory differs");
string SourceHash() => TextHash(string.Concat(new[] { "ConsumerCacheRetirementV378.csproj", "Directory.Build.props", "Directory.Build.targets", "Program.cs", "README.md" }
    .Order(StringComparer.Ordinal).Select(n => n + "\0" + Describe(ToolSource + "/" + n).Sha256 + "\n")));
void Save(string path, object value)
{
    using var stream = new FileStream(path, FileMode.CreateNew, FileAccess.Write, FileShare.None);
    JsonSerializer.Serialize(stream, value, new JsonSerializerOptions { WriteIndented = true }); stream.Flush(true);
}
CopyProof[] Guards(Entry[] entries, bool after)
{
    Require(targets.SequenceEqual(new[] { "/workspace/scratch/ribbon-consumer-v350-run02/packages", "/workspace/scratch/ribbon-consumer-v350-run03/packages" }) && Keeper == "/workspace/scratch/ribbon-consumer-v350-run04/packages", "Literal roots differ");
    Require(Hash(Completion) == CompletionSha, "Completed run04 receipt identity differs");
    using var completion = JsonDocument.Parse(File.ReadAllText(Completion)); var c = completion.RootElement;
    Require(c.GetProperty("Status").GetString() == "IMMUTABLE_INPUTS_PASS" && c.GetProperty("MatrixStatus").GetString() == "COMPLETE_28_CASE_PROFILE" &&
        c.GetProperty("RequiredCaseCount").GetInt32() == 28 && c.GetProperty("CompletedCaseCount").GetInt32() == 28 && c.GetProperty("MissingCases").GetArrayLength() == 0 &&
        c.GetProperty("ExactProductPackageCount").GetInt32() == 20 && c.GetProperty("ProductAcceptance").GetString() == "HOLD", "Run04 completion gate differs");
    Require(entries.Any(e => e.Path == Keeper && e.Directory), "Missing keeper cache");
    var byPath = entries.ToDictionary(e => e.Path, StringComparer.Ordinal); var proofs = new List<CopyProof>();
    foreach (var target in targets)
    {
        var files = entries.Where(e => !e.Directory && Within(e.Path, target)).ToArray();
        if (after) Require(!Exists(target) && !entries.Any(e => Within(e.Path, target)), "Target remains: " + target);
        else Require(files.Length == FilesPerTarget && files.Sum(e => e.Length) == BytesPerTarget, "Exact target count/logical byte total differs: " + target);
        if (!after)
            foreach (var file in files)
            {
                string retained = Keeper + "/" + Path.GetRelativePath(target, file.Path);
                Require(byPath.TryGetValue(retained, out var copy) && !copy.Directory && copy.Length == file.Length && copy.Sha256 == file.Sha256, "No exact same-relative keeper copy: " + file.Path);
                string? archive = null;
                if (file.Path.EndsWith(".nupkg", StringComparison.Ordinal))
                {
                    archive = originalArchives.SingleOrDefault(p => string.Equals(Path.GetFileName(p), Path.GetFileName(file.Path), StringComparison.OrdinalIgnoreCase));
                    Require(archive != null && byPath.TryGetValue(archive, out var original) && !original.Directory && original.Sha256 == file.Sha256 && original.Length == file.Length, "Cached archive differs from original source: " + file.Path);
                }
                proofs.Add(new(file.Path, retained, file.Sha256, file.Length, archive));
            }
        Require(after || proofs.Count(p => Within(p.Target, target) && p.OriginalArchive != null) == originalArchives.Length, "Archive coverage differs");
    }
    return proofs.OrderBy(p => p.Target, StringComparer.Ordinal).ToArray();
}
void RetainedProofs(CopyProof[] proofs, Entry[] entries)
{
    var byPath = entries.ToDictionary(e => e.Path, StringComparer.Ordinal);
    foreach (var target in targets)
    {
        var group = proofs.Where(p => Within(p.Target, target)).ToArray();
        Require(group.Length == FilesPerTarget && group.Sum(p => p.Length) == BytesPerTarget && group.Select(p => p.Target).Distinct(StringComparer.Ordinal).Count() == FilesPerTarget, "Frozen proof coverage differs");
        foreach (var p in group)
        {
            Require(p.Target != target && Path.GetFullPath(p.Target) == p.Target && p.Retained == Keeper + "/" + Path.GetRelativePath(target, p.Target), "Copy proof path escaped exact roots");
            Require(byPath.TryGetValue(p.Retained, out var copy) && !copy.Directory && copy.Sha256 == p.Sha256 && copy.Length == p.Length, "Retained proof bytes differ");
            if (p.OriginalArchive != null)
                Require(originalArchives.Contains(p.OriginalArchive) && byPath.TryGetValue(p.OriginalArchive, out var original) && !original.Directory && original.Sha256 == p.Sha256 && original.Length == p.Length, "Original archive proof differs");
        }
    }
}
bool ReferencesTarget(string value) => targets.Any(t => value.Contains(t, StringComparison.Ordinal));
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
    var fields = File.ReadAllLines(proc + "/status").Single(l => l.StartsWith("Uid:", StringComparison.Ordinal)).Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries).Skip(1).ToArray();
    Require(fields.Length == 4 && fields.All(f => uint.TryParse(f, out _)), "Malformed process UID: " + proc); return string.Join(',', fields);
}
PlatformDaemon Identity(string proc, string uids, string cmd)
{
    var stat = File.ReadAllText(proc + "/stat"); var fields = stat[(stat.LastIndexOf(')') + 1)..].Split(' ', StringSplitOptions.RemoveEmptyEntries);
    Require(fields.Length > 19 && ulong.TryParse(fields[19], out _), "Unreadable start ticks: " + proc);
    return new(int.Parse(Path.GetFileName(proc)), uids, ulong.Parse(fields[19]), cmd);
}
string ReadLink(string path)
{
    var buffer = new byte[65536]; long length = Native.ReadLink(path, buffer, (nuint)buffer.Length); int error = Marshal.GetLastPInvokeError();
    if (length < 0) throw new IOException($"Unreadable link {path}; errno={error}");
    Require(length > 0 && length < buffer.Length, "Empty/truncated link: " + path); return Encoding.UTF8.GetString(buffer, 0, checked((int)length));
}
void CheckValue(string value, string cwd, string description)
{
    Require(!ReferencesTarget(value), "Active target reference in " + description);
    foreach (var part in value.Split(new[] { '\0', ':', '=' }, StringSplitOptions.RemoveEmptyEntries))
    {
        if (part.Any(char.IsControl)) continue;
        // Check relative values such as 'packages' with cwd=run02 as well as absolute normalized paths.
        var clean = part.EndsWith(" (deleted)", StringComparison.Ordinal) ? part[..^10] : part;
        Require(!Retiring(Path.GetFullPath(clean, cwd)), "Active normalized/relative target reference in " + description);
    }
}
ProcessScan ProcessGuard()
{
    Require(OperatingSystem.IsLinux() && Directory.Exists("/proc/self/fd"), "Linux /proc required");
    string taskUids = ProcessUids("/proc/self"); Require(taskUids == "1000,1000,1000,1000", "Exception policy requires task UID 1000");
    var began = DateTime.UtcNow; var observed = new List<PlatformDaemon>(); var inspected = new List<InspectedProcess>();
    foreach (var proc in Directory.EnumerateDirectories("/proc").Where(p => int.TryParse(Path.GetFileName(p), out _)))
    {
        try
        {
            if (ProcessGone(proc)) continue;
            string cmd = Encoding.UTF8.GetString(File.ReadAllBytes(proc + "/cmdline")); Require(!ReferencesTarget(cmd), "Active argv reference: " + proc);
            string uids = ProcessUids(proc); var identity = Identity(proc, uids, cmd);
            if (uids != taskUids)
            {
                Require(platformAllowlist.Contains(identity), "Unapproved foreign UID/changed daemon: " + proc); observed.Add(identity);
                Require(Identity(proc, ProcessUids(proc), Encoding.UTF8.GetString(File.ReadAllBytes(proc + "/cmdline"))) == identity, "Daemon identity changed");
                continue; // Precisely documented UNPROVEN cwd/exe/fd/environ exception, no broader permission bypass.
            }
            string cwd = ReadLink(proc + "/cwd"); Require(cwd.StartsWith('/') && !cwd.EndsWith(" (deleted)", StringComparison.Ordinal), "Unresolvable live process cwd: " + proc);
            CheckValue(cmd, cwd, proc + "/cmdline"); var links = new List<ProcessLink>();
            foreach (var path in new[] { proc + "/cwd", proc + "/exe" }.Concat(Directory.GetFileSystemEntries(proc + "/fd")))
            {
                string value;
                try { value = ReadLink(path); }
                catch (IOException) when (path.StartsWith(proc + "/fd/", StringComparison.Ordinal) && !Exists(path)) { continue; } // Descriptor closed after enumeration.
                CheckValue(value, cwd, path); links.Add(new(path, value));
            }
            byte[] env = File.ReadAllBytes(proc + "/environ"); CheckValue(Encoding.UTF8.GetString(env), cwd, proc + "/environ");
            if (!ProcessGone(proc))
            {
                Require(Identity(proc, ProcessUids(proc), Encoding.UTF8.GetString(File.ReadAllBytes(proc + "/cmdline"))) == identity, "Process identity changed during inspection");
                Require(ReadLink(proc + "/cwd") == cwd, "Process cwd changed during inspection");
                inspected.Add(new(identity, links.ToArray(), Convert.ToHexString(SHA256.HashData(env)).ToLowerInvariant(), env.Length));
            }
        }
        catch (IOException) { Require(ProcessGone(proc), "Unable to inspect live process: " + proc); }
        catch (UnauthorizedAccessException) { Require(ProcessGone(proc), "Inaccessible live process: " + proc); }
    }
    var daemons = observed.OrderBy(p => p.Pid).ToArray(); Require(daemons.SequenceEqual(platformAllowlist), "Exact platform daemon identities missing/changed");
    return new(began, DateTime.UtcNow, daemons, inspected.OrderBy(p => p.Identity.Pid).ToArray());
}

Require(OperatingSystem.IsLinux() && RuntimeInformation.ProcessArchitecture == Architecture.X64, "Linux x64 lstat layout required");
Require(args.Length == 3 && args[0] is "--audit" or "--verify" or "--execute", "Usage: --audit FRESH-EXTERNAL-BUNDLE ROOT-REVIEW | --verify/--execute BUNDLE APPROVED-INVENTORY-SHA256");
string bundle = Path.GetFullPath(args[1]); string[] scopes = Scopes();
Require(!Within(bundle, Repo) && !Within(Repo, bundle) && !scopes.Any(s => Within(bundle, s) || Within(s, bundle)), "Evidence bundle overlaps preserved scope/repo");
string toolPath = Assembly.GetExecutingAssembly().Location; NoLinks(toolPath);
Require(toolPath == ToolSource + "/bin/Release/net10.0/ConsumerCacheRetirementV378.dll", "Helper PE must be the fixed reviewed Release build");
string toolSha = Hash(toolPath), sourceSha = SourceHash();
if (args[0] == "--audit")
{
    Require(!Exists(bundle), "Audit requires fresh external bundle"); NoLinks(Path.GetDirectoryName(bundle)!);
    string review = Path.GetFullPath(args[2]); NoLinks(review);
    Require(!Retiring(review) && new FileInfo(review).Length > 0, "Root review is empty/retiring"); var reviewEntry = Describe(review);
    string text = File.ReadAllText(review);
    foreach (var required in new[] { "V378 consumer exclusion maintained", "V378 cached-path direct replay retired", "V378 UID-0 visibility limitation accepted", "V378 complete run04 keeper retained" })
        Require(text.Contains(required, StringComparison.Ordinal), "Root review lacks attestation: " + required);
    var processesBefore = ProcessGuard(); var before = Capture(scopes); var copies = Guards(before, false); RetainedProofs(copies, before);
    Equal(before, Capture(scopes)); Equal([reviewEntry], [Describe(review)]); var processesAfter = ProcessGuard();
    Require(Hash(toolPath) == toolSha && SourceHash() == sourceSha, "Helper PE/source changed during audit");
    Directory.CreateDirectory(bundle); NoLinks(bundle);
    using (var output = new FileStream(bundle + "/root-review.txt", FileMode.CreateNew, FileAccess.Write))
    { using var input = File.OpenRead(review); input.CopyTo(output); output.Flush(true); }
    Require(Hash(bundle + "/root-review.txt") == reviewEntry.Sha256, "Copied root review differs");
    Save(bundle + "/inventory.json", new Inventory(378, Repo, targets, Keeper, scopes, toolSha, sourceSha, CompletionSha, reviewEntry.Sha256, DateTime.UtcNow, before, copies, processesBefore, processesAfter, Limitation, ReplayImpact));
    Console.WriteLine("AUDIT ONLY: 2 x 1026 files / 184447309 logical bytes each; full keeper and survivors frozen; no deletion.");
    Console.WriteLine("INVENTORY_SHA256=" + Hash(bundle + "/inventory.json")); return;
}
NoLinks(bundle); NoLinks(bundle + "/inventory.json");
Require(args[2].Length == 64 && args[2].All(Uri.IsHexDigit) && Hash(bundle + "/inventory.json") == args[2].ToLowerInvariant(), "Approved inventory SHA-256 differs");
var frozen = JsonSerializer.Deserialize<Inventory>(File.ReadAllText(bundle + "/inventory.json")) ?? throw new InvalidOperationException("Empty inventory");
Require(frozen.Version == 378 && frozen.Repo == Repo && frozen.Targets.SequenceEqual(targets) && frozen.Keeper == Keeper && frozen.Scopes.SequenceEqual(scopes) && frozen.ToolSha256 == toolSha && frozen.SourceSha256 == sourceSha && frozen.CompletionSha256 == CompletionSha, "Frozen tool/source/path/scope identity differs");
Require(frozen.ProcessesBefore.PlatformDaemons.SequenceEqual(platformAllowlist) && frozen.ProcessesAfter.PlatformDaemons.SequenceEqual(platformAllowlist) && frozen.Limitation == Limitation && frozen.ReplayImpact == ReplayImpact, "Frozen process/replay policy differs");
NoLinks(bundle + "/root-review.txt"); Require(Hash(bundle + "/root-review.txt") == frozen.RootReviewSha256, "Root review changed");
foreach (var name in new[] { "deletion-started.json", "failure.json", "pre.json", "post.json", "receipt.json" })
    Require(!Exists(bundle + "/" + name), "Bundle already started/failed/completed; preserve partial evidence; do not retry");
ProcessGuard(); var pre = Capture(scopes); Equal(frozen.Entries, pre);
Require(frozen.Copies.SequenceEqual(Guards(pre, false)), "Frozen copy proofs differ"); RetainedProofs(frozen.Copies, pre);
Console.WriteLine("GUARDS PASS: only exact run02/run03 packages; all 2052 files have exact same-relative keeper copies; all original archives and full survivor inventories match.");
if (args[0] == "--verify") { Console.WriteLine("Verification only; no retirement deletion."); return; }
try
{
    Equal(frozen.Entries, Capture(scopes));
    Require(Hash(toolPath) == toolSha && SourceHash() == sourceSha, "Helper changed before deletion");
    var finalProcesses = ProcessGuard();
    Save(bundle + "/pre.json", new { CapturedUtc = DateTime.UtcNow, Entries = pre, Processes = finalProcesses });
    Save(bundle + "/deletion-started.json", new { StartedUtc = DateTime.UtcNow, InventorySha256 = args[2], ToolSha256 = toolSha, SourceSha256 = sourceSha, Targets = targets, FilesPerTarget, BytesPerTarget, Limitation, ReplayImpact });
    started = true; int deleted = 0;
    foreach (var entry in frozen.Entries.Where(e => !e.Directory && Retiring(e.Path)))
    {
        if (deleted > 0 && deleted % 128 == 0) ProcessGuard();
        Require(Retiring(entry.Path) && !targets.Contains(entry.Path), "File delete escaped exact targets");
        Equal([entry], [Describe(entry.Path)]); File.Delete(entry.Path); deleted++;
    }
    ProcessGuard();
    foreach (var entry in frozen.Entries.Where(e => e.Directory && Retiring(e.Path)).OrderByDescending(e => e.Path.Length))
    {
        Require(Retiring(entry.Path), "Directory delete escaped exact targets"); NoLinks(entry.Path);
        Equal([entry], [Describe(entry.Path)]);
        Require(!Directory.EnumerateFileSystemEntries(entry.Path).Any(), "Unexpected member; recursive deletion prohibited"); Directory.Delete(entry.Path, false);
    }
    var processesAfter = ProcessGuard(); var post = Capture(scopes);
    Save(bundle + "/post.json", new { CapturedUtc = DateTime.UtcNow, Entries = post, Processes = processesAfter });
    Equal(frozen.Entries.Where(e => !Retiring(e.Path)), post); Guards(post, true); RetainedProofs(frozen.Copies, post);
    Require(deleted == targets.Length * FilesPerTarget && Hash(toolPath) == toolSha && SourceHash() == sourceSha, "Post tool/source/deleted count differs");
    Save(bundle + "/receipt.json", new { Version = 378, CompletedUtc = DateTime.UtcNow, Targets = targets, Keeper, DeletedFiles = deleted, LogicalBytes = targets.Length * BytesPerTarget, InventorySha256 = args[2], ToolSha256 = toolSha, SourceSha256 = sourceSha, CompletionSha256 = CompletionSha, RootReviewSha256 = frozen.RootReviewSha256, PreSha256 = Hash(bundle + "/pre.json"), PostSha256 = Hash(bundle + "/post.json"), CopyProofs = frozen.Copies, ProcessesAfter = processesAfter, Limitation, ReplayImpact, Preservation = "All frozen survivor paths/types/modes/owners/lengths/SHA-256 match; all keeper bytes, original archives and failed-run siblings remain. Exact two targets absent. Logical bytes are not physical reclaimed storage." });
    Console.WriteLine("COMPLETE: exact two package caches retired; 2052 files / 368894618 logical bytes; all frozen keeper/survivor inventories verified.");
}
catch (Exception error)
{
    Save(bundle + "/failure.json", new { FailedUtc = DateTime.UtcNow, InventorySha256 = args[2], ToolSha256 = toolSha, SourceSha256 = sourceSha, DeletionStarted = started, Error = error.ToString(), Limitation, Warning = "Preserve partial-state evidence. Do not retry, overwrite inventory or treat failure as completed retirement; a started retirement requires separate recovery review." }); throw;
}

record Entry(string Path, bool Directory, long Length, string Sha256, uint Mode, uint Uid, uint Gid);
record CopyProof(string Target, string Retained, string Sha256, long Length, string? OriginalArchive);
record ProcessLink(string Path, string Value);
record InspectedProcess(PlatformDaemon Identity, ProcessLink[] Links, string EnvironmentSha256, int EnvironmentBytes);
record ProcessScan(DateTime BeganUtc, DateTime EndedUtc, PlatformDaemon[] PlatformDaemons, InspectedProcess[] SameUidProcesses);
record Inventory(int Version, string Repo, string[] Targets, string Keeper, string[] Scopes, string ToolSha256, string SourceSha256, string CompletionSha256, string RootReviewSha256, DateTime AuditedUtc, Entry[] Entries, CopyProof[] Copies, ProcessScan ProcessesBefore, ProcessScan ProcessesAfter, string Limitation, string ReplayImpact);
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
internal static partial class Native
{
    [LibraryImport("libc", EntryPoint = "readlink", SetLastError = true, StringMarshalling = StringMarshalling.Utf8)]
    internal static partial long ReadLink(string path, [Out] byte[] buffer, nuint bufferLength);
    [LibraryImport("libc", EntryPoint = "lstat", SetLastError = true, StringMarshalling = StringMarshalling.Utf8)]
    internal static partial int LStat(string path, out LinuxStat stat);
}
