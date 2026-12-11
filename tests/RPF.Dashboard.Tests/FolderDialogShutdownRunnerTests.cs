// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Diagnostics;

namespace RPF.Dashboard.Tests;

/// <summary>Checks isolation arguments, finite waits and ownership without opening a native chooser.</summary>
public sealed class FolderDialogShutdownRunnerTests
{
    /// <summary>The normal unit-test wait budget.</summary>
    private const string Showcase = "showcase";

    /// <summary>The unused managed entry argument for apphost launches.</summary>
    private const string UnusedEntry = "unused";

    /// <summary>The literal receipt filename used by protocol tests.</summary>
    private const string ReceiptFileName = "receipt.txt";

    /// <summary>The direct caller scenario token.</summary>
    private const string DirectCaller = "direct-caller";

    /// <summary>The fake worker observation.</summary>
    private const string Observation = "observed dispatcher flags";

    /// <summary>The scenario argument's position relative to the end of the child arguments.</summary>
    private const int ModeArgumentFromEnd = 2;

    /// <summary>The injected initial wait failure message.</summary>
    private const string WaitFailureMessage = "initial wait failed";

    /// <summary>The initial wait plus the cleanup join.</summary>
    private const int ExpectedWaitAttempts = 2;

    /// <summary>The wait, termination and join failures.</summary>
    private const int ExpectedOperationFailures = 3;

    /// <summary>The join failure position after wait and termination failures.</summary>
    private const int JoinFailureIndex = 2;

    /// <summary>The operation and disposal failures.</summary>
    private const int ExpectedDisposalFailures = 2;

    /// <summary>The finite wait budget.</summary>
    private static readonly TimeSpan Deadline = TimeSpan.FromSeconds(5);

    /// <summary>The deliberately short process deadline used by the fake child.</summary>
    private static readonly TimeSpan ShortDeadline = TimeSpan.FromMilliseconds(40);

    /// <summary>Dotnet-hosted launches retain the managed entry assembly as one argument.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task DotnetHostedCommandRetainsAssemblyAndLiteralReceipt()
    {
        const string Entry = "C:/showcase path/OperationsDashboard.App.dll";
        const string Receipt = "C:/receipt path/trace.txt";
        var start = FolderDialogShutdownProtocol.CreateStartInfo("C:/dotnet/dotnet.exe", Entry, false, Receipt);
        await Assert.That(start.FileName).IsEqualTo("C:/dotnet/dotnet.exe");
        await Assert.That(string.Join("|", start.ArgumentList)).IsEqualTo($"{Entry}|{FolderDialogShutdownProtocol.Switch}|ownerless|{Receipt}");
        await Assert.That(start.UseShellExecute).IsFalse();
        await Assert.That(start.CreateNoWindow).IsTrue();
    }

    /// <summary>Apphost launches do not accidentally pass their entry assembly twice.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task ApphostCommandUsesOnlyPrivateScenarioArguments()
    {
        var start = FolderDialogShutdownProtocol.CreateStartInfo("/showcase/OperationsDashboard.App", "unused.dll", true, "/trace/receipt.txt");
        await Assert.That(string.Join("|", start.ArgumentList)).IsEqualTo($"{FolderDialogShutdownProtocol.Switch}|owned|/trace/receipt.txt");
    }

    /// <summary>Both ownership modes round-trip without selecting a separate application.</summary>
    /// <param name="owned">The ownership mode.</param>
    /// <returns>The assertions.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task IsolatedArgumentsRoundTrip(bool owned)
    {
        var start = FolderDialogShutdownProtocol.CreateStartInfo(Showcase, UnusedEntry, owned, ReceiptFileName);
        var arguments = new List<string> { Showcase };
        arguments.AddRange(start.ArgumentList);
        await Assert.That(FolderDialogShutdownProtocol.TryRead(arguments, out var actual, out var receipt)).IsTrue();
        await Assert.That(actual).IsEqualTo(owned);
        await Assert.That(receipt).IsEqualTo(ReceiptFileName);
        await Assert.That(FolderDialogShutdownProtocol.TryRead([Showcase, "--ordinary-option"], out _, out _)).IsFalse();
    }

