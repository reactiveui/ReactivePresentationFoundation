// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Input;

namespace RPF.Presentation.Tests;

/// <summary>Verifies dispatcher-driven keyboard focus recovery after eligibility changes.</summary>
public sealed class KeyboardEligibilityTests
{
    /// <summary>Ineligible visual focus survives the mutation and moves to the nearest eligible ancestor at input priority.</summary>
    /// <param name="change">The focus eligibility mutation.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments("Disabled")]
    [Arguments("Hidden")]
    [Arguments("Collapsed")]
    [Arguments("Focusable")]
    public async Task VisualEligibilityChangeMovesFocusAtInputPriority(string change)
    {
        var child = new UIElement { Focusable = true };
        var parent = new Border { Focusable = true, Child = child };
        var dispatcher = child.Dispatcher;
        var order = new List<bool>();
        IInputElement? afterPump;
        bool beforePump;
        bool childFocusedAfterPump;
        try
        {
            _ = child.Focus();
            ChangeEligibility(child, change, false);
            beforePump = child.IsKeyboardFocused && ReferenceEquals(Keyboard.FocusedElement, child);
            _ = dispatcher.BeginInvoke(() => order.Add(ReferenceEquals(Keyboard.FocusedElement, child)), DispatcherPriority.Normal);
            _ = dispatcher.BeginInvoke(() => order.Add(ReferenceEquals(Keyboard.FocusedElement, parent)), DispatcherPriority.Background);
            dispatcher.Pump();
            afterPump = Keyboard.FocusedElement;
            childFocusedAfterPump = child.IsKeyboardFocused;
        }
        finally
        {
            _ = Keyboard.Focus(null);
            dispatcher.Pump();
        }

        await Assert.That(beforePump).IsTrue();
        await Assert.That(afterPump).IsSameReferenceAs(parent);
        await Assert.That(childFocusedAfterPump).IsFalse();
        await Assert.That(order.SequenceEqual([true, true])).IsTrue();
    }

    /// <summary>Recovery skips ancestors that are ineligible through their own parent chain.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task DisabledAncestorMovesFocusOutsideItsSubtree()
    {
        var child = new UIElement { Focusable = true };
        var parent = new Border { Focusable = true, Child = child };
        var root = new Border { Focusable = true, Child = parent };
        IInputElement? selected;
        try
        {
            _ = child.Focus();
            parent.IsEnabled = false;
            child.Dispatcher.Pump();
            selected = Keyboard.FocusedElement;
        }
        finally
        {
            _ = Keyboard.Focus(null);
        }

        await Assert.That(selected).IsSameReferenceAs(root);
    }

    /// <summary>Restoring eligibility before processing preserves focus and coalesces mutations into one queued operation.</summary>
    /// <param name="change">The focus eligibility mutation.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments("Disabled")]
    [Arguments("Hidden")]
    [Arguments("Collapsed")]
    [Arguments("Focusable")]
    public async Task RestoredEligibilityRetainsFocusAndCoalescesReevaluation(string change)
    {
        var child = new UIElement { Focusable = true };
        var dispatcher = child.Dispatcher;
        dispatcher.Pump();
        var posted = 0;
        var lost = 0;
        DispatcherHookEventHandler onPosted = (_, args) => posted += args.Operation.Priority == DispatcherPriority.Input ? 1 : 0;
        IInputElement? selected;
        int lostBeforeCleanup;
        try
        {
            _ = child.Focus();
            child.AddHandler(UIElement.LostKeyboardFocusEvent, (_, _) => lost++);
            dispatcher.Hooks.OperationPosted += onPosted;
            ChangeEligibility(child, change, false);
            ChangeEligibility(child, change, true);
            dispatcher.Pump();
            selected = Keyboard.FocusedElement;
            lostBeforeCleanup = lost;
        }
        finally
        {
            dispatcher.Hooks.OperationPosted -= onPosted;
            _ = Keyboard.Focus(null);
            dispatcher.Pump();
        }

        await Assert.That(selected).IsSameReferenceAs(child);
        await Assert.That(posted).IsEqualTo(1);
        await Assert.That(lostBeforeCleanup).IsEqualTo(0);
    }

    /// <summary>A later explicit selection takes precedence over a queued eligibility repair.</summary>
    /// <param name="clear">Whether the later selection explicitly clears focus.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task PendingReevaluationPreservesNewerSelection(bool clear)
    {
        var child = new UIElement { Focusable = true };
        var parent = new Border { Focusable = true, Child = child };
        var replacement = new UIElement { Focusable = true };
        IInputElement? selected;
        try
        {
            _ = child.Focus();
            child.IsEnabled = false;
            _ = Keyboard.Focus(clear ? null : replacement);
            child.Dispatcher.Pump();
            selected = Keyboard.FocusedElement;
            GC.KeepAlive(parent);
        }
        finally
        {
            _ = Keyboard.Focus(null);
        }

        await Assert.That(selected).IsSameReferenceAs(clear ? null : replacement);
    }

