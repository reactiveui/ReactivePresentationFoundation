// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using RPF.Platform.Input;

namespace RPF.Platform.Linux.Tests;

/// <summary>Checks that the host input packet carries the device kind, contact, pressure, tilt and pen state of pen and touch input.</summary>
public sealed class InputPacketPenTouchTests
{
    /// <summary>The identifier of the contact.</summary>
    private const uint Contact = 4;

    /// <summary>The pressure of the packet.</summary>
    private const float Pressure = 0.25F;

    /// <summary>The x tilt of the packet.</summary>
    private const float TiltX = -20;

    /// <summary>The y tilt of the packet.</summary>
    private const float TiltY = 35;

    /// <summary>A packet without a device is a mouse packet, so the existing mouse paths keep their meaning.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task PacketsAreMousePacketsByDefault()
    {
        var packet = new InputPacket { Category = InputPacket.PointerCategory, Kind = InputPacket.PointerPressed };

        await Assert.That(packet.Device).IsEqualTo(InputPacket.DeviceMouse);
        await Assert.That(packet.PointerId).IsEqualTo(0U);
        await Assert.That(packet.Pressure).IsEqualTo(0F);
        await Assert.That(packet.PenFlags).IsEqualTo(0U);
    }

    /// <summary>The queue keeps the pen and touch fields of a packet.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task TheQueueKeepsThePenAndTouchFields()
    {
        var queue = new InputQueue();
        queue.Push(new()
        {
            Category = InputPacket.PointerCategory,
            Kind = InputPacket.PointerMoved,
            Device = InputPacket.DevicePen,
            PointerId = Contact,
            Pressure = Pressure,
            TiltX = TiltX,
            TiltY = TiltY,
            PenFlags = InputPacket.PenInverted | InputPacket.PenBarrel,
        });
        queue.Push(new() { Category = InputPacket.PointerCategory, Kind = InputPacket.PointerPressed, Device = InputPacket.DeviceTouch, PointerId = Contact });

        var first = queue.TryDequeue(out var pen);
        var second = queue.TryDequeue(out var touch);

        await Assert.That(first).IsEqualTo(1);
        await Assert.That(pen.Device).IsEqualTo(InputPacket.DevicePen);
        await Assert.That(pen.PointerId).IsEqualTo(Contact);
        await Assert.That(pen.Pressure).IsEqualTo(Pressure);
        await Assert.That(pen.TiltX).IsEqualTo(TiltX);
        await Assert.That(pen.TiltY).IsEqualTo(TiltY);
        await Assert.That(pen.PenFlags).IsEqualTo(InputPacket.PenInverted | InputPacket.PenBarrel);
        await Assert.That(second).IsEqualTo(1);
        await Assert.That(touch.Device).IsEqualTo(InputPacket.DeviceTouch);
    }
}
