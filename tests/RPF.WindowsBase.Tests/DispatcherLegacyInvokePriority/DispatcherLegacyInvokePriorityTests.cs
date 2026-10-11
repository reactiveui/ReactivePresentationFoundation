// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Reflection;
using System.Windows.Threading;

namespace RPF.WindowsBase.Tests;

/// <summary>Checks the scheduling priority, ordering and legacy exception route of the argument-only and timeout Dispatcher.Invoke overloads.</summary>
public sealed class DispatcherLegacyInvokePriorityTests
{
    /// <summary>The marker recorded by queued background-priority work.</summary>
    private const string QueuedBackground = "queued-background";

    /// <summary>The marker recorded by queued normal-priority work.</summary>
    private const string QueuedNormal = "queued-normal";

    /// <summary>The marker recorded by queued send-priority work.</summary>
    private const string QueuedSend = "queued-send";

    /// <summary>The marker recorded by normal-priority work queued before an invocation in the zero and timeout fixtures.</summary>
    private const string QueuedMarker = "queued";

    /// <summary>The marker recorded by the invoked callback.</summary>
    private const string InvokedMarker = "invoke";

    /// <summary>The marker recorded by the callback that runs under an infinite timeout.</summary>
    private const string InfiniteMarker = "infinite";

    /// <summary>The marker recorded by the callback that runs under a negative owner timeout.</summary>
    private const string NegativeMarker = "negative";

    /// <summary>The marker recorded by the callback that a foreign caller invokes.</summary>
    private const string ForeignMarker = "foreign";

    /// <summary>The value returned by the send-priority invocation made while processing is disabled.</summary>
    private const int DisabledSendValue = 3;

    /// <summary>The marker recorded by the argument-only overload.</summary>
    private const string DefaultMarker = "default";

    /// <summary>The marker recorded after the argument-only overload returns.</summary>
    private const string DefaultReturnedMarker = "default-returned";

    /// <summary>The marker recorded by the explicit normal-priority overload.</summary>
    private const string ExplicitMarker = "explicit";

    /// <summary>The marker recorded after the explicit normal-priority overload returns.</summary>
    private const string ExplicitReturnedMarker = "explicit-returned";

    /// <summary>The marker recorded by the explicit send-priority overload.</summary>
    private const string SendMarker = "send";

    /// <summary>The marker recorded by owner-thread background work queued before a foreign caller.</summary>
    private const string OwnerBackgroundMarker = "owner-background";

    /// <summary>The marker recorded by owner-thread normal work queued before a foreign caller.</summary>
    private const string OwnerNormalMarker = "owner-normal";

    /// <summary>The marker recorded by owner-thread send work queued before a foreign caller.</summary>
    private const string OwnerSendMarker = "owner-send";

    /// <summary>The marker recorded when the outer queued callback starts.</summary>
    private const string OuterStartMarker = "outer-start";

    /// <summary>The marker recorded when the outer queued callback finishes.</summary>
    private const string OuterEndMarker = "outer-end";

    /// <summary>The marker recorded by the nested invocation.</summary>
    private const string InnerMarker = "inner";

    /// <summary>The marker recorded by work queued after the outer callback.</summary>
    private const string AfterMarker = "after";

    /// <summary>The default-priority invocation runs after pending send and normal work and before pending background work.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task DefaultInvokeQueuesBehindPendingSendAndNormalWork()
    {
        var result = DispatcherLegacyInvokePriorityFixture.RunOnOwner(static dispatcher =>
        {
            var calls = new List<string>();
            _ = dispatcher.BeginInvoke(DispatcherPriority.Background, (Delegate)new Action(() => calls.Add(QueuedBackground)));
            _ = dispatcher.BeginInvoke(DispatcherPriority.Normal, (Delegate)new Action(() => calls.Add(QueuedNormal)));
            _ = dispatcher.BeginInvoke(DispatcherPriority.Send, (Delegate)new Action(() => calls.Add(QueuedSend)));
            var value = dispatcher.Invoke((Delegate)new Action(() => calls.Add(InvokedMarker)));
            var duringInvoke = calls.ToArray();
            dispatcher.Pump();
            return (DuringInvoke: duringInvoke, Final: calls.ToArray(), Result: value);
        });
        await Assert.That(result.DuringInvoke).IsEquivalentTo([QueuedSend, QueuedNormal, InvokedMarker], TUnit.Assertions.Enums.CollectionOrdering.Matching);
        await Assert.That(result.Final).IsEquivalentTo([QueuedSend, QueuedNormal, InvokedMarker, QueuedBackground], TUnit.Assertions.Enums.CollectionOrdering.Matching);
        await Assert.That(result.Result).IsNull();
    }

