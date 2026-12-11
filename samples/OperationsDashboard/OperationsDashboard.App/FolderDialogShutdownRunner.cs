// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Diagnostics;
using System.Runtime.ExceptionServices;

namespace OperationsDashboard.App;

/// <summary>Owns only the isolated process it starts, never the showcase dispatcher or GTK worker.</summary>
internal sealed class FolderDialogShutdownRunner
{
    /// <summary>The child process factory, replaceable by bounded managed tests.</summary>
    private readonly Func<ProcessStartInfo, IFolderShutdownChild> _start;

    /// <summary>The finite parent wait budget.</summary>
    private readonly TimeSpan _lifetime;

    /// <summary>Initializes a new instance of the <see cref="FolderDialogShutdownRunner"/> class.</summary>
    internal FolderDialogShutdownRunner()
        : this(ChildProcess.Start, FolderDialogShutdownProtocol.Lifetime)
    {
    }

    /// <summary>Initializes a new instance of the <see cref="FolderDialogShutdownRunner"/> class with a process owner.</summary>
    /// <param name="start">Starts a newly owned child process.</param>
    /// <param name="lifetime">The finite experiment duration.</param>
    internal FolderDialogShutdownRunner(Func<ProcessStartInfo, IFolderShutdownChild> start, TimeSpan lifetime)
    {
        ArgumentNullException.ThrowIfNull(start);
        ArgumentOutOfRangeException.ThrowIfLessThanOrEqual(lifetime, TimeSpan.Zero);
        _start = start;
        _lifetime = lifetime;
    }

    /// <summary>Runs one same-executable experiment and joins or terminates only its own child.</summary>
    /// <param name="owned">Whether the native chooser has an application owner.</param>
    /// <param name="cancellationToken">Stops this experiment when the workspace closes.</param>
    /// <returns>The isolated receipt and its honest completion status.</returns>
    internal Task<FolderShutdownResult> RunAsync(bool owned, CancellationToken cancellationToken)
        => RunAsync(owned ? FolderDispatcherScenario.Owned : FolderDispatcherScenario.Ownerless, cancellationToken);

    /// <summary>Runs a selected caller lifetime with the same bounded child ownership.</summary>
    /// <param name="scenario">The caller lifetime.</param>
    /// <param name="cancellationToken">The workspace lifetime.</param>
    /// <returns>The actual child receipt.</returns>
    internal async Task<FolderShutdownResult> RunAsync(FolderDispatcherScenario scenario, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        using var stop = new CancellationTokenSource();
        using var deadline = new CancellationTokenSource();
        var stopCause = new StopSignal(stop);

        // Registrations are disposed (and their callbacks joined) before either source.
        // Register also observes a workspace cancellation that raced the initial check.
        await using var workspaceRegistration = cancellationToken.Register(
            static state => ((StopSignal)state!).Observe(FolderShutdownOutcome.Stopped),
            stopCause);
        await using var deadlineRegistration = deadline.Token.Register(
            static state => ((StopSignal)state!).Observe(FolderShutdownOutcome.TimeLimit),
            stopCause);

        // Validate the timer before creating a directory or starting an owned child.
        deadline.CancelAfter(_lifetime);
        var directory = Directory.CreateTempSubdirectory("rpf-showcase-folder-shutdown-").FullName;
        var receipt = Path.Combine(directory, "receipt.txt");
        var executable = Environment.ProcessPath ?? throw new InvalidOperationException("The showcase executable could not be located.");
        var start = FolderDialogShutdownProtocol.CreateStartInfo(executable, Environment.GetCommandLineArgs()[0], scenario, receipt);
        var child = _start(start);
        ExceptionDispatchInfo? failure = null;
        FolderShutdownResult? result = null;
        try
        {
            result = await ObserveChildAsync(child, stop, stopCause, receipt).ConfigureAwait(false);
        }
        catch (Exception exception)
        {
            failure = ExceptionDispatchInfo.Capture(exception);
        }

        try
        {
            child.Dispose();
        }
        catch (Exception exception) when (failure is not null)
        {
            throw new AggregateException("The isolated child operation and disposal failed.", failure.SourceException, exception);
        }

        failure?.Throw();
        return result!;
    }

    /// <summary>Waits for the owned child and preserves failures through bounded cleanup.</summary>
    /// <param name="child">The newly owned process.</param>
    /// <param name="stop">The combined stop source.</param>
    /// <param name="stopCause">The first observed stop cause.</param>
    /// <param name="receipt">The child's receipt path.</param>
    /// <returns>The observed child result.</returns>
    private static async Task<FolderShutdownResult> ObserveChildAsync(
        IFolderShutdownChild child,
        CancellationTokenSource stop,
        StopSignal stopCause,
        string receipt)
    {
        var outcome = FolderShutdownOutcome.Completed;
        try
        {
            await child.WaitAsync(stop.Token).ConfigureAwait(false);
        }
        catch (OperationCanceledException) when (stop.IsCancellationRequested)
        {
            outcome = stopCause.Cause;
            var cleanupFailures = await TerminateAndJoinAsync(child).ConfigureAwait(false);
            if (cleanupFailures.Count == 1)
            {
                ExceptionDispatchInfo.Capture(cleanupFailures[0]).Throw();
            }

            if (cleanupFailures.Count > 1)
            {
                throw new AggregateException("The isolated child could not be cleaned up.", cleanupFailures);
            }
        }
        catch (Exception exception)
        {
            var cleanupFailures = await TerminateAndJoinAsync(child).ConfigureAwait(false);
            if (cleanupFailures.Count > 0)
            {
                cleanupFailures.Insert(0, exception);
                throw new AggregateException("The isolated child wait and cleanup failed.", cleanupFailures);
            }

            throw;
        }

        var (transcript, hasReceipt, hasError) = await ReadTranscript(receipt, child.ExitCode).ConfigureAwait(false);
        if (outcome == FolderShutdownOutcome.Completed && (child.ExitCode != 0 || !hasReceipt || hasError))
        {
            outcome = FolderShutdownOutcome.Failed;
        }

        return new(outcome, child.ExitCode, transcript, receipt);
    }

