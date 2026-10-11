// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Input;
using RPF.Presentation.Input;

namespace RPF.Presentation.Tests;

/// <summary>Verifies that pen reports of a host create tablet and stylus devices and raise the WPF stylus events in the WPF order.</summary>
[NotInParallel]
public sealed class StylusPipelineTests
{
    /// <summary>The horizontal position inside the child element.</summary>
    private const double ChildX = 20;

    /// <summary>The vertical position inside the child element.</summary>
    private const double ChildY = 25;

    /// <summary>The horizontal position inside the other element.</summary>
    private const double OtherX = 70;

    /// <summary>The vertical position inside the other element.</summary>
    private const double OtherY = 75;

    /// <summary>The pressure of a firm press.</summary>
    private const float FirmPressure = 0.8F;

    /// <summary>The number of reports a stroke has.</summary>
    private const int StrokeMoves = 2;

    /// <summary>The time a hold needs in milliseconds.</summary>
    private const int HoldDelay = 900;

    /// <summary>The distance of a drag.</summary>
    private const double DragDistance = 12;

    /// <summary>The number of mouse events a promoted press and release raise.</summary>
    private const int MouseEventCount = 2;

    /// <summary>The log entry that starts the log after a barrel button press.</summary>
    private const string BarrelDownLog = "root:PreviewStylusButtonDown";

    /// <summary>The identifier of the barrel button.</summary>
    private static readonly Guid BarrelButtonGuid = new("f0720328-663b-418f-85a6-9531ae3ecdfa");

    /// <summary>A pen that comes into range creates one stylus tablet and one stylus device, and raises enter before the in-range pair.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ProximityInCreatesTheDevicesAndRaisesEnterThenTheInRangePair()
    {
        var result = PenTouchHarness.Run(static host =>
        {
            host.Pen(HostPointerAction.ProximityIn, ChildX, ChildY);
            var stylus = Stylus.CurrentStylusDevice;
            return (
                Tablets: Tablet.TabletDevices.Count,
                Type: Tablet.CurrentTabletDevice?.Type,
                InRange: stylus?.InRange,
                InAir: stylus?.InAir,
                Valid: stylus?.IsValid,
                Over: ReferenceEquals(stylus?.DirectlyOver, host.Child),
                Owned: stylus is not null && Tablet.CurrentTabletDevice!.StylusDevices.Contains(stylus),
                Log: host.Joined(),
                Promoted: string.Join(",", host.Promotion.Calls));
        });
        await Assert.That(result.Tablets).IsEqualTo(1);
        await Assert.That(result.Type).IsEqualTo(TabletDeviceType.Stylus);
        await Assert.That(result.InRange).IsTrue();
        await Assert.That(result.InAir).IsTrue();
        await Assert.That(result.Valid).IsTrue();
        await Assert.That(result.Over).IsTrue();
        await Assert.That(result.Owned).IsTrue();
        await Assert.That(result.Log).IsEqualTo("root:StylusEnter,child:StylusEnter,root:PreviewStylusInRange,child:PreviewStylusInRange,child:StylusInRange,root:StylusInRange");
        await Assert.That(result.Promoted).IsEqualTo("move");
    }

    /// <summary>After the host is disposed the devices that it created are gone again.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task DisposingTheProcessorRemovesTheDevices()
    {
        var result = PenTouchHarness.Run(static host =>
        {
            host.Pen(HostPointerAction.ProximityIn, ChildX, ChildY);
            host.Processor.Dispose();
            return (Tablet.TabletDevices.Count, Current: Stylus.CurrentStylusDevice, host.Child.IsStylusOver);
        });
        await Assert.That(result.Count).IsEqualTo(0);
        await Assert.That(result.Current).IsNull();
        await Assert.That(result.IsStylusOver).IsFalse();
    }

