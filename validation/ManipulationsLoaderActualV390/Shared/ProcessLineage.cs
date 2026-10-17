using System.Diagnostics;
using System.Globalization;
using System.Text.Json;

// Linux kernel evidence is required for this collector profile. A PID inherited
// through the environment alone does not establish process ancestry.
internal static class ProcessLineage
{
    internal sealed record ProcessIdentity(int processId, int parentProcessId, ulong startTicks, string executable, string commandLine);
    internal sealed record Evidence(string bootId, ProcessIdentity[] chain, string producerAssembly, string producerSha256, string producerMvid);
    internal sealed record Acceptance(string evidenceSha256, int collectorProcessId, int producerProcessId);

    public static string BootId()
    {
        Guard.Require(OperatingSystem.IsLinux(), "This collector profile requires Linux /proc kernel lineage evidence.");
        return File.ReadAllText("/proc/sys/kernel/random/boot_id").Trim();
    }

    public static ProcessIdentity Read(int processId)
    {
        string directory = "/proc/" + processId.ToString(CultureInfo.InvariantCulture);
        string stat = File.ReadAllText(directory + "/stat");
        int end = stat.LastIndexOf(')');
        Guard.Require(end > 0 && int.Parse(stat.AsSpan(0, stat.IndexOf(' ')), CultureInfo.InvariantCulture) == processId, "Kernel stat PID differs.");
        // stat fields 3 onward follow the final ')' of comm (which may contain spaces).
        string[] fields = stat[(end + 2)..].Split(' ', StringSplitOptions.RemoveEmptyEntries);
        var identity = new ProcessIdentity(processId, int.Parse(fields[1], CultureInfo.InvariantCulture), ulong.Parse(fields[19], CultureInfo.InvariantCulture), File.ResolveLinkTarget(directory + "/exe", true)!.FullName, File.ReadAllText(directory + "/cmdline"));
        string after = File.ReadAllText(directory + "/stat");
        string[] afterFields = after[(after.LastIndexOf(')') + 2)..].Split(' ', StringSplitOptions.RemoveEmptyEntries);
        Guard.Require(identity.parentProcessId == int.Parse(afterFields[1], CultureInfo.InvariantCulture) && identity.startTicks == ulong.Parse(afterFields[19], CultureInfo.InvariantCulture), "Kernel process changed during capture.");
        return identity;
    }

    public static ProcessIdentity[] Capture(int producer, int launcher)
    {
        var chain = new List<ProcessIdentity>();
        while (chain.Count < 32)
        {
            Guard.Require(producer > 0 && chain.All(row => row.processId != producer), "Kernel lineage did not reach the launcher.");
            var row = Read(producer);
            chain.Add(row);
            if (producer == launcher) return chain.ToArray();
            producer = row.parentProcessId;
        }
        throw new InvalidOperationException("Kernel lineage exceeded 32 ancestors.");
    }

    private static void Publish(string path, object value)
    {
        Guard.Save(path + ".pending", value);
        File.Move(path + ".pending", path);
    }

    public static void Producer(string manifestPath, string output, string assembly)
    {
        using var manifest = JsonDocument.Parse(File.ReadAllText(manifestPath));
        var root = manifest.RootElement;
        string runnerAssembly = Path.Combine(root.GetProperty("runner").GetString()!, "ManipulationsLoaderFocusedV390.dll");
        Guard.Require(assembly == runnerAssembly, "Lineage producer must execute the frozen focused assembly.");
        int launcher = root.GetProperty("launcherProcessId").GetInt32();
        var evidence = new Evidence(BootId(), Capture(Environment.ProcessId, launcher), assembly, Guard.Hash(assembly), Guard.Mvid(assembly));
        Guard.Require(evidence.bootId == root.GetProperty("kernelBootId").GetString(), "Kernel boot changed before collection.");
        Publish(output + ".lineage.json", evidence);
        string hash = Guard.Hash(output + ".lineage.json");
        var deadline = Stopwatch.StartNew();
        while (!File.Exists(output + ".lineage-accepted.json") && deadline.Elapsed < TimeSpan.FromSeconds(20)) Thread.Sleep(10);
        Guard.Require(File.Exists(output + ".lineage-accepted.json"), "Launcher did not independently accept live kernel lineage within 20 seconds.");
        var accepted = JsonSerializer.Deserialize<Acceptance>(File.ReadAllText(output + ".lineage-accepted.json"))!;
        Guard.Require(accepted.evidenceSha256 == hash && accepted.producerProcessId == Environment.ProcessId && evidence.chain.Any(row => row.processId == accepted.collectorProcessId), "Launcher lineage acceptance does not bind this producer.");
    }

    public static Acceptance Verify(string output, ProcessIdentity collector, ProcessIdentity launcher, string bootId, string runnerAssembly)
    {
        string evidencePath = output + ".lineage.json";
        string hash = Guard.Hash(evidencePath);
        var evidence = JsonSerializer.Deserialize<Evidence>(File.ReadAllText(evidencePath))!;
        Guard.Require(evidence.bootId == bootId && BootId() == bootId && evidence.chain.Length >= 2, "Kernel boot or lineage scope differs.");
        var live = Capture(evidence.chain[0].processId, launcher.processId);
        Guard.Require(live.SequenceEqual(evidence.chain) && live[^1] == launcher && live[^2] == collector && collector.parentProcessId == launcher.processId, "Independent live kernel ancestry must link producer through the exact launched collector to this launcher.");
        Guard.Require(evidence.producerAssembly == runnerAssembly && evidence.producerSha256 == Guard.Hash(runnerAssembly) && evidence.producerMvid == Guard.Mvid(runnerAssembly), "Lineage producer assembly bytes/path/MVID differ.");
        Guard.Require(Guard.Hash(evidencePath) == hash, "Kernel evidence changed during live verification.");
        var accepted = new Acceptance(hash, collector.processId, live[0].processId);
        Publish(output + ".lineage-accepted.json", accepted);
        return accepted;
    }
}