    /// <summary>The argument-only overload orders work exactly like an explicit normal-priority invocation.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task DefaultInvokeMatchesExplicitNormalPriority()
    {
        var result = DispatcherLegacyInvokePriorityFixture.RunOnOwner(static dispatcher =>
        {
            var defaultCalls = new List<string>();
            _ = dispatcher.BeginInvoke(DispatcherPriority.Normal, (Delegate)new Action(() => defaultCalls.Add(QueuedMarker)));
            _ = dispatcher.Invoke((Delegate)new Action(() => defaultCalls.Add(DefaultMarker)));
            defaultCalls.Add(DefaultReturnedMarker);
            var explicitCalls = new List<string>();
            _ = dispatcher.BeginInvoke(DispatcherPriority.Normal, (Delegate)new Action(() => explicitCalls.Add(QueuedMarker)));
            _ = dispatcher.Invoke((Delegate)new Action(() => explicitCalls.Add(ExplicitMarker)), DispatcherPriority.Normal);
            explicitCalls.Add(ExplicitReturnedMarker);
            dispatcher.Pump();
            return (Default: defaultCalls.ToArray(), Explicit: explicitCalls.ToArray());
        });
        await Assert.That(result.Default).IsEquivalentTo([QueuedMarker, DefaultMarker, DefaultReturnedMarker], TUnit.Assertions.Enums.CollectionOrdering.Matching);
        await Assert.That(result.Explicit).IsEquivalentTo([QueuedMarker, ExplicitMarker, ExplicitReturnedMarker], TUnit.Assertions.Enums.CollectionOrdering.Matching);
    }

    /// <summary>The timeout overload waits behind pending normal work when its timeout is infinite or a negative owner duration.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task DefaultTimeoutOverloadQueuesBehindPendingNormalWork()
    {
        var result = DispatcherLegacyInvokePriorityFixture.RunOnOwner(static dispatcher =>
        {
            var infinite = new List<string>();
            var infiniteWork = new Func<string>(() =>
            {
                infinite.Add(InfiniteMarker);
                return InfiniteMarker;
            });
            _ = dispatcher.BeginInvoke(DispatcherPriority.Normal, (Delegate)new Action(() => infinite.Add(QueuedMarker)));
            var infiniteValue = dispatcher.Invoke((Delegate)infiniteWork, Timeout.InfiniteTimeSpan);
            var negative = new List<string>();
            var negativeWork = new Func<string>(() =>
            {
                negative.Add(NegativeMarker);
                return NegativeMarker;
            });
            _ = dispatcher.BeginInvoke(DispatcherPriority.Normal, (Delegate)new Action(() => negative.Add(QueuedMarker)));
            var negativeValue = dispatcher.Invoke((Delegate)negativeWork, TimeSpan.FromTicks(-1));
            return (Infinite: infinite.ToArray(), InfiniteValue: infiniteValue, Negative: negative.ToArray(), NegativeValue: negativeValue);
        });
        await Assert.That(result.Infinite).IsEquivalentTo([QueuedMarker, InfiniteMarker], TUnit.Assertions.Enums.CollectionOrdering.Matching);
        await Assert.That(result.InfiniteValue).IsEqualTo(InfiniteMarker);
        await Assert.That(result.Negative).IsEquivalentTo([QueuedMarker, NegativeMarker], TUnit.Assertions.Enums.CollectionOrdering.Matching);
        await Assert.That(result.NegativeValue).IsEqualTo(NegativeMarker);
    }

