// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Sdk.Tests;

/// <summary>Executes generated viewport contracts in an isolated runtime with bounded owned-process cleanup.</summary>
public sealed partial class Viewport3DCompilerTests
{
    /// <summary>The independently authored executable wrapper for the existing typed scene checks.</summary>
    private const string ContractEntryPoint = """
        internal static class Program
        {
            private static int Main(string[] args) => ViewportContract.View.Verify(args[0]) ? 0 : 1;
        }
        """;

    /// <summary>Stages portable dependencies and executes the scene checks in their own runtime.</summary>
    /// <param name="directory">The owned fixture directory.</param>
    /// <param name="assembly">The compiled executable contract.</param>
    /// <param name="camera">The expected camera type.</param>
    /// <returns>The asynchronous execution assertions.</returns>
    private static async Task ExecuteContractAsync(string directory, string assembly, string camera)
    {
        var presentationOutput = Path.GetDirectoryName(typeof(System.Windows.Controls.UserControl).Assembly.Location)
            ?? throw new InvalidOperationException("The portable presentation assembly directory is unavailable.");
        foreach (var dependency in Directory.EnumerateFiles(presentationOutput, "*.dll"))
        {
            File.Copy(dependency, Path.Combine(directory, Path.GetFileName(dependency)));
        }

        var testAssembly = typeof(Viewport3DCompilerTests).Assembly.Location;
        File.Copy(Path.ChangeExtension(testAssembly, ".runtimeconfig.json"), Path.ChangeExtension(assembly, ".runtimeconfig.json"));
        File.Copy(Path.ChangeExtension(testAssembly, ".deps.json"), Path.ChangeExtension(assembly, ".deps.json"));
        using var process = new Process
        {
            StartInfo = new("dotnet")
            {
                UseShellExecute = false,
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                WorkingDirectory = directory,
            },
        };
        process.StartInfo.ArgumentList.Add(assembly);
        process.StartInfo.ArgumentList.Add(camera);
        await RunFixtureProcessAsync(process, "The generated viewport contract must preserve typed ownership, sharing and transform behavior");
    }

    /// <summary>Runs an owned fixture process and observes its diagnostics before directory cleanup.</summary>
    /// <param name="process">The configured compiler or contract process.</param>
    /// <param name="expectation">The assertion context.</param>
    /// <returns>The asynchronous process assertions.</returns>
    private static async Task RunFixtureProcessAsync(Process process, string expectation)
    {
        if (!process.Start())
        {
            throw new InvalidOperationException($"The viewport fixture process could not start: {expectation}.");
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
            catch (Exception cleanupFailure)
            {
                throw new AggregateException($"The viewport fixture failed and its owned child cleanup also failed: {expectation}.", failure, cleanupFailure);
            }

            throw;
        }

        var diagnostics = await output + await error;
        await Assert.That(exitCode).IsEqualTo(0).Because($"{expectation}:{Environment.NewLine}{diagnostics}");
    }

    /// <summary>Terminates the owned child tree and bounds exit observation and diagnostic drainage.</summary>
    /// <param name="process">The fixture child owned by this test.</param>
    /// <param name="output">The redirected standard output read.</param>
    /// <param name="error">The redirected standard error read.</param>
    /// <param name="diagnosticsCancellation">The cancellation source for both redirected reads.</param>
    /// <returns>The asynchronous owned-process cleanup.</returns>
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
            throw new AggregateException("The viewport child termination and redirected diagnostic cleanup both failed.", terminationFailure, diagnosticFailure);
        }

        if (terminationFailure is null)
        {
            return;
        }

        System.Runtime.ExceptionServices.ExceptionDispatchInfo.Capture(terminationFailure).Throw();
    }

    /// <summary>Observes both redirected reads, accepting only completed cancellation by their owned token.</summary>
    /// <param name="output">The redirected standard output read.</param>
    /// <param name="error">The redirected standard error read.</param>
    /// <param name="diagnosticsCancellation">The token used to cancel both reads.</param>
    /// <param name="timeout">The cleanup deadline.</param>
    /// <returns>The asynchronous redirected-read observation.</returns>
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

    /// <summary>Observes exit using the target framework's cancellation-aware process API.</summary>
    /// <param name="process">The compiler or contract child process.</param>
    /// <param name="cancellationToken">The bounded process wait.</param>
    /// <returns>The exit code, or a failure code for termination by signal.</returns>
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
