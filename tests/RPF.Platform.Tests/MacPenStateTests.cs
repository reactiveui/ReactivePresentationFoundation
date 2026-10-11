// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using RPF.Platform.Input;
using RPF.Platform.MacOS;

namespace RPF.Platform.Tests;

/// <summary>Verifies that the tablet events of a macOS window map to pen packets of the host, without AppKit.</summary>
public sealed class MacPenStateTests
{
    /// <summary>The <c>NSPointingDeviceTypePen</c> value.</summary>
    private const long PenDevice = 1;

    /// <summary>The <c>NSPointingDeviceTypeEraser</c> value.</summary>
    private const long EraserDevice = 3;

    /// <summary>The horizontal position of the events.</summary>
    private const float X = 12;

    /// <summary>The vertical position of the events.</summary>
    private const float Y = 34;

    /// <summary>The pressure of the events.</summary>
    private const float Pressure = 0.6F;

    /// <summary>The tilt of AppKit that is half of the highest tilt.</summary>
    private const double HalfTilt = 0.5;

    /// <summary>A tilt that is beyond the highest tilt of AppKit.</summary>
    private const double BeyondTilt = 5;

    /// <summary>The tilt in degrees that half of the highest tilt is.</summary>
    private const float HalfTiltDegrees = 45;

    /// <summary>The <c>NSEventButtonMask</c> bit of the lower side button of a pen.</summary>
    private const ulong LowerSideButton = 0x2;

    /// <summary>The <c>NSEventButtonMask</c> bit of the tip of a pen.</summary>
    private const ulong TipButton = 0x1;

    /// <summary>The <c>NSEventSubtypeMouseEvent</c> value of an ordinary mouse event.</summary>
    private const long NoSubtype = 0;

    /// <summary>The <c>NSEventSubtypeTabletProximity</c> value, which is not a tablet point.</summary>
    private const long ProximitySubtype = 2;

    /// <summary>The number of packets of a stroke with a proximity entry and exit.</summary>
    private const int StrokePackets = 5;

    /// <summary>A stroke that starts with a proximity event becomes a proximity entry, a press, a move, a release and a proximity exit.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task AStrokeBecomesPenPackets()
    {
        var packets = new List<InputPacket>();
        var state = new MacPenState(packets.Add);
        var point = new MacPenPoint(X, Y, Pressure, 0, 0, TipButton);

        state.Proximity(true, PenDevice, X, Y);
        state.Point(MacPenPhase.Pressed, PenDevice, point);
        state.Point(MacPenPhase.Moved, PenDevice, point);
        state.Point(MacPenPhase.Released, PenDevice, point);
        state.Proximity(false, PenDevice, X, Y);

        await Assert.That(packets.Count).IsEqualTo(StrokePackets);
        await Assert.That(packets[0].Kind).IsEqualTo(InputPacket.PointerProximityEntered);
        await Assert.That(packets[1].Kind).IsEqualTo(InputPacket.PointerPressed);
        await Assert.That(packets[1].Button).IsEqualTo(1U);
        await Assert.That(packets[1].Pressure).IsEqualTo(Pressure);
        await Assert.That(packets[2].Kind).IsEqualTo(InputPacket.PointerMoved);
        await Assert.That(packets[3].Kind).IsEqualTo(InputPacket.PointerReleased);
        await Assert.That(packets[3].Pressure).IsEqualTo(0F);
        await Assert.That(packets[4].Kind).IsEqualTo(InputPacket.PointerProximityLeft);
        await Assert.That(packets[2].Device).IsEqualTo(InputPacket.DevicePen);
        await Assert.That(packets[2].X).IsEqualTo(X);
        await Assert.That(packets[2].Y).IsEqualTo(Y);
    }

    /// <summary>An eraser pointing device inverts the pen, and a side button sets the barrel flag.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task EraserAndSideButtonsSetThePenFlags()
    {
        var packets = new List<InputPacket>();
        var state = new MacPenState(packets.Add);

        state.Proximity(true, EraserDevice, X, Y);
        state.Point(MacPenPhase.Moved, EraserDevice, new(X, Y, 0, 0, 0, LowerSideButton));
        state.Point(MacPenPhase.Moved, PenDevice, new(X, Y, 0, 0, 0, 0));

        await Assert.That(packets[0].PenFlags).IsEqualTo(InputPacket.PenInverted);
        await Assert.That(packets[1].PenFlags).IsEqualTo(InputPacket.PenInverted | InputPacket.PenBarrel);
        await Assert.That(packets[2].PenFlags).IsEqualTo(0U);
    }

    /// <summary>A tablet that sends no proximity event brings the pen into range with its first point, and leaving while down releases first.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task PointsWithoutProximityEnterTheRangeAndExitReleases()
    {
        var packets = new List<InputPacket>();
        var state = new MacPenState(packets.Add);

        state.Point(MacPenPhase.Pressed, PenDevice, new(X, Y, Pressure, 0, 0, TipButton));
        state.Proximity(false, PenDevice, X, Y);
        state.Proximity(false, PenDevice, X, Y);

        await Assert.That(packets.Count).IsEqualTo(StrokePackets - 1);
        await Assert.That(packets[0].Kind).IsEqualTo(InputPacket.PointerProximityEntered);
        await Assert.That(packets[1].Kind).IsEqualTo(InputPacket.PointerPressed);
        await Assert.That(packets[2].Kind).IsEqualTo(InputPacket.PointerReleased);
        await Assert.That(packets[3].Kind).IsEqualTo(InputPacket.PointerProximityLeft);
    }

    /// <summary>The tilt of AppKit converts to degrees and is clamped, and only the tablet point subtype is a tablet event.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task TiltAndSubtypeConversions()
    {
        await Assert.That(MacPenState.ToDegrees(HalfTilt)).IsEqualTo(HalfTiltDegrees);
        await Assert.That(MacPenState.ToDegrees(-1)).IsEqualTo(-MacPenState.DegreesPerTilt);
        await Assert.That(MacPenState.ToDegrees(BeyondTilt)).IsEqualTo(MacPenState.DegreesPerTilt);
        await Assert.That(MacPenState.IsTabletPoint(MacPenState.TabletPointSubtype)).IsTrue();
        await Assert.That(MacPenState.IsTabletPoint(NoSubtype)).IsFalse();
        await Assert.That(MacPenState.IsTabletPoint(ProximitySubtype)).IsFalse();
    }
}