    /// <summary>A zero timeout on the default timeout overload aborts the invoked callback when it cannot start at once, and queued normal work still runs.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task DefaultZeroTimeoutAbortsInvokedCallback()
    {
        var result = DispatcherLegacyInvokePriorityFixture.RunOnOwner(static dispatcher =>
        {
            var calls = new List<string>();
            _ = dispatcher.BeginInvoke(DispatcherPriority.Normal, (Delegate)new Action(() => calls.Add(QueuedMarker)));
            var value = dispatcher.Invoke((Delegate)new Action(() => calls.Add(InvokedMarker)), TimeSpan.Zero);
            var duringInvoke = calls.ToArray();
            dispatcher.Pump();
            return (DuringInvoke: duringInvoke, Final: calls.ToArray(), Result: value);
        });
        await Assert.That(result.DuringInvoke).IsEmpty();
        await Assert.That(result.Final).IsEquivalentTo([QueuedMarker], TUnit.Assertions.Enums.CollectionOrdering.Matching);
        await Assert.That(result.Result).IsNull();
    }

    /// <summary>A default-priority invocation made from a queued normal callback runs after work already queued at normal priority.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task NestedDefaultInvokeRunsAfterPendingNormalWork()
    {
        var calls = DispatcherLegacyInvokePriorityFixture.RunOnOwner(static dispatcher =>
        {
            var observed = new List<string>();
            _ = dispatcher.BeginInvoke(DispatcherPriority.Normal, (Delegate)new Action(() =>
            {
                observed.Add(OuterStartMarker);
                _ = dispatcher.Invoke((Delegate)new Action(() => observed.Add(InnerMarker)));
                observed.Add(OuterEndMarker);
            }));
            _ = dispatcher.BeginInvoke(DispatcherPriority.Normal, (Delegate)new Action(() => observed.Add(AfterMarker)));
            dispatcher.Pump();
            return observed.ToArray();
        });
        await Assert.That(calls).IsEquivalentTo([OuterStartMarker, AfterMarker, InnerMarker, OuterEndMarker], TUnit.Assertions.Enums.CollectionOrdering.Matching);
    }

    /// <summary>The explicit send priority still runs inline on the owner ahead of pending normal work.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ExplicitSendInvokeStillRunsInlineAheadOfNormalWork()
    {
        var result = DispatcherLegacyInvokePriorityFixture.RunOnOwner(static dispatcher =>
        {
            var calls = new List<string>();
            _ = dispatcher.BeginInvoke(DispatcherPriority.Normal, (Delegate)new Action(() => calls.Add(QueuedMarker)));
            _ = dispatcher.Invoke((Delegate)new Action(() => calls.Add(SendMarker)), DispatcherPriority.Send);
            var duringInvoke = calls.ToArray();
            dispatcher.Pump();
            return (DuringInvoke: duringInvoke, Final: calls.ToArray());
        });
        await Assert.That(result.DuringInvoke).IsEquivalentTo([SendMarker], TUnit.Assertions.Enums.CollectionOrdering.Matching);
        await Assert.That(result.Final).IsEquivalentTo([SendMarker, QueuedMarker], TUnit.Assertions.Enums.CollectionOrdering.Matching);
    }

    /// <summary>A foreign default-priority invocation queues behind pending send and normal work and ahead of pending background work.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ForeignDefaultInvokeQueuesAtNormalPriority()
    {
        var result = DispatcherLegacyInvokePriorityFixture.RunOnOwner(static dispatcher =>
        {
            var calls = new List<string>();
            _ = dispatcher.BeginInvoke(DispatcherPriority.Background, (Delegate)new Action(() => calls.Add(OwnerBackgroundMarker)));
            _ = dispatcher.BeginInvoke(DispatcherPriority.Normal, (Delegate)new Action(() => calls.Add(OwnerNormalMarker)));
            _ = dispatcher.BeginInvoke(DispatcherPriority.Send, (Delegate)new Action(() => calls.Add(OwnerSendMarker)));
            using var posted = new ForeignPostObserver(dispatcher);
            var foreign = new ForeignInvocation<object?>(() => dispatcher.Invoke((Delegate)new Func<string>(() =>
            {
                calls.Add(ForeignMarker);
                return ForeignMarker;
            })));
            foreign.Start();
            posted.WaitForForeignPost();
            var value = foreign.PumpUntilComplete(dispatcher);
            dispatcher.Pump();
            return (Calls: calls.ToArray(), Value: value);
        });
        await Assert.That(result.Calls).IsEquivalentTo([OwnerSendMarker, OwnerNormalMarker, ForeignMarker, OwnerBackgroundMarker], TUnit.Assertions.Enums.CollectionOrdering.Matching);
        await Assert.That(result.Value).IsEqualTo(ForeignMarker);
    }