    /// <summary>Distinct caller lifetimes remain explicit through argument-safe process launch.</summary>
    /// <param name="mode">The private mode token.</param>
    /// <returns>The assertions.</returns>
    [Test]
    [Arguments(DirectCaller)]
    [Arguments("finished-caller")]
    public async Task SeparateCallerScenariosRoundTrip(string mode)
    {
        var expected = mode == DirectCaller ? FolderDispatcherScenario.DirectCaller : FolderDispatcherScenario.FinishedCaller;
        var start = FolderDialogShutdownProtocol.CreateStartInfo(Showcase, UnusedEntry, expected, "literal receipt path.txt");
        await Assert.That(string.Join("|", start.ArgumentList)).IsEqualTo($"{FolderDialogShutdownProtocol.Switch}|{mode}|literal receipt path.txt");
        await Assert.That(FolderDialogShutdownProtocol.TryReadScenario(new List<string>(start.ArgumentList), out var actual, out var receipt)).IsTrue();
        await Assert.That(actual).IsEqualTo(expected);
        await Assert.That(receipt).IsEqualTo("literal receipt path.txt");
    }

    /// <summary>Separate caller modes retain the parent's bounded exclusively owned process cleanup.</summary>
    /// <param name="finished">Whether to use an already-finished caller.</param>
    /// <returns>The assertions.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task SeparateCallerDeadlineTerminatesAndJoinsOnlyOwnedChild(bool finished)
    {
        var child = new FakeChild(completed: false);
        var scenario = finished ? FolderDispatcherScenario.FinishedCaller : FolderDispatcherScenario.DirectCaller;
        string? launchedMode = null;
        var runner = new FolderDialogShutdownRunner(
            start =>
        {
            launchedMode = start.ArgumentList[start.ArgumentList.Count - ModeArgumentFromEnd];
            WriteReceipt(start);
            return child;
        },
            ShortDeadline);
        var result = await runner.RunAsync(scenario, CancellationToken.None).WaitAsync(Deadline);
        await Assert.That(launchedMode).IsEqualTo(finished ? "finished-caller" : DirectCaller);
        await Assert.That(result.Outcome).IsEqualTo(FolderShutdownOutcome.TimeLimit);
        await Assert.That(child.Terminations).IsEqualTo(1);
        await Assert.That(child.Disposed).IsTrue();
    }

    /// <summary>Unknown caller modes and trailing arguments cannot accidentally launch a different lifetime.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task InvalidCallerScenarioArgumentsAreRejected()
    {
        await Assert.That(static () => FolderDialogShutdownProtocol.TryReadScenario([FolderDialogShutdownProtocol.Switch, "unknown", ReceiptFileName], out _, out _)).Throws<ArgumentException>();
        await Assert.That(static () => FolderDialogShutdownProtocol.TryReadScenario(
            [FolderDialogShutdownProtocol.Switch, DirectCaller, ReceiptFileName, "extra"],
            out _,
            out _)).Throws<ArgumentException>();
        await Assert.That(static () => FolderDialogShutdownProtocol.CreateStartInfo(Showcase, UnusedEntry, (FolderDispatcherScenario)(-1), ReceiptFileName)).Throws<ArgumentOutOfRangeException>();
    }

    /// <summary>Malformed isolated invocations fail before any chooser is opened.</summary>
    /// <param name="mode">The invalid ownership or missing path.</param>
    /// <returns>The assertions.</returns>
    [Test]
    [Arguments("other")]
    [Arguments("")]
    public async Task MalformedPrivateArgumentsAreRejected(string mode)
    {
        await Assert.That(() => FolderDialogShutdownProtocol.TryRead([FolderDialogShutdownProtocol.Switch, mode], out _, out _)).Throws<ArgumentException>();
    }

