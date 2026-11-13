// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Windows.Input;

namespace RPF.Presentation.Tests;

/// <summary>Checks the lifetime and routing of deferred keyboard focus failures.</summary>
[NotInParallel]
public sealed class KeyboardFocusFailureObservationTests
{
    /// <summary>A private focus reevaluation task is observed while its exception follows the dispatcher route.</summary>
    /// <param name="handled">Whether the dispatcher handles the callback failure.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task DeferredFocusFailureIsRoutedAndObserved(bool handled)
    {
        var expected = new InvalidOperationException("Focus notification failure.");
        var result = RunDeferredFocusFailure(handled, expected);
        var task = result.Operation.Task;
        var observed = TaskFailureObservation.IsObserved(task);
        var taskFailure = task.Exception?.InnerException;
        await Assert.That(result.Operation.Priority).IsEqualTo(DispatcherPriority.Input);
        await Assert.That(task.IsFaulted).IsTrue();
        await Assert.That(observed).IsTrue();
        await Assert.That(taskFailure).IsSameReferenceAs(expected);
        await Assert.That(result.Routed).IsEqualTo(1);
        await Assert.That(result.Propagated).IsSameReferenceAs(handled ? null : expected);
        await Assert.That(result.Focused).IsNull();
    }

    /// <summary>Runs deferred focus reevaluation without consuming its task exception.</summary>
    /// <param name="handled">Whether to handle the callback failure.</param>
    /// <param name="expected">The lost focus callback failure.</param>
    /// <returns>The operation, routing count, propagation and final focus.</returns>
    private static (DispatcherOperation Operation, int Routed, Exception? Propagated, IInputElement? Focused) RunDeferredFocusFailure(bool handled, Exception expected)
    {
        var dispatcher = Dispatcher.CurrentDispatcher;
        var element = new Button { Focusable = true };
        DispatcherOperation? operation = null;
        var routed = 0;
        Exception? propagated = null;
        RoutedEventHandler lostFocus = (_, _) => throw expected;
        DispatcherHookEventHandler posted = (_, args) => operation = args.Operation;
        DispatcherUnhandledExceptionEventHandler unhandled = (_, args) =>
        {
            if (!ReferenceEquals(args.Exception, expected))
            {
                return;
            }

            routed++;
            args.Handled = handled;
        };

        _ = Keyboard.Focus(element);
        element.LostFocus += lostFocus;
        dispatcher.Hooks.OperationPosted += posted;
        dispatcher.UnhandledException += unhandled;
        try
        {
            element.Focusable = false;
            dispatcher.Hooks.OperationPosted -= posted;
            try
            {
                dispatcher.Pump();
            }
            catch (Exception exception)
            {
                propagated = exception;
            }

            return (operation!, routed, propagated, Keyboard.FocusedElement);
        }
        finally
        {
            dispatcher.Hooks.OperationPosted -= posted;
            dispatcher.UnhandledException -= unhandled;
            element.LostFocus -= lostFocus;
            _ = Keyboard.Focus(null);
        }
    }
}
