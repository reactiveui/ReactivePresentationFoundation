// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Reflection;
using System.Runtime.CompilerServices;

namespace RPF.WindowsBase.Tests;

/// <summary>Checks operation-event cleanup without dispatcher locks or timer equality callbacks.</summary>
public sealed class DispatcherOperationShutdownTests
{
    /// <summary>The ordinary, delayed and private timer abort notifications.</summary>
    private const int ExpectedAbortCount = 3;

    /// <summary>The maximum physical worker join duration.</summary>
    private const int TimeoutSeconds = 5;

    /// <summary>Observes the own timer's private pending operation for integration-only coverage.</summary>
    private static readonly FieldInfo PendingField = typeof(DispatcherTimer).GetField("_pending", BindingFlags.Instance | BindingFlags.NonPublic)!;

    /// <summary>Observes the own dispatcher's private timer registry without invoking equality.</summary>
    private static readonly FieldInfo TimersField = typeof(Dispatcher).GetField("_timers", BindingFlags.Instance | BindingFlags.NonPublic)!;

    /// <summary>A pump stops executing work while shutdown completion is deferred.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task PumpStopsAfterShutdownStartsBeforeDeferredCompletion()
    {
        var dispatcher = new Dispatcher();
        var laterRan = false;
        dispatcher.DeferShutdownCompletion();
        var later = dispatcher.BeginInvoke(() => laterRan = true, DispatcherPriority.Background);
        _ = dispatcher.BeginInvoke(dispatcher.InvokeShutdown, DispatcherPriority.Normal);
        bool started;
        bool finishedBeforeRelease;
        DispatcherOperationStatus statusBeforeRelease;
        try
        {
            dispatcher.Pump();
            started = dispatcher.HasShutdownStarted;
            finishedBeforeRelease = dispatcher.HasShutdownFinished;
            statusBeforeRelease = later.Status;
        }
        finally
        {
            dispatcher.ReleaseShutdownCompletion();
        }

        await Assert.That(laterRan).IsFalse();
        await Assert.That(started).IsTrue();
        await Assert.That(finishedBeforeRelease).IsFalse();
        await Assert.That(statusBeforeRelease).IsEqualTo(DispatcherOperationStatus.Pending);
        await Assert.That(later.Status).IsEqualTo(DispatcherOperationStatus.Aborted);
        await Assert.That(dispatcher.HasShutdownFinished).IsTrue();
    }

    /// <summary>Rejected action posts retain their exception type and identify the shutdown rejection.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task ActionPostAfterShutdownHasMarkedInvalidOperationException()
    {
        var dispatcher = new Dispatcher();
        dispatcher.InvokeShutdown();

        var error = await Assert.That(() => dispatcher.BeginInvoke(static () => { }, DispatcherPriority.Background)).Throws<InvalidOperationException>();
        await Assert.That(error!.GetType()).IsEqualTo(typeof(InvalidOperationException));
        await Assert.That(error.Data["RPF.Dispatcher.ShutdownRejected"] is true).IsTrue();
    }

    /// <summary>Every queue and timer is attempted after an abort handler fails outside the queue gate.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task ShutdownAbortFailureStillFinishesEveryPhase()
    {
        var result = ObserveShutdown(false);
        await Assert.That(result.FirstErrorPreserved).IsTrue();
        await Assert.That(result.QueueGateReleased).IsTrue();
        await Assert.That(result.AllOperationsCanceled).IsTrue();
        await Assert.That(result.AllTimersStopped).IsTrue();
        await Assert.That(result.AbortHandlers).IsEqualTo(ExpectedAbortCount);
        await Assert.That(result.Finished).IsTrue();
    }

    /// <summary>An earlier ShutdownStarted exception remains authoritative over operation and finished errors.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task StartedFailureRemainsFirstAfterAllTerminalNotifications()
    {
        var result = ObserveShutdown(true);
        await Assert.That(result.FirstErrorPreserved).IsTrue();
        await Assert.That(result.QueueGateReleased).IsTrue();
        await Assert.That(result.AllOperationsCanceled).IsTrue();
        await Assert.That(result.AllTimersStopped).IsTrue();
        await Assert.That(result.AbortHandlers).IsEqualTo(ExpectedAbortCount);
        await Assert.That(result.Finished).IsTrue();
    }