    /// <summary>Normal completion returns the real receipt and never invokes termination.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task SuccessfulOwnedChildIsJoinedAndDisposedWithoutTermination()
    {
        var child = new FakeChild(completed: true);
        var runner = CreateRunner(child, writeReceipt: true);
        var result = await runner.RunAsync(true, CancellationToken.None).WaitAsync(Deadline);
        await Assert.That(result.Outcome).IsEqualTo(FolderShutdownOutcome.Completed);
        await Assert.That(result.Transcript).IsEqualTo(Observation);
        await Assert.That(child.Terminations).IsEqualTo(0);
        await Assert.That(child.Disposed).IsTrue();
        await Assert.That(File.Exists(result.ReceiptPath)).IsTrue();
    }

    /// <summary>A child without an observation is not reported as a successful experiment.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task MissingReceiptIsReportedAsFailure()
    {
        var child = new FakeChild(completed: true);
        var result = await CreateRunner(child, writeReceipt: false).RunAsync(false, CancellationToken.None).WaitAsync(Deadline);
        await Assert.That(result.Outcome).IsEqualTo(FolderShutdownOutcome.Failed);
        await Assert.That(child.Terminations).IsEqualTo(0);
        await Assert.That(child.Disposed).IsTrue();
    }

    /// <summary>A worker diagnostic is visible and cannot be mistaken for successful completion.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task WorkerFailurePreservesReceiptAndReportsFailure()
    {
        var child = new FakeChild(completed: true);
        var runner = new FolderDialogShutdownRunner(
            start =>
        {
            WriteReceipt(start);
            FolderDialogShutdownProtocol.ReportWorkerFailure(start.ArgumentList[^1], new InvalidOperationException("setup failed"));
            return child;
        },
            Deadline);

        var result = await runner.RunAsync(FolderDispatcherScenario.DirectCaller, CancellationToken.None).WaitAsync(Deadline);
        await Assert.That(result.Outcome).IsEqualTo(FolderShutdownOutcome.Failed);
        await Assert.That(result.Transcript.Contains(Observation, StringComparison.Ordinal)).IsTrue();
        await Assert.That(result.Transcript.Contains("setup failed", StringComparison.Ordinal)).IsTrue();
        await Assert.That(child.Terminations).IsEqualTo(0);
    }

    /// <summary>A diagnostic augments a timeout without changing its outcome.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task WorkerFailureDoesNotMaskTimeLimit()
    {
        var child = new FakeChild(completed: false);
        var runner = new FolderDialogShutdownRunner(
            start =>
        {
            FolderDialogShutdownProtocol.ReportWorkerFailure(start.ArgumentList[^1], new InvalidOperationException("cleanup failed"));
            return child;
        },
            ShortDeadline);

        var result = await runner.RunAsync(FolderDispatcherScenario.FinishedCaller, CancellationToken.None).WaitAsync(Deadline);
        await Assert.That(result.Outcome).IsEqualTo(FolderShutdownOutcome.TimeLimit);
        await Assert.That(result.Transcript.Contains("cleanup failed", StringComparison.Ordinal)).IsTrue();
        await Assert.That(child.Terminations).IsEqualTo(1);
    }

    /// <summary>The finite deadline terminates exactly the child returned by the factory.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task DeadlineTerminatesAndJoinsOnlyOwnedChild()
    {
        var child = new FakeChild(completed: false);
        var result = await CreateRunner(child, writeReceipt: true, lifetime: ShortDeadline).RunAsync(false, CancellationToken.None).WaitAsync(Deadline);
        await Assert.That(result.Outcome).IsEqualTo(FolderShutdownOutcome.TimeLimit);
        await Assert.That(child.Terminations).IsEqualTo(1);
        await Assert.That(child.Disposed).IsTrue();
    }

