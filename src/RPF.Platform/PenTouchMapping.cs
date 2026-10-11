// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using RPF.Platform.Input;
using RPF.Presentation.Input;

namespace RPF.Platform;

/// <summary>Maps the pen and touch packets of the native backends to the reports of the stylus and touch pipeline.</summary>
internal static class PenTouchMapping
{
    /// <summary>Gets whether a packet describes a pen or a touch contact rather than a mouse.</summary>
    /// <param name="pointer">The packet.</param>
    /// <returns>Whether the packet is a pen or a touch packet.</returns>
    internal static bool IsPenOrTouch(NativePointerEvent pointer) => pointer.Device is InputPacket.DevicePen or InputPacket.DeviceTouch;

    /// <summary>Creates the report of a pen or touch packet.</summary>
    /// <param name="pointer">The packet, whose position is in pixels of the window buffer.</param>
    /// <param name="scale">The number of buffer pixels per device independent pixel.</param>
    /// <param name="timestamp">The time of the packet in milliseconds.</param>
    /// <param name="report">The report.</param>
    /// <returns>Whether the packet has a kind that the pipeline understands.</returns>
    internal static bool TryCreateReport(NativePointerEvent pointer, double scale, int timestamp, out HostPointerReport report)
    {
        var device = pointer.Device == InputPacket.DeviceTouch ? HostPointerDevice.Touch : HostPointerDevice.Pen;
        report = default;
        if (MapAction(device, pointer.Kind) is not { } action)
        {
            return false;
        }

        report = new(
            device,
            action,
            unchecked((int)pointer.PointerId),
            new(pointer.X / scale, pointer.Y / scale),
            pointer.Pressure,
            pointer.TiltX,
            pointer.TiltY,
            MapPenState(pointer.PenFlags),
            timestamp,
            (float)(pointer.ContactWidth / scale),
            (float)(pointer.ContactHeight / scale));
        return true;
    }

    /// <summary>Maps the kind of a packet to the action of a report.</summary>
    /// <param name="device">The device kind.</param>
    /// <param name="kind">The packet kind.</param>
    /// <returns>The action, or null when the kind is not understood.</returns>
    private static HostPointerAction? MapAction(HostPointerDevice device, int kind) => kind switch
    {
        (int)InputPacket.PointerMoved => HostPointerAction.Move,
        (int)InputPacket.PointerPressed => HostPointerAction.Down,
        (int)InputPacket.PointerReleased => HostPointerAction.Up,
        (int)InputPacket.PointerCanceled => HostPointerAction.Cancel,
        (int)InputPacket.PointerProximityEntered => HostPointerAction.ProximityIn,
        (int)InputPacket.PointerProximityLeft => HostPointerAction.ProximityOut,
        (int)InputPacket.PointerExited => device == HostPointerDevice.Touch ? HostPointerAction.Cancel : HostPointerAction.ProximityOut,
        _ => null,
    };

    /// <summary>Maps the pen flags of a packet to the pen state of a report.</summary>
    /// <param name="flags">The pen flags of the packet.</param>
    /// <returns>The pen state.</returns>
    private static HostPenState MapPenState(uint flags)
    {
        var state = HostPenState.None;
        if ((flags & InputPacket.PenInverted) != 0)
        {
            state |= HostPenState.Inverted;
        }

        if ((flags & InputPacket.PenBarrel) != 0)
        {
            state |= HostPenState.Barrel;
        }

        return state;
    }
}
