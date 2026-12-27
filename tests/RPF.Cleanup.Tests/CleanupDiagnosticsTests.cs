// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Diagnostics;
using System.Reflection;
using System.Runtime.CompilerServices;

namespace RPF.Cleanup.Tests;

/// <summary>Checks cleanup diagnostics against an isolated repository.</summary>
public sealed class CleanupDiagnosticsTests
{
    /// <summary>The .NET host command.</summary>
    private const string Dotnet = "dotnet";

    /// <summary>The cleanup root option.</summary>
    private const string RootOption = "--root";

    /// <summary>The cleanup apply option.</summary>
    private const string ApplyOption = "--apply";

    /// <summary>The Git quiet option.</summary>
    private const string QuietOption = "--quiet";

    /// <summary>The tracked fixture content.</summary>
    private const string TrackedText = "tracked";

    /// <summary>The cleanup source file.</summary>
    private const string ToolSource = "CleanUp.cs";

    /// <summary>The tracked fixture filename.</summary>
    private const string TrackedFile = "tracked.txt";

    /// <summary>The generated fixture filename.</summary>
    private const string GeneratedFile = "generated.dll";

    /// <summary>The maximum time allowed for a fixture process.</summary>
    private const int ProcessTimeoutMinutes = 2;

    /// <summary>The cleanup executable selected or built by the test runner.</summary>
    private static readonly Lazy<Task<string>> Tool = new(static () => BuildTool(false));

    /// <summary>Builds the same cleaner with a test resolver for isolated signal tests.</summary>
    private static readonly Lazy<Task<string>> SignalTool = new(static () => BuildTool(true));

    /// <summary>Preview reports candidates without claiming deletion; apply reports actual deletion.</summary>
    /// <returns>The asynchronous test task.</returns>
    [Test]
    public async Task PreviewAndApplyDescribeTheirActions()
    {
        var root = Directory.CreateTempSubdirectory("rpf-cleanup-diagnostics-");
        try
        {
            var tool = await Tool.Value;
            await RequireSuccess("git", "init", QuietOption, root.FullName);
            var tracked = Path.Combine(root.FullName, TrackedFile);
            await File.WriteAllTextAsync(tracked, TrackedText);
            var output = Directory.CreateDirectory(Path.Combine(root.FullName, "bin"));
            var trackedOutput = Path.Combine(output.FullName, "tracked.dll");
            await File.WriteAllTextAsync(trackedOutput, "tracked output");
            await RequireSuccess("git", "-C", root.FullName, "add", "-f", TrackedFile, "bin/tracked.dll");
            await CommitFixture(root.FullName);
            await RequireSuccess("git", "-C", root.FullName, "rm", "--cached", "--quiet", "bin/tracked.dll");
            var stagedOutput = Path.Combine(output.FullName, "staged.dll");
            await File.WriteAllTextAsync(stagedOutput, "staged output");
            await RequireSuccess("git", "-C", root.FullName, "add", "-f", "bin/staged.dll");
            var candidate = Path.Combine(output.FullName, GeneratedFile);
            await File.WriteAllTextAsync(candidate, "abc");

            var preview = await Run(Dotnet, tool, RootOption, root.FullName);
            await Assert.That(preview.ExitCode).IsEqualTo(0);
            await Assert.That(preview.Output).Contains("Scanning repository");
            await Assert.That(preview.Output).Contains("Scan complete; checking 1 candidates.");
            await Assert.That(preview.Output).Contains("Dry-run: 1 files, 3 bytes");
            await Assert.That(preview.Output).Contains("No files were removed");
            await Assert.That(preview.Output).DoesNotContain("Unremoved files:");
            await Assert.That(preview.Output).Contains("Protected tracked candidates: 2");
            await Assert.That(File.Exists(candidate)).IsTrue();
            await Assert.That(File.Exists(tracked)).IsTrue();
            await Assert.That(File.Exists(trackedOutput)).IsTrue();
            await Assert.That(File.Exists(stagedOutput)).IsTrue();

            var apply = await Run(Dotnet, tool, RootOption, root.FullName, ApplyOption);
            await Assert.That(apply.ExitCode).IsEqualTo(0);
            await Assert.That(apply.Output).Contains("Scan complete; checking 1 candidates.");
            await Assert.That(apply.Output).Contains("Deleted 1 files, 3 bytes");
            await Assert.That(apply.Output).Contains("Unremoved files: 0");
            await Assert.That(File.Exists(candidate)).IsFalse();
            await Assert.That(File.Exists(tracked)).IsTrue();
            await Assert.That(File.Exists(trackedOutput)).IsTrue();
            await Assert.That(File.Exists(stagedOutput)).IsTrue();
        }
        finally
        {
            foreach (var file in root.EnumerateFiles("*", SearchOption.AllDirectories))
            {
                file.Attributes &= ~FileAttributes.ReadOnly;
            }

            root.Delete(recursive: true);
        }
    }