    /// <summary>The argument-only overload passes its arguments and returns the callback result.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task DefaultInvokePassesArgumentsAndReturnsResult()
    {
        var result = DispatcherLegacyInvokePriorityFixture.RunOnOwner(static dispatcher =>
            dispatcher.Invoke((Delegate)new Func<string, string, string>(static (left, right) => left + right), "a", "b"));
        await Assert.That(result).IsEqualTo("ab");
    }

    /// <summary>A null method is rejected on the owner and a foreign thread, naming the method parameter.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task DefaultInvokeRejectsNullMethodOnOwnerAndForeignThreads()
    {
        var result = DispatcherLegacyInvokePriorityFixture.RunOnOwner(static dispatcher =>
        {
            var owner = DispatcherLegacyInvokePriorityFixture.Capture(() => _ = dispatcher.Invoke((Delegate)null!));
            var foreign = new ForeignInvocation<object?>(() => dispatcher.Invoke((Delegate)null!));
            foreign.Start();
            var foreignFailure = DispatcherLegacyInvokePriorityFixture.Capture(() => _ = foreign.Complete());
            return (Owner: owner, Foreign: foreignFailure);
        });
        await Assert.That(result.Owner?.GetType()).IsEqualTo(typeof(ArgumentNullException));
        await Assert.That(((ArgumentNullException?)result.Owner)?.ParamName).IsEqualTo("method");
        await Assert.That(result.Foreign?.GetType()).IsEqualTo(typeof(ArgumentNullException));
        await Assert.That(((ArgumentNullException?)result.Foreign)?.ParamName).IsEqualTo("method");
    }

    /// <summary>A negative timeout is rejected on a foreign thread by the timeout overload, naming the timeout parameter.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task DefaultTimeoutOverloadRejectsNegativeForeignTimeout()
    {
        var failure = DispatcherLegacyInvokePriorityFixture.RunOnOwner(static dispatcher =>
        {
            var foreign = new ForeignInvocation<object?>(() => dispatcher.Invoke((Delegate)new Func<int>(static () => 1), TimeSpan.FromTicks(-1)));
            foreign.Start();
            return DispatcherLegacyInvokePriorityFixture.Capture(() => _ = foreign.Complete());
        });
        await Assert.That(failure?.GetType()).IsEqualTo(typeof(ArgumentOutOfRangeException));
        await Assert.That(((ArgumentOutOfRangeException?)failure)?.ParamName).IsEqualTo("timeout");
    }

    /// <summary>Unhandled failures keep WPF's legacy wrapping: direct callbacks rethrow the original exception, and other delegates throw TargetInvocationException.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task DefaultInvokeUnhandledFailuresKeepLegacyWrapping()
    {
        var result = DispatcherLegacyInvokePriorityFixture.RunOnOwner(static dispatcher =>
        {
            Delegate failingAction = new Action(static () => throw new InvalidOperationException("Unhandled action failure."));
            Delegate failingFunction = new Func<int>(static () => throw new InvalidOperationException("Unhandled function failure."));
            Delegate failingSend = new Action(static () => throw new InvalidOperationException("Unhandled send failure."));
            var action = DispatcherLegacyInvokePriorityFixture.Capture(() => _ = dispatcher.Invoke(failingAction));
            var function = DispatcherLegacyInvokePriorityFixture.Capture(() => _ = dispatcher.Invoke(failingFunction));
            var send = DispatcherLegacyInvokePriorityFixture.Capture(() => _ = dispatcher.Invoke(failingSend, DispatcherPriority.Send));
            return (Action: action, Function: function, Send: send);
        });
        await Assert.That(result.Action?.GetType()).IsEqualTo(typeof(InvalidOperationException));
        await Assert.That(result.Function?.GetType()).IsEqualTo(typeof(TargetInvocationException));
        await Assert.That(((TargetInvocationException?)result.Function)?.InnerException?.GetType()).IsEqualTo(typeof(InvalidOperationException));
        await Assert.That(result.Send?.GetType()).IsEqualTo(typeof(InvalidOperationException));
    }

