// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Input;
using RPF.Presentation.Input;

namespace RPF.Presentation.Tests;

/// <summary>Verifies that touch reports of a host raise the WPF touch events, track the touch state of the elements and promote the primary contact to the mouse.</summary>
[NotInParallel]
public sealed class TouchPipelineTests
{
    /// <summary>The horizontal position inside the child element.</summary>
    private const double ChildX = 20;

    /// <summary>The vertical position inside the child element.</summary>
    private const double ChildY = 25;

    /// <summary>The horizontal position inside the other element.</summary>
    private const double OtherX = 70;

    /// <summary>The vertical position inside the other element.</summary>
    private const double OtherY = 75;

    /// <summary>The identifier of the first contact.</summary>
    private const int FirstContact = 1;

    /// <summary>The identifier of the second contact.</summary>
    private const int SecondContact = 2;

    /// <summary>A touch contact raises the touch events after the stylus events, and a touch tablet with a stylus device appears.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ATouchRaisesTheStylusAndThenTheTouchEvents()
    {
        var result = PenTouchHarness.Run(static host =>
        {
            host.Touch(FirstContact, HostPointerAction.Down, ChildX, ChildY);
            var tablet = Tablet.TabletDevices.Count > 0 ? Tablet.TabletDevices[0] : null;
            var devices = (Tablets: Tablet.TabletDevices.Count, Type: tablet?.Type, Styluses: tablet?.StylusDevices.Count);
            host.Touch(FirstContact, HostPointerAction.Move, ChildX + 1, ChildY);
            host.Touch(FirstContact, HostPointerAction.Up, ChildX + 1, ChildY);
            return (devices, Log: host.Joined(), After: (Tablet.TabletDevices.Count, Tablet.TabletDevices[0].StylusDevices.Count));
        });
        await Assert.That(result.devices).IsEqualTo((1, TabletDeviceType.Touch, 1));
        await Assert.That(result.Log).Contains("child:StylusDown,root:StylusDown,root:TouchEnter,child:TouchEnter,root:PreviewTouchDown,child:PreviewTouchDown,child:TouchDown,root:TouchDown");
        await Assert.That(result.Log).Contains("root:PreviewTouchMove,child:PreviewTouchMove,child:TouchMove,root:TouchMove");
        await Assert.That(result.Log).Contains("root:PreviewTouchUp,child:PreviewTouchUp,child:TouchUp,root:TouchUp");
        await Assert.That(result.After).IsEqualTo((1, 0));
    }

    /// <summary>The touch state properties of the elements follow the contact, and touch enter and leave are raised along the chain.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task TouchStatePropertiesAndEnterLeaveFollowTheContact()
    {
        var result = PenTouchHarness.Run(static host =>
        {
            host.Touch(FirstContact, HostPointerAction.Down, ChildX, ChildY);
            var down = (
                host.Child.AreAnyTouchesDirectlyOver,
                host.Child.AreAnyTouchesOver,
                host.Root.AreAnyTouchesOver,
                host.Root.AreAnyTouchesDirectlyOver,
                CountOf(host.Child.TouchesOver),
                CountOf(host.Child.TouchesDirectlyOver));
            var enterLog = host.Joined();
            host.Log.Clear();
            host.Touch(FirstContact, HostPointerAction.Up, ChildX, ChildY);
            var up = (host.Child.AreAnyTouchesDirectlyOver, host.Child.AreAnyTouchesOver, host.Root.AreAnyTouchesOver);
            return (down, up, enterLog, leaveLog: host.Joined());
        });
        await Assert.That(result.down).IsEqualTo((true, true, true, false, 1, 1));
        await Assert.That(result.up).IsEqualTo((false, false, false));
        await Assert.That(result.enterLog).Contains("root:TouchEnter,child:TouchEnter");
        await Assert.That(result.leaveLog).Contains("child:TouchLeave,root:TouchLeave");
    }

    /// <summary>The primary contact is promoted to the mouse, and a second contact is not.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task OnlyThePrimaryContactIsPromotedToTheMouse()
    {
        var result = PenTouchHarness.Run(static host =>
        {
            host.Touch(FirstContact, HostPointerAction.Down, ChildX, ChildY);
            host.Touch(SecondContact, HostPointerAction.Down, OtherX, OtherY);
            host.Touch(SecondContact, HostPointerAction.Move, OtherX + 1, OtherY);
            host.Touch(FirstContact, HostPointerAction.Move, ChildX + 1, ChildY);
            host.Touch(SecondContact, HostPointerAction.Up, OtherX + 1, OtherY);
            host.Touch(FirstContact, HostPointerAction.Up, ChildX + 1, ChildY);
            return string.Join(",", host.Promotion.Calls);
        });
        await Assert.That(result).IsEqualTo("down,move,up");
    }

