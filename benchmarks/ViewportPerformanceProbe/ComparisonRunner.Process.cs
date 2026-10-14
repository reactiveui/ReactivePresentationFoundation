// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Diagnostics;
using System.Globalization;
using System.Text;

namespace ViewportPerformanceProbe;

/// <summary>Owns bounded redirected child execution separately from all child measurements.</summary>
internal static partial class ComparisonRunner
{
    /// <summary>The stdout character limit retained for exact single-record validation.</summary>
    private const int MaximumStdoutCharacters = 65_536;

    /// <summary>The stderr tail and failure-text bound in characters.</summary>
    private const int MaximumDiagnosticCharacters = 4096;

    /// <summary>The stream-drain buffer size in characters.</summary>
    private const int ReadBufferCharacters = 4096;

    /// <summary>The bounded cleanup deadline after process failure or timeout.</summary>
    private const int CleanupSeconds = 5;

    /// <summary>The milliseconds in one launch-time second.</summary>
    private const double MillisecondsPerSecond = 1000;

    /// <summary>Starts one explicit child with argument-list escaping and bounded exit/pipe completion.</summary>
    /// <param name="options">The reviewed bounded settings.</param>
    /// <param name="bundle">The actual selected bundle.</param>
    /// <param name="workload">The exact requested workload.</param>
    /// <param name="label">The exact requested binary label.</param>
    /// <param name="repetition">The independent repeat index.</param>
    /// <param name="clock">The caller-selected launch timestamp provider.</param>
    /// <returns>The actual completed child output and excluded launch duration.</returns>
    private static async Task<ChildExecution> ExecuteChild(ComparisonOptions options, ComparisonBundle bundle, string workload, string label, int repetition, TimeProvider clock)
    {
        var iterations = IsChanging(workload) ? options.FrameIterations : options.FastIterations;
        var start = new ProcessStartInfo(options.Dotnet)
        {
            UseShellExecute = false,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            CreateNoWindow = true,
        };
        start.ArgumentList.Add(bundle.Probe);
        start.ArgumentList.Add(workload);
        start.ArgumentList.Add(iterations.ToString(CultureInfo.InvariantCulture));
        start.ArgumentList.Add(options.IdleMilliseconds.ToString(CultureInfo.InvariantCulture));
        start.ArgumentList.Add(label);
        using var process = new Process { StartInfo = start };
        var launched = clock.GetUtcNow().ToUnixTimeMilliseconds() / MillisecondsPerSecond;
        var started = Stopwatch.GetTimestamp();
        Require(process.Start(), $"Unable to start actual probe: {bundle.Probe}");
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(options.ProcessTimeout));
        var stdout = CaptureStream(process.StandardOutput, MaximumStdoutCharacters, keepTail: false, timeout.Token);
        var stderr = CaptureStream(process.StandardError, MaximumDiagnosticCharacters, keepTail: true, timeout.Token);
        try
        {
            await process.WaitForExitAsync(timeout.Token).ConfigureAwait(false);
            await Task.WhenAll(stdout, stderr).WaitAsync(timeout.Token).ConfigureAwait(false);
        }
        catch (Exception exception)
        {
            var cleanup = await RetireFailedChild(process, timeout, stdout, stderr).ConfigureAwait(false);
            if (exception is OperationCanceledException && timeout.IsCancellationRequested)
            {
                var seconds = options.ProcessTimeout.ToString(CultureInfo.InvariantCulture);
                throw new TimeoutException($"{label}/{workload}/{repetition} exceeded the {seconds} second process/pipe deadline.{cleanup}", exception);
            }

            throw new InvalidOperationException($"{label}/{workload}/{repetition} failed while collecting bounded child output.{cleanup}", exception);
        }

