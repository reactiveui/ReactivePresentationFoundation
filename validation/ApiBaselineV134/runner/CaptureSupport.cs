using System.Diagnostics;
using System.Security.Cryptography;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Reflection.Metadata;
using System.Reflection.PortableExecutable;

static class CaptureSupport
{
    const string root = "/workspace/ReactivePresentationFoundation";
    const string output = root + "/validation/ApiBaselineV134";
    const string dotnet = "/workspace/toolchains/dotnet/dotnet";
    const string core = "/workspace/toolchains/nuget/microsoft.netcore.app.ref/10.0.13/ref/net10.0";
    static readonly JsonSerializerOptions json = new() { WriteIndented = true };
    static readonly string[] tools = [
        root + "/validation/ApiBaselineV134/tools/capture/bin/Release/net11.0/ApiBaseline.dll",
        root + "/validation/ApiBaselineV134/tools/planner/bin/Release/net10.0/WpfApiPriorityPlan.dll",
        root + "/validation/ApiBaselineV134/tools/audit/bin/Release/net10.0/SupportingAudit.dll"
    ];
    static readonly List<object> calls = [];
    public static JsonNode Read(string path) => JsonNode.Parse(File.ReadAllText(path))!;
    public static void Write(string path, object value) => File.WriteAllText(path, JsonSerializer.Serialize(value, json) + "\n");
    public static int Int(JsonNode node, string key) => node[key]!.GetValue<int>();
    public static AssemblyGuard PeIdentity(string path) {
        using var stream = File.OpenRead(path);
        using var pe = new PEReader(stream);
        var reader = pe.GetMetadataReader();
        var assembly = reader.GetAssemblyDefinition();
        return new(Guard(path), reader.GetString(assembly.Name), assembly.Version.ToString(), reader.GetGuid(reader.GetModuleDefinition().Mvid).ToString());
    }
    public static FileGuard Guard(string path) {
        path = Path.GetFullPath(path);
        using var stream = File.OpenRead(path);
        return new(path, Convert.ToHexStringLower(SHA256.HashData(stream)), new FileInfo(path).Length);
    }
    public static FileGuard[] Sources() => Git("ls-files", "-z", "--cached", "--others", "--exclude-standard").Split('\0', StringSplitOptions.RemoveEmptyEntries)
        .Where(p => p.StartsWith("src/", StringComparison.Ordinal) || p.StartsWith("native/", StringComparison.Ordinal) || p.StartsWith("build/", StringComparison.Ordinal) || p.StartsWith("schema/", StringComparison.Ordinal) || p.StartsWith("tools/", StringComparison.Ordinal) || p.StartsWith("Directory.", StringComparison.Ordinal) || p == "global.json")
        .Distinct(StringComparer.Ordinal).Order(StringComparer.Ordinal).Select(p => Guard(Path.Combine(root, p))).ToArray();
    public static FileGuard[] Framework() => Directory.GetFiles(core, "*.dll").Order(StringComparer.Ordinal).Select(Guard).ToArray();
    public static string[] ToolPaths() {
        var paths = new HashSet<string>(StringComparer.Ordinal) { dotnet };
        foreach (var dll in tools) foreach (var p in Directory.GetFiles(Path.GetDirectoryName(dll)!, "*", SearchOption.AllDirectories)) paths.Add(p);
        foreach (var dir in new[] { root + "/validation/ApiBaseline", root + "/tools/WpfApiPriorityPlan", root + "/docs/wpf-supporting-api-inventory/tool" })
            foreach (var p in Directory.GetFiles(dir)) paths.Add(p);
        foreach (var p in Directory.GetFiles(output + "/runner", "*", SearchOption.AllDirectories)) paths.Add(p);
        return paths.Order(StringComparer.Ordinal).ToArray();
    }
    public static string Git(params string[] arguments) {
        var start = new ProcessStartInfo("git") { WorkingDirectory = root, RedirectStandardOutput = true, UseShellExecute = false };
        foreach (var argument in arguments) start.ArgumentList.Add(argument);
        using var process = Process.Start(start)!;
        var result = process.StandardOutput.ReadToEnd(); process.WaitForExit();
        if (process.ExitCode != 0) throw new IOException("Git provenance failed.");
        return result;
    }
    public static void Run(string label, params string[] arguments) {
        var start = new ProcessStartInfo(dotnet) { WorkingDirectory = root, RedirectStandardOutput = true, RedirectStandardError = true, UseShellExecute = false };
        foreach (var argument in arguments) start.ArgumentList.Add(argument);
        using var process = Process.Start(start)!;
        var stdout = process.StandardOutput.ReadToEndAsync();
        var stderr = process.StandardError.ReadToEndAsync();
        process.WaitForExit(); Task.WaitAll(stdout, stderr);
        File.WriteAllText(output + "/" + label + ".stdout.log", stdout.Result);
        File.WriteAllText(output + "/" + label + ".stderr.log", stderr.Result);
        calls.Add(new { label, executable = dotnet, arguments, exitCode = process.ExitCode });
        Write(output + "/capture-commands.json", new { workingDirectory = root, invocations = calls, productBuildOrTestsPerformed = false });
        if (process.ExitCode != 0) throw new IOException(label + " failed; see logs.");
    }
}
record FileGuard(string path, string sha256, long bytes);
record AssemblyGuard(FileGuard file, string assembly, string version, string mvid);
