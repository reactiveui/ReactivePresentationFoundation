// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Input;
using RPF.Presentation.Input;

namespace RPF.Presentation.Tests;

/// <summary>Verifies that a touch or pen press that is held in place becomes a right click and does not click.</summary>
[NotInParallel]
public sealed class HostPointerPressAndHoldTests
{
    /// <summary>The name that the recording promotion gives to the cancellation of the mouse press.</summary>
    private const string CancelCall = "cancel";

    /// <summary>The horizontal position inside the child element.</summary>
    private const double PointX = 20;

    /// <summary>The vertical position inside the child element.</summary>
    private const double PointY = 25;

    /// <summary>The distance that is far enough to be a drag.</summary>
    private const double DragDistance = 30;

    /// <summary>The time in milliseconds that is longer than the hold time.</summary>
    private const int HoldDelay = 900;

    /// <summary>The identifier of the touch contact.</summary>
    private const int ContactId = 7;

    /// <summary>A pen press that is held cancels the left press and, on release, raises the hold end and the right tap and clicks the right button.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task AHeldPenPressBecomesARightClick()
    {
        var result = PenTouchHarness.Run(static host =>
        {
            host.Pen(HostPointerAction.ProximityIn, PointX, PointY);
            host.Pen(HostPointerAction.Down, PointX, PointY);
            host.Processor.AdvanceTime(host.Now() + HoldDelay);
            host.Log.Clear();
            host.Pen(HostPointerAction.Up, PointX, PointY, 0);
            return (Calls: string.Join(",", host.Promotion.Calls), Gestures: GestureNames(host.Log));
        });

        await Assert.That(result.Calls).Contains("down,");
        await Assert.That(result.Calls).EndsWith($"{CancelCall},down-right,up-right");
        await Assert.That(result.Gestures).IsEqualTo("HoldLeave,RightTap");
    }

    /// <summary>A touch press that is held is promoted the same way.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task AHeldTouchPressBecomesARightClick()
    {
        var result = PenTouchHarness.Run(static host =>
        {
            host.Touch(ContactId, HostPointerAction.Down, PointX, PointY);
            host.Processor.AdvanceTime(host.Now() + HoldDelay);
            host.Log.Clear();
            host.Touch(ContactId, HostPointerAction.Up, PointX, PointY);
            return (Calls: string.Join(",", host.Promotion.Calls), Gestures: GestureNames(host.Log));
        });

        await Assert.That(result.Calls).EndsWith($"{CancelCall},down-right,up-right");
        await Assert.That(result.Gestures).IsEqualTo("HoldLeave,RightTap");
    }

    /// <summary>A held touch ends as a right button click: the left button never comes up, and the right button release asks the element for its context menu.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task AHeldTouchRequestsTheContextMenu()
    {
        var result = PenTouchHarness.Run(static host =>
        {
            var leftUps = 0;
            var rightUps = 0;
            var menus = 0;
            host.Child.MouseLeftButtonUp += (_, _) => leftUps++;
            host.Child.MouseRightButtonUp += (_, _) => rightUps++;
            host.Child.ContextMenuOpening += (_, e) =>
            {
                menus++;
                e.Handled = true;
            };
            host.Promotion.Forward = (name, position) =>
            {
                var local = new Point(position.X - PenTouchHarness.ChildOffset, position.Y - PenTouchHarness.ChildOffset);
                if (name == "down")
                {
                    host.Child.DispatchPointerPressed(local);
                }
                else if (name == CancelCall)
                {
                    host.Child.DispatchPointerCanceled();
                }
                else if (name == "down-right")
                {
                    host.Child.DispatchPointerPressed(local, MouseButton.Right);
                }
                else if (name == "up-right")
                {
                    host.Child.DispatchPointerReleased(local, MouseButton.Right);
                }
            };
            host.Touch(ContactId, HostPointerAction.Down, PointX, PointY);
            host.Processor.AdvanceTime(host.Now() + HoldDelay);
            host.Touch(ContactId, HostPointerAction.Up, PointX, PointY);
            return (leftUps, rightUps, menus);
        });

        await Assert.That(result.leftUps).IsEqualTo(0);
        await Assert.That(result.rightUps).IsEqualTo(1);
        await Assert.That(result.menus).IsEqualTo(1);
    }

    /// <summary>A press that is released before the hold time stays a left click.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task AShortPressStaysALeftClick()
    {
        var calls = PenTouchHarness.Run(static host =>
        {
            host.Touch(ContactId, HostPointerAction.Down, PointX, PointY);
            host.Touch(ContactId, HostPointerAction.Up, PointX, PointY);
            return string.Join(",", host.Promotion.Calls);
        });

        await Assert.That(calls).DoesNotContain(CancelCall);
        await Assert.That(calls).DoesNotContain("-right");
        await Assert.That(calls).EndsWith("up");
    }

    /// <summary>An element that turns press and hold off gets no hold gesture and the press stays a left click.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task PressAndHoldCanBeTurnedOffForAnElement()
    {
        var result = PenTouchHarness.Run(static host =>
        {
            Stylus.SetIsPressAndHoldEnabled(host.Child, false);
            host.Touch(ContactId, HostPointerAction.Down, PointX, PointY);
            host.Log.Clear();
            host.Processor.AdvanceTime(host.Now() + HoldDelay);
            var holdLog = host.Joined();
            host.Touch(ContactId, HostPointerAction.Up, PointX, PointY);
            return (holdLog, Calls: string.Join(",", host.Promotion.Calls), Gestures: GestureNames(host.Log));
        });

        await Assert.That(result.holdLog).IsEqualTo(string.Empty);
        await Assert.That(result.Calls).DoesNotContain(CancelCall);
        await Assert.That(result.Calls).DoesNotContain("-right");
        await Assert.That(result.Gestures).IsEqualTo("Tap");
    }

    /// <summary>A hold that turns into a drag ends the hold and becomes a right drag with the right button down.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task AHoldFollowedByADragIsARightDrag()
    {
        var result = PenTouchHarness.Run(static host =>
        {
            host.Touch(ContactId, HostPointerAction.Down, PointX, PointY);
            host.Processor.AdvanceTime(host.Now() + HoldDelay);
            host.Log.Clear();
            host.Touch(ContactId, HostPointerAction.Move, PointX + DragDistance, PointY);
            host.Touch(ContactId, HostPointerAction.Up, PointX + DragDistance, PointY);
            return (Calls: string.Join(",", host.Promotion.Calls), Gestures: GestureNames(host.Log));
        });

        await Assert.That(result.Gestures).IsEqualTo("HoldLeave,RightDrag");
        await Assert.That(result.Calls).Contains($"{CancelCall},down-right,move");
        await Assert.That(result.Calls).EndsWith("up-right");
    }

    /// <summary>Lists the distinct system gestures of a log in the order they were raised, once for each routed bubbling event.</summary>
    /// <param name="log">The event log.</param>
    /// <returns>The gesture names separated by commas.</returns>
    private static string GestureNames(List<string> log)
    {
        var names = new List<string>();
        foreach (var entry in log)
        {
            if (entry.StartsWith("child:StylusSystemGesture:", StringComparison.Ordinal))
            {
                names.Add(entry["child:StylusSystemGesture:".Length..]);
            }
        }

        return string.Join(",", names);
    }
}