    /// <summary>Stopping a timer removes its actual registry identity without calling application Equals.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task TimerRemovalUsesIdentityWithoutApplicationEquality()
    {
        var dispatcher = new Dispatcher();
        var retained = new EqualityTimer(dispatcher, false);
        var removed = new EqualityTimer(dispatcher, true);
        retained.Start();
        removed.Start();
        removed.Stop();
        var retainedRegistered = IsRegistered(dispatcher, retained);
        var removedRegistered = IsRegistered(dispatcher, removed);
        retained.Stop();
        await Assert.That(retainedRegistered).IsTrue();
        await Assert.That(removedRegistered).IsFalse();
        await Assert.That(retained.EqualityCalls).IsEqualTo(0);
        await Assert.That(removed.EqualityCalls).IsEqualTo(0);
    }

    /// <summary>A private pending-operation notification cannot leave a stopped timer registered after failure.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task TimerStopCleansPendingBeforeAbortFailure()
    {
        var result = ObserveTimerStop(false);
        await Assert.That(result.ErrorPreserved).IsTrue();
        await Assert.That(result.PendingCleared).IsTrue();
        await Assert.That(result.Canceled).IsTrue();
        await Assert.That(result.Enabled).IsFalse();
        await Assert.That(result.Registered).IsFalse();
    }

    /// <summary>Private pending-operation reentry may restart the timer without an obsolete outer unregister.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task TimerStopPreservesNestedStopStartWinnerAfterFailure()
    {
        var result = ObserveTimerStop(true);
        await Assert.That(result.ErrorPreserved).IsTrue();
        await Assert.That(result.PendingCleared).IsTrue();
        await Assert.That(result.Canceled).IsTrue();
        await Assert.That(result.Enabled).IsTrue();
        await Assert.That(result.Registered).IsTrue();
    }

    /// <summary>Exercises ordinary, delayed and private timer-operation cancellation in one shutdown.</summary>
    /// <param name="failStarted">Whether ShutdownStarted supplies the first error.</param>
    /// <returns>The completed phase observations.</returns>
    private static ShutdownObservation ObserveShutdown(bool failStarted)
    {
        var dispatcher = new Dispatcher();
        var first = new InvalidOperationException("first shutdown error");
        var operation = dispatcher.InvokeAsync(static () => { });
        var delayed = dispatcher.Schedule(static () => { }, DispatcherPriority.Normal, dispatcher.Timestamp + TimeSpan.FromHours(1).Ticks);
        var timer = new DispatcherTimer(DispatcherPriority.Normal, dispatcher);
        var otherTimer = new DispatcherTimer(DispatcherPriority.Normal, dispatcher);
        var timerOperation = new DispatcherOperation(dispatcher, static () => { }, DispatcherPriority.Normal, false);
        timer.Start();
        otherTimer.Start();
        PendingField.SetValue(timer, timerOperation);
        var abortHandlers = 0;
        var queueGateReleased = false;
        operation.Aborted += (_, _) =>
        {
            abortHandlers++;
            queueGateReleased = CanReachShutdownQueue(dispatcher);
            throw new InvalidOperationException("later abort");
        };
        delayed.Aborted += (_, _) =>
        {
            abortHandlers++;
            throw new InvalidOperationException("later delayed abort");
        };
        timerOperation.Aborted += (_, _) =>
        {
            abortHandlers++;
            throw new InvalidOperationException("later timer abort");
        };
        if (failStarted)
        {
            dispatcher.ShutdownStarted += (_, _) => throw first;
        }

        var finishedHandler = false;
        dispatcher.ShutdownFinished += (_, _) =>
        {
            finishedHandler = true;

            // WPF raises ShutdownFinished before marking shutdown finished and draining the queue.
            throw failStarted ? new InvalidOperationException("later finished error") : first;
        };
        var observed = CaptureException(dispatcher.InvokeShutdown);
        dispatcher.InvokeShutdown();
        return new(
            ReferenceEquals(first, observed),
            queueGateReleased,
            operation.Task.IsCanceled && delayed.Task.IsCanceled && timerOperation.Task.IsCanceled,
            !timer.IsEnabled && !otherTimer.IsEnabled,
            abortHandlers,
            dispatcher.HasShutdownFinished && finishedHandler);
    }

    /// <summary>Verifies another thread can acquire the queue gate while a terminal handler is executing.</summary>
    /// <param name="dispatcher">The shutting-down dispatcher.</param>
    /// <returns>Whether posting returned canceled operations without blocking or invoking callbacks.</returns>
    private static bool CanReachShutdownQueue(Dispatcher dispatcher)
    {
        var rejected = false;
        var worker = new Thread(() =>
        {
            var invoked = false;
            var action = dispatcher.InvokeAsync((Action)(() => invoked = true));
            var function = dispatcher.InvokeAsync((Func<bool>)(() => invoked = true));
            rejected = action.Status == DispatcherOperationStatus.Aborted
                && function.Status == DispatcherOperationStatus.Aborted
                && action.Task.IsCanceled
                && function.Task.IsCanceled
                && !invoked;
        }) { IsBackground = true };
        worker.Start();
        return worker.Join(TimeSpan.FromSeconds(TimeoutSeconds)) && rejected;
    }

