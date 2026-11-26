// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Diagnostics;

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
    internal async Task<FolderShutdownResult> RunAsync(bool owned, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var directory = Directory.CreateTempSubdirectory("rpf-showcase-folder-shutdown-").FullName;
        var receipt = Path.Combine(directory, "receipt.txt");
        var executable = Environment.ProcessPath ?? throw new InvalidOperationException("The showcase executable could not be located.");
        var start = FolderDialogShutdownProtocol.CreateStartInfo(executable, Environment.GetCommandLineArgs()[0], owned, receipt);
        using var child = _start(start);
        using var deadline = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        deadline.CancelAfter(_lifetime);
        var outcome = FolderShutdownOutcome.Completed;
        try
        {
            await child.WaitAsync(deadline.Token).ConfigureAwait(false);
        }
        catch (OperationCanceledException) when (deadline.IsCancellationRequested)
        {
            outcome = cancellationToken.IsCancellationRequested ? FolderShutdownOutcome.Stopped : FolderShutdownOutcome.TimeLimit;
            child.Terminate();
            using var join = new CancellationTokenSource(FolderDialogShutdownProtocol.JoinBudget);
            await child.WaitAsync(join.Token).ConfigureAwait(false);
        }

        var transcript = File.Exists(receipt) ? await File.ReadAllTextAsync(receipt, CancellationToken.None).ConfigureAwait(false) : "No receipt was produced.";
        if (outcome == FolderShutdownOutcome.Completed && (child.ExitCode != 0 || !File.Exists(receipt)))
        {
            outcome = FolderShutdownOutcome.Failed;
        }

        return new(outcome, child.ExitCode, transcript, receipt);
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
