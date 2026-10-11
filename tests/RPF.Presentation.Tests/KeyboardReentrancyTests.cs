// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Windows.Input;

namespace RPF.Presentation.Tests;

/// <summary>Verifies that callback-driven focus changes supersede pending requests.</summary>
public sealed class KeyboardReentrancyTests
{
    /// <summary>A lost-focus handler can replace a target before it acquires focus.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task LostFocusRedirectSkipsPendingGotAndLostEvents()
    {
        var first = new UIElement { Focusable = true };
        var pending = new UIElement { Focusable = true };
        var last = new UIElement { Focusable = true };
        var pendingEvents = 0;
        IInputElement? result;
        (bool First, bool Pending, bool Last) state;
        try
        {
            _ = first.Focus();
            first.AddHandler(UIElement.LostKeyboardFocusEvent, (_, _) => _ = last.Focus());
            pending.AddHandler(UIElement.GotKeyboardFocusEvent, (_, _) => pendingEvents++);
            pending.AddHandler(UIElement.LostKeyboardFocusEvent, (_, _) => pendingEvents++);
            result = Keyboard.Focus(pending);
            state = (first.IsKeyboardFocused, pending.IsKeyboardFocused, last.IsKeyboardFocused);
        }
        finally
        {
            _ = Keyboard.Focus(null);
        }

        await Assert.That(result).IsSameReferenceAs(last);
        await Assert.That(state).IsEqualTo((false, false, true));
        await Assert.That(pendingEvents).IsEqualTo(0);
    }

    /// <summary>Returning to a pending target does not let an older request send Got twice.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task RedirectAwayAndBackPublishesGotOnce()
    {
        var first = new UIElement { Focusable = true };
        var pending = new UIElement { Focusable = true };
        var temporary = new UIElement { Focusable = true };
        var got = 0;
        IInputElement? result;
        (bool First, bool Pending, bool Temporary) state;
        try
        {
            _ = first.Focus();
            first.AddHandler(UIElement.LostKeyboardFocusEvent, (_, _) =>
            {
                _ = temporary.Focus();
                _ = pending.Focus();
            });
            pending.AddHandler(UIElement.GotKeyboardFocusEvent, (_, _) => got++);
            result = Keyboard.Focus(pending);
            state = (first.IsKeyboardFocused, pending.IsKeyboardFocused, temporary.IsKeyboardFocused);
        }
        finally
        {
            _ = Keyboard.Focus(null);
        }

        await Assert.That(result).IsSameReferenceAs(pending);
        await Assert.That(state).IsEqualTo((false, true, false));
        await Assert.That(got).IsEqualTo(1);
    }

    /// <summary>A Got handler may redirect focus without a stale invalidation afterward.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task GotFocusRedirectLeavesOnlyTheNewTargetFocused()
    {
        var first = new UIElement { Focusable = true };
        var last = new UIElement { Focusable = true };
        var invalidations = 0;
        IInputElement? result;
        (bool First, bool Last) state;
        try
        {
            first.AddHandler(UIElement.GotKeyboardFocusEvent, (_, _) => _ = last.Focus());
            first.Invalidated += (_, _) => invalidations++;
            result = Keyboard.Focus(first);
            state = (first.IsKeyboardFocused, last.IsKeyboardFocused);
        }
        finally
        {
            _ = Keyboard.Focus(null);
        }

        await Assert.That(result).IsSameReferenceAs(last);
        await Assert.That(state).IsEqualTo((false, true));
        await Assert.That(invalidations).IsEqualTo(1);
    }

    /// <summary>A property observer can redirect and throw before a stale Got event is published.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task FocusPropertyObserverCanRedirectAndThrowWithoutStaleGot()
    {
        var pending = new UIElement { Focusable = true };
        var last = new UIElement { Focusable = true };
        var expected = new InvalidOperationException("Focus observer failed.");
        var got = 0;
        InvalidOperationException? failure;
        IInputElement? focused;
        (bool Pending, bool Last) state;
        try
        {
            pending.AddHandler(UIElement.GotKeyboardFocusEvent, (_, _) => got++);
            using var subscription = pending.ObserveValue(UIElement.IsKeyboardFocusedProperty).Subscribe(new Observer<object?>(value =>
            {
                if (value is not true)
                {
                    return;
                }

                _ = last.Focus();
                throw expected;
            }));
            failure = CaptureFailure(() => _ = pending.Focus());
            focused = Keyboard.FocusedElement;
            state = (pending.IsKeyboardFocused, last.IsKeyboardFocused);
        }
        finally
        {
            _ = Keyboard.Focus(null);
        }

        await Assert.That(failure).IsSameReferenceAs(expected);
        await Assert.That(focused).IsSameReferenceAs(last);
        await Assert.That(state).IsEqualTo((false, true));
        await Assert.That(got).IsEqualTo(0);
    }

