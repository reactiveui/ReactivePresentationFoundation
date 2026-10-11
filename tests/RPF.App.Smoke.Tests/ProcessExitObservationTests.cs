// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace RPF.App.Smoke.Tests;

/// <summary>Checks child-process outcomes used by showcase smoke tests.</summary>
public sealed class ProcessExitObservationTests
{
    /// <summary>Normal exit codes remain distinguishable on each supported test host.</summary>
    /// <param name="code">The child exit code.</param>
    /// <param name="cancellationToken">The test cancellation token.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(0)]
    [Arguments(17)]
    [Arguments(143)]
    public async Task RecognizesNormalExit(int code, CancellationToken cancellationToken)
    {
        using var process = StartShell($"exit {code}");
        await process.WaitForExitAsync(cancellationToken);
        await Assert.That(ProcessExitObservation.ExitedWithCode(process, code)).IsTrue();
        await Assert.That(ProcessExitObservation.ExitedWithCode(process, code + 1)).IsFalse();
    }

    /// <summary>A signal cannot be mistaken for the equivalent normal exit on .NET 11.</summary>
    /// <param name="cancellationToken">The test cancellation token.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task SignalDoesNotMatchNormalExit(CancellationToken cancellationToken)
    {
        if (OperatingSystem.IsWindows())
        {
            Skip.Test("POSIX signals require a Unix host.");
            return;
        }

        using var process = StartShell("kill -TERM $$");
        await process.WaitForExitAsync(cancellationToken);
        const int SignalExitCode = 143;
#if NET11_0_OR_GREATER
        await Assert.That(ProcessExitObservation.ExitedWithCode(process, SignalExitCode)).IsFalse();
#else
        await Assert.That(ProcessExitObservation.ExitedWithCode(process, SignalExitCode)).IsTrue();
#endif
    }

    /// <summary>Starts a shell with one exit expression.</summary>
    /// <param name="command">The shell command.</param>
    /// <returns>The running process.</returns>
    private static Process StartShell(string command)
    {
        var start = new ProcessStartInfo(OperatingSystem.IsWindows() ? "cmd.exe" : "/bin/sh");
        start.ArgumentList.Add(OperatingSystem.IsWindows() ? "/c" : "-c");
        start.ArgumentList.Add(command);
        return Process.Start(start) ?? throw new InvalidOperationException("Could not start the exit-status probe.");
    }
}
