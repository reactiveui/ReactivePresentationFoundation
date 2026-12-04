// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Reflection;
using System.Windows;
using HandleOptions = System.Windows.BaseCompatibilityPreferences.HandleDispatcherRequestProcessingFailureOptions;

namespace RPF.WindowsBase.Tests;

/// <summary>Verifies where the dispatcher reads the synchronization-context switches and how the context behaves under each of them.</summary>
[NotInParallel]
public sealed class DispatcherSynchronizationContextSwitchTests
{
    /// <summary>The Win32 result of a wait that timed out.</summary>
    private const int WaitTimeoutResult = 258;

    /// <summary>A short wait in milliseconds.</summary>
    private const int ShortWaitMilliseconds = 10;

    /// <summary>The number of failures that exceeds the retained log size.</summary>
    private const int ManyFailures = 1105;

    /// <summary>The number of operations the priority test queues.</summary>
    private const int ThreeOperations = 3;

    /// <summary>The text an operation that was queued before the send records.</summary>
    private const string QueuedText = "queued";

    /// <summary>The name of the failed request that the failure tests report.</summary>
    private const string PostMessageName = "PostMessage";

    /// <summary>Reads the priority a context was created with.</summary>
    private static readonly FieldInfo PriorityField = typeof(DispatcherSynchronizationContext).GetField("_priority", BindingFlags.Instance | BindingFlags.NonPublic)!;

    /// <summary>An operation runs under a context that carries its own priority, and every operation gets its own instance.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task OperationsRunUnderAContextCarryingTheirPriority()
    {
        ResetCompatibilityPreferences();
        var dispatcher = new Dispatcher();
        var seen = new List<SynchronizationContext?>();
        _ = dispatcher.BeginInvoke(() => seen.Add(SynchronizationContext.Current), DispatcherPriority.Background);
        _ = dispatcher.BeginInvoke(() => seen.Add(SynchronizationContext.Current), DispatcherPriority.Background);
        _ = dispatcher.BeginInvoke(() => seen.Add(SynchronizationContext.Current), DispatcherPriority.Normal);
        dispatcher.Pump();
        ResetCompatibilityPreferences();
        await Assert.That(seen.Count).IsEqualTo(ThreeOperations);
        await Assert.That(PriorityOf(seen[0])).IsEqualTo(DispatcherPriority.Normal);
        await Assert.That(PriorityOf(seen[1])).IsEqualTo(DispatcherPriority.Background);
        await Assert.That(PriorityOf(seen[2])).IsEqualTo(DispatcherPriority.Background);
        await Assert.That(ReferenceEquals(seen[1], seen[2])).IsFalse();
    }

    /// <summary>The previous synchronization context is restored after an operation.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task OperationRestoresThePreviousContext()
    {
        ResetCompatibilityPreferences();
        var dispatcher = new Dispatcher();
        var marker = new SynchronizationContext();
        var previous = SynchronizationContext.Current;
        SynchronizationContext.SetSynchronizationContext(marker);
        try
        {
            _ = dispatcher.BeginInvoke(static () => { });
            dispatcher.Pump();
            await Assert.That(SynchronizationContext.Current).IsSameReferenceAs(marker);
        }
        finally
        {
            SynchronizationContext.SetSynchronizationContext(previous);
            ResetCompatibilityPreferences();
        }
    }

    /// <summary>With priority flow off every operation runs under a normal-priority context.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task FlowSwitchOffGivesNormalPriorityContexts()
    {
        ResetCompatibilityPreferences();
        BaseCompatibilityPreferences.FlowDispatcherSynchronizationContextPriority = false;
        try
        {
            var dispatcher = new Dispatcher();
            SynchronizationContext? seen = null;
            _ = dispatcher.BeginInvoke(() => seen = SynchronizationContext.Current, DispatcherPriority.Background);
            dispatcher.Pump();
            var copy = new DispatcherSynchronizationContext(dispatcher, DispatcherPriority.Background).CreateCopy();
            await Assert.That(PriorityOf(seen)).IsEqualTo(DispatcherPriority.Normal);
            await Assert.That(PriorityOf(copy)).IsEqualTo(DispatcherPriority.Normal);
        }
        finally
        {
            ResetCompatibilityPreferences();
        }
    }

    /// <summary>With reuse on every operation runs under the dispatcher's one shared context, and a copy is the same instance.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ReuseSwitchOnSharesOneContext()
    {
        ResetCompatibilityPreferences();
        BaseCompatibilityPreferences.ReuseDispatcherSynchronizationContextInstance = true;
        try
        {
            var dispatcher = new Dispatcher();
            var seen = new List<SynchronizationContext?>();
            _ = dispatcher.BeginInvoke(() => seen.Add(SynchronizationContext.Current), DispatcherPriority.Background);
            _ = dispatcher.BeginInvoke(() => seen.Add(SynchronizationContext.Current), DispatcherPriority.Normal);
            dispatcher.Pump();
            var context = new DispatcherSynchronizationContext(dispatcher);
            await Assert.That(seen[0]).IsSameReferenceAs(seen[1]);
            await Assert.That(seen[0]).IsSameReferenceAs(dispatcher.DefaultSynchronizationContext);
            await Assert.That(context.CreateCopy()).IsSameReferenceAs(context);
        }
        finally
        {
            ResetCompatibilityPreferences();
        }
    }

