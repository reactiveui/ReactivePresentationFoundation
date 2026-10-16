// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;

namespace RPF.Tools;

/// <summary>Builds, signs, and verifies the IDE release packages.</summary>
internal static partial class PluginRelease
{
    /// <summary>Runs an owned release command with a bounded timeout.</summary>
    /// <param name="executable">The executable value.</param>
    /// <param name="arguments">The arguments value.</param>
    /// <param name="workingDirectory">The workingDirectory value.</param>
    /// <returns>A task completing with the release result.</returns>
    private static async Task Run(string executable, IEnumerable<string> arguments, string workingDirectory)
    {
        var start = new ProcessStartInfo(executable) { WorkingDirectory = workingDirectory, UseShellExecute = false, RedirectStandardOutput = true, RedirectStandardError = true };
        foreach (var argument in arguments)
        {
            start.ArgumentList.Add(argument);
        }

        using var process = Process.Start(start) ?? throw new InvalidOperationException($"Unable to start {executable}.");
        var output = process.StandardOutput.ReadToEndAsync();
        var errors = process.StandardError.ReadToEndAsync();
        using var timeout = new CancellationTokenSource(TimeSpan.FromMinutes(CommandTimeoutMinutes));
        string standardOutput;
        string standardError;
        try
        {
            await process.WaitForExitAsync(timeout.Token);
            standardOutput = await output.WaitAsync(timeout.Token);
            standardError = await errors.WaitAsync(timeout.Token);
        }
        catch (OperationCanceledException)
        {
            if (!process.HasExited)
            {
                process.Kill(entireProcessTree: true);
            }

            throw new TimeoutException($"{executable} exceeded the release command timeout.");
        }

        var text = SafeMessage($"{standardOutput}{standardError}");
        if (process.ExitCode != 0)
        {
            throw new InvalidOperationException($"{executable} failed with exit code {process.ExitCode}. {text}");
        }

        await Console.Out.WriteAsync(text);
    }
}
