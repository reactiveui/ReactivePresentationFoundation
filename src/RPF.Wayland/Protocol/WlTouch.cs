// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using RPF.Wayland.Wire;

namespace RPF.Wayland.Protocol;

/// <summary>A touch screen (wl_touch).</summary>
internal sealed class WlTouch : WaylandObject
{
    /// <summary>The release request opcode, available since version 3.</summary>
    private const int ReleaseRequest = 0;

    /// <summary>The first protocol version that supports release.</summary>
    private const uint ReleaseVersion = 3;

    /// <summary>The down event opcode.</summary>
    private const int DownEvent = 0;

    /// <summary>The up event opcode.</summary>
    private const int UpEvent = 1;

    /// <summary>The motion event opcode.</summary>
    private const int MotionEvent = 2;

    /// <summary>The frame event opcode.</summary>
    private const int FrameEvent = 3;

    /// <summary>The cancel event opcode.</summary>
    private const int CancelEvent = 4;

    /// <summary>The shape event opcode, available since version 6.</summary>
    private const int ShapeEvent = 5;

    /// <summary>The orientation event opcode, available since version 6.</summary>
    private const int OrientationEvent = 6;

    /// <summary>Whether the device has been retired.</summary>
    private bool _released;

    /// <summary>Initializes a new instance of the <see cref="WlTouch"/> class.</summary>
    /// <param name="connection">The owning connection.</param>
    internal WlTouch(WaylandConnection connection)
        : base(connection, connection.AllocateId())
    {
    }

    /// <summary>Gets or sets the handler called when a contact touches a surface, with the contact id, the surface id, x and y in surface units.</summary>
    internal Action<int, uint, double, double>? Down { get; set; }

    /// <summary>Gets or sets the handler called when a contact leaves the surface, with the contact id.</summary>
    internal Action<int>? Up { get; set; }

    /// <summary>Gets or sets the handler called when a contact moves, with the contact id, x and y in surface units.</summary>
    internal Action<int, double, double>? Motion { get; set; }

    /// <summary>Gets or sets the handler called when a group of touch events is complete.</summary>
    internal Action? FrameEnded { get; set; }

    /// <summary>Gets or sets the handler called when the compositor cancels every contact.</summary>
    internal Action? Canceled { get; set; }

    /// <summary>Gets or sets the handler called when the shape of a contact is reported, with the contact id and the major and minor diameters of the contact ellipse in surface units.</summary>
    internal Action<int, double, double>? ShapeChanged { get; set; }

    /// <summary>Gets or sets the handler called when the orientation of a contact is reported, with the contact id and the angle in degrees of the major axis from the vertical.</summary>
    internal Action<int, double>? OrientationChanged { get; set; }

    /// <summary>Retires this device and releases it on versions supporting the request.</summary>
    /// <param name="version">The bound seat version inherited by the device.</param>
    internal void Release(uint version)
    {
        if (_released)
        {
            return;
        }

        _released = true;
        Down = null;
        Up = null;
        Motion = null;
        FrameEnded = null;
        Canceled = null;
        ShapeChanged = null;
        OrientationChanged = null;
        if (version < ReleaseVersion)
        {
            return;
        }

        var writer = Request(ReleaseRequest);
        writer.End();
    }

    /// <inheritdoc />
    internal override void Dispatch(int opcode, ref WireReader body)
    {
        if (_released)
        {
            return;
        }

        _ = opcode switch
        {
            DownEvent => AnnounceDown(ref body),
            UpEvent => AnnounceUp(ref body),
            MotionEvent => AnnounceMotion(ref body),
            FrameEvent => AnnounceFrame(),
            CancelEvent => AnnounceCancel(),
            ShapeEvent => AnnounceShape(ref body),
            OrientationEvent => AnnounceOrientation(ref body),
            _ => false,
        };
    }

    /// <summary>Reads a down event.</summary>
    /// <param name="body">The event arguments.</param>
    /// <returns>Always <see langword="true"/>.</returns>
    private bool AnnounceDown(ref WireReader body)
    {
        Connection.InputSerial = body.ReadUInt();
        _ = body.ReadUInt();
        var surface = body.ReadUInt();
        var id = body.ReadInt();
        var x = body.ReadFixed();
        var y = body.ReadFixed();
        Down?.Invoke(id, surface, x, y);
        return true;
    }

    /// <summary>Reads an up event.</summary>
    /// <param name="body">The event arguments.</param>
    /// <returns>Always <see langword="true"/>.</returns>
    private bool AnnounceUp(ref WireReader body)
    {
        Connection.InputSerial = body.ReadUInt();
        _ = body.ReadUInt();
        Up?.Invoke(body.ReadInt());
        return true;
    }

    /// <summary>Reads a motion event.</summary>
    /// <param name="body">The event arguments.</param>
    /// <returns>Always <see langword="true"/>.</returns>
    private bool AnnounceMotion(ref WireReader body)
    {
        _ = body.ReadUInt();
        var id = body.ReadInt();
        var x = body.ReadFixed();
        var y = body.ReadFixed();
        Motion?.Invoke(id, x, y);
        return true;
    }

    /// <summary>Notifies the handler that a group of touch events is complete.</summary>
    /// <returns>Always <see langword="true"/>.</returns>
    private bool AnnounceFrame()
    {
        FrameEnded?.Invoke();
        return true;
    }

    /// <summary>Reads a shape event.</summary>
    /// <param name="body">The event arguments.</param>
    /// <returns>Always <see langword="true"/>.</returns>
    private bool AnnounceShape(ref WireReader body)
    {
        var id = body.ReadInt();
        var major = body.ReadFixed();
        var minor = body.ReadFixed();
        ShapeChanged?.Invoke(id, major, minor);
        return true;
    }

    /// <summary>Reads an orientation event.</summary>
    /// <param name="body">The event arguments.</param>
    /// <returns>Always <see langword="true"/>.</returns>
    private bool AnnounceOrientation(ref WireReader body)
    {
        var id = body.ReadInt();
        OrientationChanged?.Invoke(id, body.ReadFixed());
        return true;
    }

    /// <summary>Notifies the handler that the compositor cancelled the contacts.</summary>
    /// <returns>Always <see langword="true"/>.</returns>
    private bool AnnounceCancel()
    {
        Canceled?.Invoke();
        return true;
    }
}
