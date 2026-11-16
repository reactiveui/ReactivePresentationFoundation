// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using RPF.Wayland.Wire;

namespace RPF.Wayland.Protocol;

/// <summary>A pointing device (wl_pointer).</summary>
internal sealed class WlPointer : WaylandObject
{
    /// <summary>The vertical scroll axis.</summary>
    internal const uint VerticalAxis = 0;

    /// <summary>The horizontal scroll axis.</summary>
    internal const uint HorizontalAxis = 1;

    /// <summary>The set_cursor request opcode.</summary>
    private const int SetCursorRequest = 0;

    /// <summary>The release request opcode, available since version 3.</summary>
    private const int ReleaseRequest = 1;

    /// <summary>The first protocol version that supports release.</summary>
    private const uint ReleaseVersion = 3;

    /// <summary>The enter event opcode.</summary>
    private const int EnterEvent = 0;

    /// <summary>The leave event opcode.</summary>
    private const int LeaveEvent = 1;

    /// <summary>The motion event opcode.</summary>
    private const int MotionEvent = 2;

    /// <summary>The button event opcode.</summary>
    private const int ButtonEvent = 3;

    /// <summary>The axis event opcode.</summary>
    private const int AxisEvent = 4;

    /// <summary>The frame event opcode.</summary>
    private const int FrameEvent = 5;

    /// <summary>The axis_discrete event opcode, available on pointer versions 5 through 7.</summary>
    private const int AxisDiscreteEvent = 8;

    /// <summary>The host wheel units in one discrete step.</summary>
    private const int WheelDetent = 120;

    /// <summary>The axis_value120 event opcode.</summary>
    private const int AxisValue120Event = 9;

    /// <summary>The wl_pointer.button_state value for pressed.</summary>
    private const uint ButtonPressed = 1;

    /// <summary>Whether the device has been retired.</summary>
    private bool _released;

    /// <summary>Initializes a new instance of the <see cref="WlPointer"/> class.</summary>
    /// <param name="connection">The owning connection.</param>
    internal WlPointer(WaylandConnection connection)
        : base(connection, connection.AllocateId())
    {
    }

    /// <summary>Gets the serial of the latest enter event, which a cursor request has to quote.</summary>
    internal uint EnterSerial { get; private set; }

    /// <summary>Gets or sets the handler called when the pointer enters a surface, with the surface id, x and y.</summary>
    internal Action<uint, double, double>? Entered { get; set; }

    /// <summary>Gets or sets the handler called when the pointer leaves a surface, with the surface id.</summary>
    internal Action<uint>? Left { get; set; }

    /// <summary>Gets or sets the handler called when the pointer moves within the focused surface, with x and y in surface units.</summary>
    internal Action<double, double>? Moved { get; set; }

    /// <summary>Gets or sets the handler called when a button changes, with the Linux button code and whether it is now pressed.</summary>
    internal Action<uint, bool>? ButtonChanged { get; set; }

    /// <summary>Gets or sets the handler called for a continuous scroll, with the axis and distance in surface units.</summary>
    internal Action<uint, double>? Scrolled { get; set; }

    /// <summary>Gets or sets the handler called for a wheel scroll, with the axis and distance in 120ths of a notch.</summary>
    internal Action<uint, int>? WheelScrolled { get; set; }

    /// <summary>Gets or sets the handler called when a group of pointer events is complete.</summary>
    internal Action? FrameEnded { get; set; }

    /// <summary>Hides the cursor, or shows the contents of a surface as the cursor, while the pointer is over a surface of this client.</summary>
    /// <param name="serial">The serial of the pointer enter event.</param>
    /// <param name="surface">The cursor surface id, or zero to hide the cursor.</param>
    /// <param name="hotspotX">The horizontal hotspot in surface coordinates.</param>
    /// <param name="hotspotY">The vertical hotspot in surface coordinates.</param>
    internal void SetCursor(uint serial, uint surface, int hotspotX, int hotspotY)
    {
        var writer = Request(SetCursorRequest);
        writer.WriteUInt(serial);
        writer.WriteUInt(surface);
        writer.WriteInt(hotspotX);
        writer.WriteInt(hotspotY);
        writer.End();
    }

