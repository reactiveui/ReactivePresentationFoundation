// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.ComponentModel;
using System.Windows.Input;

namespace RPF.Presentation.Tests;

/// <summary>Verifies mouse gestures, mouse bindings, capture events and query-cursor requests.</summary>
[NotInParallel]
public sealed class MouseGestureAndCaptureTests
{
    /// <summary>An action value that is not defined by the mouse action enumeration.</summary>
    private const int UndefinedAction = 99;

    /// <summary>The position used by the press that produces the event data under test.</summary>
    private static readonly Point PressPosition = new(2, 2);

    /// <summary>A gesture reports the action and modifiers it was created with.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task GestureExposesActionAndModifiers()
    {
        var defaults = new MouseGesture();
        await Assert.That(defaults.MouseAction).IsEqualTo(MouseAction.None);
        await Assert.That(defaults.Modifiers).IsEqualTo(ModifierKeys.None);
        var gesture = new MouseGesture(MouseAction.RightClick, ModifierKeys.Control);
        await Assert.That(gesture.MouseAction).IsEqualTo(MouseAction.RightClick);
        await Assert.That(gesture.Modifiers).IsEqualTo(ModifierKeys.Control);
    }

    /// <summary>A gesture rejects an action outside the mouse action enumeration.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task GestureRejectsUndefinedAction()
    {
        await Assert.That(static () => new MouseGesture((MouseAction)UndefinedAction)).Throws<InvalidEnumArgumentException>();
    }

    /// <summary>A left click gesture matches a left press and not a right press or a plain motion.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task LeftClickGestureMatchesLeftPressOnly()
    {
        var border = new Border();
        var presses = new List<MouseButtonEventArgs>();
        border.MouseDown += (_, e) => presses.Add(e);
        border.DispatchPointerPressed(PressPosition);
        border.DispatchPointerReleased(PressPosition);
        await Assert.That(presses.Count).IsEqualTo(1);
        await Assert.That(new MouseGesture(MouseAction.LeftClick).Matches(border, presses[0])).IsTrue();
        await Assert.That(new MouseGesture(MouseAction.RightClick).Matches(border, presses[0])).IsFalse();
        await Assert.That(new MouseGesture(MouseAction.None).Matches(border, presses[0])).IsFalse();
        await Assert.That(new MouseGesture(MouseAction.LeftClick).Matches(border, new MouseEventArgs(Mouse.PrimaryDevice, 0))).IsFalse();
    }

    /// <summary>A mouse binding projects its gesture's action and keeps the modifiers when the action changes.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task BindingProjectsGestureAndKeepsModifiers()
    {
        var command = new RoutedCommand();
        var binding = new MouseBinding(command, new MouseGesture(MouseAction.LeftClick, ModifierKeys.Shift));
        await Assert.That(binding.MouseAction).IsEqualTo(MouseAction.LeftClick);
        await Assert.That(binding.Command).IsSameReferenceAs(command);
        binding.MouseAction = MouseAction.RightClick;
        var gesture = (MouseGesture)binding.Gesture;
        await Assert.That(gesture.MouseAction).IsEqualTo(MouseAction.RightClick);
        await Assert.That(gesture.Modifiers).IsEqualTo(ModifierKeys.Shift);
    }

    /// <summary>A mouse binding rejects a gesture that is not a mouse gesture.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task BindingRejectsNonMouseGesture()
    {
        var binding = new MouseBinding();
        await Assert.That(() => binding.Gesture = new KeyGesture(Key.F5)).Throws<ArgumentException>();
    }

    /// <summary>Capture changes raise lost and gained events on the elements that lose and gain the capture.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task CaptureChangesRaiseGainedAndLostEvents()
    {
        var first = new Border();
        var second = new Border();
        var firstGained = 0;
        var firstLost = 0;
        var secondGained = 0;
        var secondLost = 0;
        first.GotMouseCapture += (_, _) => firstGained++;
        first.LostMouseCapture += (_, _) => firstLost++;
        second.GotMouseCapture += (_, _) => secondGained++;
        second.LostMouseCapture += (_, _) => secondLost++;
        await Assert.That(Mouse.Capture(first)).IsTrue();
        await Assert.That(Mouse.Captured).IsSameReferenceAs(first);
        await Assert.That(Mouse.Capture(second)).IsTrue();
        await Assert.That(Mouse.Captured).IsSameReferenceAs(second);
        _ = Mouse.Capture(null!);
        await Assert.That(firstGained).IsEqualTo(1);
        await Assert.That(firstLost).IsEqualTo(1);
        await Assert.That(secondGained).IsEqualTo(1);
        await Assert.That(secondLost).IsEqualTo(1);
        await Assert.That(Mouse.Captured).IsNull();
    }

    /// <summary>A pointer motion raises the query-cursor request over the element.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task MotionRaisesQueryCursorRequest()
    {
        var border = new Border();
        var queries = new List<RoutedEvent>();
        border.QueryCursor += (_, e) => queries.Add(e.RoutedEvent);
        border.DispatchPointerMoved(PressPosition);
        await Assert.That(queries.Count).IsEqualTo(1);
        await Assert.That(queries[0]).IsSameReferenceAs(Mouse.QueryCursorEvent);
    }
}
