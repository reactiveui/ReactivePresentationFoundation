// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Threading;

namespace RPF.WindowsBase.Tests;

/// <summary>Verifies observable legacy callback failures and task-only asynchronous faults.</summary>
public sealed class DispatcherUnhandledExceptionTests
{
    /// <summary>Defines the failure identity used by the owner-thread routing scenarios.</summary>
    private const string FailureMessage = "Expected dispatcher callback failure.";

    /// <summary>Defines the deterministic timer cadence in milliseconds.</summary>
    private const int TickMilliseconds = 20;

    /// <summary>Defines the expected timer failure count after two due intervals.</summary>
    private const int ExpectedTicks = 2;

    /// <summary>Legacy failures reach both events and propagate when no handler accepts them.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task UnhandledLegacyFailurePublishesEventsAndPropagates()
    {
        var dispatcher = new Dispatcher();
        var expected = new InvalidOperationException(FailureMessage);
        var events = new List<string>();
        Exception? filtered = null;
        Exception? published = null;
        Dispatcher? eventDispatcher = null;
        object? eventSender = null;
        var ownerThread = false;
        dispatcher.UnhandledExceptionFilter += (_, args) =>
        {
            events.Add("filter");
            filtered = args.Exception;
        };
        dispatcher.UnhandledException += (sender, args) =>
        {
            events.Add("unhandled");
            published = args.Exception;
            eventDispatcher = args.Dispatcher;
            eventSender = sender;
            ownerThread = dispatcher.CheckAccess();
        };
        var operation = dispatcher.BeginInvoke(() => throw expected);
        Exception? propagated = null;
        try
        {
            dispatcher.Pump();
        }
        catch (InvalidOperationException exception)
        {
            propagated = exception;
        }

        await Assert.That(events).IsEquivalentTo(["filter", "unhandled"], TUnit.Assertions.Enums.CollectionOrdering.Matching);
        await Assert.That(ReferenceEquals(filtered, expected)).IsTrue();
        await Assert.That(ReferenceEquals(published, expected)).IsTrue();
        await Assert.That(ReferenceEquals(propagated, expected)).IsTrue();
        await Assert.That(ReferenceEquals(eventDispatcher, dispatcher)).IsTrue();
        await Assert.That(ReferenceEquals(eventSender, dispatcher)).IsTrue();
        await Assert.That(ownerThread).IsTrue();
        await Assert.That(operation.Status).IsEqualTo(DispatcherOperationStatus.Completed);
        await Assert.That(ReferenceEquals(operation.Task.Exception?.InnerException, expected)).IsTrue();
    }

    /// <summary>Accepting a legacy failure lets later queued work complete during the same pump.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task HandledLegacyFailureContinuesQueuedWork()
    {
        var dispatcher = new Dispatcher();
        var expected = new InvalidOperationException(FailureMessage);
        Exception? published = null;
        var completed = false;
        dispatcher.UnhandledException += (_, args) =>
        {
            published = args.Exception;
            args.Handled = true;
        };
        var failed = dispatcher.BeginInvoke(() => throw expected);
        var later = dispatcher.BeginInvoke(() => completed = true);
        dispatcher.Pump();
        await Assert.That(ReferenceEquals(published, expected)).IsTrue();
        await Assert.That(completed).IsTrue();
        await Assert.That(failed.Task.IsFaulted).IsTrue();
        await Assert.That(failed.Task.Exception?.InnerException).IsSameReferenceAs(expected);
        await Assert.That(later.Task.IsCompletedSuccessfully).IsTrue();
    }

