// Copyright (c) 2026 Chris Pulman and contributors. Licensed under MIT; see LICENSE.
using System.Diagnostics;
using System.IO.Compression;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Text.Json;

if (!OperatingSystem.IsWindows() || RuntimeInformation.OSArchitecture != Architecture.X64 || RuntimeInformation.ProcessArchitecture != Architecture.X64)
{
    Console.Error.WriteLine("HOLD: use native Windows x64 and the genuine x64 .NET 10 SDK/runtimes. No Windows evidence was collected.");
    return 2;
}
if (args.Length is not (2 or 4) || args[0] != "--expected-commit" || args[1].Length != 40 || !args[1].All(Uri.IsHexDigit) || (args.Length == 4 && args[2] != "--output"))
    throw new ArgumentException("Usage: --expected-commit FULL_40_HEX_SHA [--output NEW_ABSOLUTE_DIRECTORY]");
var project = FindParent(AppContext.BaseDirectory, path => File.Exists(Path.Combine(path, "PixelFormatWindowsCapture.csproj")));
var root = FindParent(project, path => Directory.Exists(Path.Combine(path, ".git")) || File.Exists(Path.Combine(path, ".git")));
var output = Path.GetFullPath(args.Length == 4 ? args[3] : Path.Combine(Path.GetTempPath(), $"RPF-PixelFormat-WindowsCapture-{DateTime.UtcNow:yyyyMMddTHHmmssZ}-{Guid.NewGuid():N}"));
if (Directory.Exists(output) || File.Exists(output) || File.Exists(output + ".zip") || File.Exists(output + ".zip.sha256.txt")) throw new IOException("Use a fresh output path and archive name.");
if (output.StartsWith(root.TrimEnd(Path.DirectorySeparatorChar) + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase)) throw new IOException("Evidence must be outside the checkout.");
Directory.CreateDirectory(output);
return await new Session(project, root, output, args[1]).Execute();

static string FindParent(string start, Func<string, bool> predicate)
{
    for (var directory = new DirectoryInfo(start); directory != null; directory = directory.Parent)
        if (predicate(directory.FullName)) return directory.FullName;
    throw new DirectoryNotFoundException("Run the checked-in validation/PixelFormatWindowsCaptureV2320 project from its Git checkout.");
}