    /// <summary>Workspace cancellation stops its child independently of the timeout outcome.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task WorkspaceCancellationStopsAndJoinsItsOwnChild()
    {
        using var stop = new CancellationTokenSource();
        var child = new FakeChild(completed: false);
        var runner = new FolderDialogShutdownRunner(
            start =>
        {
            WriteReceipt(start);
            stop.Cancel();
            return child;
        },
            Deadline);
        var result = await runner.RunAsync(false, stop.Token).WaitAsync(Deadline);
        await Assert.That(result.Outcome).IsEqualTo(FolderShutdownOutcome.Stopped);
        await Assert.That(child.Terminations).IsEqualTo(1);
        await Assert.That(child.Disposed).IsTrue();
    }

    /// <summary>A workspace stop during a paused timeout cannot replace the first observed cause.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task DeadlineBeforeWorkspaceCancellationPreservesTimeLimit()
    {
        using var stop = new CancellationTokenSource();
        var child = new PausedCancellationChild();
        var runner = new FolderDialogShutdownRunner(_ => child, ShortDeadline);
        var pending = runner.RunAsync(false, stop.Token);
        try
        {
            await child.CancellationObserved.WaitAsync(Deadline);
            await stop.CancelAsync();
        }
        finally
        {
            child.ReleaseCancellation();
        }

        var result = await pending.WaitAsync(Deadline);
        await Assert.That(result.Outcome).IsEqualTo(FolderShutdownOutcome.TimeLimit);
        await Assert.That(child.Terminations).IsEqualTo(1);
        await Assert.That(child.Joins).IsEqualTo(1);
        await Assert.That(child.Disposals).IsEqualTo(1);
    }

    /// <summary>A workspace stop observed before the deadline remains a stopped experiment.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task WorkspaceCancellationBeforeDeadlinePreservesStopped()
    {
        using var stop = new CancellationTokenSource();
        var child = new PausedCancellationChild();
        var runner = new FolderDialogShutdownRunner(
            _ =>
        {
            stop.Cancel();
            return child;
        },
            ShortDeadline);
        var pending = runner.RunAsync(false, stop.Token);
        try
        {
            await child.WaitEntered.WaitAsync(Deadline);
            await child.CancellationObserved.WaitAsync(Deadline);

            // Keep exception delivery paused across the real timeout window as well.
            // The runner's private deadline token has no externally observable callback.
            await Task.Delay(ShortDeadline + ShortDeadline).WaitAsync(Deadline);
        }
        finally
        {
            child.ReleaseCancellation();
        }

        var result = await pending.WaitAsync(Deadline);
        await Assert.That(result.Outcome).IsEqualTo(FolderShutdownOutcome.Stopped);
        await Assert.That(child.Terminations).IsEqualTo(1);
        await Assert.That(child.Joins).IsEqualTo(1);
        await Assert.That(child.Disposals).IsEqualTo(1);
    }

    /// <summary>Already canceled work cannot create an unrelated or abandoned process.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task CanceledBeforeStartNeverCallsProcessFactory()
    {
        var started = false;
        var runner = new FolderDialogShutdownRunner(
            _ =>
        {
            started = true;
            return new FakeChild(completed: true);
        },
            Deadline);
        Exception? failure = null;
        try
        {
            _ = await runner.RunAsync(false, new(canceled: true));
        }
        catch (OperationCanceledException exception)
        {
            failure = exception;
        }

        await Assert.That(failure).IsTypeOf<OperationCanceledException>();
        await Assert.That(started).IsFalse();
    }

    /// <summary>An invalid timer cannot leave an already-started child running.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task OversizedLifetimeIsRejectedBeforeStartingChild()
    {
        var started = false;
        var runner = new FolderDialogShutdownRunner(
            _ =>
        {
            started = true;
            return new FakeChild(completed: true);
        },
            TimeSpan.MaxValue);
        Exception? failure = null;
        try
        {
            _ = await runner.RunAsync(false, CancellationToken.None);
        }
        catch (ArgumentOutOfRangeException exception)
        {
            failure = exception;
        }

        await Assert.That(failure).IsTypeOf<ArgumentOutOfRangeException>();
        await Assert.That(started).IsFalse();
    }

