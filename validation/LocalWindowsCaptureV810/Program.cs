using System.Diagnostics;
using System.IO.Compression;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;

// Orchestration only: the genuine WPF harness and public caller remain unchanged.
if (!OperatingSystem.IsWindows() || RuntimeInformation.OSArchitecture != Architecture.X64 || RuntimeInformation.ProcessArchitecture != Architecture.X64)
{
    Console.Error.WriteLine("HOLD: Run this validation runner on native Windows x64 with the x64 .NET 10 SDK. No native evidence was collected.");
    return 2;
}
string? expectedCommit = null;
string? requestedOutput = null;
for (var index = 0; index < args.Length; index++)
{
    if (index + 1 >= args.Length) throw new ArgumentException("Usage: [--expected-commit FULL_SHA] [--output NEW_ABSOLUTE_DIRECTORY]");
    switch (args[index++])
    {
        case "--expected-commit": expectedCommit = args[index]; break;
        case "--output": requestedOutput = args[index]; break;
        default: throw new ArgumentException("Unknown option.");
    }
}
var root = FindRoot();
var capture = Path.Combine(root, "validation", "BitmapWindowsCaptureV558");
var output = Path.GetFullPath(requestedOutput ?? Path.Combine(Path.GetTempPath(), $"RPF-WindowsCapture-{DateTime.UtcNow:yyyyMMddTHHmmssZ}-{Guid.NewGuid():N}"));
if (Directory.Exists(output) || File.Exists(output)) throw new IOException("Use a new evidence directory.");
if (output.StartsWith(root.TrimEnd(Path.DirectorySeparatorChar) + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase)) throw new IOException("Choose an evidence directory outside the checkout.");
Directory.CreateDirectory(output);
return await new CaptureSession(root, capture, output, expectedCommit).Execute();

static string FindRoot()
{
    for (var directory = new DirectoryInfo(AppContext.BaseDirectory); directory != null; directory = directory.Parent)
        if (File.Exists(Path.Combine(directory.FullName, "validation", "BitmapWindowsCaptureV558", "BitmapWindowsCapture.csproj"))) return directory.FullName;
    throw new DirectoryNotFoundException("Run from the repository's validation/LocalWindowsCaptureV810 project.");
}

