// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Presentation.Tests;

/// <summary>Checks WPF delegate overloads and RPF's additional routed-handler overloads.</summary>
public sealed class UIElementIsVisibleParityRoutedThreadTests
{
    /// <summary>The maximum time allowed for a sequential worker call to return.</summary>
    private const int WorkerJoinSeconds = 5;

    /// <summary>A worker can add and remove a WPF delegate while dispatch remains on the owner thread.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task WpfDelegateOverloadsAcceptSequentialForeignThreadCalls()
    {
        var element = new UIElement();
        var routedEvent = UIElement.GotFocusEvent;
        var calls = 0;
        RoutedEventHandler handler = (_, _) => calls++;

        var added = RunOnWorker(() => element.AddHandler(routedEvent, (Delegate)handler));
        (bool Joined, Exception? Failure) removed = default;
        if (added.Joined && added.Failure is null)
        {
            element.RaiseEvent(new(routedEvent, element));
            removed = RunOnWorker(() => element.RemoveHandler(routedEvent, (Delegate)handler));
        }

        if (removed.Joined && removed.Failure is null)
        {
            element.RaiseEvent(new(routedEvent, element));
        }

        await Assert.That(added.Joined).IsTrue();
        await Assert.That(added.Failure).IsNull();
        await Assert.That(removed.Joined).IsTrue();
        await Assert.That(removed.Failure).IsNull();
        await Assert.That(calls).IsEqualTo(1);
    }

    /// <summary>WPF validates null and illegal arguments before any dispatcher check on delegate overloads.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ForeignThreadDelegateCallsRetainArgumentValidation()
    {
        var element = new UIElement();
        var routedEvent = UIElement.GotFocusEvent;
        RoutedEventHandler handler = static (_, _) => { };
        Action<object?, RoutedEventArgs> illegal = static (_, _) => { };
        Exception? addNullEvent = null;
        Exception? addNullHandler = null;
        Exception? addIllegal = null;
        Exception? removeNullEvent = null;
        Exception? removeNullHandler = null;
        Exception? removeIllegal = null;

        var worker = RunOnWorker(() =>
        {
            addNullEvent = CaptureFailure(() => element.AddHandler(null!, (Delegate)handler, false));
            addNullHandler = CaptureFailure(() => element.AddHandler(routedEvent, (Delegate)null!, false));
            addIllegal = CaptureFailure(() => element.AddHandler(routedEvent, (Delegate)illegal, false));
            removeNullEvent = CaptureFailure(() => element.RemoveHandler(null!, (Delegate)handler));
            removeNullHandler = CaptureFailure(() => element.RemoveHandler(routedEvent, (Delegate)null!));
            removeIllegal = CaptureFailure(() => element.RemoveHandler(routedEvent, (Delegate)illegal));
        });

        await Assert.That(worker.Joined).IsTrue();
        await Assert.That(worker.Failure).IsNull();
        await Assert.That(addNullEvent).IsTypeOf<ArgumentNullException>();
        await Assert.That(((ArgumentNullException)addNullEvent!).ParamName).IsEqualTo("routedEvent");
        await Assert.That(addNullHandler).IsTypeOf<ArgumentNullException>();
        await Assert.That(((ArgumentNullException)addNullHandler!).ParamName).IsEqualTo("handler");
        await Assert.That(addIllegal).IsTypeOf<ArgumentException>();
        await Assert.That(removeNullEvent).IsTypeOf<ArgumentNullException>();
        await Assert.That(((ArgumentNullException)removeNullEvent!).ParamName).IsEqualTo("routedEvent");
        await Assert.That(removeNullHandler).IsTypeOf<ArgumentNullException>();
        await Assert.That(((ArgumentNullException)removeNullHandler!).ParamName).IsEqualTo("handler");
        await Assert.That(removeIllegal).IsTypeOf<ArgumentException>();
    }