    /// <summary>Nonvisual eligibility changes recover through content and visual ancestors after the dispatcher runs.</summary>
    /// <param name="disableParent">Whether the content parent rather than the target loses eligibility.</param>
    /// <param name="focusable">Whether target focusability rather than enabled state changes.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments(false, false)]
    [Arguments(false, true)]
    [Arguments(true, false)]
    public async Task ContentEligibilityChangeFindsEligibleAncestor(bool disableParent, bool focusable)
    {
        var child = new ContentElement { Focusable = true };
        var parent = new ContentElement { Focusable = true };
        var host = new UIElement { Focusable = true };
        ContentOperations.SetParent(child, parent);
        ContentOperations.SetParent(parent, host);
        bool beforePump;
        IInputElement? selected;
        try
        {
            _ = child.Focus();
            if (focusable)
            {
                child.Focusable = false;
            }
            else
            {
                (disableParent ? parent : child).IsEnabled = false;
            }

            beforePump = child.IsKeyboardFocused && ReferenceEquals(Keyboard.FocusedElement, child);
            child.Dispatcher.Pump();
            selected = Keyboard.FocusedElement;
        }
        finally
        {
            _ = Keyboard.Focus(null);
            child.Dispatcher.Pump();
        }

        await Assert.That(beforePump).IsTrue();
        await Assert.That(selected).IsSameReferenceAs(disableParent ? host : parent);
    }

    /// <summary>An acquired focus invalidated by its Got callback remains selected until queued recovery runs.</summary>
    /// <param name="change">The property invalidated by the acquisition callback.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments("Disabled")]
    [Arguments("Hidden")]
    [Arguments("Collapsed")]
    [Arguments("Focusable")]
    public async Task GotFocusEligibilityChangeWaitsForDispatcher(string change)
    {
        var child = new UIElement { Focusable = true };
        var parent = new Border { Focusable = true, Child = child };
        IInputElement? result;
        IInputElement? selected;
        var lost = 0;
        bool focusedBeforePump;
        int lostBeforePump;
        try
        {
            child.AddHandler(UIElement.GotKeyboardFocusEvent, (_, _) => ChangeEligibility(child, change, false));
            child.AddHandler(UIElement.LostKeyboardFocusEvent, (_, _) => lost++);
            result = Keyboard.Focus(child);
            focusedBeforePump = child.IsKeyboardFocused && ReferenceEquals(Keyboard.FocusedElement, child);
            lostBeforePump = lost;
            child.Dispatcher.Pump();
            selected = Keyboard.FocusedElement;
        }
        finally
        {
            _ = Keyboard.Focus(null);
        }

        await Assert.That(result).IsSameReferenceAs(child);
        await Assert.That(focusedBeforePump).IsTrue();
        await Assert.That(lostBeforePump).IsEqualTo(0);
        await Assert.That(selected).IsSameReferenceAs(parent);
    }

    /// <summary>An ineligible target rejected during preview must not acquire routed focus.</summary>
    /// <returns>A task representing the asynchronous assertions.</returns>
    [Test]
    public async Task PreviewEligibilityChangeRejectsUnacquiredFocus()
    {
        var child = new UIElement { Focusable = true };
        var routedEvents = 0;
        IInputElement? result;
        IInputElement? selected;
        bool childFocused;
        try
        {
            child.AddHandler(Keyboard.PreviewGotKeyboardFocusEvent, (_, _) => child.IsEnabled = false);
            child.AddHandler(Keyboard.GotKeyboardFocusEvent, (_, _) => routedEvents++);
            child.AddHandler(Keyboard.LostKeyboardFocusEvent, (_, _) => routedEvents++);
            result = Keyboard.Focus(child);
            child.Dispatcher.Pump();
            selected = Keyboard.FocusedElement;
            childFocused = child.IsKeyboardFocused;
        }
        finally
        {
            _ = Keyboard.Focus(null);
            child.Dispatcher.Pump();
        }

        await Assert.That(result).IsNull();
        await Assert.That(selected).IsNull();
        await Assert.That(childFocused).IsFalse();
        await Assert.That(routedEvents).IsEqualTo(0);
    }

    /// <summary>Changes or restores the selected eligibility property.</summary>
    /// <param name="element">The affected input element.</param>
    /// <param name="change">The property transition.</param>
    /// <param name="restore">Whether to restore the original eligible state.</param>
    private static void ChangeEligibility(UIElement element, string change, bool restore)
    {
        if (change == "Disabled")
        {
            element.IsEnabled = restore;
        }
        else if (change == "Focusable")
        {
            element.Focusable = restore;
        }
        else
        {
            var hidden = change == "Hidden" ? Visibility.Hidden : Visibility.Collapsed;
            element.Visibility = restore ? Visibility.Visible : hidden;
        }
    }
}