    /// <summary>Cleanup ignores a Git executable placed in the repository and PATH.</summary>
    /// <returns>The asynchronous test task.</returns>
    [Test]
    public async Task CleanupIgnoresPathAndRepositoryGit()
    {
        if (!OperatingSystem.IsLinux())
        {
            Skip.Test("The shell shim requires Linux.");
            return;
        }

        var root = Directory.CreateTempSubdirectory("rpf-cleanup-signal-");
        try
        {
            var tool = await Tool.Value;
            await RequireSuccess("git", "init", QuietOption, root.FullName);
            await File.WriteAllTextAsync(Path.Combine(root.FullName, TrackedFile), TrackedText);
            await RequireSuccess("git", "-C", root.FullName, "add", TrackedFile);
            await CommitFixture(root.FullName);
            var git = Path.Combine(root.FullName, "git");
            await File.WriteAllTextAsync(git, "#!/bin/sh\ntouch \"$0-ran\"\nexit 99\n");
            File.SetUnixFileMode(git, UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.UserExecute);
            var output = Directory.CreateDirectory(Path.Combine(root.FullName, "bin"));
            var candidate = Path.Combine(output.FullName, GeneratedFile);
            await File.WriteAllTextAsync(candidate, "abc");
            var searchPath = string.Concat(root.FullName, Path.PathSeparator, Environment.GetEnvironmentVariable("PATH"));

            var result = await RunWithPath(searchPath, null, Dotnet, tool, RootOption, root.FullName, ApplyOption);
            await Assert.That(result.ExitCode).IsEqualTo(0);
            await Assert.That(result.Output).Contains("Deleted 1 files, 3 bytes");
            await Assert.That(File.Exists(candidate)).IsFalse();
            await Assert.That(File.Exists($"{git}-ran")).IsFalse();
        }
        finally
        {
            root.Delete(recursive: true);
        }
    }

    /// <summary>A Git process terminated by a signal stops cleanup before deleting outputs.</summary>
    /// <returns>The asynchronous test task.</returns>
    [Test]
    public async Task SignalledGitStopsCleanup()
    {
        if (!OperatingSystem.IsLinux())
        {
            Skip.Test("Signal termination requires Linux.");
            return;
        }

        var root = Directory.CreateTempSubdirectory("rpf-cleanup-signal-");
        try
        {
            var tool = await SignalTool.Value;
            var git = Path.Combine(root.FullName, "git");
            await File.WriteAllTextAsync(git, "#!/bin/sh\nkill -TERM $$\n");
            File.SetUnixFileMode(git, UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.UserExecute);
            var output = Directory.CreateDirectory(Path.Combine(root.FullName, "bin"));
            var candidate = Path.Combine(output.FullName, GeneratedFile);
            await File.WriteAllTextAsync(candidate, "abc");
            var searchPath = string.Concat(root.FullName, Path.PathSeparator, Environment.GetEnvironmentVariable("PATH"));

            var result = await RunWithPath(searchPath, null, Dotnet, tool, RootOption, root.FullName, ApplyOption);
            await Assert.That(result.ExitCode).IsNotEqualTo(0);
            await Assert.That(result.Error).Contains("Git failed");
#if NET11_0_OR_GREATER
            await Assert.That(result.Error).Contains("SIGTERM");
#endif
            await Assert.That(result.Output).Contains("Scanning repository");
            await Assert.That(result.Output).DoesNotContain("Deleted ");
            await Assert.That(File.Exists(candidate)).IsTrue();
        }
        finally
        {
            root.Delete(recursive: true);
        }
    }

