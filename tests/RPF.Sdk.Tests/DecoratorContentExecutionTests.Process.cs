// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Sdk.Tests;

/// <summary>Bounds actual compiler/runtime children and completes owned process cleanup on failure.</summary>
public sealed partial class DecoratorContentExecutionTests
{
    /// <summary>Observes one actual process without turning a legitimate compile-negative result into a harness error.</summary>
    /// <param name="process">The configured owned child.</param>
    /// <returns>The observed exit and redirected diagnostics.</returns>
    private static async Task<FixtureResult> RunFixtureProcessAsync(Process process)
    {
        if (!process.Start())
        {
            throw new InvalidOperationException("The decorator fixture process could not start.");
        }

        using var diagnosticsCancellation = new CancellationTokenSource();
        var output = process.StandardOutput.ReadToEndAsync(diagnosticsCancellation.Token);
        var error = process.StandardError.ReadToEndAsync(diagnosticsCancellation.Token);
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(CompilerTimeoutSeconds));
        int exitCode;
        try
        {
            exitCode = await WaitForFixtureExitAsync(process, timeout.Token);
            await Task.WhenAll(output, error).WaitAsync(TimeSpan.FromSeconds(CompilerCleanupTimeoutSeconds));
        }
        catch (Exception failure)
        {
            try
            {
                await TerminateFixtureAsync(process, output, error, diagnosticsCancellation);
            }
            catch (Exception cleanup)
            {
                throw new AggregateException("The original decorator fixture and owned-child cleanup both failed.", failure, cleanup);
            }

            throw;
        }

        return new(exitCode, await output + await error);
    }

    /// <summary>Attempts both process retirement and diagnostic drainage within a finite cleanup window.</summary>
    /// <param name="process">The started child owned by this fixture.</param>
    /// <param name="output">The active output read.</param>
    /// <param name="error">The active error read.</param>
    /// <param name="diagnosticsCancellation">The cancellation source for both diagnostic reads.</param>
    /// <returns>The asynchronous cleanup observation.</returns>
    private static async Task TerminateFixtureAsync(Process process, Task<string> output, Task<string> error, CancellationTokenSource diagnosticsCancellation)
    {
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(CompilerCleanupTimeoutSeconds));
        Exception? terminationFailure = null;
        try
        {
            if (!process.HasExited)
            {
                process.Kill(entireProcessTree: true);
            }

            _ = await WaitForFixtureExitAsync(process, timeout.Token);
        }
        catch (Exception exception)
        {
            terminationFailure = exception;
        }

        try
        {
            await diagnosticsCancellation.CancelAsync().WaitAsync(timeout.Token);
            await ObserveCanceledDiagnosticsAsync(output, error, diagnosticsCancellation.Token, timeout.Token);
        }
        catch (Exception diagnosticFailure) when (terminationFailure is not null)
        {
            throw new AggregateException("The decorator child termination and redirected diagnostic cleanup both failed.", terminationFailure, diagnosticFailure);
        }

        if (terminationFailure is null)
        {
            return;
        }

        System.Runtime.ExceptionServices.ExceptionDispatchInfo.Capture(terminationFailure).Throw();
    }

    /// <summary>Accepts canceled reads only when both owned reads have completed without a different fault.</summary>
    /// <param name="output">The output read.</param>
    /// <param name="error">The error read.</param>
    /// <param name="diagnosticsCancellation">The actual diagnostic cancellation token.</param>
    /// <param name="timeout">The finite cleanup deadline.</param>
    /// <returns>The asynchronous read observation.</returns>
    private static async Task ObserveCanceledDiagnosticsAsync(Task<string> output, Task<string> error, CancellationToken diagnosticsCancellation, CancellationToken timeout)
    {
        try
        {
            await Task.WhenAll(output, error).WaitAsync(timeout);
        }
        catch (OperationCanceledException) when (diagnosticsCancellation.IsCancellationRequested &&
            output.IsCompleted && error.IsCompleted && !output.IsFaulted && !error.IsFaulted)
        {
            return;
        }
    }

    /// <summary>Converts .NET11's canceled exit status into the same owned kill/wait path as earlier frameworks.</summary>
    /// <param name="process">The actual compiler or fixture child.</param>
    /// <param name="cancellationToken">The bounded process deadline.</param>
    /// <returns>The exit code or failure for termination by signal.</returns>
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