internal sealed class Session(string project, string root, string output, string expectedCommit)
{
    private readonly List<object> commands = [];
    private string sourceProjectScope => Path.GetRelativePath(root, project).Replace('\\', '/');
    private readonly string[] sourceGateCommandNames = ["git-expected-ancestor", "git-project-diff", "git-project-status"];
    private string? head;
    private string? failure;
    internal async Task<int> Execute()
    {
        try
        {
            head = (await Run("git-head", "git", "-C", root, "rev-parse", "HEAD")).Trim();
            Write("checkout.json", new { commit = head, expectedCommit, checkout = root, project, sourceProjectScope, sourceGateCommandNames, commandRecords = "commands.json", utc = DateTimeOffset.UtcNow, os = RuntimeInformation.OSDescription, architecture = RuntimeInformation.ProcessArchitecture.ToString(), environmentVersion = Environment.Version.ToString() });
            await Run("git-expected-ancestor", "git", "-C", root, "merge-base", "--is-ancestor", expectedCommit, "HEAD");
            await Run("git-project-diff", "git", "-C", root, "--literal-pathspecs", "diff", "--no-ext-diff", "--no-textconv", "--exit-code", expectedCommit, "HEAD", "--", sourceProjectScope);
            if (!string.IsNullOrWhiteSpace(await Run("git-project-status", "git", "-C", root, "--literal-pathspecs", "status", "--porcelain=v1", "--untracked-files=all", "--", sourceProjectScope))) throw new InvalidDataException("The capture project must have no tracked or untracked changes. Unrelated checkout changes are permitted.");
            await Run("dotnet-info", "dotnet", "--info");
            await Run("dotnet-sdks", "dotnet", "--list-sdks");
            var runtimes = await Run("dotnet-runtimes", "dotnet", "--list-runtimes");
            foreach (var framework in new[] { "Microsoft.NETCore.App", "Microsoft.WindowsDesktop.App" })
                if (!runtimes.Split('\n').Any(line => line.TrimEnd('\r').StartsWith(framework + " 10.0.13 [", StringComparison.Ordinal)))
                    throw new InvalidDataException("Missing exact x64 " + framework + " 10.0.13; install the genuine Microsoft runtime manually, then retry. No installation attempted.");
            if (Environment.Version != new Version(10, 0, 13)) throw new InvalidDataException("Runner must execute under core runtime 10.0.13.");
            RetainSource();
            var oracleProject = Path.Combine(project, "Oracle", "Oracle.csproj");
            await Run("build", "dotnet", "build", oracleProject, "-c", "Release", "--no-incremental", "-warnaserror", $"-bl:{Path.Combine(output, "build.binlog")}");
            var binary = Path.Combine(project, "Oracle", "bin", "Release", "net10.0-windows", "Oracle.dll");
            VerifyRuntimeConfiguration(Path.ChangeExtension(binary, ".runtimeconfig.json"));
            await Run("capture", "dotnet", binary, Path.Combine(output, "native"));
            using var receiptDocument = JsonDocument.Parse(File.ReadAllText(Path.Combine(output, "native", "receipt.json")));
            var receipt = receiptDocument.RootElement;
            if (receipt.GetProperty("status").GetString() != "CAPTURED_REVIEW_REQUIRED" || receipt.GetProperty("unexpectedProductDependency").GetBoolean() ||
                receipt.GetProperty("environmentVersion").GetString() != "10.0.13" || receipt.GetProperty("processArchitecture").GetString() != "X64") throw new InvalidDataException("Native receipt guard failed.");
        }
        catch (Exception error) { failure = error.ToString(); Console.Error.WriteLine("HOLD: " + error.Message); }
        finally
        {
            Write("commands.json", commands);
            Write("local-receipt.json", new { status = failure == null ? "CAPTURED_REVIEW_REQUIRED" : "HOLD", diagnostic = failure, commit = head, expectedCommit, sourceProjectScope, sourceGateCommandNames, commandRecords = "commands.json", utc = DateTimeOffset.UtcNow, evidence = output, acceptance = "Observations only; independent provenance/behavior review remains required. No parity decision." });
            Write("artifact-manifest.json", Directory.EnumerateFiles(output, "*", SearchOption.AllDirectories).Order(StringComparer.Ordinal).Select(path => FileIdentity(path, Path.GetRelativePath(output, path).Replace('\\', '/'))).ToArray());
            var archive = output + ".zip";
            ZipFile.CreateFromDirectory(output, archive, CompressionLevel.Optimal, includeBaseDirectory: true);
            File.WriteAllText(archive + ".sha256.txt", Hash(archive) + Environment.NewLine);
            Console.WriteLine($"Evidence: {output}\nReturn archive: {archive}\nArchive checksum: {archive}.sha256.txt");
        }
        return failure == null ? 0 : 2;
    }
    private void RetainSource()
    {
        var sourceNames = new[] { "PixelFormatWindowsCapture.csproj", "Program.cs", "Directory.Build.props", "Directory.Build.targets", "global.json", "README.md", "LICENSE", "EVIDENCE-SEARCH.txt", "SOURCE-SHA256.txt", "Oracle/Oracle.csproj", "Oracle/Program.cs" };
        var destination = Path.Combine(output, "build-inputs");
        foreach (var name in sourceNames)
        {
            var target = Path.Combine(destination, name);
            Directory.CreateDirectory(Path.GetDirectoryName(target)!);
            File.Copy(Path.Combine(project, name), target);
        }
        Write("build-input-identities.json", sourceNames.Select(name => FileIdentity(Path.Combine(project, name), name)).ToArray());
        var runner = typeof(Session).Assembly.Location;
        foreach (var path in new[] { runner, Path.ChangeExtension(runner, ".pdb"), Path.ChangeExtension(runner, ".runtimeconfig.json"), Path.ChangeExtension(runner, ".deps.json") }) File.Copy(path, Path.Combine(destination, Path.GetFileName(path)));
    }
    private void VerifyRuntimeConfiguration(string path)
    {
        File.Copy(path, Path.Combine(output, "oracle-runtimeconfig.json"));
        using var config = JsonDocument.Parse(File.ReadAllText(path));
        var options = config.RootElement.GetProperty("runtimeOptions");
        if (options.GetProperty("rollForward").GetString() != "Disable") throw new InvalidDataException("Oracle roll-forward must be disabled; config is never rewritten by this runner.");
        var frameworks = options.GetProperty("frameworks").EnumerateArray().ToArray();
        if (frameworks.Length != 2 || !frameworks.Select(f => f.GetProperty("name").GetString()).Order(StringComparer.Ordinal).SequenceEqual(new[] { "Microsoft.NETCore.App", "Microsoft.WindowsDesktop.App" }) ||
            frameworks.Any(f => f.GetProperty("version").GetString() != "10.0.13")) throw new InvalidDataException("Both oracle frameworks must be exactly 10.0.13.");
    }
    private async Task<string> Run(string name, string executable, params string[] arguments)
    {
        var start = DateTimeOffset.UtcNow;
        var info = new ProcessStartInfo(executable) { WorkingDirectory = project, UseShellExecute = false, RedirectStandardOutput = true, RedirectStandardError = true };
        info.Environment["DOTNET_CLI_UI_LANGUAGE"] = "en-US";
        foreach (var argument in arguments) info.ArgumentList.Add(argument);
        using var process = new Process { StartInfo = info };
        bool started = false, timedOut = false;
        int? exitCode = null;
        try
        {
            started = process.Start();
            var stdout = process.StandardOutput.ReadToEndAsync();
            var stderr = process.StandardError.ReadToEndAsync();
            using var timeout = new CancellationTokenSource(TimeSpan.FromMinutes(15));
            try { await process.WaitForExitAsync(timeout.Token); }
            catch (OperationCanceledException) { timedOut = true; process.Kill(entireProcessTree: true); await process.WaitForExitAsync(); }
            var text = await stdout;
            await File.WriteAllTextAsync(Path.Combine(output, name + ".stdout.log"), text);
            await File.WriteAllTextAsync(Path.Combine(output, name + ".stderr.log"), await stderr);
            exitCode = process.ExitCode;
            if (timedOut || exitCode != 0) throw new InvalidOperationException($"{name} failed (exit {exitCode}; timeout {timedOut}); retain the archive.");
            return text;
        }
        finally { commands.Add(new { name, executable, arguments, workingDirectory = project, started, startUtc = start, endUtc = DateTimeOffset.UtcNow, timeoutSeconds = 900, timedOut, exitCode }); }
    }
    private void Write(string name, object value) => File.WriteAllText(Path.Combine(output, name), JsonSerializer.Serialize(value, new JsonSerializerOptions { WriteIndented = true }));
    private static string Hash(string path) { using var stream = File.OpenRead(path); return Convert.ToHexStringLower(SHA256.HashData(stream)); }
    private static object FileIdentity(string path, string retainedPath) => new { path = retainedPath, bytes = new FileInfo(path).Length, sha256 = Hash(path) };
}
