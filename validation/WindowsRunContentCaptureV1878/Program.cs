using System.Diagnostics;
using System.IO.Compression;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;

if (!OperatingSystem.IsWindows() || RuntimeInformation.OSArchitecture != Architecture.X64 || RuntimeInformation.ProcessArchitecture != Architecture.X64)
{
    Console.Error.WriteLine("HOLD: Run on native Windows x64 using the x64 .NET 10 SDK. No Windows WPF observations were collected.");
    return 2;
}
string? requestedOutput = null;
string? expectedCommit = null;
for (var i = 0; i < args.Length; i++)
{
    if (i + 1 >= args.Length) throw new ArgumentException("Usage: [--output NEW_ABSOLUTE_DIRECTORY] [--expected-commit FULL_SHA]");
    switch (args[i++])
    {
        case "--output": requestedOutput = args[i]; break;
        case "--expected-commit": expectedCommit = args[i]; break;
        default: throw new ArgumentException("Unknown option.");
    }
}
if (expectedCommit != null && !Regex.IsMatch(expectedCommit, "^[0-9a-fA-F]{40}$")) throw new ArgumentException("Expected commit must be a full 40-character SHA.");
if (requestedOutput != null && !Path.IsPathFullyQualified(requestedOutput)) throw new ArgumentException("Output must be an absolute path.");
var capture = FindCapture();
var output = Path.GetFullPath(requestedOutput ?? Path.Combine(Path.GetTempPath(), $"RPF-RunContent-Windows-{DateTime.UtcNow:yyyyMMddTHHmmssZ}-{Guid.NewGuid():N}"));
if (Directory.Exists(output) || File.Exists(output)) throw new IOException("Use a new output directory.");
Directory.CreateDirectory(output);
return await new CaptureSession(capture, output, expectedCommit).Execute();

static string FindCapture()
{
    for (var directory = new DirectoryInfo(AppContext.BaseDirectory); directory != null; directory = directory.Parent)
        if (File.Exists(Path.Combine(directory.FullName, "WindowsRunContentCapture.csproj"))) return directory.FullName;
    throw new DirectoryNotFoundException("Cannot locate WindowsRunContentCapture.csproj beside its source files.");
}

internal sealed class CaptureSession(string capture, string output, string? expectedCommit)
{
    private readonly List<object> commands = [];
    private object? failure;
    internal async Task<int> Execute()
    {
        try
        {
            Evidence.RetainCaller(Assembly.GetExecutingAssembly().Location, Path.Combine(output, "bootstrap-caller"));
            var root = (await Run("git-root", "git", "-C", capture, "rev-parse", "--show-toplevel")).Trim();
            if (output.Equals(root, StringComparison.OrdinalIgnoreCase) || output.StartsWith(root.TrimEnd(Path.DirectorySeparatorChar) + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase))
                throw new IOException("Use an evidence directory outside the checkout.");
            var head = (await Run("git-head", "git", "-C", root, "rev-parse", "HEAD")).Trim();
            if (expectedCommit != null && !head.Equals(expectedCommit, StringComparison.OrdinalIgnoreCase)) throw new InvalidDataException("HEAD does not match the expected full commit.");
            var status = await Run("git-status", "git", "-C", root, "status", "--porcelain=v1", "--untracked-files=all");
            Evidence.Write(Path.Combine(output, "checkout.json"), new { root, head, expectedCommit, status });
            if (!string.IsNullOrWhiteSpace(status)) throw new InvalidDataException("Capture requires a clean checkout, including untracked files.");
            SnapshotInputs();
            await Run("dotnet-info", "dotnet", "--info");
            var sdks = await Run("dotnet-sdks", "dotnet", "--list-sdks");
            if (!Regex.IsMatch(sdks, @"^10\.0\.\d+\s", RegexOptions.Multiline)) throw new InvalidDataException("A stable .NET 10 SDK is required.");
            var runtimes = await Run("dotnet-runtimes", "dotnet", "--list-runtimes");
            foreach (var name in new[] { "Microsoft.NETCore.App", "Microsoft.WindowsDesktop.App" })
                if (!Regex.IsMatch(runtimes, "^" + Regex.Escape(name) + @" 10\.0\.13 \[", RegexOptions.Multiline))
                    throw new InvalidDataException($"Missing {name} 10.0.13 x64. Manually install Microsoft's exact Windows Desktop Runtime 10.0.13 x64 and required .NET runtime, then retry. This runner does not install software.");
            var oracleProject = Path.Combine(capture, "Oracle", "Oracle.csproj");
            await Run("build", "dotnet", "build", oracleProject, "-c", "Release", "--no-incremental", "-bl:" + Path.Combine(output, "oracle-build.binlog"));
            var binary = Path.Combine(capture, "Oracle", "bin", "Release", "net10.0-windows", "Oracle.dll");
            PinRuntimeConfiguration(binary);
            var native = Path.Combine(output, "native");
            await Run("oracle", "dotnet", binary, native);
            ValidateReceipt(native);
        }
        catch (Exception error) { failure = Evidence.Error(error); Console.Error.WriteLine("HOLD: " + error.Message); }
        finally { FinalizeEvidence(); }
        return failure == null ? 0 : 2;
    }