    /// <summary>Attempts both termination and a finite join, retaining every cleanup failure.</summary>
    /// <param name="child">The exclusively owned child.</param>
    /// <returns>The failures in termination and join order.</returns>
    private static async Task<List<Exception>> TerminateAndJoinAsync(IFolderShutdownChild child)
    {
        List<Exception> failures = [];
        var terminationFailure = TryTerminate(child);
        if (terminationFailure is not null)
        {
            failures.Add(terminationFailure);
        }

        try
        {
            using var join = new CancellationTokenSource(FolderDialogShutdownProtocol.JoinBudget);
            await child.WaitAsync(join.Token).ConfigureAwait(false);
        }
        catch (Exception exception)
        {
            failures.Add(exception);
        }

        return failures;
    }

    /// <summary>Attempts termination without preventing a later join.</summary>
    /// <param name="child">The exclusively owned child.</param>
    /// <returns>The termination failure, if any.</returns>
    private static Exception? TryTerminate(IFolderShutdownChild child)
    {
        try
        {
            child.Terminate();
            return null;
        }
        catch (Exception exception)
        {
            return exception;
        }
    }

    /// <summary>Reads the child's receipt and any separate worker failure after it exits.</summary>
    /// <param name="receipt">The expected receipt path.</param>
    /// <param name="exitCode">The actual child exit code.</param>
    /// <returns>The transcript and presence flags.</returns>
    private static async Task<(string Transcript, bool HasReceipt, bool HasError)> ReadTranscript(string receipt, int exitCode)
    {
        var hasReceipt = File.Exists(receipt);
        var transcript = hasReceipt ? await File.ReadAllTextAsync(receipt, CancellationToken.None).ConfigureAwait(false) : "No receipt was produced.";
        var errorPath = $"{receipt}.error";
        var hasError = File.Exists(errorPath);
        if (hasError)
        {
            try
            {
                var diagnostic = await File.ReadAllTextAsync(errorPath, CancellationToken.None).ConfigureAwait(false);
                transcript = $"{transcript}{Environment.NewLine}{diagnostic}";
            }
            catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
            {
                transcript += $"{Environment.NewLine}Worker diagnostics could not be read: {exception.Message}";
            }
        }
        else if (exitCode != 0)
        {
            transcript += $"{Environment.NewLine}Worker diagnostics are unavailable.";
        }

        return (transcript, hasReceipt, hasError);
    }

    /// <summary>Publishes the first observed stop cause before cancelling the child wait.</summary>
    /// <param name="source">The cancellation source used by the child wait.</param>
    private sealed class StopSignal(CancellationTokenSource source)
    {
        /// <summary>The first observed reason, or completed before a stop is observed.</summary>
        private int _cause;

        /// <summary>Gets the first observed reason.</summary>
        internal FolderShutdownOutcome Cause => (FolderShutdownOutcome)Volatile.Read(ref _cause);

        /// <summary>Records a reason only if no earlier signal won.</summary>
        /// <param name="cause">The observed stop reason.</param>
        internal void Observe(FolderShutdownOutcome cause)
        {
            if (Interlocked.CompareExchange(ref _cause, (int)cause, (int)FolderShutdownOutcome.Completed)
                != (int)FolderShutdownOutcome.Completed)
            {
                return;
            }

            source.Cancel();
        }
    }

    /// <summary>Adapts a newly started process without discovering or attaching to unrelated processes.</summary>
    /// <param name="process">The exclusively owned child process.</param>
    private sealed class ChildProcess(Process process) : IFolderShutdownChild
    {
        /// <inheritdoc />
        public int ExitCode => process.ExitCode;

        /// <inheritdoc />
        public void Dispose() => process.Dispose();

        /// <inheritdoc />
        public Task WaitAsync(CancellationToken cancellationToken) => process.WaitForExitAsync(cancellationToken);

        /// <inheritdoc />
        public void Terminate()
        {
            try
            {
                if (!process.HasExited)
                {
                    process.Kill(entireProcessTree: true);
                }
            }
            catch (InvalidOperationException) when (process.HasExited)
            {
                // A naturally completed owned child can race the deadline.
            }
        }

        /// <summary>Starts exactly the supplied same-executable invocation.</summary>
        /// <param name="start">The argument-safe process description.</param>
        /// <returns>The newly owned process.</returns>
        internal static ChildProcess Start(ProcessStartInfo start) => new(Process.Start(start)
            ?? throw new InvalidOperationException("The isolated showcase instance could not be started."));
    }
}