    /// <summary>A loss-property observer may reacquire the original element without stale Lost.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task LossPropertyObserverCanReacquireOriginalElement()
    {
        var first = new UIElement { Focusable = true };
        var pending = new UIElement { Focusable = true };
        var lost = 0;
        int observedLost;
        IInputElement? result;
        (bool First, bool Pending) state;
        try
        {
            _ = first.Focus();
            first.AddHandler(UIElement.LostKeyboardFocusEvent, (_, _) => lost++);
            using var subscription = first.ObserveValue(UIElement.IsKeyboardFocusedProperty).Subscribe(new Observer<object?>(value =>
            {
                if (value is not false)
                {
                    return;
                }

                _ = first.Focus();
            }));
            result = Keyboard.Focus(pending);
            state = (first.IsKeyboardFocused, pending.IsKeyboardFocused);
            observedLost = lost;
        }
        finally
        {
            _ = Keyboard.Focus(null);
        }

        await Assert.That(result).IsSameReferenceAs(first);
        await Assert.That(state).IsEqualTo((true, false));
        await Assert.That(observedLost).IsEqualTo(0);
    }

    /// <summary>Loss invalidation callbacks supersede the request before its target receives Got.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task LossInvalidationCanReplacePendingTarget()
    {
        var first = new UIElement { Focusable = true };
        var pending = new UIElement { Focusable = true };
        var last = new UIElement { Focusable = true };
        var got = 0;
        IInputElement? result;
        (bool First, bool Pending, bool Last) state;
        try
        {
            _ = first.Focus();
            first.Invalidated += (_, _) => _ = last.Focus();
            pending.AddHandler(UIElement.GotKeyboardFocusEvent, (_, _) => got++);
            result = Keyboard.Focus(pending);
            state = (first.IsKeyboardFocused, pending.IsKeyboardFocused, last.IsKeyboardFocused);
        }
        finally
        {
            _ = Keyboard.Focus(null);
        }

        await Assert.That(result).IsSameReferenceAs(last);
        await Assert.That(state).IsEqualTo((false, false, true));
        await Assert.That(got).IsEqualTo(0);
    }

    /// <summary>Every surviving phase completes, while the earliest failure remains observable.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task CallbackFailuresPreserveFirstExceptionAndCompleteFocusState()
    {
        var first = new UIElement { Focusable = true };
        var second = new UIElement { Focusable = true };
        var expected = new InvalidOperationException("Lost failed first.");
        var later = new InvalidOperationException("A later callback failed.");
        var notifications = new List<string>();
        InvalidOperationException? failure;
        IInputElement? focused;
        (bool First, bool Second) state;
        EventHandler invalidated = (_, _) =>
        {
            notifications.Add("invalidated");
            throw later;
        };
        try
        {
            _ = first.Focus();
            first.AddHandler(UIElement.LostKeyboardFocusEvent, (_, _) =>
            {
                notifications.Add("lost");
                throw expected;
            });
            second.AddHandler(UIElement.GotKeyboardFocusEvent, (_, _) =>
            {
                notifications.Add("got");
                throw later;
            });
            second.Invalidated += invalidated;
            failure = CaptureFailure(() => _ = second.Focus());
            focused = Keyboard.FocusedElement;
            state = (first.IsKeyboardFocused, second.IsKeyboardFocused);
        }
        finally
        {
            second.Invalidated -= invalidated;
            _ = Keyboard.Focus(null);
        }

        await Assert.That(failure).IsSameReferenceAs(expected);
        await Assert.That(focused).IsSameReferenceAs(second);
        await Assert.That(state).IsEqualTo((false, true));
        await Assert.That(string.Join(",", notifications)).IsEqualTo("lost,got,invalidated");
    }

