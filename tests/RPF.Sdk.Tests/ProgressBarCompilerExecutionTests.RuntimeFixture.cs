// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Sdk.Tests;

/// <summary>Owns the generated progress fixture processes until their mapped assemblies are released.</summary>
public sealed partial class ProgressBarCompilerExecutionTests
{
    /// <summary>Runs the owned child with bounded execution and observes its output before cleanup.</summary>
    /// <param name="process">The configured child process.</param>
    /// <param name="expectation">The assertion context.</param>
    /// <returns>The actual child exit code.</returns>
    private static async Task<int> RunFixtureProcessAsync(Process process, string expectation)
    {
        _ = process.Start();
        var output = process.StandardOutput.ReadToEndAsync();
        var error = process.StandardError.ReadToEndAsync();
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(CompilerTimeoutSeconds));
        var timedOut = false;
        int exitCode;
        try
        {
            exitCode = await WaitForFixtureExitAsync(process, timeout.Token);
        }
        catch (OperationCanceledException)
        {
            timedOut = true;
            if (!process.HasExited)
            {
                process.Kill(entireProcessTree: true);
            }

            exitCode = await WaitForFixtureExitAsync(process, CancellationToken.None);
        }

        var diagnostics = await output + await error;
        await Assert.That(timedOut).IsFalse().Because($"{expectation} within {CompilerTimeoutSeconds} seconds:{Environment.NewLine}{diagnostics}");
        await Assert.That(exitCode).IsEqualTo(0).Because($"{expectation}:{Environment.NewLine}{diagnostics}");
        return exitCode;
    }

    /// <summary>Observes normal exit using the target framework's supported process API.</summary>
    /// <param name="process">The fixture child process.</param>
    /// <param name="cancellationToken">The execution timeout.</param>
    /// <returns>The observed exit code, or a failure code for termination by signal.</returns>
    private static async Task<int> WaitForFixtureExitAsync(Process process, CancellationToken cancellationToken)
    {
#if NET11_0_OR_GREATER
        var status = await process.WaitForExitStatusAsync(cancellationToken);
        if (status.Canceled)
        {
            throw new OperationCanceledException(cancellationToken);
        }

        return status.Signal is null ? status.ExitCode : -1;
#else
        await process.WaitForExitAsync(cancellationToken);
        return process.ExitCode;
#endif
    }
}