    /// <summary>Handled failures return null and report the same exception shapes to the unhandled-exception event.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task DefaultInvokeHandledFailuresReturnNullAndReportLegacyWrapping()
    {
        var result = DispatcherLegacyInvokePriorityFixture.RunOnOwner(static dispatcher =>
        {
            var observed = new List<Type>();
            DispatcherUnhandledExceptionEventHandler handler = (_, args) =>
            {
                observed.Add(args.Exception.GetType());
                args.Handled = true;
            };
            dispatcher.UnhandledException += handler;
            var action = dispatcher.Invoke((Delegate)new Action(static () => throw new InvalidOperationException("Handled action failure.")));
            var function = dispatcher.Invoke((Delegate)new Func<int>(static () => throw new InvalidOperationException("Handled function failure.")));
            dispatcher.UnhandledException -= handler;
            return (Action: action, Function: function, Observed: observed.ToArray());
        });
        await Assert.That(result.Action).IsNull();
        await Assert.That(result.Function).IsNull();
        await Assert.That(result.Observed).IsEquivalentTo([typeof(InvalidOperationException), typeof(TargetInvocationException)], TUnit.Assertions.Enums.CollectionOrdering.Matching);
    }

    /// <summary>Single-argument WPF callbacks receive their argument, including null, and return their result on the owner.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task DefaultSingleArgumentCallbacksPassArgumentsAndResults()
    {
        var result = DispatcherLegacyInvokePriorityFixture.RunOnOwner(static dispatcher =>
        {
            var posted = new List<string>();
            var value = dispatcher.Invoke((Delegate)new DispatcherOperationCallback(static argument => $"got:{argument}"), "x");
            var nullValue = dispatcher.Invoke((Delegate)new DispatcherOperationCallback(static argument => argument is null ? "null" : "value"), (object?)null);
            var sent = dispatcher.Invoke((Delegate)new SendOrPostCallback(state => posted.Add((string)state!)), "sent");
            return (Value: value, NullValue: nullValue, Sent: sent, Posted: posted.ToArray());
        });
        await Assert.That(result.Value).IsEqualTo("got:x");
        await Assert.That(result.NullValue).IsEqualTo("null");
        await Assert.That(result.Sent).IsNull();
        await Assert.That(result.Posted).IsEquivalentTo(["sent"], TUnit.Assertions.Enums.CollectionOrdering.Matching);
    }

    /// <summary>A foreign single-argument callback runs on the owner and returns its result to the foreign caller.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ForeignDefaultSingleArgumentCallbackReturnsResult()
    {
        var result = DispatcherLegacyInvokePriorityFixture.RunOnOwner(static dispatcher =>
        {
            var foreign = new ForeignInvocation<object?>(() => dispatcher.Invoke((Delegate)new DispatcherOperationCallback(static argument => $"foreign:{argument}"), "q"));
            foreign.Start();
            return foreign.PumpUntilComplete(dispatcher);
        });
        await Assert.That(result).IsEqualTo("foreign:q");
    }

    /// <summary>A failing single-argument SendOrPostCallback surfaces its original exception from the owner.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task DefaultSingleArgumentCallbackFailureSurfacesRaw()
    {
        var failure = DispatcherLegacyInvokePriorityFixture.RunOnOwner(static dispatcher =>
        {
            var callback = new SendOrPostCallback(static _ => throw new InvalidOperationException("Unhandled send-or-post failure."));
            return DispatcherLegacyInvokePriorityFixture.Capture(() => _ = dispatcher.Invoke((Delegate)callback, "x"));
        });
        await Assert.That(failure?.GetType()).IsEqualTo(typeof(InvalidOperationException));
        await Assert.That(failure?.Message).IsEqualTo("Unhandled send-or-post failure.");
    }

