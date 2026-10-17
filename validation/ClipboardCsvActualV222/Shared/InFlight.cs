using System.Diagnostics;
using System.Text.Json;

internal sealed class InFlight : IDisposable
{
    private readonly string _manifest = Environment.GetEnvironmentVariable("CSV_V222_MANIFEST") ?? throw new InvalidOperationException("Independent launcher required.");
    private readonly string _hash;
    private readonly JsonDocument _document;
    internal InFlight() { _hash = Guard.Hash(_manifest); _document = JsonDocument.Parse(File.ReadAllText(_manifest)); Check(); }
    internal string Runner => _document.RootElement.GetProperty("runner").GetString()!;
    internal void Check()
    {
        Guard.Require(Guard.Hash(_manifest) == _hash, "Immutable launch manifest changed.");
        var root = _document.RootElement;
        Frozen.Verify(root.GetProperty("fixtures").GetString()!);
        foreach (var source in root.GetProperty("sourceFiles").EnumerateObject()) Guard.Require(Guard.Hash(source.Name) == source.Value.GetString(), "Immutable source changed: " + source.Name);
        foreach (var binding in root.GetProperty("bindings").EnumerateArray()) Guard.Require(Guard.Hash(binding.GetProperty("source").GetString()!) == binding.GetProperty("sha256").GetString(), "Immutable actor/fixture input changed.");
        foreach (var expected in root.GetProperty("runnerManaged").EnumerateObject())
        {
            var loaded = AppDomain.CurrentDomain.GetAssemblies().Where(a => !a.IsDynamic && Path.GetFileName(a.Location) == Path.GetFileName(expected.Name)).ToArray();
            Guard.Require(loaded.Length == 0 || loaded.Length == 1 && Path.GetFullPath(loaded[0].Location) == expected.Name && loaded[0].ManifestModule.ModuleVersionId.ToString() == expected.Value.GetString(), "Loaded actor/harness path/MVID mismatch: " + expected.Name);
        }
    }
    internal void Native()
    {
        string filename = OperatingSystem.IsWindows() ? "rpf_window.dll" : OperatingSystem.IsMacOS() ? "librpf_window.dylib" : "librpf_window.so";
        string path = Path.Combine(Runner, filename);
        using var process = Process.GetCurrentProcess();
        var loaded = process.Modules.Cast<ProcessModule>().Where(m => Path.GetFileName(m.FileName) == filename).ToArray();
        Guard.Require(loaded.Length == 1 && Path.GetFullPath(loaded[0].FileName) == path, "Actual native library must load from guarded runner: " + path);
        var binding = _document.RootElement.GetProperty("bindings").EnumerateArray().Single(b => b.GetProperty("runtime").GetString() == path);
        Guard.Require(Guard.Hash(path) == binding.GetProperty("sha256").GetString(), "Actual native library bytes changed.");
    }
    internal void Save(string path, bool passed, object observations, string? failure)
    {
        Check();
        Guard.Save(path, new { passed, processId = Environment.ProcessId, manifestSha256 = _hash, observations, failure,
            lineage = Lineage(),
            loaded = AppDomain.CurrentDomain.GetAssemblies().Where(a => !a.IsDynamic).Select(a => new { a.FullName, path = a.Location, mvid = a.ManifestModule.ModuleVersionId }),
            audit = "Immutable actor/source SHA and loaded runner path/MVID during instrumentation. Complete runner byte inventories checked independently before/after collection." });
    }
    private static int[] Lineage()
    {
        Guard.Require(OperatingSystem.IsLinux(), "This bounded lineage receipt currently requires Linux /proc.");
        var result = new List<int>();
        int pid = Environment.ProcessId;
        while (pid > 0 && !result.Contains(pid))
        {
            result.Add(pid);
            string status = File.ReadAllText("/proc/" + pid + "/status");
            pid = int.Parse(status.Split('\n').Single(line => line.StartsWith("PPid:", StringComparison.Ordinal))[5..].Trim());
        }
        return result.ToArray();
    }
    public void Dispose() => _document.Dispose();
}
