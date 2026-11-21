// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using RPF.Presentation.Input;

namespace RPF.Platform.Tests;

/// <summary>Checks the mapping of the pen and touch packets of the native backends to the reports of the stylus and touch pipeline.</summary>
public sealed class PenTouchMappingTests
{
    /// <summary>The device value of a pen.</summary>
    private const uint Pen = 1;

    /// <summary>The device value of a touch contact.</summary>
    private const uint TouchContact = 2;

    /// <summary>The pointer kind for motion.</summary>
    private const int Moved = 3;

    /// <summary>The pointer kind for a press.</summary>
    private const int Pressed = 4;

    /// <summary>The pointer kind for a release.</summary>
    private const int Released = 5;

    /// <summary>The pointer kind for leaving the window.</summary>
    private const int Exited = 6;

    /// <summary>The pointer kind for a cancelled gesture.</summary>
    private const int Canceled = 7;

    /// <summary>The pointer kind for a pen that came into range.</summary>
    private const int ProximityEntered = 8;

    /// <summary>The pointer kind for a pen that left the range.</summary>
    private const int ProximityLeft = 9;

    /// <summary>A kind that no backend sends.</summary>
    private const int UnknownKind = 99;

    /// <summary>The pen flag for the eraser end.</summary>
    private const uint Inverted = 1;

    /// <summary>The pen flag for the barrel button.</summary>
    private const uint Barrel = 2;

    /// <summary>The scale of the window in the position test.</summary>
    private const double Scale = 2;

    /// <summary>The horizontal position of the packet in buffer pixels.</summary>
    private const float PacketX = 40;

    /// <summary>The vertical position of the packet in buffer pixels.</summary>
    private const float PacketY = 20;

    /// <summary>The contact identifier of the packet.</summary>
    private const uint PacketId = 5;

    /// <summary>The pressure of the packet.</summary>
    private const float PacketPressure = 0.5F;

    /// <summary>The x tilt of the packet in degrees.</summary>
    private const float PacketTiltX = -30;

    /// <summary>The y tilt of the packet in degrees.</summary>
    private const float PacketTiltY = 45;

    /// <summary>The width of the contact area of the packet in buffer pixels.</summary>
    private const float ContactWidth = 30;

    /// <summary>The height of the contact area of the packet in buffer pixels.</summary>
    private const float ContactHeight = 50;

    /// <summary>The time of the packet in the tests.</summary>
    private const int Timestamp = 123;

    /// <summary>The pointer kinds map to the actions of the pipeline, and leaving the window cancels touch but takes a pen out of range.</summary>
    /// <param name="device">The device value.</param>
    /// <param name="kind">The pointer kind.</param>
    /// <param name="expected">The expected action.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(Pen, Moved, HostPointerAction.Move)]
    [Arguments(Pen, Pressed, HostPointerAction.Down)]
    [Arguments(Pen, Released, HostPointerAction.Up)]
    [Arguments(Pen, Canceled, HostPointerAction.Cancel)]
    [Arguments(Pen, ProximityEntered, HostPointerAction.ProximityIn)]
    [Arguments(Pen, ProximityLeft, HostPointerAction.ProximityOut)]
    [Arguments(Pen, Exited, HostPointerAction.ProximityOut)]
    [Arguments(TouchContact, Exited, HostPointerAction.Cancel)]
    [Arguments(TouchContact, Pressed, HostPointerAction.Down)]
    public async Task KindsMapToActions(uint device, int kind, HostPointerAction expected)
    {
        var mapped = PenTouchMapping.TryCreateReport(new() { Device = device, Kind = kind }, 1, Timestamp, out var report);

        await Assert.That(mapped).IsTrue();
        await Assert.That(report.Action).IsEqualTo(expected);
        await Assert.That(report.Device).IsEqualTo(device == Pen ? HostPointerDevice.Pen : HostPointerDevice.Touch);
    }

    /// <summary>An unknown kind is not mapped.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task UnknownKindsAreNotMapped() =>
        await Assert.That(PenTouchMapping.TryCreateReport(new() { Device = Pen, Kind = UnknownKind }, 1, Timestamp, out _)).IsFalse();

    /// <summary>The position is divided by the scale, and the pressure, tilt, identifier, flags and time are carried over.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ValuesAreCarriedOver()
    {
        var packet = new NativePointerEvent
        {
            Device = Pen,
            Kind = Moved,
            X = PacketX,
            Y = PacketY,
            PointerId = PacketId,
            Pressure = PacketPressure,
            TiltX = PacketTiltX,
            TiltY = PacketTiltY,
            PenFlags = Inverted | Barrel,
        };

        _ = PenTouchMapping.TryCreateReport(packet, Scale, Timestamp, out var report);

        await Assert.That(report.Position).IsEqualTo(new(PacketX / Scale, PacketY / Scale));
        await Assert.That(report.PointerId).IsEqualTo((int)PacketId);
        await Assert.That(report.Pressure).IsEqualTo(PacketPressure);
        await Assert.That(report.TiltX).IsEqualTo(PacketTiltX);
        await Assert.That(report.TiltY).IsEqualTo(PacketTiltY);
        await Assert.That(report.PenState).IsEqualTo(HostPenState.Inverted | HostPenState.Barrel);
        await Assert.That(report.Timestamp).IsEqualTo(Timestamp);
    }

    /// <summary>The contact size of a touch packet is converted from buffer pixels to device independent pixels like the position.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task TheContactSizeIsScaledLikeThePosition()
    {
        var packet = new NativePointerEvent { Device = TouchContact, Kind = Pressed, X = PacketX, Y = PacketY, PointerId = PacketId, ContactWidth = ContactWidth, ContactHeight = ContactHeight };

        _ = PenTouchMapping.TryCreateReport(packet, Scale, Timestamp, out var report);

        await Assert.That(report.ContactWidth).IsEqualTo(ContactWidth / (float)Scale);
        await Assert.That(report.ContactHeight).IsEqualTo(ContactHeight / (float)Scale);
    }

    /// <summary>Packets of the mouse are not pen or touch packets.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task MousePacketsAreNotPenOrTouch()
    {
        await Assert.That(PenTouchMapping.IsPenOrTouch(new() { Device = 0 })).IsFalse();
        await Assert.That(PenTouchMapping.IsPenOrTouch(new() { Device = Pen })).IsTrue();
        await Assert.That(PenTouchMapping.IsPenOrTouch(new() { Device = TouchContact })).IsTrue();
    }
}