    /// <summary>By default a copy is a new context that keeps the priority.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task CreateCopyKeepsThePriorityByDefault()
    {
        ResetCompatibilityPreferences();
        try
        {
            var context = new DispatcherSynchronizationContext(new Dispatcher(), DispatcherPriority.Background);
            var copy = context.CreateCopy();
            await Assert.That(copy).IsNotSameReferenceAs(context);
            await Assert.That(copy).IsTypeOf<DispatcherSynchronizationContext>();
            await Assert.That(PriorityOf(copy)).IsEqualTo(DispatcherPriority.Background);
        }
        finally
        {
            ResetCompatibilityPreferences();
        }
    }

    /// <summary>The first read of any switch seals the three switches and a later change is rejected.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task RunningAnOperationSealsTheSwitches()
    {
        ResetCompatibilityPreferences();
        try
        {
            var dispatcher = new Dispatcher();
            BaseCompatibilityPreferences.FlowDispatcherSynchronizationContextPriority = false;
            _ = dispatcher.BeginInvoke(static () => { });
            dispatcher.Pump();
            var failure = Capture(static () => BaseCompatibilityPreferences.ReuseDispatcherSynchronizationContextInstance = true);
            await Assert.That(failure).IsTypeOf<InvalidOperationException>();
            await Assert.That(BaseCompatibilityPreferences.FlowDispatcherSynchronizationContextPriority).IsFalse();
        }
        finally
        {
            ResetCompatibilityPreferences();
        }
    }

    /// <summary>With inline send on, a send on the dispatcher thread runs at once under a send-priority context.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task InlineSendRunsBeforeQueuedWork()
    {
        ResetCompatibilityPreferences();
        try
        {
            var dispatcher = new Dispatcher();
            var order = new List<string>();
            SynchronizationContext? inside = null;
            _ = dispatcher.BeginInvoke(() => order.Add(QueuedText), DispatcherPriority.Normal);
            new DispatcherSynchronizationContext(dispatcher, DispatcherPriority.Background).Send(
                _ =>
                {
                    order.Add("sent");
                    inside = SynchronizationContext.Current;
                },
                null);
            dispatcher.Pump();
            await Assert.That(order).IsEquivalentTo(["sent", QueuedText], TUnit.Assertions.Enums.CollectionOrdering.Matching);
            await Assert.That(PriorityOf(inside)).IsEqualTo(DispatcherPriority.Send);
        }
        finally
        {
            ResetCompatibilityPreferences();
        }
    }

    /// <summary>With inline send off, a send on the dispatcher thread goes through the queue at the context priority.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task InlineSendOffQueuesAtTheContextPriority()
    {
        ResetCompatibilityPreferences();
        BaseCompatibilityPreferences.InlineDispatcherSynchronizationContextSend = false;
        try
        {
            var dispatcher = new Dispatcher();
            var order = new List<string>();
            _ = dispatcher.BeginInvoke(() => order.Add(QueuedText), DispatcherPriority.Normal);
            new DispatcherSynchronizationContext(dispatcher, DispatcherPriority.Background).Send(static _ => { }, null);
            order.Add("returned");
            dispatcher.Pump();
            await Assert.That(order).IsEquivalentTo([QueuedText, "returned"], TUnit.Assertions.Enums.CollectionOrdering.Matching);
        }
        finally
        {
            ResetCompatibilityPreferences();
        }
    }

    /// <summary>A posted callback runs at the context priority and its failure reaches the dispatcher exception route.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task PostRoutesFailuresToTheDispatcher()
    {
        ResetCompatibilityPreferences();
        try
        {
            var dispatcher = new Dispatcher();
            var routed = 0;
            dispatcher.UnhandledException += (_, args) =>
            {
                routed++;
                args.Handled = true;
            };
            new DispatcherSynchronizationContext(dispatcher).Post(static _ => throw new InvalidOperationException("post"), null);
            dispatcher.Pump();
            await Assert.That(routed).IsEqualTo(1);
        }
        finally
        {
            ResetCompatibilityPreferences();
        }
    }

    /// <summary>A wait returns the index of a signaled handle both with processing enabled and while it is disabled.</summary>
    /// <param name="disabled">Whether processing is disabled during the wait.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task WaitReturnsTheSignaledHandle(bool disabled)
    {
        ResetCompatibilityPreferences();
        try
        {
            var dispatcher = new Dispatcher();
            var context = new DispatcherSynchronizationContext(dispatcher);
            using var signaled = new ManualResetEvent(true);
            using var unsignaled = new ManualResetEvent(false);
            IntPtr[] handles = [RawHandle(unsignaled), RawHandle(signaled)];
            var scope = disabled ? dispatcher.DisableProcessing() : default;
            int signaledIndex;
            int timedOut;
            try
            {
                signaledIndex = context.Wait(handles, false, ShortWaitMilliseconds);
                timedOut = context.Wait([handles[0]], false, ShortWaitMilliseconds);
            }
            finally
            {
                scope.Dispose();
            }

            await Assert.That(signaledIndex).IsEqualTo(1);
            await Assert.That(timedOut).IsEqualTo(WaitTimeoutResult);
        }
        finally
        {
            ResetCompatibilityPreferences();
        }
    }