    /// <summary>Retires this device and releases it on versions supporting the request.</summary>
    /// <param name="version">The bound seat version inherited by the device.</param>
    internal void Release(uint version)
    {
        if (_released)
        {
            return;
        }

        _released = true;
        Entered = null;
        Left = null;
        Moved = null;
        ButtonChanged = null;
        Scrolled = null;
        WheelScrolled = null;
        FrameEnded = null;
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
            EnterEvent => AnnounceEnter(ref body),
            LeaveEvent => AnnounceLeave(ref body),
            MotionEvent => AnnounceMotion(ref body),
            ButtonEvent => AnnounceButton(ref body),
            AxisEvent => AnnounceAxis(ref body),
            FrameEvent => AnnounceFrame(),
            AxisDiscreteEvent => AnnounceDiscreteWheel(ref body),
            AxisValue120Event => AnnounceWheel(ref body),
            _ => false,
        };
    }

    /// <summary>Notifies the handler that a group of pointer events is complete.</summary>
    /// <returns>Always <see langword="true"/>.</returns>
    private bool AnnounceFrame()
    {
        FrameEnded?.Invoke();
        return true;
    }

    /// <summary>Reads an enter event.</summary>
    /// <param name="body">The event arguments.</param>
    /// <returns>Always <see langword="true"/>.</returns>
    private bool AnnounceEnter(ref WireReader body)
    {
        Connection.InputSerial = body.ReadUInt();
        EnterSerial = Connection.InputSerial;
        var surface = body.ReadUInt();
        var x = body.ReadFixed();
        var y = body.ReadFixed();
        Entered?.Invoke(surface, x, y);
        return true;
    }

    /// <summary>Reads a leave event.</summary>
    /// <param name="body">The event arguments.</param>
    /// <returns>Always <see langword="true"/>.</returns>
    private bool AnnounceLeave(ref WireReader body)
    {
        _ = body.ReadUInt();
        Left?.Invoke(body.ReadUInt());
        return true;
    }

    /// <summary>Reads a motion event.</summary>
    /// <param name="body">The event arguments.</param>
    /// <returns>Always <see langword="true"/>.</returns>
    private bool AnnounceMotion(ref WireReader body)
    {
        _ = body.ReadUInt();
        var x = body.ReadFixed();
        var y = body.ReadFixed();
        Moved?.Invoke(x, y);
        return true;
    }

    /// <summary>Reads a button event.</summary>
    /// <param name="body">The event arguments.</param>
    /// <returns>Always <see langword="true"/>.</returns>
    private bool AnnounceButton(ref WireReader body)
    {
        Connection.InputSerial = body.ReadUInt();
        _ = body.ReadUInt();
        var button = body.ReadUInt();
        ButtonChanged?.Invoke(button, body.ReadUInt() == ButtonPressed);
        return true;
    }

    /// <summary>Reads a continuous axis event.</summary>
    /// <param name="body">The event arguments.</param>
    /// <returns>Always <see langword="true"/>.</returns>
    private bool AnnounceAxis(ref WireReader body)
    {
        _ = body.ReadUInt();
        var axis = body.ReadUInt();
        Scrolled?.Invoke(axis, body.ReadFixed());
        return true;
    }

    /// <summary>Reads a high-resolution wheel event.</summary>
    /// <param name="body">The event arguments.</param>
    /// <returns>Always <see langword="true"/>.</returns>
    private bool AnnounceWheel(ref WireReader body)
    {
        var axis = body.ReadUInt();
        WheelScrolled?.Invoke(axis, body.ReadInt());
        return true;
    }

    /// <summary>Normalizes legacy discrete steps to the same units as axis_value120.</summary>
    /// <param name="body">The axis and signed discrete step count.</param>
    /// <returns>Always <see langword="true"/>.</returns>
    private bool AnnounceDiscreteWheel(ref WireReader body)
    {
        var axis = body.ReadUInt();
        WheelScrolled?.Invoke(axis, checked(body.ReadInt() * WheelDetent));
        return true;
    }
}
