// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Diagnostics;
using BenchmarkDotNet.Attributes;

namespace RPF.Cleanup.Benchmarks;

/// <summary>Measures the actual cleanup executable against isolated Git repositories.</summary>
public class CleanupScanBenchmarks
{
    /// <summary>The fixture file contents and commit message.</summary>
    private const string Fixture = "fixture";

    /// <summary>The temporary repository root.</summary>
    private string _root = string.Empty;

    /// <summary>The cleanup executable being measured.</summary>
    private string _tool = string.Empty;

    /// <summary>Gets or sets the number of generated files in the fixture.</summary>
    [Params(128, 2048)]
    public int Files { get; set; }

    /// <summary>Creates a repository whose untracked outputs are safe to preview.</summary>
    /// <returns>The asynchronous setup task.</returns>
    [GlobalSetup]
    public async Task Setup()
    {
        _tool = Environment.GetEnvironmentVariable("RPF_CLEANUP_BENCH_DLL")
            ?? throw new InvalidOperationException("Set RPF_CLEANUP_BENCH_DLL to the cleanup build to measure.");
        _root = Path.Combine(Path.GetTempPath(), $"rpf-cleanup-benchmark-{Guid.NewGuid():N}");
        _ = Directory.CreateDirectory(_root);
        await Run("git", "init", "--quiet", _root);
        await File.WriteAllTextAsync(Path.Combine(_root, "tracked.txt"), Fixture);
        await Run("git", "-C", _root, "add", "tracked.txt");
        await Run(
            "git",
            "-C",
            _root,
            "-c",
            "user.name=RPF Benchmark",
            "-c",
            "user.email=rpf-benchmark@example.invalid",
            "-c",
            "commit.gpgsign=false",
            "commit",
            "--quiet",
            "-m",
            Fixture);
        var output = Directory.CreateDirectory(Path.Combine(_root, "bin"));
        for (var index = 0; index < Files; index++)
        {
            await File.WriteAllTextAsync(Path.Combine(output.FullName, $"output-{index:D5}.dll"), Fixture);
        }
    }

    /// <summary>Runs the real preview, including Git checks and filesystem traversal.</summary>
    /// <returns>The asynchronous preview task.</returns>
    [Benchmark]
    public Task Preview() => Run("dotnet", _tool, "--root", _root);

    /// <summary>Runs a command and requires successful completion.</summary>
    /// <param name="executable">The executable.</param>
    /// <param name="arguments">Arguments passed without shell parsing.</param>
    /// <returns>The asynchronous process task.</returns>
    private static async Task Run(string executable, params string[] arguments)
    {
        var start = new ProcessStartInfo(executable) { RedirectStandardOutput = true, RedirectStandardError = true, UseShellExecute = false };
        foreach (var argument in arguments)
        {
            start.ArgumentList.Add(argument);
        }

        using var process = Process.Start(start) ?? throw new InvalidOperationException($"Could not start {executable}.");
        var output = process.StandardOutput.ReadToEndAsync();
        var error = process.StandardError.ReadToEndAsync();
#if NET11_0_OR_GREATER
        var status = await process.WaitForExitStatusAsync();
        if (status.ExitCode != 0 || status.Signal is not null)
#else
        await process.WaitForExitAsync();
        if (process.ExitCode != 0)
#endif
        {
            throw new InvalidOperationException($"{executable} failed: {await error}");
        }

        _ = await output;
        _ = await error;
    }
}