    /// <summary>A throwing lost handler must not roll back the focus it selected recursively.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ThrowingRedirectPreservesNewerFocus()
    {
        var first = new UIElement { Focusable = true };
        var pending = new UIElement { Focusable = true };
        var last = new UIElement { Focusable = true };
        var expected = new InvalidOperationException("Redirect callback failed.");
        InvalidOperationException? failure;
        IInputElement? focused;
        (bool First, bool Pending, bool Last) state;
        try
        {
            _ = first.Focus();
            first.AddHandler(UIElement.LostKeyboardFocusEvent, (_, _) =>
            {
                _ = last.Focus();
                throw expected;
            });
            failure = CaptureFailure(() => _ = pending.Focus());
            focused = Keyboard.FocusedElement;
            state = (first.IsKeyboardFocused, pending.IsKeyboardFocused, last.IsKeyboardFocused);
        }
        finally
        {
            _ = Keyboard.Focus(null);
        }

        await Assert.That(failure).IsSameReferenceAs(expected);
        await Assert.That(focused).IsSameReferenceAs(last);
        await Assert.That(state).IsEqualTo((false, false, true));
    }

    /// <summary>Callbacks may invalidate a pending target before it acquires focus.</summary>
    /// <param name="change">The eligibility or ancestry change.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments("hidden")]
    [Arguments("disabled")]
    [Arguments("detached")]
    [Arguments("nonfocusable")]
    public async Task PendingTargetInvalidatedByLostHandlerDoesNotAcquireFocus(string change)
    {
        var first = new UIElement { Focusable = true };
        var pending = new UIElement { Focusable = true };
        var parent = new Border { Child = pending };
        var got = 0;
        IInputElement? result;
        (bool First, bool Pending) state;
        try
        {
            _ = first.Focus();
            pending.AddHandler(UIElement.GotKeyboardFocusEvent, (_, _) => got++);
            Action<Border, UIElement> invalidate = change switch
            {
                "hidden" => static (ancestor, _) => ancestor.Visibility = Visibility.Hidden,
                "disabled" => static (ancestor, _) => ancestor.IsEnabled = false,
                "detached" => static (ancestor, _) => ancestor.Child = null,
                "nonfocusable" => static (_, target) => target.Focusable = false,
                _ => throw new ArgumentOutOfRangeException(nameof(change), change, "Unsupported focus eligibility scenario."),
            };
            first.AddHandler(UIElement.LostKeyboardFocusEvent, (_, _) => invalidate(parent, pending));
            result = Keyboard.Focus(pending);
            state = (first.IsKeyboardFocused, pending.IsKeyboardFocused);
        }
        finally
        {
            _ = Keyboard.Focus(null);
        }

        await Assert.That(result).IsNull();
        await Assert.That(state).IsEqualTo((false, false));
        await Assert.That(got).IsEqualTo(0);
    }

    /// <summary>Clearing focus releases state even when a lost-focus handler throws.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ClearFocusFinishesBeforeRethrowingLostFailure()
    {
        var element = new UIElement { Focusable = true };
        var expected = new InvalidOperationException("Clear callback failed.");
        InvalidOperationException? failure;
        IInputElement? focused;
        bool state;
        try
        {
            _ = element.Focus();
            element.AddHandler(UIElement.LostKeyboardFocusEvent, (_, _) => throw expected);
            failure = CaptureFailure(static () => _ = Keyboard.Focus(null));
            focused = Keyboard.FocusedElement;
            state = element.IsKeyboardFocused;
        }
        finally
        {
            _ = Keyboard.Focus(null);
        }

        await Assert.That(failure).IsSameReferenceAs(expected);
        await Assert.That(focused).IsNull();
        await Assert.That(state).IsFalse();
    }

    /// <summary>A clear request does not overwrite focus chosen by its lost-focus callback.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ClearFocusPreservesCallbackRedirect()
    {
        var first = new UIElement { Focusable = true };
        var last = new UIElement { Focusable = true };
        IInputElement? result;
        (bool First, bool Last) state;
        try
        {
            _ = first.Focus();
            first.AddHandler(UIElement.LostKeyboardFocusEvent, (_, _) => _ = last.Focus());
            result = Keyboard.Focus(null);
            state = (first.IsKeyboardFocused, last.IsKeyboardFocused);
        }
        finally
        {
            _ = Keyboard.Focus(null);
        }

        await Assert.That(result).IsSameReferenceAs(last);
        await Assert.That(state).IsEqualTo((false, true));
    }

