// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Input;

namespace RPF.Presentation.Tests;

/// <summary>Verifies the primary mouse device state and the routed mouse button and move events.</summary>
[NotInParallel]
public sealed class MouseInputTests
{
    /// <summary>The number of routed events a button transition raises.</summary>
    private const int ButtonStageCount = 4;

    /// <summary>The number of routed events a pointer motion raises.</summary>
    private const int MoveStageCount = 2;

    /// <summary>The element-local x coordinate used by the press and release checks.</summary>
    private const double PressX = 3;

    /// <summary>The element-local y coordinate used by the press and release checks.</summary>
    private const double PressY = 4;

    /// <summary>The element-local x coordinate used by the motion check.</summary>
    private const double MoveX = 7;

    /// <summary>The element-local y coordinate used by the motion check.</summary>
    private const double MoveY = 9;

    /// <summary>The element-local position used by the press and release checks.</summary>
    private static readonly Point PressPosition = new(PressX, PressY);

    /// <summary>The element-local position used by the motion check.</summary>
    private static readonly Point MovePosition = new(MoveX, MoveY);

    /// <summary>The routed event names of a left button press, in route order.</summary>
    private static readonly string[] PressStages = ["PreviewMouseDown", "PreviewMouseLeftButtonDown", "MouseDown", "MouseLeftButtonDown"];

    /// <summary>The routed event names of a left button release, in route order.</summary>
    private static readonly string[] ReleaseStages = ["PreviewMouseUp", "PreviewMouseLeftButtonUp", "MouseUp", "MouseLeftButtonUp"];

    /// <summary>A left button press routes preview and bubbling events in order and updates the button state.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task LeftPressRoutesPreviewThenBubblingEvents()
    {
        var border = new Border();
        var events = new List<string>();
        var states = new List<MouseButtonState>();
        border.PreviewMouseDown += (_, e) => Record(events, states, PressStages[0], e);
        border.PreviewMouseLeftButtonDown += (_, e) => Record(events, states, PressStages[1], e);
        border.MouseDown += (_, e) => Record(events, states, PressStages[2], e);
        border.MouseLeftButtonDown += (_, e) => Record(events, states, PressStages[3], e);
        border.DispatchPointerPressed(PressPosition);
        await Assert.That(events.Count).IsEqualTo(ButtonStageCount);
        for (var index = 0; index < ButtonStageCount; index++)
        {
            await Assert.That(events[index]).IsEqualTo(PressStages[index]);
            await Assert.That(states[index]).IsEqualTo(MouseButtonState.Pressed);
        }

        await Assert.That(Mouse.LeftButton).IsEqualTo(MouseButtonState.Pressed);
        border.DispatchPointerReleased(PressPosition);
    }

    /// <summary>A left button release routes release events and returns the button to released.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task LeftReleaseRoutesReleaseEventsAndUpdatesState()
    {
        var border = new Border();
        var events = new List<string>();
        var states = new List<MouseButtonState>();
        border.DispatchPointerPressed(PressPosition);
        border.PreviewMouseUp += (_, e) => Record(events, states, ReleaseStages[0], e);
        border.PreviewMouseLeftButtonUp += (_, e) => Record(events, states, ReleaseStages[1], e);
        border.MouseUp += (_, e) => Record(events, states, ReleaseStages[2], e);
        border.MouseLeftButtonUp += (_, e) => Record(events, states, ReleaseStages[3], e);
        border.DispatchPointerReleased(PressPosition);
        await Assert.That(events.Count).IsEqualTo(ButtonStageCount);
        for (var index = 0; index < ButtonStageCount; index++)
        {
            await Assert.That(events[index]).IsEqualTo(ReleaseStages[index]);
            await Assert.That(states[index]).IsEqualTo(MouseButtonState.Released);
        }

        await Assert.That(Mouse.LeftButton).IsEqualTo(MouseButtonState.Released);
    }

    /// <summary>A handled preview event suppresses the bubbling handlers of the same press.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task HandledPreviewEventSuppressesBubblingHandlers()
    {
        var border = new Border();
        var bubbleCalls = 0;
        border.PreviewMouseDown += static (_, e) => e.Handled = true;
        border.MouseDown += (_, _) => bubbleCalls++;
        border.DispatchPointerPressed(PressPosition);
        border.DispatchPointerReleased(PressPosition);
        await Assert.That(bubbleCalls).IsEqualTo(0);
    }

    /// <summary>A pointer motion routes move events whose position is relative to the element.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task MotionRoutesMoveEventsWithElementPosition()
    {
        var border = new Border();
        var positions = new List<Point>();
        border.PreviewMouseMove += (_, e) => positions.Add(e.GetPosition(border));
        border.MouseMove += (_, e) => positions.Add(e.GetPosition(border));
        border.DispatchPointerMoved(MovePosition);
        await Assert.That(positions.Count).IsEqualTo(MoveStageCount);
        await Assert.That(positions[0]).IsEqualTo(MovePosition);
        await Assert.That(positions[1]).IsEqualTo(MovePosition);
    }

    /// <summary>The mouse reports its last position and rejects a null relative element.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task MouseReportsLastPositionAndRejectsNullElement()
    {
        var border = new Border();
        border.DispatchPointerMoved(MovePosition);
        await Assert.That(Mouse.GetPosition(border)).IsEqualTo(MovePosition);
        await Assert.That(Mouse.DirectlyOver).IsSameReferenceAs(border);
        await Assert.That(Mouse.PrimaryDevice.Target).IsSameReferenceAs(border);
        await Assert.That(static () => Mouse.GetPosition(null!)).Throws<ArgumentNullException>();
    }

    /// <summary>A button event exposes the changed button, its state and its click count.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ButtonEventExposesChangedButtonStateAndClickCount()
    {
        var args = new MouseButtonEventArgs(Mouse.PrimaryDevice, 0, MouseButton.Right);
        await Assert.That(args.ChangedButton).IsEqualTo(MouseButton.Right);
        await Assert.That(args.ClickCount).IsEqualTo(0);
        await Assert.That(args.ButtonState).IsEqualTo(MouseButtonState.Released);
        await Assert.That(args.MouseDevice).IsSameReferenceAs(Mouse.PrimaryDevice);
        await Assert.That(args.StylusDevice).IsNull();
    }

    /// <summary>Records one routed event and the left button state it observed.</summary>
    /// <param name="events">The routed event names in arrival order.</param>
    /// <param name="states">The left button states observed in arrival order.</param>
    /// <param name="name">The event name.</param>
    /// <param name="e">The event data.</param>
    private static void Record(List<string> events, List<MouseButtonState> states, string name, MouseButtonEventArgs e)
    {
        events.Add(name);
        states.Add(e.MouseDevice.LeftButton);
    }
}