    /// <summary>A stroke raises the preview and the bubbling event of every kind in order, with the pressure, the in-air state and the position of the report.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task AStrokeRaisesDownMoveAndUpWithTheirPoints()
    {
        var result = PenTouchHarness.Run(static host =>
        {
            host.Pen(HostPointerAction.ProximityIn, ChildX, ChildY);
            host.Log.Clear();
            var seen = new List<string>();
            host.Child.AddHandler(
                Stylus.StylusDownEvent,
                new StylusDownEventHandler((_, e) => seen.Add($"down {e.InAir} {e.GetStylusPoints(host.Child)[0].PressureFactor} {e.GetPosition(host.Child)} {e.TapCount}")));
            host.Child.AddHandler(Stylus.StylusMoveEvent, new StylusEventHandler((_, e) => seen.Add($"move {e.InAir} {e.GetStylusPoints(host.Root)[0].X}")));
            host.Child.AddHandler(Stylus.StylusUpEvent, new StylusEventHandler((_, e) => seen.Add($"up {e.InAir}")));
            host.Pen(HostPointerAction.Down, ChildX, ChildY, FirmPressure);
            host.Pen(HostPointerAction.Move, ChildX + 1, ChildY, FirmPressure);
            host.Pen(HostPointerAction.Move, ChildX + StrokeMoves, ChildY, FirmPressure);
            host.Pen(HostPointerAction.Up, ChildX + StrokeMoves, ChildY, 0);
            return (Log: host.Joined(), Seen: string.Join("|", seen));
        });
        await Assert.That(result.Log).IsEqualTo(
            "root:PreviewStylusDown,child:PreviewStylusDown,child:StylusDown,root:StylusDown,"
            + "root:PreviewStylusMove,child:PreviewStylusMove,child:StylusMove,root:StylusMove,"
            + "root:PreviewStylusMove,child:PreviewStylusMove,child:StylusMove,root:StylusMove,"
            + "root:PreviewStylusUp,child:PreviewStylusUp,child:StylusUp,root:StylusUp,"
            + "root:PreviewStylusSystemGesture:Tap,child:PreviewStylusSystemGesture:Tap,child:StylusSystemGesture:Tap,root:StylusSystemGesture:Tap");
        await Assert.That(result.Seen).IsEqualTo("down False 0.8 10,15 1|move False 21|move False 22|up True");
    }

    /// <summary>A pen in the air raises the in-air move pair, and a pen that moves to another element raises leave and enter.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task InAirMovesRaiseEnterAndLeaveOnTheElementsTheyCross()
    {
        var result = PenTouchHarness.Run(static host =>
        {
            host.Pen(HostPointerAction.ProximityIn, ChildX, ChildY);
            host.Log.Clear();
            host.Pen(HostPointerAction.Move, OtherX, OtherY);
            var stylus = Stylus.CurrentStylusDevice;
            return (
                Log: host.Joined(),
                ChildOver: host.Child.IsStylusOver,
                OtherOver: host.Other.IsStylusDirectlyOver,
                RootOver: host.Root.IsStylusOver,
                Directly: ReferenceEquals(stylus?.DirectlyOver, host.Other));
        });
        await Assert.That(result.Log).IsEqualTo("child:StylusLeave,other:StylusEnter,root:PreviewStylusInAirMove,other:PreviewStylusInAirMove,other:StylusInAirMove,root:StylusInAirMove");
        await Assert.That(result.ChildOver).IsFalse();
        await Assert.That(result.OtherOver).IsTrue();
        await Assert.That(result.RootOver).IsTrue();
        await Assert.That(result.Directly).IsTrue();
    }

    /// <summary>The inverted state of the report is reported by the stylus device and its event arguments, and the barrel button raises the button events.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task EraserAndBarrelStateAreReported()
    {
        var result = PenTouchHarness.Run(static host =>
        {
            host.Pen(HostPointerAction.ProximityIn, ChildX, ChildY, 0, HostPenState.Inverted);
            var inverted = Stylus.CurrentStylusDevice!.Inverted;
            host.Log.Clear();
            host.Pen(HostPointerAction.Move, ChildX, ChildY, 0, HostPenState.Barrel);
            var barrelButton = Stylus.CurrentStylusDevice.StylusButtons.GetStylusButtonByGuid(BarrelButtonGuid);
            var barrelState = barrelButton?.StylusButtonState;
            host.Pen(HostPointerAction.Move, ChildX, ChildY);
            return (inverted, Later: Stylus.CurrentStylusDevice.Inverted, Barrel: barrelState, Log: host.Joined());
        });
        await Assert.That(result.inverted).IsTrue();
        await Assert.That(result.Later).IsFalse();
        await Assert.That(result.Barrel).IsEqualTo(StylusButtonState.Down);
        await Assert.That(result.Log).StartsWith(BarrelDownLog);
        await Assert.That(result.Log).Contains("child:StylusButtonDown,root:StylusButtonDown");
        await Assert.That(result.Log).Contains("child:StylusButtonUp,root:StylusButtonUp");
    }