    /// <summary>Invalidation failures survive cancellation failures while focus cleanup waits for input processing.</summary>
    /// <param name="hidden">Whether visibility rather than enabled state changes.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task InvalidationFailurePrecedesCancellationFailure(bool hidden)
    {
        var root = new InteractionProbe();
        var child = new InteractionProbe { Focusable = true };
        root.AttachChild(child);
        var expected = new InvalidOperationException("Invalidation failed first.");
        var later = new InvalidOperationException("Cancellation failed later.");
        EventHandler invalidated = (_, _) => throw expected;
        InvalidOperationException? failure;
        IInputElement? focused;
        bool childFocused;
        bool focusedBeforePump;
        try
        {
            _ = child.Focus();
            root.Invalidated += invalidated;
            child.Cancellation = () => throw later;
            failure = CaptureFailure(() =>
            {
                if (hidden)
                {
                    root.Visibility = Visibility.Hidden;
                    return;
                }

                root.IsEnabled = false;
            });
            focusedBeforePump = ReferenceEquals(Keyboard.FocusedElement, child) && child.IsKeyboardFocused;
            root.Invalidated -= invalidated;
            child.Dispatcher.Pump();
            focused = Keyboard.FocusedElement;
            childFocused = child.IsKeyboardFocused;
        }
        finally
        {
            root.Invalidated -= invalidated;
            child.Cancellation = null;
            _ = Keyboard.Focus(null);
        }

        await Assert.That(failure).IsSameReferenceAs(expected);
        await Assert.That(focusedBeforePump).IsTrue();
        await Assert.That(focused).IsNull();
        await Assert.That(childFocused).IsFalse();
    }

    /// <summary>Detach cancellation failures survive the subsequent failing invalidation phase.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task DetachPreservesCancellationFailureBeforeInvalidationFailure()
    {
        var root = new InteractionProbe();
        var child = new InteractionProbe { Focusable = true };
        root.AttachChild(child);
        var expected = new InvalidOperationException("Detach cancellation failed first.");
        var later = new InvalidOperationException("Detach invalidation failed later.");
        EventHandler invalidated = (_, _) => throw later;
        InvalidOperationException? failure;
        IInputElement? focused;
        bool childFocused;
        try
        {
            _ = child.Focus();
            child.Cancellation = () => throw expected;
            child.Invalidated += invalidated;
            failure = CaptureFailure(() => root.DetachChild(child));
            focused = Keyboard.FocusedElement;
            childFocused = child.IsKeyboardFocused;
        }
        finally
        {
            child.Cancellation = null;
            child.Invalidated -= invalidated;
            _ = Keyboard.Focus(null);
        }

        await Assert.That(failure).IsSameReferenceAs(expected);
        await Assert.That(focused).IsNull();
        await Assert.That(childFocused).IsFalse();
    }

    /// <summary>Re-enabling during cancellation preserves a newly selected eligible child.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ReenabledCancellationPreservesNewFocus()
    {
        var root = new InteractionProbe();
        var first = new InteractionProbe { Focusable = true };
        var last = new InteractionProbe { Focusable = true };
        root.AttachChild(first);
        root.AttachChild(last);
        IInputElement? focused;
        (bool First, bool Last) state;
        try
        {
            _ = first.Focus();
            root.Cancellation = () =>
            {
                root.IsEnabled = true;
                _ = last.Focus();
            };
            root.IsEnabled = false;
            focused = Keyboard.FocusedElement;
            state = (first.IsKeyboardFocused, last.IsKeyboardFocused);
        }
        finally
        {
            root.Cancellation = null;
            _ = Keyboard.Focus(null);
        }

        await Assert.That(focused).IsSameReferenceAs(last);
        await Assert.That(state).IsEqualTo((false, true));
    }