    /// <summary>A failed initial wait retains its identity after termination and joining.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task WaitFailureTerminatesJoinsAndPreservesOriginalException()
    {
        var expected = new InvalidOperationException(WaitFailureMessage);
        var child = new FailingChild { WaitFailure = expected };
        var runner = new FolderDialogShutdownRunner(_ => child, Deadline);
        var failure = await ObserveFailureAsync(runner.RunAsync(false, CancellationToken.None));
        await Assert.That(failure).IsSameReferenceAs(expected);
        await Assert.That(child.Terminations).IsEqualTo(1);
        await Assert.That(child.Waits).IsEqualTo(ExpectedWaitAttempts);
        await Assert.That(child.Disposals).IsEqualTo(1);
    }

    /// <summary>Wait, termination and join failures are retained in operation order.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task WaitFailureRetainsBothCleanupFailuresInOrder()
    {
        var waitFailure = new InvalidOperationException(WaitFailureMessage);
        var terminateFailure = new InvalidOperationException("termination failed");
        var joinFailure = new InvalidOperationException("join failed");
        var child = new FailingChild { WaitFailure = waitFailure, TerminateFailure = terminateFailure, JoinFailure = joinFailure };
        var runner = new FolderDialogShutdownRunner(_ => child, Deadline);
        var failure = await ObserveFailureAsync(runner.RunAsync(false, CancellationToken.None));
        await Assert.That(failure).IsTypeOf<AggregateException>();
        var failures = ((AggregateException)failure!).InnerExceptions;
        await Assert.That(failures.Count).IsEqualTo(ExpectedOperationFailures);
        await Assert.That(failures[0]).IsSameReferenceAs(waitFailure);
        await Assert.That(failures[1]).IsSameReferenceAs(terminateFailure);
        await Assert.That(failures[JoinFailureIndex]).IsSameReferenceAs(joinFailure);
        await Assert.That(child.Terminations).IsEqualTo(1);
        await Assert.That(child.Waits).IsEqualTo(ExpectedWaitAttempts);
        await Assert.That(child.Disposals).IsEqualTo(1);
    }

    /// <summary>Disposal cannot replace an operation failure that is already propagating.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task DisposeFailureRetainsPendingWaitFailure()
    {
        var waitFailure = new InvalidOperationException(WaitFailureMessage);
        var disposeFailure = new InvalidOperationException("disposal failed");
        var child = new FailingChild { WaitFailure = waitFailure, DisposeFailure = disposeFailure };
        var runner = new FolderDialogShutdownRunner(_ => child, Deadline);
        var failure = await ObserveFailureAsync(runner.RunAsync(false, CancellationToken.None));
        await Assert.That(failure).IsTypeOf<AggregateException>();
        var failures = ((AggregateException)failure!).InnerExceptions;
        await Assert.That(failures.Count).IsEqualTo(ExpectedDisposalFailures);
        await Assert.That(failures[0]).IsSameReferenceAs(waitFailure);
        await Assert.That(failures[1]).IsSameReferenceAs(disposeFailure);
        await Assert.That(child.Terminations).IsEqualTo(1);
        await Assert.That(child.Waits).IsEqualTo(ExpectedWaitAttempts);
        await Assert.That(child.Disposals).IsEqualTo(1);
    }