    /// <summary>A handled touch down stops the promotion to the mouse.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task AHandledTouchDownIsNotPromoted()
    {
        var result = PenTouchHarness.Run(static host =>
        {
            host.Child.AddHandler(UIElement.TouchDownEvent, new EventHandler<TouchEventArgs>(static (_, e) => e.Handled = true));
            host.Touch(FirstContact, HostPointerAction.Down, ChildX, ChildY);
            host.Touch(FirstContact, HostPointerAction.Up, ChildX, ChildY);
            return string.Join(",", host.Promotion.Calls);
        });
        await Assert.That(result).IsEqualTo(string.Empty);
    }

    /// <summary>A touch device that is captured keeps the touch events on the capturing element and publishes the capture properties in a shown window.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task CaptureRedirectsTouchEventsAndPublishesTheCaptureState()
    {
        var result = await PenTouchHarness.RunInWindow(static host =>
        {
            TouchDevice? device = null;
            host.Child.AddHandler(UIElement.TouchDownEvent, new EventHandler<TouchEventArgs>((_, e) =>
            {
                device = e.TouchDevice;
                _ = host.Other.CaptureTouch(e.TouchDevice);
            }));
            host.Touch(FirstContact, HostPointerAction.Down, ChildX, ChildY);
            var state = (
                host.Other.AreAnyTouchesCaptured,
                host.Root.AreAnyTouchesCapturedWithin,
                CountOf(host.Other.TouchesCaptured),
                ReferenceEquals(device?.Captured, host.Other),
                host.Other.AreAnyTouchesDirectlyOver);
            host.Log.Clear();
            host.Touch(FirstContact, HostPointerAction.Move, ChildX + 1, ChildY);
            var moveLog = host.Joined();
            host.Touch(FirstContact, HostPointerAction.Up, ChildX + 1, ChildY);
            return (state, moveLog, Released: host.Other.AreAnyTouchesCaptured, WithinReleased: host.Root.AreAnyTouchesCapturedWithin);
        });
        await Assert.That(result.state).IsEqualTo((true, true, 1, true, true));
        await Assert.That(result.moveLog).Contains("other:TouchMove");
        await Assert.That(result.moveLog).DoesNotContain("child:TouchMove");
        await Assert.That(result.Released).IsFalse();
        await Assert.That(result.WithinReleased).IsFalse();
    }

    /// <summary>A cancelled contact releases its state and promotes a cancellation to the mouse.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ACancelledContactIsReleased()
    {
        var result = PenTouchHarness.Run(static host =>
        {
            host.Touch(FirstContact, HostPointerAction.Down, ChildX, ChildY);
            host.Touch(FirstContact, HostPointerAction.Cancel, ChildX, ChildY);
            return (Over: host.Child.AreAnyTouchesOver, Calls: string.Join(",", host.Promotion.Calls), Styluses: Tablet.TabletDevices[0].StylusDevices.Count);
        });
        await Assert.That(result.Over).IsFalse();
        await Assert.That(result.Calls).IsEqualTo("down,cancel");
        await Assert.That(result.Styluses).IsEqualTo(0);
    }

    /// <summary>The frame reported event carries the contacts of every active touch device.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task TouchFramesCarryTheActiveContacts()
    {
        var result = PenTouchHarness.Run(static host =>
        {
            var counts = new List<int>();
            TouchFrameEventHandler handler = (_, e) => counts.Add(e.GetTouchPoints(host.Root).Count);
            Touch.FrameReported += handler;
            try
            {
                host.Touch(FirstContact, HostPointerAction.Down, ChildX, ChildY);
                host.Touch(SecondContact, HostPointerAction.Down, OtherX, OtherY);
                host.Touch(SecondContact, HostPointerAction.Up, OtherX, OtherY);
                host.Touch(FirstContact, HostPointerAction.Up, ChildX, ChildY);
            }
            finally
            {
                Touch.FrameReported -= handler;
            }

            return string.Join(",", counts);
        });
        await Assert.That(result).IsEqualTo("1,2,2,1");
    }

    /// <summary>Counts the touch devices of a sequence.</summary>
    /// <param name="devices">The devices.</param>
    /// <returns>The number of devices.</returns>
    private static int CountOf(IEnumerable<TouchDevice> devices)
    {
        var count = 0;
        foreach (var unused in devices)
        {
            count++;
        }

        return count;
    }
}
