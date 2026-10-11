// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Diagnostics;
using System.Diagnostics.CodeAnalysis;
using System.Runtime.ExceptionServices;
using System.Text.Json;

namespace RPF.Validation.DecoratorContent;

/// <summary>Supervises the actual instrumented generated application's entry point.</summary>
internal static partial class Program
{
    /// <summary>The hard owned-process execution deadline.</summary>
    private const int NativeDeadlineSeconds = 15;

    /// <summary>The maximum post-kill reaping time.</summary>
    private const int ReapMilliseconds = 1000;

    /// <summary>Runs the actual instrumented consumer in a bounded owned process.</summary>
    /// <param name="directory">The fresh evidence directory.</param>
    /// <param name="application">The instrumented source-SDK application DLL.</param>
    /// <returns>Zero only after a successful real native observation and process exit.</returns>
    [SuppressMessage(
        "Reliability",
        "CA2025",
        Justification = "Both copy tasks start inside the protected try; finally awaits Task.WhenAll to settle both on fault or cancellation " +
            "before await-using destination streams and the owned Process are disposed.")]
    private static async Task<int> RunNativeAsync(string directory, string application)
    {
        using var process = new Process { StartInfo = new("dotnet") { RedirectStandardOutput = true, RedirectStandardError = true, UseShellExecute = false } };
        process.StartInfo.ArgumentList.Add(application);
        process.StartInfo.Environment["RPF_DECORATOR_CAPTURE"] = directory;
        await using var stdout = new FileStream(Path.Combine(directory, "native.stdout.txt"), FileMode.CreateNew, FileAccess.Write);
        await using var stderr = new FileStream(Path.Combine(directory, "native.stderr.txt"), FileMode.CreateNew, FileAccess.Write);
        using var deadline = new CancellationTokenSource(TimeSpan.FromSeconds(NativeDeadlineSeconds));
        var elapsed = Stopwatch.StartNew();
        var outputCopy = Task.CompletedTask;
        var errorCopy = Task.CompletedTask;
        ExceptionDispatchInfo? failure = null;
        int? exitCode = null;
        Require(process.Start(), "The owned generated application did not start.");
        try
        {
            outputCopy = process.StandardOutput.BaseStream.CopyToAsync(stdout, deadline.Token);
            errorCopy = process.StandardError.BaseStream.CopyToAsync(stderr, deadline.Token);
            await process.WaitForExitAsync(deadline.Token);
            exitCode = process.ExitCode;
            Require(exitCode == 0 && File.Exists(Path.Combine(directory, "native.json")), "The real native application failed or produced no observation.");
            ValidateNativeReceipt(directory);
        }
        catch (Exception error)
        {
            failure = ExceptionDispatchInfo.Capture(error);
        }
        finally
        {
            if (failure is not null)
            {
                failure = await StopChildAsync(process, failure);
            }

            try
            {
                await Task.WhenAll(outputCopy, errorCopy);
            }
            catch (Exception error)
            {
                failure ??= ExceptionDispatchInfo.Capture(error);
            }

            Cleanup(stdout.Flush, ref failure);
            Cleanup(stderr.Flush, ref failure);
            PersistSupervisor(process, directory, elapsed, exitCode, ref failure, deadline.Token);
        }

        failure?.Throw();
        return 0;
    }

    /// <summary>Checks the actual native receipt after the real process exits.</summary>
    /// <param name="directory">The fresh native output directory.</param>
    private static void ValidateNativeReceipt(string directory)
    {
        using var input = File.OpenRead(Path.Combine(directory, "native.json"));
        using var receipt = JsonDocument.Parse(input);
        var value = receipt.RootElement;
        var owner = value.GetProperty("owner").GetInt32();
        Require(value.GetProperty("failureType").ValueKind == JsonValueKind.Null, "The actual native observer reported a failure.");
        Require(value.GetProperty("visible").GetBoolean() && value.GetProperty("loaded").GetBoolean(), "The native window was never visible and loaded.");
        Require(
            value.GetProperty("closed").GetInt32() == 1 && value.GetProperty("tick").GetInt32() == owner && value.GetProperty("closeThread").GetInt32() == owner,
            "The real native callbacks did not share their owner thread.");
        Require(
            !value.GetProperty("visibleAfterClose").GetBoolean() && !value.GetProperty("loadedAfterClose").GetBoolean() && value.GetProperty("shutdownStarted").GetBoolean(),
            "The actual native window or dispatcher did not retire.");
        Require(
            !value.GetProperty("shutdownFinished").GetBoolean() && value.GetProperty("finishedThread").GetInt32() == owner,
            "The owner did not report the expected state during ShutdownFinished.");
        using var completion = File.OpenRead(Path.Combine(directory, "native-completion.json"));
        using var final = JsonDocument.Parse(completion);
        Require(
            final.RootElement.GetProperty("observed").GetBoolean() && final.RootElement.GetProperty("shutdownFinished").GetBoolean(),
            "The owner dispatcher did not finish after its event returned.");
    }

    /// <summary>Attempts a fresh actual status receipt even after a wait, child or cleanup failure.</summary>
    /// <param name="process">The actual owned process.</param>
    /// <param name="directory">The fresh output directory.</param>
    /// <param name="elapsed">The actual elapsed time including cleanup.</param>
    /// <param name="waitExitCode">The normal exit code, if the wait completed.</param>
    /// <param name="failure">The first original error.</param>
    /// <param name="deadline">The actual hard deadline token.</param>
    private static void PersistSupervisor(Process process, string directory, Stopwatch elapsed, int? waitExitCode, ref ExceptionDispatchInfo? failure, CancellationToken deadline)
    {
        int? actualExitCode = null;
        Cleanup(() => actualExitCode = process.HasExited ? process.ExitCode : null, ref failure);
        var failureType = failure?.SourceException.GetType().FullName;
        Cleanup(
            () => WriteReceipt(Path.Combine(directory, "native-supervisor.json"), new
            {
                actualExitCode,
                waitExitCode,
                deadlineSeconds = NativeDeadlineSeconds,
                deadlineExpired = deadline.IsCancellationRequested,
                elapsedMilliseconds = elapsed.ElapsedMilliseconds,
                failureType,
            }),
            ref failure);
    }

    /// <summary>Attempts process-tree termination and asynchronous bounded reaping without losing the primary error.</summary>
    /// <param name="process">The actual owned child.</param>
    /// <param name="failure">The first original error.</param>
    /// <returns>The first original error after cleanup attempts.</returns>
    private static async Task<ExceptionDispatchInfo?> StopChildAsync(Process process, ExceptionDispatchInfo? failure)
    {
        Cleanup(
            () =>
            {
                if (process.HasExited)
                {
                    return;
                }

                process.Kill(entireProcessTree: true);
            },
            ref failure);
        using var reap = new CancellationTokenSource(ReapMilliseconds);
        try
        {
            await process.WaitForExitAsync(reap.Token);
        }
        catch (Exception error)
        {
            failure ??= ExceptionDispatchInfo.Capture(error);
        }

        return failure;
    }
}