    /// <summary>The Continue option records the failure and keeps going.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ContinueRecordsTheFailure()
    {
        ResetCompatibilityPreferences();
        var dispatcher = new Dispatcher();
        dispatcher.OnRequestProcessingFailure(PostMessageName);
        await Assert.That(dispatcher.HasRequestProcessingFailed).IsTrue();
        await Assert.That(dispatcher.RequestProcessingFailures.Count).IsEqualTo(1);
        await Assert.That(dispatcher.RequestProcessingFailures[0]).Contains("PostMessage failed");
    }

    /// <summary>The Throw option raises the framework message after recording the failure.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ThrowRaisesAnInvalidOperationException()
    {
        ResetCompatibilityPreferences();
        BaseCompatibilityPreferences.HandleDispatcherRequestProcessingFailure = HandleOptions.Throw;
        try
        {
            var dispatcher = new Dispatcher();
            var failure = Capture(() => dispatcher.OnRequestProcessingFailure("SetTimer"));
            await Assert.That(failure).IsTypeOf<InvalidOperationException>();
            await Assert.That(dispatcher.HasRequestProcessingFailed).IsTrue();
        }
        finally
        {
            ResetCompatibilityPreferences();
        }
    }

    /// <summary>The Reset option clears the outstanding wake request so that another request is made when needed.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ResetClearsTheOutstandingWakeRequest()
    {
        ResetCompatibilityPreferences();
        BaseCompatibilityPreferences.HandleDispatcherRequestProcessingFailure = HandleOptions.Reset;
        try
        {
            var dispatcher = new Dispatcher();
            typeof(Dispatcher).GetField("_wakeRequested", BindingFlags.Instance | BindingFlags.NonPublic)!.SetValue(dispatcher, true);
            var before = dispatcher.IsWakeRequested;
            dispatcher.OnRequestProcessingFailure(PostMessageName);
            await Assert.That(before).IsTrue();
            await Assert.That(dispatcher.IsWakeRequested).IsFalse();
        }
        finally
        {
            ResetCompatibilityPreferences();
        }
    }

    /// <summary>The failure log keeps the earliest and latest entries and marks the gap.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task FailureLogIsTrimmed()
    {
        ResetCompatibilityPreferences();
        var dispatcher = new Dispatcher();
        for (var index = 0; index < ManyFailures; index++)
        {
            dispatcher.OnRequestProcessingFailure(PostMessageName);
        }

        await Assert.That(dispatcher.RequestProcessingFailures.Count).IsLessThan(ManyFailures);
        await Assert.That(dispatcher.RequestProcessingFailures).Contains("... entries removed to conserve memory ...");
    }

    /// <summary>Reads the priority a dispatcher context carries.</summary>
    /// <param name="context">The context.</param>
    /// <returns>The priority, or invalid when the context is not a dispatcher context.</returns>
    private static DispatcherPriority PriorityOf(SynchronizationContext? context) =>
        context is DispatcherSynchronizationContext ? (DispatcherPriority)PriorityField.GetValue(context)! : DispatcherPriority.Invalid;

    /// <summary>Gets the native handle of a wait handle that the caller keeps alive for the duration of the test.</summary>
    /// <param name="handle">The wait handle.</param>
    /// <returns>The native handle.</returns>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Usage", "SST2484", Justification = "DispatcherSynchronizationContext.Wait takes raw handles by contract, and the tests own and outlive them.")]
    private static IntPtr RawHandle(WaitHandle handle) => handle.SafeWaitHandle.DangerousGetHandle();

    /// <summary>Runs an action and returns the exception it throws, or null.</summary>
    /// <param name="action">The operation to run.</param>
    /// <returns>The exception thrown by the action, or null.</returns>
    private static Exception? Capture(Action action)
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

    /// <summary>Returns the process-wide compatibility preferences to their defaults and clears the seal.</summary>
    private static void ResetCompatibilityPreferences()
    {
        typeof(BaseCompatibilityPreferences).GetField("_isSealed", BindingFlags.NonPublic | BindingFlags.Static)!.SetValue(null, false);
        BaseCompatibilityPreferences.ReuseDispatcherSynchronizationContextInstance = false;
        BaseCompatibilityPreferences.FlowDispatcherSynchronizationContextPriority = true;
        BaseCompatibilityPreferences.InlineDispatcherSynchronizationContextSend = true;
        BaseCompatibilityPreferences.HandleDispatcherRequestProcessingFailure = HandleOptions.Continue;
    }
}
