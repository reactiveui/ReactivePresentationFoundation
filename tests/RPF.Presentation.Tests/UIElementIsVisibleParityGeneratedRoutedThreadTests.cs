// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Input;

namespace RPF.Presentation.Tests;

/// <summary>Checks generated WPF event accessors on sequential foreign-thread calls.</summary>
public sealed class UIElementIsVisibleParityGeneratedRoutedThreadTests
{
    /// <summary>The maximum time allowed for a worker to return.</summary>
    private const int WorkerJoinSeconds = 5;

    /// <summary>The parameter name used by WPF's routed handler validation.</summary>
    private const string HandlerParameterName = "handler";

    /// <summary>Focus and keyboard handlers added by a worker are dispatched and removed in order.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task GeneratedAccessorsAcceptSequentialForeignThreadCalls()
    {
        var element = new UIElement();
        var focusCalls = 0;
        var keyCalls = 0;
        var keyboardFocusCalls = 0;
        var senderMatches = true;
        RoutedEventHandler focus = (sender, _) =>
        {
            senderMatches &= ReferenceEquals(sender, element);
            focusCalls++;
        };
        KeyEventHandler key = (sender, _) =>
        {
            senderMatches &= ReferenceEquals(sender, element);
            keyCalls++;
        };
        KeyboardFocusChangedEventHandler keyboardFocus = (sender, _) =>
        {
            senderMatches &= ReferenceEquals(sender, element);
            keyboardFocusCalls++;
        };

        var added = RunOnWorker(() =>
        {
            element.GotFocus += focus;
            element.KeyDown += key;
            element.GotKeyboardFocus += keyboardFocus;
        });
        (bool Joined, Exception? Failure) removed = default;
        if (added.Joined && added.Failure is null)
        {
            RaiseEvents(element);
            removed = RunOnWorker(() =>
            {
                element.GotFocus -= focus;
                element.KeyDown -= key;
                element.GotKeyboardFocus -= keyboardFocus;
            });
        }

        if (removed.Joined && removed.Failure is null)
        {
            RaiseEvents(element);
        }

        await Assert.That(added.Joined).IsTrue();
        await Assert.That(added.Failure).IsNull();
        await Assert.That(removed.Joined).IsTrue();
        await Assert.That(removed.Failure).IsNull();
        await Assert.That(senderMatches).IsTrue();
        await Assert.That(focusCalls).IsEqualTo(1);
        await Assert.That(keyCalls).IsEqualTo(1);
        await Assert.That(keyboardFocusCalls).IsEqualTo(1);
    }

    /// <summary>Generated routed accessors reject null handlers on a worker even without an event store.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task GeneratedAccessorsValidateNullHandlersBeforeThreadAffinity()
    {
        var element = new UIElement();
        Exception? addFocus = null;
        Exception? removeFocus = null;
        Exception? addKey = null;
        Exception? removeKey = null;
        Exception? addKeyboardFocus = null;
        Exception? removeKeyboardFocus = null;
        var worker = RunOnWorker(() =>
        {
            addFocus = CaptureFailure(() => element.GotFocus += null!);
            removeFocus = CaptureFailure(() => element.GotFocus -= null!);
            addKey = CaptureFailure(() => element.KeyDown += null!);
            removeKey = CaptureFailure(() => element.KeyDown -= null!);
            addKeyboardFocus = CaptureFailure(() => element.GotKeyboardFocus += null!);
            removeKeyboardFocus = CaptureFailure(() => element.GotKeyboardFocus -= null!);
        });

        await Assert.That(worker.Joined).IsTrue();
        await Assert.That(worker.Failure).IsNull();
        await Assert.That(addFocus).IsTypeOf<ArgumentNullException>();
        await Assert.That(((ArgumentNullException)addFocus!).ParamName).IsEqualTo(HandlerParameterName);
        await Assert.That(removeFocus).IsTypeOf<ArgumentNullException>();
        await Assert.That(((ArgumentNullException)removeFocus!).ParamName).IsEqualTo(HandlerParameterName);
        await Assert.That(addKey).IsTypeOf<ArgumentNullException>();
        await Assert.That(((ArgumentNullException)addKey!).ParamName).IsEqualTo(HandlerParameterName);
        await Assert.That(removeKey).IsTypeOf<ArgumentNullException>();
        await Assert.That(((ArgumentNullException)removeKey!).ParamName).IsEqualTo(HandlerParameterName);
        await Assert.That(addKeyboardFocus).IsTypeOf<ArgumentNullException>();
        await Assert.That(((ArgumentNullException)addKeyboardFocus!).ParamName).IsEqualTo(HandlerParameterName);
        await Assert.That(removeKeyboardFocus).IsTypeOf<ArgumentNullException>();
        await Assert.That(((ArgumentNullException)removeKeyboardFocus!).ParamName).IsEqualTo(HandlerParameterName);
    }

    /// <summary>Raises the three registered events on the element's owner thread.</summary>
    /// <param name="element">The event target.</param>
    private static void RaiseEvents(UIElement element)
    {
        element.RaiseEvent(new(UIElement.GotFocusEvent, element));
        element.RaiseEvent(new KeyEventArgs(Key.S) { RoutedEvent = UIElement.KeyDownEvent, Source = element });
        element.RaiseEvent(new KeyboardFocusChangedEventArgs(Keyboard.PrimaryDevice, 0, null, element)
        {
            RoutedEvent = UIElement.GotKeyboardFocusEvent,
            Source = element,
        });
    }

    /// <summary>Runs one operation on a worker without concurrent owner access.</summary>
    /// <param name="action">The operation to run.</param>
    /// <returns>Whether the worker completed and its captured exception.</returns>
    private static (bool Joined, Exception? Failure) RunOnWorker(Action action)
    {
        Exception? failure = null;
        var thread = new Thread(() => failure = CaptureFailure(action)) { IsBackground = true };
        thread.Start();
        return (thread.Join(TimeSpan.FromSeconds(WorkerJoinSeconds)), failure);
    }

    /// <summary>Captures a synchronous worker exception for later assertion.</summary>
    /// <param name="action">The operation to run.</param>
    /// <returns>The exception, or null if the call completed.</returns>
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
}