    /// <summary>Uses only own private timer state to expose a future operation-notification integration boundary.</summary>
    /// <param name="restart">Whether a handler performs a nested Stop/Start before throwing.</param>
    /// <returns>The timer and original-exception observations.</returns>
    private static TimerObservation ObserveTimerStop(bool restart)
    {
        var dispatcher = new Dispatcher();
        var timer = new DispatcherTimer(DispatcherPriority.Normal, dispatcher);
        var operation = new DispatcherOperation(dispatcher, static () => { }, DispatcherPriority.Normal, false);
        var first = new InvalidOperationException("timer abort handler");
        timer.Start();
        PendingField.SetValue(timer, operation);
        operation.Aborted += (_, _) =>
        {
            if (restart)
            {
                timer.Stop();
                timer.Start();
            }

            throw first;
        };
        var observed = CaptureException(timer.Stop);
        var result = new TimerObservation(
            ReferenceEquals(first, observed),
            !ReferenceEquals(PendingField.GetValue(timer), operation),
            operation.Task.IsCanceled,
            timer.IsEnabled,
            IsRegistered(dispatcher, timer));
        timer.Stop();
        return result;
    }

    /// <summary>Checks registry membership by identity rather than application equality.</summary>
    /// <param name="dispatcher">The owning dispatcher.</param>
    /// <param name="timer">The requested identity.</param>
    /// <returns>Whether that exact timer is registered.</returns>
    private static bool IsRegistered(Dispatcher dispatcher, DispatcherTimer timer)
    {
        foreach (var candidate in (IReadOnlyList<DispatcherTimer>)TimersField.GetValue(dispatcher)!)
        {
            if (ReferenceEquals(candidate, timer))
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>Returns the actual first error without wrapping it.</summary>
    /// <param name="action">The operation to observe.</param>
    /// <returns>The original exception, or null.</returns>
    private static Exception? CaptureException(Action action)
    {
        try
        {
            action();
            return null;
        }
        catch (Exception exception)
        {
            return exception;
        }
    }

    /// <summary>Records completed shutdown behavior.</summary>
    /// <param name="FirstErrorPreserved">Whether the original exception survived.</param>
    /// <param name="QueueGateReleased">Whether foreign posting acquired the queue gate.</param>
    /// <param name="AllOperationsCanceled">Whether all operation tasks were canceled.</param>
    /// <param name="AllTimersStopped">Whether both timers stopped.</param>
    /// <param name="AbortHandlers">The number of distinct abort notifications.</param>
    /// <param name="Finished">Whether the final phase and state completed.</param>
    private readonly record struct ShutdownObservation(bool FirstErrorPreserved, bool QueueGateReleased, bool AllOperationsCanceled, bool AllTimersStopped, int AbortHandlers, bool Finished);

    /// <summary>Records timer-stop cleanup and reentrant ownership.</summary>
    /// <param name="ErrorPreserved">Whether the original exception survived.</param>
    /// <param name="PendingCleared">Whether the pending slot was cleared before notification.</param>
    /// <param name="Canceled">Whether the operation task was canceled.</param>
    /// <param name="Enabled">Whether the timer remains enabled.</param>
    /// <param name="Registered">Whether the actual timer identity remains registered.</param>
    private readonly record struct TimerObservation(bool ErrorPreserved, bool PendingCleared, bool Canceled, bool Enabled, bool Registered);

    /// <summary>Would make value-based registry removal either remove the wrong timer or throw.</summary>
    /// <param name="dispatcher">The owning dispatcher.</param>
    /// <param name="throwOnEquality">Whether unexpected equality must throw.</param>
    private sealed class EqualityTimer(Dispatcher dispatcher, bool throwOnEquality) : DispatcherTimer(DispatcherPriority.Normal, dispatcher)
    {
        /// <summary>Gets the number of unwanted application equality callbacks.</summary>
        internal int EqualityCalls { get; private set; }

        /// <inheritdoc/>
        public override bool Equals(object? obj)
        {
            EqualityCalls++;
            return !throwOnEquality || RejectEquality();
        }

        /// <inheritdoc/>
        public override int GetHashCode() => RuntimeHelpers.GetHashCode(this);

        /// <summary>Fails if the registry invokes the adversarial equality implementation.</summary>
        /// <returns>Never returns normally.</returns>
        private static bool RejectEquality() => throw new InvalidOperationException("Timer equality must not run under the queue gate.");
    }
}