internal sealed class CaptureSession(string root, string capture, string output, string? expectedCommit)
{
private readonly List<object> commands = [];
private string? failure;

internal async Task<int> Execute()
{
try
{
    await CaptureCheckout();
    await CheckPrerequisites();
    SnapshotBuildInputs();
    await Run("build", "dotnet", "build", Path.Combine(capture, "BitmapWindowsCapture.csproj"), "-c", "Release", "--no-incremental", $"-bl:{Path.Combine(output, "build.binlog")}");
    var binary = Path.Combine(capture, "bin", "Release", "net10.0-windows", "BitmapWindowsCapture.dll");
    PinRuntimeConfiguration(binary);
    // The unchanged harness requires its own fresh directory without existing JSON.
    var native = Path.Combine(output, "native");
    Directory.CreateDirectory(native);
    await Run("capture", "dotnet", binary, native);
    ValidateReceipt(native);
}
catch (Exception error)
{
    failure = error.ToString();
    Console.Error.WriteLine("HOLD: " + error.Message);
}
finally { FinalizeEvidence(); }
return failure == null ? 0 : 2;
}

private async Task CaptureCheckout()
{
    var head = (await Run("git-head", "git", "-C", root, "rev-parse", "HEAD")).Trim();
    if (expectedCommit != null && (!Patterns.Commit().IsMatch(expectedCommit) || !head.Equals(expectedCommit, StringComparison.OrdinalIgnoreCase))) throw new InvalidDataException("HEAD does not match the full expected commit SHA.");
    if (!string.IsNullOrWhiteSpace(await Run("git-status", "git", "-C", root, "status", "--porcelain=v1", "--untracked-files=all"))) throw new InvalidDataException("Use a clean checkout, including untracked files, to bind this run to its exact source commit.");
    var paths = (await Run("git-files", "git", "-C", root, "ls-files", "-z")).Split('\0', StringSplitOptions.RemoveEmptyEntries);
    Write("checkout-inventory.json", paths.Select(path => FileIdentity(Path.Combine(root, path), path)).ToArray());
    Write("local-provenance.json", new { commit = head, expectedCommit, checkout = root, os = RuntimeInformation.OSDescription, osArchitecture = RuntimeInformation.OSArchitecture.ToString(), processArchitecture = RuntimeInformation.ProcessArchitecture.ToString(), orchestratorRuntime = RuntimeInformation.FrameworkDescription, utc = DateTimeOffset.UtcNow });
}

private async Task CheckPrerequisites()
{
    var info = await Run("dotnet-info", "dotnet", "--info");
    if (!Patterns.Architecture().IsMatch(info)) throw new InvalidDataException("Select the x64 dotnet SDK in PATH.");
    var sdks = await Run("dotnet-sdks", "dotnet", "--list-sdks");
    var runtimes = await Run("dotnet-runtimes", "dotnet", "--list-runtimes");
    if (!Patterns.Sdk().IsMatch(sdks)) throw new InvalidDataException("Install a stable x64 .NET 10 SDK, then retry in a fresh evidence directory.");
    foreach (var framework in new[] { "Microsoft.NETCore.App", "Microsoft.WindowsDesktop.App" })
        if (!Regex.IsMatch(runtimes, "^" + Regex.Escape(framework) + @" 10\.0\.13 \[", RegexOptions.Multiline)) throw new InvalidDataException($"Missing genuine x64 {framework} 10.0.13. Manually install Microsoft's Windows Desktop Runtime 10.0.13 x64 and its required .NET runtime, then rerun. No software installation was attempted.");
}

private void SnapshotBuildInputs()
{
    var inputs = Path.Combine(output, "build-inputs");
    Directory.CreateDirectory(inputs);
    File.Copy(Path.Combine(root, "tools", "BitmapWindowsCaptureV558", "Capture.cs"), Path.Combine(inputs, "Capture.cs"));
    foreach (var name in new[] { "Program.cs", "BitmapWindowsCapture.csproj", "Directory.Build.props", "Directory.Build.targets", "global.json" }) File.Copy(Path.Combine(capture, name), Path.Combine(inputs, name));
    File.Copy(Path.Combine(root, "validation", "BitmapSizeOptionsParityV552", "GenuineCaller", "Calls.cs"), Path.Combine(inputs, "Calls.cs"));
    var localInputs = Path.Combine(inputs, "local-runner");
    Directory.CreateDirectory(localInputs);
    foreach (var name in new[] { "Program.cs", "LocalWindowsCapture.csproj", "Directory.Build.props", "Directory.Build.targets", "global.json", "README.md" }) File.Copy(Path.Combine(root, "validation", "LocalWindowsCaptureV810", name), Path.Combine(localInputs, name));
}

private void PinRuntimeConfiguration(string binary)
{
    var configPath = Path.ChangeExtension(binary, ".runtimeconfig.json");
    File.Copy(configPath, Path.Combine(output, "runtimeconfig.before-pin.json"));
    var config = JsonNode.Parse(File.ReadAllText(configPath)) ?? throw new InvalidDataException("Empty runtime configuration.");
    var options = config["runtimeOptions"]?.AsObject() ?? throw new InvalidDataException("Missing runtimeOptions.");
    var frameworks = new List<JsonObject>();
    if (options["frameworks"] is JsonArray many) frameworks.AddRange(many.Select(node => node?.AsObject() ?? throw new InvalidDataException("Invalid framework entry.")));
    if (options["framework"] is JsonObject single) frameworks.Add(single);
    var names = frameworks.Select(framework => framework["name"]?.GetValue<string>()).ToArray();
    if (!names.Contains("Microsoft.NETCore.App") || !names.Contains("Microsoft.WindowsDesktop.App") || names.Distinct().Count() != names.Length || names.Length != 2) throw new InvalidDataException("Unexpected generated framework configuration; refusing to change it.");
    foreach (var framework in frameworks) framework["version"] = "10.0.13";
    options["rollForward"] = "Disable";
    File.WriteAllText(configPath, config.ToJsonString(new JsonSerializerOptions { WriteIndented = true }));
}

private static void ValidateReceipt(string native)
{
    using var receiptDocument = JsonDocument.Parse(File.ReadAllText(Path.Combine(native, "receipt.json")));
    var receipt = receiptDocument.RootElement;
    if (receipt.GetProperty("status").GetString() != "CAPTURED_REVIEW_REQUIRED" || receipt.GetProperty("unexpectedProductDependency").GetBoolean()) throw new InvalidDataException("Genuine capture receipt failed validation.");
    if (receipt.GetProperty("environmentVersion").GetString() != "10.0.13" || receipt.GetProperty("processArchitecture").GetString() != "X64") throw new InvalidDataException("Receipt does not prove core runtime 10.0.13 in an x64 process.");
    var actors = receipt.GetProperty("assemblies").EnumerateArray().Where(actor => actor.GetProperty("fullName").GetString()?.StartsWith("PresentationCore,", StringComparison.Ordinal) == true).ToArray();
    if (actors.Length != 1 || !actors[0].GetProperty("file").GetProperty("path").GetString()!.Replace('\\', '/').EndsWith("/Microsoft.WindowsDesktop.App/10.0.13/PresentationCore.dll", StringComparison.OrdinalIgnoreCase)) throw new InvalidDataException("Receipt does not prove the physical WindowsDesktop 10.0.13 actor.");
}

private void FinalizeEvidence()
{
    Write("commands.json", commands);
    Write("local-receipt.json", new { status = failure == null ? "CAPTURED_REVIEW_REQUIRED" : "HOLD", diagnostic = failure, utc = DateTimeOffset.UtcNow, evidence = output, acceptance = "13 bitmap rows remain HOLD pending independent review; capture is not parity approval." });
    Write("artifact-manifest.json", Directory.EnumerateFiles(output, "*", SearchOption.AllDirectories).Order(StringComparer.Ordinal).Select(path => FileIdentity(path, Path.GetRelativePath(output, path))).ToArray());
    var archive = output + ".zip";
    ZipFile.CreateFromDirectory(output, archive, CompressionLevel.Optimal, includeBaseDirectory: true);
    File.WriteAllText(archive + ".sha256.txt", Hash(archive) + Environment.NewLine);
    Console.WriteLine($"Evidence: {output}\nReturn archive: {archive}\nArchive checksum: {archive}.sha256.txt");
}

private async Task<string> Run(string name, string executable, params string[] arguments)
{
    var start = DateTimeOffset.UtcNow;
    var info = new ProcessStartInfo(executable) { WorkingDirectory = capture, UseShellExecute = false, RedirectStandardOutput = true, RedirectStandardError = true };
    info.Environment["DOTNET_CLI_UI_LANGUAGE"] = "en-US";
    foreach (var argument in arguments) info.ArgumentList.Add(argument);
    using var process = new Process { StartInfo = info };
    var started = false;
    var timedOut = false;
    int? exitCode = null;
    try
    {
        started = process.Start();
        var stdout = process.StandardOutput.ReadToEndAsync();
        var stderr = process.StandardError.ReadToEndAsync();
        using var timeout = new CancellationTokenSource(TimeSpan.FromMinutes(15));
        try { await process.WaitForExitAsync(timeout.Token); }
        catch (OperationCanceledException) { timedOut = true; process.Kill(entireProcessTree: true); await process.WaitForExitAsync(); }
        var result = await stdout;
        await File.WriteAllTextAsync(Path.Combine(output, name + ".stdout.log"), result);
        await File.WriteAllTextAsync(Path.Combine(output, name + ".stderr.log"), await stderr);
        exitCode = process.ExitCode;
        if (timedOut || exitCode != 0) throw new InvalidOperationException($"{name} failed (exit {exitCode}; timeout {timedOut}). Retain the evidence archive.");
        return result;
    }
    finally { commands.Add(new { name, executable, arguments, workingDirectory = capture, started, startUtc = start, endUtc = DateTimeOffset.UtcNow, timeoutSeconds = 900, timedOut, exitCode }); }
}
private void Write(string name, object value) => File.WriteAllText(Path.Combine(output, name), JsonSerializer.Serialize(value, new JsonSerializerOptions { WriteIndented = true }));
private static string Hash(string path) { using var stream = File.OpenRead(path); return Convert.ToHexStringLower(SHA256.HashData(stream)); }
private static object FileIdentity(string path, string retainedPath) => new { path = retainedPath, bytes = new FileInfo(path).Length, sha256 = Hash(path) };
}

internal static partial class Patterns
{
    [GeneratedRegex("^[0-9a-fA-F]{40}$")]
    internal static partial Regex Commit();

    [GeneratedRegex(@"^\s*Architecture:\s*x64\s*$", RegexOptions.Multiline | RegexOptions.IgnoreCase)]
    internal static partial Regex Architecture();

    [GeneratedRegex(@"^10\.0\.\d+\s", RegexOptions.Multiline)]
    internal static partial Regex Sdk();
}