    /// <summary>A filter refusal overrides later subscribers that request catching the same failure.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task FilterCanDeclineDispatcherHandling()
    {
        var dispatcher = new Dispatcher();
        var expected = new InvalidOperationException(FailureMessage);
        var handlingCalls = 0;
        var laterCompleted = false;
        var refusalPreserved = false;
        dispatcher.UnhandledExceptionFilter += static (_, args) => args.RequestCatch = false;
        dispatcher.UnhandledExceptionFilter += (_, args) =>
        {
            args.RequestCatch = true;
            refusalPreserved = !args.RequestCatch;
        };
        dispatcher.UnhandledException += (_, args) =>
        {
            handlingCalls++;
            args.Handled = true;
        };
        var failed = dispatcher.BeginInvoke(() => throw expected);
        _ = dispatcher.BeginInvoke(() => laterCompleted = true);
        Exception? propagated = null;
        try
        {
            dispatcher.Pump();
        }
        catch (InvalidOperationException exception)
        {
            propagated = exception;
        }

        var completedBeforeSecondPump = laterCompleted;
        dispatcher.Pump();
        await Assert.That(ReferenceEquals(propagated, expected)).IsTrue();
        await Assert.That(handlingCalls).IsEqualTo(0);
        await Assert.That(refusalPreserved).IsTrue();
        await Assert.That(completedBeforeSecondPump).IsFalse();
        await Assert.That(laterCompleted).IsTrue();
        await Assert.That(failed.Task.Exception?.InnerException).IsSameReferenceAs(expected);
    }

    /// <summary>InvokeAsync exposes callback failure through its task without legacy exception events.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task AsyncFailureRemainsObservableThroughPublicTask()
    {
        var dispatcher = new Dispatcher();
        var expected = new InvalidOperationException(FailureMessage);
        var eventCalls = 0;
        dispatcher.UnhandledExceptionFilter += (_, _) => eventCalls++;
        dispatcher.UnhandledException += (_, _) => eventCalls++;
        var operation = dispatcher.InvokeAsync(() => throw expected);
        dispatcher.Pump();
        await Assert.That(eventCalls).IsEqualTo(0);
        await Assert.That(operation.Status).IsEqualTo(DispatcherOperationStatus.Completed);
        await Assert.That(ReferenceEquals(operation.Task.Exception?.InnerException, expected)).IsTrue();
        await Assert.That(async () => await operation.Task).Throws<InvalidOperationException>();
    }

    /// <summary>Handled timer failures are observable on every due interval and keep recurring.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task TimerFailuresAreObservableAndDoNotPreventRearming()
    {
        var time = new ManualTime();
        var dispatcher = new Dispatcher(time);
        var expected = new InvalidOperationException(FailureMessage);
        var published = new List<Exception>();
        var ticks = 0;
        dispatcher.UnhandledException += (_, args) =>
        {
            published.Add(args.Exception);
            args.Handled = true;
        };
        var timer = new DispatcherTimer(DispatcherPriority.Render, dispatcher) { Interval = TimeSpan.FromMilliseconds(TickMilliseconds) };
        timer.Tick += (_, _) =>
        {
            ticks++;
            throw expected;
        };
        timer.Start();
        time.Advance(timer.Interval);
        dispatcher.Pump();
        time.Advance(timer.Interval);
        dispatcher.Pump();
        var enabled = timer.IsEnabled;
        timer.Stop();
        dispatcher.InvokeShutdown();
        await Assert.That(ticks).IsEqualTo(ExpectedTicks);
        await Assert.That(published.Count).IsEqualTo(ExpectedTicks);
        await Assert.That(ReferenceEquals(published[0], expected)).IsTrue();
        await Assert.That(ReferenceEquals(published[1], expected)).IsTrue();
        await Assert.That(enabled).IsTrue();
    }

    /// <summary>Supplies monotonic time without background timer callbacks.</summary>
    private sealed class ManualTime : TimeProvider
    {
        /// <summary>Stores elapsed time in TimeSpan ticks.</summary>
        private long _ticks;

        /// <summary>Gets the timestamp units per second.</summary>
        public override long TimestampFrequency => TimeSpan.TicksPerSecond;

        /// <summary>Reads the current manually advanced timestamp.</summary>
        /// <returns>The elapsed tick count.</returns>
        public override long GetTimestamp() => _ticks;

        /// <summary>Advances time by one deterministic timer interval.</summary>
        /// <param name="elapsed">The interval to advance.</param>
        internal void Advance(TimeSpan elapsed) => _ticks += elapsed.Ticks;
    }
}