    private void SnapshotInputs()
    {
        var destination = Path.Combine(output, "build-inputs");
        Directory.CreateDirectory(destination);
        var paths = new[] { "Program.cs", "Evidence.cs", "WindowsRunContentCapture.csproj", "Directory.Build.props", "Directory.Build.targets", "global.json", "README.md", "SOURCE-REVIEW.md", "Oracle/Program.cs", "Oracle/Cases.cs", "Oracle/Oracle.csproj" };
        foreach (var relative in paths)
        {
            var target = Path.Combine(destination, relative);
            Directory.CreateDirectory(Path.GetDirectoryName(target)!);
            File.Copy(Path.Combine(capture, relative), target);
        }
        Evidence.Write(Path.Combine(output, "source-input-identities.json"), paths.Select(p => new { relativePath = p, file = Evidence.FileIdentity(Path.Combine(capture, p)) }).ToArray());
    }
    private void PinRuntimeConfiguration(string binary)
    {
        var path = Path.ChangeExtension(binary, ".runtimeconfig.json");
        File.Copy(path, Path.Combine(output, "runtimeconfig.before-pin.json"));
        var json = JsonNode.Parse(File.ReadAllText(path)) ?? throw new InvalidDataException("Missing generated runtime configuration.");
        var options = json["runtimeOptions"]?.AsObject() ?? throw new InvalidDataException("Missing runtimeOptions.");
        var frameworks = new List<JsonObject>();
        if (options["frameworks"] is JsonArray many) frameworks.AddRange(many.Select(n => n?.AsObject() ?? throw new InvalidDataException("Invalid framework entry.")));
        if (options["framework"] is JsonObject one) frameworks.Add(one);
        var names = frameworks.Select(f => f["name"]?.GetValue<string>()).Order(StringComparer.Ordinal).ToArray();
        if (!names.SequenceEqual(new[] { "Microsoft.NETCore.App", "Microsoft.WindowsDesktop.App" })) throw new InvalidDataException("Unexpected generated framework names; refusing to modify runtime configuration.");
        foreach (var framework in frameworks) framework["version"] = "10.0.13";
        options["rollForward"] = "Disable";
        File.WriteAllText(path, json.ToJsonString(Evidence.Json));
        File.Copy(path, Path.Combine(output, "runtimeconfig.executed.json"));
    }
    private static void ValidateReceipt(string native)
    {
        using var document = JsonDocument.Parse(File.ReadAllText(Path.Combine(native, "receipt.json")));
        var receipt = document.RootElement;
        if (receipt.GetProperty("status").GetString() != "CAPTURED_REVIEW_REQUIRED" || receipt.GetProperty("unexpectedProductDependency").GetBoolean() ||
            receipt.GetProperty("environmentVersion").GetString() != "10.0.13" || receipt.GetProperty("processArchitecture").GetString() != "X64" || receipt.GetProperty("apartment").GetString() != "STA")
            throw new InvalidDataException("Oracle receipt does not establish the required capture environment.");
        foreach (var name in new[] { "PresentationFramework", "PresentationCore", "WindowsBase", "System.Xaml" })
        {
            var actor = receipt.GetProperty("assemblies").EnumerateArray().Single(a => a.GetProperty("fullName").GetString()!.StartsWith(name + ",", StringComparison.Ordinal));
            var path = actor.GetProperty("file").GetProperty("path").GetString()!.Replace('\\', '/');
            if (!path.EndsWith("/Microsoft.WindowsDesktop.App/10.0.13/" + name + ".dll", StringComparison.OrdinalIgnoreCase)) throw new InvalidDataException("Unexpected runtime actor path: " + path);
        }
    }
    private void FinalizeEvidence()
    {
        Evidence.Write(Path.Combine(output, "commands.json"), commands);
        Evidence.Write(Path.Combine(output, "capture-receipt.json"), new
        {
            status = failure == null ? "CAPTURED_REVIEW_REQUIRED" : "HOLD", failure,
            utc = DateTimeOffset.UtcNow, evidence = output,
            os = RuntimeInformation.OSDescription, osArchitecture = RuntimeInformation.OSArchitecture.ToString(),
            processArchitecture = RuntimeInformation.ProcessArchitecture.ToString(),
            bootstrapRuntime = RuntimeInformation.FrameworkDescription, bootstrapEnvironmentVersion = Environment.Version.ToString(),
            bootstrapAssembly = Evidence.AssemblyIdentity(Assembly.GetExecutingAssembly().Location),
            acceptance = "Evidence collection only. Review observations before drawing WPF or RPF semantic conclusions."
        });
        Evidence.Write(Path.Combine(output, "artifact-manifest.json"), Directory.EnumerateFiles(output, "*", SearchOption.AllDirectories).Order(StringComparer.Ordinal).Select(path => new
        {
            path = Path.GetRelativePath(output, path).Replace('\\', '/'), bytes = new FileInfo(path).Length, sha256 = Evidence.Hash(path)
        }).ToArray());
        var archive = output + ".zip";
        ZipFile.CreateFromDirectory(output, archive, CompressionLevel.Optimal, includeBaseDirectory: true);
        File.WriteAllText(archive + ".sha256.txt", Evidence.Hash(archive) + Environment.NewLine);
        Console.WriteLine($"Evidence: {output}\nReturn archive: {archive}\nArchive checksum: {archive}.sha256.txt");
    }
    private async Task<string> Run(string label, string executable, params string[] arguments)
    {
        var startUtc = DateTimeOffset.UtcNow;
        var info = new ProcessStartInfo(executable) { WorkingDirectory = capture, UseShellExecute = false, RedirectStandardOutput = true, RedirectStandardError = true };
        info.Environment["DOTNET_CLI_UI_LANGUAGE"] = "en-US";
        foreach (var argument in arguments) info.ArgumentList.Add(argument);
        using var process = new Process { StartInfo = info };
        bool started = false, timedOut = false;
        int? exitCode = null;
        try
        {
            Console.WriteLine(label + "...");
            started = process.Start();
            var stdout = process.StandardOutput.ReadToEndAsync();
            var stderr = process.StandardError.ReadToEndAsync();
            using var timeout = new CancellationTokenSource(TimeSpan.FromMinutes(15));
            try { await process.WaitForExitAsync(timeout.Token); }
            catch (OperationCanceledException) { timedOut = true; process.Kill(entireProcessTree: true); await process.WaitForExitAsync(); }
            var result = await stdout;
            await File.WriteAllTextAsync(Path.Combine(output, label + ".stdout.log"), result);
            await File.WriteAllTextAsync(Path.Combine(output, label + ".stderr.log"), await stderr);
            exitCode = process.ExitCode;
            if (timedOut || exitCode != 0) throw new InvalidOperationException($"{label} failed: exit={exitCode}, timedOut={timedOut}. Return the evidence archive.");
            return result;
        }
        finally { commands.Add(new { label, executable, arguments, workingDirectory = capture, startUtc, endUtc = DateTimeOffset.UtcNow, timeoutSeconds = 900, started, timedOut, exitCode }); }
    }
}