    /// <summary>A handled preview event stops the bubbling event and the promotion to the mouse.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task AHandledPreviewDownStopsTheBubbleAndThePromotion()
    {
        var result = PenTouchHarness.Run(static host =>
        {
            host.Pen(HostPointerAction.ProximityIn, ChildX, ChildY);
            host.Promotion.Calls.Clear();
            host.Log.Clear();
            host.Child.AddHandler(Stylus.PreviewStylusDownEvent, new StylusDownEventHandler(static (_, e) => e.Handled = true));
            host.Pen(HostPointerAction.Down, ChildX, ChildY);
            host.Pen(HostPointerAction.Up, ChildX, ChildY);
            return (Log: host.Joined(), Promoted: string.Join(",", host.Promotion.Calls));
        });
        await Assert.That(result.Log).DoesNotContain("child:StylusDown");
        await Assert.That(result.Promoted).IsEqualTo(string.Empty);
    }

    /// <summary>An unhandled press and release are promoted to the mouse, and the mouse events report the stylus device.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task UnhandledInputIsPromotedToTheMouseWithTheStylusDevice()
    {
        var result = PenTouchHarness.Run(static host =>
        {
            var devices = new List<bool>();
            host.Child.MouseLeftButtonDown += (_, e) => devices.Add(ReferenceEquals(e.StylusDevice, Stylus.CurrentStylusDevice) && e.StylusDevice is not null);
            host.Child.MouseLeftButtonUp += (_, e) => devices.Add(e.StylusDevice is not null);
            host.Promotion.Forward = (name, position) =>
            {
                if (name == "down")
                {
                    host.Root.DispatchPointerPressed(position);
                }
                else if (name == "up")
                {
                    host.Root.DispatchPointerReleased(position);
                }
            };
            host.Pen(HostPointerAction.ProximityIn, ChildX, ChildY);
            host.Pen(HostPointerAction.Down, ChildX, ChildY);
            host.Pen(HostPointerAction.Up, ChildX, ChildY);
            return (Calls: string.Join(",", host.Promotion.Calls), Devices: devices);
        });
        await Assert.That(result.Calls).IsEqualTo("move,down,up");
        await Assert.That(result.Devices.Count).IsEqualTo(MouseEventCount);
        await Assert.That(result.Devices[0]).IsTrue();
        await Assert.That(result.Devices[1]).IsTrue();
    }

    /// <summary>Leaving the range raises the out-of-range pair, leave events and removes the current stylus.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task LeavingTheRangeRaisesOutOfRangeAndLeave()
    {
        var result = PenTouchHarness.Run(static host =>
        {
            host.Pen(HostPointerAction.ProximityIn, ChildX, ChildY);
            host.Log.Clear();
            host.Pen(HostPointerAction.ProximityOut, ChildX, ChildY);
            return (Log: host.Joined(), Current: Stylus.CurrentStylusDevice, ChildOver: host.Child.IsStylusOver, host.Root.IsStylusOver, Promoted: host.Promotion.Calls[^1]);
        });
        await Assert.That(result.Log).IsEqualTo("root:PreviewStylusOutOfRange,child:PreviewStylusOutOfRange,child:StylusOutOfRange,root:StylusOutOfRange,child:StylusLeave,root:StylusLeave");
        await Assert.That(result.Current).IsNull();
        await Assert.That(result.ChildOver).IsFalse();
        await Assert.That(result.Promoted).IsEqualTo("leave");
    }

    /// <summary>Capturing the stylus redirects its events, sets the capture properties and raises the capture events, and releasing restores them.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task CaptureRedirectsTheEventsAndPublishesTheCaptureState()
    {
        var result = PenTouchHarness.Run(static host =>
        {
            host.Pen(HostPointerAction.ProximityIn, ChildX, ChildY);
            host.Log.Clear();
            var captured = Stylus.Capture(host.Other);
            var stylus = Stylus.CurrentStylusDevice!;
            var state = (
                host.Other.IsStylusCaptured,
                host.Root.IsStylusCaptureWithin,
                host.Other.IsStylusCaptureWithin,
                ReferenceEquals(stylus.Captured, host.Other),
                ReferenceEquals(Stylus.Captured, host.Other));
            var captureLog = host.Joined();
            host.Log.Clear();
            host.Pen(HostPointerAction.Move, ChildX, ChildY);
            var moveLog = host.Joined();
            var released = stylus.Capture(null);
            return (captured, state, captureLog, moveLog, released, host.Other.IsStylusCaptured, host.Root.IsStylusCaptureWithin, Over: ReferenceEquals(stylus.DirectlyOver, host.Child));
        });
        await Assert.That(result.captured).IsTrue();
        await Assert.That(result.state).IsEqualTo((true, true, true, true, true));
        await Assert.That(result.captureLog).StartsWith("other:GotStylusCapture,root:GotStylusCapture");
        await Assert.That(result.moveLog).Contains("other:StylusInAirMove");
        await Assert.That(result.released).IsTrue();
        await Assert.That(result.IsStylusCaptured).IsFalse();
        await Assert.That(result.IsStylusCaptureWithin).IsFalse();
        await Assert.That(result.Over).IsTrue();
    }