    /// <summary>An unhandled foreign Action failure surfaces its original exception from the owner's queued operation.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ForeignDefaultInvokeActionFailureSurfacesRaw()
    {
        var result = DispatcherLegacyInvokePriorityFixture.RunOnOwner(static dispatcher =>
        {
            var foreign = new ForeignInvocation<object?>(() => dispatcher.Invoke((Delegate)new Action(static () => throw new InvalidOperationException("Foreign action failure."))));
            foreign.Start();
            return DispatcherLegacyInvokePriorityFixture.Capture(() => _ = foreign.PumpUntilComplete(dispatcher));
        });
        await Assert.That(result?.GetType()).IsEqualTo(typeof(InvalidOperationException));
        await Assert.That(result?.Message).IsEqualTo("Foreign action failure.");
    }

    /// <summary>An unhandled foreign function failure keeps the legacy TargetInvocationException wrapper from the owner's queued operation.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ForeignDefaultInvokeFunctionFailureKeepsLegacyWrapping()
    {
        var result = DispatcherLegacyInvokePriorityFixture.RunOnOwner(static dispatcher =>
        {
            var foreign = new ForeignInvocation<object?>(() => dispatcher.Invoke((Delegate)new Func<int>(static () => throw new InvalidOperationException("Foreign function failure."))));
            foreign.Start();
            return DispatcherLegacyInvokePriorityFixture.Capture(() => _ = foreign.PumpUntilComplete(dispatcher));
        });
        await Assert.That(result?.GetType()).IsEqualTo(typeof(TargetInvocationException));
        await Assert.That(((TargetInvocationException?)result)?.InnerException?.GetType()).IsEqualTo(typeof(InvalidOperationException));
    }

    /// <summary>A handled foreign Action failure reports its original exception and returns null to the foreign caller.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ForeignDefaultInvokeHandledActionFailureReturnsNull()
    {
        var result = DispatcherLegacyInvokePriorityFixture.RunOnOwner(static dispatcher =>
        {
            var observed = new List<Type>();
            DispatcherUnhandledExceptionEventHandler handler = (_, args) =>
            {
                observed.Add(args.Exception.GetType());
                args.Handled = true;
            };
            dispatcher.UnhandledException += handler;
            var foreign = new ForeignInvocation<object?>(() => dispatcher.Invoke((Delegate)new Action(static () => throw new InvalidOperationException("Handled foreign action failure."))));
            foreign.Start();
            var pumpFailure = DispatcherLegacyInvokePriorityFixture.Capture(() => _ = foreign.PumpUntilComplete(dispatcher));
            var value = foreign.Complete();
            dispatcher.UnhandledException -= handler;
            return (Value: value, Pump: pumpFailure, Observed: observed.ToArray());
        });
        await Assert.That(result.Value).IsNull();
        await Assert.That(result.Pump).IsNull();
        await Assert.That(result.Observed).IsEquivalentTo([typeof(InvalidOperationException)], TUnit.Assertions.Enums.CollectionOrdering.Matching);
    }

    /// <summary>Owner waits throw while processing is disabled, while zero timeouts and explicit send invocations still complete.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task DefaultInvokeWaitsThrowWhileProcessingIsDisabled()
    {
        var result = DispatcherLegacyInvokePriorityFixture.RunOnOwner(static dispatcher =>
        {
            using var disabled = dispatcher.DisableProcessing();
            var wait = DispatcherLegacyInvokePriorityFixture.Capture(() => _ = dispatcher.Invoke((Delegate)new Func<int>(static () => 1)));
            var zero = dispatcher.Invoke((Delegate)new Func<int>(static () => 1), TimeSpan.Zero);
            var send = dispatcher.Invoke((Delegate)new Func<int>(static () => DisabledSendValue), DispatcherPriority.Send);
            return (Wait: wait, Zero: zero, Send: send);
        });
        await Assert.That(result.Wait?.GetType()).IsEqualTo(typeof(InvalidOperationException));
        await Assert.That(result.Zero).IsNull();
        await Assert.That(result.Send).IsEqualTo(DisabledSendValue);
    }
}