    /// <summary>A failed protected-file refresh prevents all deletions.</summary>
    /// <returns>The asynchronous test task.</returns>
    [Test]
    public async Task SignalledGitDuringApplyStopsBeforeDeletion()
    {
        if (!OperatingSystem.IsLinux())
        {
            Skip.Test("Signal termination requires Linux.");
            return;
        }

        var root = Directory.CreateTempSubdirectory("rpf-cleanup-refresh-signal-");
        try
        {
            var tool = await SignalTool.Value;
            await RequireSuccess("git", "init", QuietOption, root.FullName);
            await File.WriteAllTextAsync(Path.Combine(root.FullName, TrackedFile), TrackedText);
            await RequireSuccess("git", "-C", root.FullName, "add", TrackedFile);
            await CommitFixture(root.FullName);
            var output = Directory.CreateDirectory(Path.Combine(root.FullName, "bin"));
            var candidate = Path.Combine(output.FullName, GeneratedFile);
            await File.WriteAllTextAsync(candidate, "abc");
            var shim = Directory.CreateDirectory(Path.Combine(root.FullName, "shim"));
            var git = Path.Combine(shim.FullName, "git");
            await File.WriteAllTextAsync(
                git,
                "#!/bin/sh\nn=0\n[ ! -f \"$0.count\" ] || read -r n < \"$0.count\"\n" +
                "n=$((n+1))\nprintf '%s' \"$n\" > \"$0.count\"\n[ \"$n\" -ne 5 ] || kill -TERM $$\n" +
                "exec \"$RPF_CLEANUP_TEST_REAL_GIT\" \"$@\"\n");
            File.SetUnixFileMode(git, UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.UserExecute);
            var searchPath = string.Concat(shim.FullName, Path.PathSeparator, Environment.GetEnvironmentVariable("PATH"));

            var result = await RunWithPath(searchPath, FindGit(), Dotnet, tool, RootOption, root.FullName, ApplyOption);
            await Assert.That(result.ExitCode).IsNotEqualTo(0);
            await Assert.That(result.Error).Contains("Git failed");
#if NET11_0_OR_GREATER
            await Assert.That(result.Error).Contains("SIGTERM");
#endif
            await Assert.That(result.Output).DoesNotContain("Deleted ");
            await Assert.That(await File.ReadAllTextAsync($"{git}.count")).IsEqualTo("5");
            await Assert.That(File.Exists(candidate)).IsTrue();
        }
        finally
        {
            root.Delete(recursive: true);
        }
    }

    /// <summary>Finds the real Git executable before installing a test shim.</summary>
    /// <returns>The executable path.</returns>
    private static string FindGit()
    {
        var paths = (Environment.GetEnvironmentVariable("PATH") ?? string.Empty).Split(Path.PathSeparator);
        foreach (var path in paths)
        {
            var candidate = Path.Combine(path, "git");
            if (File.Exists(candidate))
            {
                return candidate;
            }
        }

        throw new FileNotFoundException("Git was not found on PATH.");
    }

    /// <summary>Commits the protected fixture paths with an isolated identity.</summary>
    /// <param name="root">The fixture repository.</param>
    /// <returns>The asynchronous task.</returns>
    private static Task CommitFixture(string root) => RequireSuccess(
        "git",
        "-C",
        root,
        "-c",
        "user.name=RPF Test",
        "-c",
        "user.email=rpf-test@example.invalid",
        "-c",
        "commit.gpgsign=false",
        "commit",
        QuietOption,
        "-m",
        "fixture");

