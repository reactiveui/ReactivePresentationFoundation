// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace RPF.App.Smoke.Tests;

/// <summary>Checks the outcome of an already completed child process.</summary>
internal static class ProcessExitObservation
{
    /// <summary>Distinguishes normal exit from signal termination where the runtime exposes it.</summary>
    /// <param name="process">The completed child process.</param>
    /// <param name="expected">The expected normal exit code.</param>
    /// <returns>Whether the process exited normally with the expected code.</returns>
    internal static bool ExitedWithCode(Process process, int expected)
    {
#if NET11_0_OR_GREATER
        var status = process.WaitForExitStatus();
        return !status.Canceled && status.Signal is null && status.ExitCode == expected;
#else
        return process.ExitCode == expected;
#endif
    }
}