    /// <summary>Reattaching during cancellation makes the subtree's new focus eligible again.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ReattachedCancellationPreservesNewFocus()
    {
        var source = new InteractionProbe();
        var destination = new InteractionProbe();
        var root = new InteractionProbe();
        var first = new InteractionProbe { Focusable = true };
        var last = new InteractionProbe { Focusable = true };
        root.AttachChild(first);
        root.AttachChild(last);
        source.AttachChild(root);
        IInputElement? focused;
        (bool First, bool Last) state;
        bool reattached;
        try
        {
            _ = first.Focus();
            root.Cancellation = () =>
            {
                destination.AttachChild(root);
                _ = last.Focus();
            };
            source.DetachChild(root);
            focused = Keyboard.FocusedElement;
            state = (first.IsKeyboardFocused, last.IsKeyboardFocused);
            reattached = ReferenceEquals(root.VisualParent, destination);
        }
        finally
        {
            root.Cancellation = null;
            _ = Keyboard.Focus(null);
        }

        await Assert.That(focused).IsSameReferenceAs(last);
        await Assert.That(state).IsEqualTo((false, true));
        await Assert.That(reattached).IsTrue();
    }

    /// <summary>A loss handler cannot restore removed focus during detach, but later standalone focus remains allowed.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task DetachLossCannotRefocusRemovedSubtree()
    {
        var source = new InteractionProbe();
        var root = new InteractionProbe();
        var child = new UIElement { Focusable = true };
        root.AttachChild(child);
        source.AttachChild(root);
        var attempted = true;
        var restoreDuringLoss = true;
        IInputElement? focused;
        bool childFocused;
        bool standaloneAccepted;
        try
        {
            _ = child.Focus();
            child.AddHandler(UIElement.LostKeyboardFocusEvent, (_, _) =>
            {
                if (!restoreDuringLoss)
                {
                    return;
                }

                restoreDuringLoss = false;
                attempted = child.Focus();
            });
            source.DetachChild(root);
            focused = Keyboard.FocusedElement;
            childFocused = child.IsKeyboardFocused;
            standaloneAccepted = child.Focus();
        }
        finally
        {
            restoreDuringLoss = false;
            _ = Keyboard.Focus(null);
        }

        await Assert.That(attempted).IsFalse();
        await Assert.That(focused).IsNull();
        await Assert.That(childFocused).IsFalse();
        await Assert.That(standaloneAccepted).IsTrue();
    }

    /// <summary>A loss callback can reattach its subtree and acquire focus in the new valid parent.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task DetachLossAllowsFocusAfterReattachment()
    {
        var source = new InteractionProbe();
        var destination = new InteractionProbe();
        var root = new InteractionProbe();
        var child = new UIElement { Focusable = true };
        root.AttachChild(child);
        source.AttachChild(root);
        var accepted = false;
        IInputElement? focused;
        bool childFocused;
        EventHandler<RoutedEventArgs> restore = (_, _) =>
        {
            destination.AttachChild(root);
            accepted = child.Focus();
        };
        try
        {
            _ = child.Focus();
            child.AddHandler(UIElement.LostKeyboardFocusEvent, restore);
            source.DetachChild(root);
            focused = Keyboard.FocusedElement;
            childFocused = child.IsKeyboardFocused;
        }
        finally
        {
            child.RemoveHandler(UIElement.LostKeyboardFocusEvent, restore);
            _ = Keyboard.Focus(null);
        }

        await Assert.That(accepted).IsTrue();
        await Assert.That(focused).IsSameReferenceAs(child);
        await Assert.That(childFocused).IsTrue();
    }

    /// <summary>Captures the callback exception without moving UI work past an await.</summary>
    /// <param name="action">The synchronous focus request.</param>
    /// <returns>The thrown callback failure, if any.</returns>
    private static InvalidOperationException? CaptureFailure(Action action)
    {
        try
        {
            action();
            return null;
        }
        catch (InvalidOperationException exception)
        {
            return exception;
        }
    }

    /// <summary>Exposes real visual attachment and a controllable cancellation callback.</summary>
    private sealed class InteractionProbe : UIElement
    {
        /// <summary>Gets or sets the callback invoked during gesture cancellation.</summary>
        internal Action? Cancellation { get; set; }

        /// <summary>Attaches a child to this visual parent.</summary>
        /// <param name="child">The child to attach.</param>
        internal void AttachChild(UIElement child) => AttachVisual(child);

        /// <summary>Removes a child from this visual parent.</summary>
        /// <param name="child">The child to detach.</param>
        internal void DetachChild(UIElement child) => DetachVisual(child);

        /// <inheritdoc/>
        protected override void OnPointerCanceled()
        {
            base.OnPointerCanceled();
            Cancellation?.Invoke();
        }
    }
}