    /// <summary>Finds or builds the cleaner from the current checkout.</summary>
    /// <param name="signalFixture">Whether to compile with a disposable Git shim.</param>
    /// <returns>The executable path.</returns>
    private static async Task<string> BuildTool(bool signalFixture)
    {
        var configured = Environment.GetEnvironmentVariable("RPF_CLEANUP_TEST_DLL");
        if (!signalFixture && !string.IsNullOrEmpty(configured))
        {
            return configured;
        }

        var directory = new DirectoryInfo(Path.GetDirectoryName(SourceFile())!);
        while (directory is not null && !File.Exists(Path.Combine(directory.FullName, "tools", ToolSource)))
        {
            directory = directory.Parent;
        }

        if (directory is null)
        {
            throw new DirectoryNotFoundException("Could not find tools/CleanUp.cs from the test source directory.");
        }

        var output = Directory.CreateTempSubdirectory("rpf-cleanup-test-tool-");
        var source = Path.Combine(directory.FullName, "tools", ToolSource);
        if (signalFixture)
        {
            var fixture = output.CreateSubdirectory("fixture");
            File.Copy(source, Path.Combine(fixture.FullName, ToolSource));
            source = Path.Combine(fixture.FullName, ToolSource);
            await File.WriteAllTextAsync(Path.Combine(fixture.FullName, "CleanUp.Git.cs"), """
                namespace RPF.Tools;
                internal static partial class CleanUp
                {
                    private static string GitExecutable() => "git";
                }
                """);
        }

#if NET11_0_OR_GREATER
        const string framework = "-p:TargetFramework=net11.0";
#else
        const string framework = "-p:TargetFramework=net10.0";
#endif
        await RequireSuccess(
            Dotnet,
            "build",
            source,
            "-c",
            "Release",
            framework,
            "-p:MinVerSkip=true",
            "-p:UseSharedCompilation=false",
            "--artifacts-path",
            output.FullName,
            "-o",
            output.FullName,
            "--nologo");
        return Path.Combine(output.FullName, "CleanUp.dll");
    }

    /// <summary>Gets the test source path captured by the compiler.</summary>
    /// <param name="path">The compiler-supplied source path.</param>
    /// <returns>The source path.</returns>
    private static string SourceFile([CallerFilePath] string path = "") => path;

    /// <summary>Runs a command that must succeed while creating the fixture.</summary>
    /// <param name="executable">The executable.</param>
    /// <param name="arguments">The argument list.</param>
    /// <returns>The asynchronous task.</returns>
    private static async Task RequireSuccess(string executable, params string[] arguments)
    {
        var result = await Run(executable, arguments);
        if (result.ExitCode != 0)
        {
            throw new InvalidOperationException($"{executable} failed: {result.Output} {result.Error}");
        }
    }

    /// <summary>Captures a command's output and exit code.</summary>
    /// <param name="executable">The executable.</param>
    /// <param name="arguments">The argument list.</param>
    /// <returns>The exit code and captured streams.</returns>
    private static Task<(int ExitCode, string Output, string Error)> Run(string executable, params string[] arguments)
        => RunWithPath(null, null, executable, arguments);

    /// <summary>Captures a command with an optional executable search path.</summary>
    /// <param name="searchPath">The path override, or null to inherit it.</param>
    /// <param name="realGit">The real Git path for a test shim, or null.</param>
    /// <param name="executable">The executable.</param>
    /// <param name="arguments">The argument list.</param>
    /// <returns>The exit code and captured streams.</returns>
    private static async Task<(int ExitCode, string Output, string Error)> RunWithPath(string? searchPath, string? realGit, string executable, params string[] arguments)
    {
        var start = new ProcessStartInfo(executable) { RedirectStandardOutput = true, RedirectStandardError = true, UseShellExecute = false };
        if (searchPath is not null)
        {
            start.Environment["PATH"] = searchPath;
        }

        if (realGit is not null)
        {
            start.Environment["RPF_CLEANUP_TEST_REAL_GIT"] = realGit;
        }

        foreach (var argument in arguments)
        {
            start.ArgumentList.Add(argument);
        }

        using var process = Process.Start(start) ?? throw new InvalidOperationException($"Could not start {executable}.");
        using var timeout = new CancellationTokenSource(TimeSpan.FromMinutes(ProcessTimeoutMinutes));
        var output = process.StandardOutput.ReadToEndAsync();
        var error = process.StandardError.ReadToEndAsync();
        try
        {
#if NET11_0_OR_GREATER
            var status = await process.WaitForExitStatusAsync(timeout.Token);
            var exitCode = status.ExitCode;
#else
            await process.WaitForExitAsync(timeout.Token);
            var exitCode = process.ExitCode;
#endif
            return (exitCode, await output, await error);
        }
        catch (OperationCanceledException)
        {
            if (!process.HasExited)
            {
                process.Kill(entireProcessTree: true);
            }

            throw;
        }
    }
}