    /// <summary>A workspace stop still joins its child when termination fails.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task WorkspaceCancellationTerminationFailureStillAttemptsJoin()
    {
        using var stop = new CancellationTokenSource();
        var expected = new InvalidOperationException("termination failed");
        var child = new FailingChild { TerminateFailure = expected };
        var runner = new FolderDialogShutdownRunner(
            _ =>
        {
            stop.Cancel();
            return child;
        },
            Deadline);
        var failure = await ObserveFailureAsync(runner.RunAsync(false, stop.Token));
        await Assert.That(failure).IsSameReferenceAs(expected);
        await Assert.That(child.Terminations).IsEqualTo(1);
        await Assert.That(child.Waits).IsEqualTo(ExpectedWaitAttempts);
        await Assert.That(child.Disposals).IsEqualTo(1);
    }

    /// <summary>Observes the actual runner failure within the test's finite deadline.</summary>
    /// <param name="operation">The owned child operation.</param>
    /// <returns>The original failure, or null for unexpected success.</returns>
    private static async Task<Exception?> ObserveFailureAsync(Task<FolderShutdownResult> operation)
    {
        try
        {
            _ = await operation.WaitAsync(Deadline);
            return null;
        }
        catch (Exception exception)
        {
            return exception;
        }
    }

    /// <summary>Creates an exclusively owned fake process and optional receipt.</summary>
    /// <param name="child">The fake process owned by this scenario.</param>
    /// <param name="writeReceipt">Whether the child writes an observation.</param>
    /// <param name="lifetime">The optional finite deadline.</param>
    /// <returns>The isolated process runner.</returns>
    private static FolderDialogShutdownRunner CreateRunner(FakeChild child, bool writeReceipt, TimeSpan? lifetime = null) =>
        new(
            start =>
        {
            if (writeReceipt)
            {
                WriteReceipt(start);
            }

            return child;
        },
            lifetime ?? Deadline);

    /// <summary>Writes only the newly assigned test receipt.</summary>
    /// <param name="start">The exact private child invocation.</param>
    private static void WriteReceipt(ProcessStartInfo start) => File.WriteAllText(start.ArgumentList[^1], Observation);

    /// <summary>Pauses cancellation delivery so a later workspace signal can race the runner's catch.</summary>
    private sealed class PausedCancellationChild : IFolderShutdownChild
    {
        /// <summary>The exit code after the owned child is stopped.</summary>
        private const int ForcedExitCode = 124;

        /// <summary>The first wait's entry signal.</summary>
        private readonly TaskCompletionSource _waitEntered = new(TaskCreationOptions.RunContinuationsAsynchronously);

        /// <summary>The canceled wait's observation signal.</summary>
        private readonly TaskCompletionSource _cancellationObserved = new(TaskCreationOptions.RunContinuationsAsynchronously);

        /// <summary>The test-controlled permission to throw cancellation.</summary>
        private readonly TaskCompletionSource _release = new(TaskCreationOptions.RunContinuationsAsynchronously);

        /// <inheritdoc />
        public int ExitCode => ForcedExitCode;

        /// <summary>Gets the initial wait entry.</summary>
        internal Task WaitEntered => _waitEntered.Task;

        /// <summary>Gets the cancellation observation before its exception reaches the runner.</summary>
        internal Task CancellationObserved => _cancellationObserved.Task;

        /// <summary>Gets the owned-child termination count.</summary>
        internal int Terminations { get; private set; }

        /// <summary>Gets the successful post-termination join count.</summary>
        internal int Joins { get; private set; }

        /// <summary>Gets the owned-child disposal count.</summary>
        internal int Disposals { get; private set; }

        /// <inheritdoc />
        public void Dispose() => Disposals++;

        /// <inheritdoc />
        public async Task WaitAsync(CancellationToken cancellationToken)
        {
            if (Terminations != 0)
            {
                cancellationToken.ThrowIfCancellationRequested();
                Joins++;
                return;
            }

            _ = _waitEntered.TrySetResult();
            var canceled = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
            await using var registration = cancellationToken.Register(static state => ((TaskCompletionSource)state!).TrySetResult(), canceled);
            await canceled.Task.WaitAsync(Deadline, CancellationToken.None);
            _ = _cancellationObserved.TrySetResult();
            await _release.Task.WaitAsync(Deadline, CancellationToken.None);
            cancellationToken.ThrowIfCancellationRequested();
        }