    /// <summary>A press that is held still for the hold time raises the hold gestures, and a quick press and release raises a tap.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task HoldAndTapGesturesAreRaised()
    {
        var result = PenTouchHarness.Run(static host =>
        {
            host.Pen(HostPointerAction.ProximityIn, ChildX, ChildY);
            host.Pen(HostPointerAction.Down, ChildX, ChildY);
            host.Log.Clear();
            host.Processor.AdvanceTime(host.Now() + HoldDelay);
            var holdLog = host.Joined();
            host.Log.Clear();
            host.Pen(HostPointerAction.Up, ChildX, ChildY);
            return (holdLog, upLog: host.Joined());
        });
        await Assert.That(result.holdLog).IsEqualTo(
            "root:PreviewStylusSystemGesture:HoldEnter,child:PreviewStylusSystemGesture:HoldEnter,"
            + "child:StylusSystemGesture:HoldEnter,root:StylusSystemGesture:HoldEnter");
        await Assert.That(result.upLog).Contains("child:StylusSystemGesture:HoldLeave");
        await Assert.That(result.upLog).DoesNotContain(":Tap");
        await Assert.That(result.upLog).Contains("child:StylusSystemGesture:RightTap");
    }

    /// <summary>A press that moves beyond the drag distance raises the drag gesture once and no tap.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task MovingFarEnoughRaisesDragAndNoTap()
    {
        var result = PenTouchHarness.Run(static host =>
        {
            host.Pen(HostPointerAction.ProximityIn, ChildX, ChildY);
            host.Pen(HostPointerAction.Down, ChildX, ChildY);
            host.Log.Clear();
            host.Pen(HostPointerAction.Move, ChildX + DragDistance, ChildY);
            host.Pen(HostPointerAction.Move, ChildX + DragDistance + 1, ChildY);
            host.Pen(HostPointerAction.Up, ChildX + DragDistance + 1, ChildY);
            return host.Joined();
        });
        await Assert.That(result).Contains("child:StylusSystemGesture:Drag");
        await Assert.That(result.Split("child:StylusSystemGesture:Drag").Length).IsEqualTo(StrokeMoves);
        await Assert.That(result).DoesNotContain("Tap");
    }

    /// <summary>A second press at the same place within the double tap time raises a tap count of two.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ARepeatedPressCountsTaps()
    {
        var result = PenTouchHarness.Run(static host =>
        {
            var counts = new List<int>();
            host.Child.AddHandler(Stylus.StylusDownEvent, new StylusDownEventHandler((_, e) => counts.Add(e.TapCount)));
            host.Pen(HostPointerAction.ProximityIn, ChildX, ChildY);
            host.Pen(HostPointerAction.Down, ChildX, ChildY);
            host.Pen(HostPointerAction.Up, ChildX, ChildY);
            host.Pen(HostPointerAction.Down, ChildX, ChildY);
            host.Pen(HostPointerAction.Up, ChildX, ChildY);
            return string.Join(",", counts);
        });
        await Assert.That(result).IsEqualTo("1,2");
    }

    /// <summary>A cancelled press promotes a cancellation to the mouse instead of a release.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ACancelledPressPromotesACancel()
    {
        var result = PenTouchHarness.Run(static host =>
        {
            host.Pen(HostPointerAction.ProximityIn, ChildX, ChildY);
            host.Pen(HostPointerAction.Down, ChildX, ChildY);
            host.Pen(HostPointerAction.Cancel, ChildX, ChildY);
            return (Calls: string.Join(",", host.Promotion.Calls), Down: Stylus.CurrentStylusDevice!.InAir);
        });
        await Assert.That(result.Calls).IsEqualTo("move,down,cancel");
        await Assert.That(result.Down).IsTrue();
    }

    /// <summary>The raw position of a stylus device that has not reported input cannot be read.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ReportsOfTheMouseAreIgnored()
    {
        var result = PenTouchHarness.Run(static host =>
        {
            host.Processor.Process(new(HostPointerDevice.Mouse, HostPointerAction.Down, 0, new(ChildX, ChildY), 1, 0, 0, HostPenState.None, 0));
            return (Tablets: Tablet.TabletDevices.Count, Events: host.Log.Count, Calls: host.Promotion.Calls.Count);
        });
        await Assert.That(result.Tablets).IsEqualTo(0);
        await Assert.That(result.Events).IsEqualTo(0);
        await Assert.That(result.Calls).IsEqualTo(0);
    }
}