        var output = await stdout.ConfigureAwait(false);
        var errors = await stderr.ConfigureAwait(false);
        Require(process.ExitCode == 0, $"{label}/{workload}/{repetition} failed ({process.ExitCode}): {errors.Text}\n{Clip(output.Text)}");
        Require(!output.Clipped, $"{label}/{workload}/{repetition} exceeded the {MaximumStdoutCharacters} character stdout bound; no partial JSON is accepted.");
        return new(output, errors, launched, Stopwatch.GetElapsedTime(started).TotalSeconds, process.ExitCode);
    }

    /// <summary>Drains a redirected stream while retaining only a bounded prefix or tail.</summary>
    /// <param name="reader">The actual redirected text stream.</param>
    /// <param name="limit">The retained character bound.</param>
    /// <param name="keepTail">Whether to retain the final diagnostic characters.</param>
    /// <param name="cancellation">The process/pipe deadline.</param>
    /// <returns>The bounded text and actual total character count.</returns>
    private static async Task<CapturedText> CaptureStream(StreamReader reader, int limit, bool keepTail, CancellationToken cancellation)
    {
        var buffer = new char[ReadBufferCharacters];
        var captured = new StringBuilder(limit);
        long characters = 0;
        while (true)
        {
            var count = await reader.ReadAsync(buffer.AsMemory(), cancellation).ConfigureAwait(false);
            if (count == 0)
            {
                break;
            }

            characters += count;
            if (keepTail)
            {
                _ = captured.Append(buffer, 0, count);
                if (captured.Length > limit)
                {
                    _ = captured.Remove(0, captured.Length - limit);
                }
            }
            else if (captured.Length < limit)
            {
                _ = captured.Append(buffer, 0, Math.Min(count, limit - captured.Length));
            }
        }

        return new(captured.ToString(), characters, characters > limit);
    }

    /// <summary>Kills a still-running child tree and bounds stream/process cleanup after any failure.</summary>
    /// <param name="process">The actual started child.</param>
    /// <param name="timeout">The original deadline source.</param>
    /// <param name="stdout">The bounded stdout reader task.</param>
    /// <param name="stderr">The bounded stderr reader task.</param>
    /// <returns>Any bounded cleanup failure detail; it never replaces the original child failure.</returns>
    private static async Task<string> RetireFailedChild(Process process, CancellationTokenSource timeout, Task<CapturedText> stdout, Task<CapturedText> stderr)
    {
        string? failure = null;
        try
        {
            if (!process.HasExited)
            {
                process.Kill(entireProcessTree: true);
            }
        }
        catch (Exception exception)
        {
            failure = Clip(exception.Message);
        }

        try
        {
            await timeout.CancelAsync().ConfigureAwait(false);
        }
        catch (Exception exception)
        {
            failure ??= Clip(exception.Message);
        }

        using var cleanup = new CancellationTokenSource(TimeSpan.FromSeconds(CleanupSeconds));
        try
        {
            await process.WaitForExitAsync(cleanup.Token).ConfigureAwait(false);
        }
        catch (Exception exception)
        {
            failure ??= Clip(exception.Message);
        }

        // An exited child can leave inherited pipes open; never await their closure indefinitely.
        var stdoutFailure = DisposeFailedPipe(process.StandardOutput);
        failure ??= stdoutFailure;
        var stderrFailure = DisposeFailedPipe(process.StandardError);
        failure ??= stderrFailure;

        try
        {
            await Task.WhenAll(stdout, stderr).WaitAsync(cleanup.Token).ConfigureAwait(false);
        }
        catch (Exception exception)
        {
            // Cancellation/closed streams are expected here. A finite task wait still observes failures.
            _ = exception;
        }

        return failure is null ? string.Empty : $" Cleanup detail: {failure}";
    }

    /// <summary>Closes one failed pipe without preventing the other pipe from retiring.</summary>
    /// <param name="reader">The actual child pipe reader.</param>
    /// <returns>The bounded disposal failure, if any.</returns>
    private static string? DisposeFailedPipe(StreamReader reader)
    {
        try
        {
            reader.Dispose();
            return null;
        }
        catch (Exception exception)
        {
            return Clip(exception.Message);
        }
    }

    /// <summary>Clips diagnostics without serializing unbounded child output into an error.</summary>
    /// <param name="text">The actual diagnostic text.</param>
    /// <returns>At most the configured diagnostic character bound.</returns>
    private static string Clip(string text) => text.Length <= MaximumDiagnosticCharacters ? text : text[..MaximumDiagnosticCharacters];

    /// <summary>Stores bounded capture without losing clipping provenance.</summary>
    /// <param name="Text">The retained actual text.</param>
    /// <param name="Characters">The total drained character count.</param>
    /// <param name="Clipped">Whether retention omitted characters.</param>
    private sealed record CapturedText(string Text, long Characters, bool Clipped);

    /// <summary>Stores one successfully completed actual process.</summary>
    /// <param name="Stdout">The bounded untruncated stdout.</param>
    /// <param name="Stderr">The bounded diagnostic tail.</param>
    /// <param name="LaunchUnixSeconds">The observed launch time.</param>
    /// <param name="LaunchToExitSeconds">The excluded startup/warmup/measurement/retirement process duration.</param>
    /// <param name="ExitCode">The actual successful exit status.</param>
    private sealed record ChildExecution(CapturedText Stdout, CapturedText Stderr, double LaunchUnixSeconds, double LaunchToExitSeconds, int ExitCode);
}