        /// <inheritdoc />
        public void Terminate() => Terminations++;

        /// <summary>Allows the canceled wait to deliver its exception.</summary>
        internal void ReleaseCancellation() => _release.TrySetResult();
    }

    /// <summary>Injects finite managed failures without launching or observing any process.</summary>
    private sealed class FailingChild : IFolderShutdownChild
    {
        /// <inheritdoc />
        public int ExitCode => 0;

        /// <summary>Gets the initial wait failure, or observes the supplied cancellation.</summary>
        internal Exception? WaitFailure { get; init; }

        /// <summary>Gets the injected termination failure.</summary>
        internal Exception? TerminateFailure { get; init; }

        /// <summary>Gets the injected join failure.</summary>
        internal Exception? JoinFailure { get; init; }

        /// <summary>Gets the injected disposal failure.</summary>
        internal Exception? DisposeFailure { get; init; }

        /// <summary>Gets the number of wait attempts, including the cleanup join.</summary>
        internal int Waits { get; private set; }

        /// <summary>Gets the number of termination attempts.</summary>
        internal int Terminations { get; private set; }

        /// <summary>Gets the number of disposal attempts.</summary>
        internal int Disposals { get; private set; }

        /// <inheritdoc />
        public void Dispose()
        {
            Disposals++;
            if (DisposeFailure is null)
            {
                return;
            }

            using var stream = new FailingFlushStream(DisposeFailure);
            using var writer = new StreamWriter(stream);
        }

        /// <inheritdoc />
        public Task WaitAsync(CancellationToken cancellationToken)
        {
            Waits++;
            cancellationToken.ThrowIfCancellationRequested();
            var failure = Waits == 1 ? WaitFailure : JoinFailure;
            return failure is null ? Task.CompletedTask : Task.FromException(failure);
        }

        /// <inheritdoc />
        public void Terminate()
        {
            Terminations++;
            if (TerminateFailure is null)
            {
                return;
            }

            throw TerminateFailure;
        }
    }

    /// <summary>Injects a stream flush failure when the real writer releases its resource.</summary>
    /// <param name="failure">The exact disposal exception to preserve.</param>
    private sealed class FailingFlushStream(Exception failure) : MemoryStream
    {
        /// <inheritdoc />
        public override void Flush() => throw failure;
    }

    /// <summary>A finite process model that cannot enumerate or select any external process.</summary>
    private sealed class FakeChild : IFolderShutdownChild
    {
        /// <summary>The forced process exit status.</summary>
        private const int ForcedExitCode = 124;

        /// <summary>The owned process's exit signal.</summary>
        private readonly TaskCompletionSource _exit = new(TaskCreationOptions.RunContinuationsAsynchronously);

        /// <summary>Initializes a new instance of the <see cref="FakeChild"/> class.</summary>
        /// <param name="completed">Whether the child has already exited.</param>
        internal FakeChild(bool completed)
        {
            if (!completed)
            {
                return;
            }

            _ = _exit.TrySetResult();
        }

        /// <inheritdoc />
        public int ExitCode => Terminations == 0 ? 0 : ForcedExitCode;

        /// <summary>Gets the number of owned-process termination requests.</summary>
        internal int Terminations { get; private set; }

        /// <summary>Gets whether the process owner released its handle.</summary>
        internal bool Disposed { get; private set; }

        /// <inheritdoc />
        public void Dispose() => Disposed = true;

        /// <inheritdoc />
        public Task WaitAsync(CancellationToken cancellationToken) => _exit.Task.WaitAsync(cancellationToken);

        /// <inheritdoc />
        public void Terminate()
        {
            Terminations++;
            _ = _exit.TrySetResult();
        }
    }
}
