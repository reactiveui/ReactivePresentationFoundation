// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using RPF.Platform.Input;

namespace RPF.Wayland;

/// <summary>Queues the pen and touch input of the compositor.</summary>
internal sealed partial class WaylandWindow
{
    /// <summary>Queues a pen sample of a tablet tool.</summary>
    /// <param name="sample">The sample, whose position is in surface units.</param>
    /// <param name="toolId">The object id of the tool, which identifies the pen.</param>
    internal void OnPenSample(WaylandPenSample sample, uint toolId) => Input.Push(new()
    {
        Category = InputPacket.PointerCategory,
        Kind = sample.Kind,
        X = (float)(sample.X * ScaleFactor),
        Y = (float)(sample.Y * ScaleFactor),
        Button = sample.Kind is InputPacket.PointerPressed or InputPacket.PointerReleased ? 1U : 0U,
        Device = InputPacket.DevicePen,
        PointerId = toolId,
        Pressure = sample.Pressure,
        TiltX = sample.TiltX,
        TiltY = sample.TiltY,
        PenFlags = sample.Flags,
    });

    /// <summary>Queues a touch contact event.</summary>
    /// <param name="kind">The pointer kind: pressed, moved, released or cancelled.</param>
    /// <param name="id">The contact id of the compositor.</param>
    /// <param name="x">The x position in surface units.</param>
    /// <param name="y">The y position in surface units.</param>
    /// <param name="width">The width of the contact area in surface units, or 0 when unknown.</param>
    /// <param name="height">The height of the contact area in surface units, or 0 when unknown.</param>
    internal void OnTouch(uint kind, int id, double x, double y, float width, float height) => Input.Push(new()
    {
        Category = InputPacket.PointerCategory,
        Kind = kind,
        X = (float)(x * ScaleFactor),
        Y = (float)(y * ScaleFactor),
        Button = kind is InputPacket.PointerPressed or InputPacket.PointerReleased ? 1U : 0U,
        Device = InputPacket.DeviceTouch,
        PointerId = unchecked((uint)id),
        Pressure = kind is InputPacket.PointerReleased or InputPacket.PointerCanceled ? 0F : 1F,
        ContactWidth = (float)(width * ScaleFactor),
        ContactHeight = (float)(height * ScaleFactor),
    });
}
