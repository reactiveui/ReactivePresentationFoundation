// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Diagnostics;

namespace RPF.Sdk.Tests;

/// <summary>Checks platform target selection through the real SDK evaluator.</summary>
public sealed class PlatformTargetFrameworkTests
{
    /// <summary>The deadline for one SDK evaluation.</summary>
    private const int EvaluationTimeoutSeconds = 60;

    /// <summary>Explicit opt-out excludes Apple targets while the default retains them on supported hosts.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task AppleTargetsRequireAnExplicitOptOut()
    {
        var root = FindRepositoryRoot();
        var normal = await EvaluateTargets(root, false);
        var excluded = await EvaluateTargets(root, true);
        await Assert.That(normal.Contains("net10.0", StringComparer.Ordinal)).IsTrue();
        await Assert.That(normal.Contains("net11.0", StringComparer.Ordinal)).IsTrue();
        await Assert.That(excluded.Contains("net10.0", StringComparer.Ordinal)).IsTrue();
        await Assert.That(excluded.Contains("net11.0", StringComparer.Ordinal)).IsTrue();
        var supportsApple = OperatingSystem.IsWindows() || OperatingSystem.IsMacOS();
        await Assert.That(normal.Contains("net10.0-macos", StringComparer.Ordinal)).IsEqualTo(supportsApple);
        await Assert.That(normal.Contains("net11.0-macos", StringComparer.Ordinal)).IsEqualTo(supportsApple);
        await Assert.That(excluded.Contains("net10.0-macos", StringComparer.Ordinal)).IsFalse();
        await Assert.That(excluded.Contains("net11.0-macos", StringComparer.Ordinal)).IsFalse();
    }

    /// <summary>Evaluates the actual platform project without restoring or building it.</summary>
    /// <param name="root">The repository root.</param>
    /// <param name="excludeApple">Whether to set the explicit opt-out.</param>
    /// <returns>The evaluated framework names.</returns>
    private static async Task<string[]> EvaluateTargets(string root, bool excludeApple)
    {
        var start = new ProcessStartInfo(Environment.GetEnvironmentVariable("DOTNET_HOST_PATH") ?? "dotnet")
        {
            WorkingDirectory = root,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            UseShellExecute = false,
        };
        start.ArgumentList.Add("msbuild");
        start.ArgumentList.Add("src/RPF.Platform/RPF.Platform.csproj");
        start.ArgumentList.Add("-nologo");
        start.ArgumentList.Add("-getProperty:TargetFrameworks");
        _ = start.Environment.Remove("RPFWithoutAppleTargets");
        if (excludeApple)
        {
            start.Environment["RPFWithoutAppleTargets"] = "true";
        }

        using var process = Process.Start(start) ?? throw new InvalidOperationException("Could not start the SDK evaluator.");
        var output = process.StandardOutput.ReadToEndAsync();
        var error = process.StandardError.ReadToEndAsync();
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(EvaluationTimeoutSeconds));
        int exitCode;
        try
        {
#if NET11_0_OR_GREATER
            var status = await process.WaitForExitStatusAsync(timeout.Token);
            await Assert.That(status.Signal).IsNull();
            await Assert.That(status.Canceled).IsFalse();
            exitCode = status.ExitCode;
#else
            await process.WaitForExitAsync(timeout.Token);
            exitCode = process.ExitCode;
#endif
        }
        catch (OperationCanceledException)
        {
            process.Kill(entireProcessTree: true);
            throw;
        }

        var text = await output;
        var diagnostic = await error;
        await Assert.That(exitCode).IsEqualTo(0).Because(diagnostic);
        return text.Trim().Split(';', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
    }

    /// <summary>Finds the repository from an explicit test root or the test output directory.</summary>
    /// <returns>The repository root.</returns>
    private static string FindRepositoryRoot()
    {
        var directory = new DirectoryInfo(Environment.GetEnvironmentVariable("RPF_TEST_REPOSITORY_ROOT") ?? AppContext.BaseDirectory);
        while (directory is not null && !File.Exists(Path.Combine(directory.FullName, "RPF.slnx")))
        {
            directory = directory.Parent;
        }

        return directory?.FullName ?? throw new DirectoryNotFoundException("RPF.slnx was not found.");
    }
}
