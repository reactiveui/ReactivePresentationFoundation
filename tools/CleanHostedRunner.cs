// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Diagnostics;

namespace RPF.Tools;

/// <summary>Reclaims unused SDK storage on a GitHub-hosted Linux desktop build runner.</summary>
internal static class CleanHostedRunner
{
    /// <summary>Removes only the predefined SDK trees unused by desktop RPF verification.</summary>
    /// <returns>A task that completes after cleanup and disk reporting.</returns>
    private static async Task Main()
    {
        if (!OperatingSystem.IsLinux()
            || Environment.GetEnvironmentVariable("GITHUB_ACTIONS") != "true"
            || Environment.GetEnvironmentVariable("RUNNER_ENVIRONMENT") != "github-hosted")
        {
            throw new InvalidOperationException("SDK cleanup requires a GitHub-hosted Linux runner.");
        }

        await ReportFreeSpace().ConfigureAwait(false);
        var start = new ProcessStartInfo("sudo") { UseShellExecute = false };
        start.ArgumentList.Add("rm");
        start.ArgumentList.Add("-rf");
        start.ArgumentList.Add("--");
        foreach (var path in new[] { "/usr/local/lib/android", "/opt/ghc", "/usr/share/swift" })
        {
            if (Directory.Exists(path))
            {
                await Console.Out.WriteLineAsync($"Reclaiming unused hosted SDK: {path}").ConfigureAwait(false);
                start.ArgumentList.Add(path);
            }
        }

        const int CommandArgumentCount = 3;
        if (start.ArgumentList.Count > CommandArgumentCount)
        {
            await RemoveSdkTrees(start).ConfigureAwait(false);
        }

        await ReportFreeSpace().ConfigureAwait(false);
    }

    /// <summary>Runs the fixed cleanup command with a bounded deadline.</summary>
    /// <param name="start">The validated command and explicit SDK paths.</param>
    /// <returns>The asynchronous cleanup result.</returns>
    private static async Task RemoveSdkTrees(ProcessStartInfo start)
    {
        const int TimeoutMinutes = 2;
        using var timeout = new CancellationTokenSource(TimeSpan.FromMinutes(TimeoutMinutes));
        using var process = Process.Start(start) ?? throw new InvalidOperationException("Could not start hosted SDK cleanup.");
        try
        {
            await process.WaitForExitAsync(timeout.Token).ConfigureAwait(false);
        }
        finally
        {
            if (!process.HasExited)
            {
                process.Kill(entireProcessTree: true);
                await process.WaitForExitAsync(CancellationToken.None).ConfigureAwait(false);
            }
        }

        if (process.ExitCode == 0)
        {
            return;
        }

        throw new IOException($"Hosted SDK cleanup failed with exit code {process.ExitCode}.");
    }

    /// <summary>Reports the disk space available to builds.</summary>
    /// <returns>The asynchronous console write.</returns>
    private static Task ReportFreeSpace() => Console.Out.WriteLineAsync($"Available disk bytes: {new DriveInfo("/").AvailableFreeSpace}");
}