    /// <summary>The additional concrete RPF overloads retain their owner-thread guard.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ConcreteCompatibilityOverloadsStillRejectForeignThreadCalls()
    {
        var element = new UIElement();
        var routedEvent = UIElement.GotFocusEvent;
        var calls = 0;
        EventHandler<RoutedEventArgs> handler = (_, _) => calls++;
        element.AddHandler(routedEvent, handler);

        Exception? addFailure = null;
        Exception? removeFailure = null;
        var worker = RunOnWorker(() =>
        {
            addFailure = CaptureFailure(() => element.AddHandler(routedEvent, handler));
            removeFailure = CaptureFailure(() => element.RemoveHandler(routedEvent, handler));
        });
        if (worker.Joined)
        {
            element.RaiseEvent(new(routedEvent, element));
        }

        await Assert.That(worker.Joined).IsTrue();
        await Assert.That(worker.Failure).IsNull();
        await Assert.That(addFailure).IsTypeOf<InvalidOperationException>();
        await Assert.That(removeFailure).IsTypeOf<InvalidOperationException>();
        await Assert.That(calls).IsEqualTo(1);
    }

    /// <summary>The additional protected RPF handler hooks retain their owner-thread guard.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ProtectedCompatibilityHooksStillRejectForeignThreadCalls()
    {
        var element = new HookElement();
        var routedEvent = UIElement.GotFocusEvent;
        var calls = 0;
        RoutedEventHandler handler = (_, _) => calls++;
        element.AddHook(routedEvent, handler);

        Exception? addFailure = null;
        Exception? removeFailure = null;
        var worker = RunOnWorker(() =>
        {
            addFailure = CaptureFailure(() => element.AddHook(routedEvent, handler));
            removeFailure = CaptureFailure(() => element.RemoveHook(routedEvent, handler));
        });
        if (worker.Joined)
        {
            element.RaiseEvent(new(routedEvent, element));
        }

        await Assert.That(worker.Joined).IsTrue();
        await Assert.That(worker.Failure).IsNull();
        await Assert.That(addFailure).IsTypeOf<InvalidOperationException>();
        await Assert.That(removeFailure).IsTypeOf<InvalidOperationException>();
        await Assert.That(calls).IsEqualTo(1);
    }

    /// <summary>Synthetic RPF events remain usable through the delegate overload on sequential workers.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task SyntheticEventDelegateOverloadsRemainUsable()
    {
        var element = new UIElement();
        var routedEvent = new RoutedEvent(nameof(SyntheticEventDelegateOverloadsRemainUsable));
        var calls = 0;
        EventHandler<RoutedEventArgs> handler = (_, _) => calls++;

        var added = RunOnWorker(() => element.AddHandler(routedEvent, (Delegate)handler, false));
        (bool Joined, Exception? Failure) removed = default;
        if (added.Joined && added.Failure is null)
        {
            element.RaiseEvent(new(routedEvent, element));
            removed = RunOnWorker(() => element.RemoveHandler(routedEvent, (Delegate)handler));
        }

        if (removed.Joined && removed.Failure is null)
        {
            element.RaiseEvent(new(routedEvent, element));
        }

        await Assert.That(added.Joined).IsTrue();
        await Assert.That(added.Failure).IsNull();
        await Assert.That(removed.Joined).IsTrue();
        await Assert.That(removed.Failure).IsNull();
        await Assert.That(calls).IsEqualTo(1);
    }

    /// <summary>Executes one operation on a distinct worker and waits for its completion.</summary>
    /// <param name="action">The operation to run.</param>
    /// <returns>Whether the worker completed and its captured exception.</returns>
    private static (bool Joined, Exception? Failure) RunOnWorker(Action action)
    {
        Exception? failure = null;
        var thread = new Thread(() => failure = CaptureFailure(action)) { IsBackground = true };
        thread.Start();
        return (thread.Join(TimeSpan.FromSeconds(WorkerJoinSeconds)), failure);
    }

    /// <summary>Captures a synchronous exception without asserting on the worker thread.</summary>
    /// <param name="action">The operation to invoke.</param>
    /// <returns>The original exception, or null.</returns>
    private static Exception? CaptureFailure(Action action)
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

    /// <summary>Exposes the RPF-specific protected routed registration hooks.</summary>
    private sealed class HookElement : UIElement
    {
        /// <summary>Registers one typed hook.</summary>
        /// <param name="routedEvent">The registered event.</param>
        /// <param name="handler">The handler.</param>
        internal void AddHook(RoutedEvent routedEvent, RoutedEventHandler handler) =>
            AddTypedHandler(routedEvent, handler, static (callback, sender, args) => callback(sender, args));

        /// <summary>Removes one typed hook.</summary>
        /// <param name="routedEvent">The registered event.</param>
        /// <param name="handler">The handler.</param>
        internal void RemoveHook(RoutedEvent routedEvent, RoutedEventHandler handler) => RemoveTypedHandler(routedEvent, handler);
    }
}
