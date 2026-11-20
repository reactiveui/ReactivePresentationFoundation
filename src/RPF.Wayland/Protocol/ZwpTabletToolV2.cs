// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using RPF.Wayland.Wire;

namespace RPF.Wayland.Protocol;

/// <summary>A pen, an eraser or another tool of a tablet (zwp_tablet_tool_v2).</summary>
internal sealed class ZwpTabletToolV2 : WaylandObject
{
    /// <summary>The destroy request opcode.</summary>
    private const int DestroyRequest = 1;

    /// <summary>The type event opcode.</summary>
    private const int TypeEvent = 0;

    /// <summary>The removed event opcode.</summary>
    private const int RemovedEvent = 5;

    /// <summary>The proximity_in event opcode.</summary>
    private const int ProximityInEvent = 6;

    /// <summary>The proximity_out event opcode.</summary>
    private const int ProximityOutEvent = 7;

    /// <summary>The down event opcode.</summary>
    private const int DownEvent = 8;

    /// <summary>The up event opcode.</summary>
    private const int UpEvent = 9;

    /// <summary>The motion event opcode.</summary>
    private const int MotionEvent = 10;

    /// <summary>The pressure event opcode.</summary>
    private const int PressureEvent = 11;

    /// <summary>The tilt event opcode.</summary>
    private const int TiltEvent = 13;

    /// <summary>The button event opcode.</summary>
    private const int ButtonEvent = 17;

    /// <summary>The frame event opcode.</summary>
    private const int FrameEvent = 18;

    /// <summary>The zwp_tablet_tool_v2.button_state value for pressed.</summary>
    private const uint ButtonPressed = 1;

    /// <summary>Whether the tool has been retired.</summary>
    private bool _released;

    /// <summary>Initializes a new instance of the <see cref="ZwpTabletToolV2"/> class.</summary>
    /// <param name="connection">The owning connection.</param>
    /// <param name="id">The object id that the compositor allocated.</param>
    internal ZwpTabletToolV2(WaylandConnection connection, uint id)
        : base(connection, id)
    {
    }

    /// <summary>Gets or sets the handler called with the type of the tool, such as pen or eraser.</summary>
    internal Action<uint>? TypeReported { get; set; }

    /// <summary>Gets or sets the handler called when the tool comes into the range of a tablet, with the id of the surface it is over.</summary>
    internal Action<uint>? ProximityEntered { get; set; }

    /// <summary>Gets or sets the handler called when the tool leaves the range of the tablet.</summary>
    internal Action? ProximityLeft { get; set; }

    /// <summary>Gets or sets the handler called when the tool touches the tablet.</summary>
    internal Action? Down { get; set; }

    /// <summary>Gets or sets the handler called when the tool leaves the tablet surface.</summary>
    internal Action? Up { get; set; }

    /// <summary>Gets or sets the handler called when the tool moves, with x and y in surface units.</summary>
    internal Action<double, double>? Moved { get; set; }

    /// <summary>Gets or sets the handler called when the pressure changes, with the pressure from 0 to 65535.</summary>
    internal Action<uint>? PressureChanged { get; set; }

    /// <summary>Gets or sets the handler called when the tilt changes, with the tilt along x and y in degrees.</summary>
    internal Action<double, double>? Tilted { get; set; }

    /// <summary>Gets or sets the handler called when a button changes, with the Linux button code and whether it is now pressed.</summary>
    internal Action<uint, bool>? ButtonChanged { get; set; }

    /// <summary>Gets or sets the handler called when a group of tool events is complete.</summary>
    internal Action? FrameEnded { get; set; }

    /// <summary>Gets or sets the handler called when the tool is removed.</summary>
    internal Action? Removed { get; set; }

    /// <summary>Retires this tool and destroys it.</summary>
    internal void Release()
    {
        if (_released)
        {
            return;
        }

        _released = true;
        TypeReported = null;
        ProximityEntered = null;
        ProximityLeft = null;
        Down = null;
        Up = null;
        Moved = null;
        PressureChanged = null;
        Tilted = null;
        ButtonChanged = null;
        FrameEnded = null;
        Removed = null;
        var writer = Request(DestroyRequest);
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
            TypeEvent => AnnounceType(ref body),
            RemovedEvent => Announce(Removed),
            ProximityInEvent => AnnounceProximityIn(ref body),
            ProximityOutEvent => Announce(ProximityLeft),
            DownEvent => AnnounceDown(ref body),
            UpEvent => Announce(Up),
            MotionEvent => AnnounceMotion(ref body),
            PressureEvent => AnnouncePressure(ref body),
            TiltEvent => AnnounceTilt(ref body),
            ButtonEvent => AnnounceButton(ref body),
            FrameEvent => Announce(FrameEnded),
            _ => false,
        };
    }

    /// <summary>Calls a handler that takes no arguments.</summary>
    /// <param name="handler">The handler, or null.</param>
    /// <returns>Always <see langword="true"/>.</returns>
    private static bool Announce(Action? handler)
    {
        handler?.Invoke();
        return true;
    }

    /// <summary>Reads a type event.</summary>
    /// <param name="body">The event arguments.</param>
    /// <returns>Always <see langword="true"/>.</returns>
    private bool AnnounceType(ref WireReader body)
    {
        TypeReported?.Invoke(body.ReadUInt());
        return true;
    }

    /// <summary>Reads a proximity_in event.</summary>
    /// <param name="body">The event arguments.</param>
    /// <returns>Always <see langword="true"/>.</returns>
    private bool AnnounceProximityIn(ref WireReader body)
    {
        Connection.InputSerial = body.ReadUInt();
        _ = body.ReadUInt();
        ProximityEntered?.Invoke(body.ReadUInt());
        return true;
    }

    /// <summary>Reads a down event.</summary>
    /// <param name="body">The event arguments.</param>
    /// <returns>Always <see langword="true"/>.</returns>
    private bool AnnounceDown(ref WireReader body)
    {
        Connection.InputSerial = body.ReadUInt();
        Down?.Invoke();
        return true;
    }

    /// <summary>Reads a motion event.</summary>
    /// <param name="body">The event arguments.</param>
    /// <returns>Always <see langword="true"/>.</returns>
    private bool AnnounceMotion(ref WireReader body)
    {
        var x = body.ReadFixed();
        var y = body.ReadFixed();
        Moved?.Invoke(x, y);
        return true;
    }

    /// <summary>Reads a pressure event.</summary>
    /// <param name="body">The event arguments.</param>
    /// <returns>Always <see langword="true"/>.</returns>
    private bool AnnouncePressure(ref WireReader body)
    {
        PressureChanged?.Invoke(body.ReadUInt());
        return true;
    }

    /// <summary>Reads a tilt event.</summary>
    /// <param name="body">The event arguments.</param>
    /// <returns>Always <see langword="true"/>.</returns>
    private bool AnnounceTilt(ref WireReader body)
    {
        var x = body.ReadFixed();
        var y = body.ReadFixed();
        Tilted?.Invoke(x, y);
        return true;
    }

    /// <summary>Reads a button event.</summary>
    /// <param name="body">The event arguments.</param>
    /// <returns>Always <see langword="true"/>.</returns>
    private bool AnnounceButton(ref WireReader body)
    {
        Connection.InputSerial = body.ReadUInt();
        var button = body.ReadUInt();
        ButtonChanged?.Invoke(button, body.ReadUInt() == ButtonPressed);
        return true;
    }
}
