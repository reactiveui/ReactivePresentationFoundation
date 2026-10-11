// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using RPF.Wayland.Wire;

namespace RPF.Wayland.Protocol;

/// <summary>A group of input devices (wl_seat).</summary>
internal sealed class WlSeat : WaylandObject
{
    /// <summary>The capability bit for a pointer.</summary>
    internal const uint PointerCapability = 1;

    /// <summary>The capability bit for a keyboard.</summary>
    internal const uint KeyboardCapability = 2;

    /// <summary>The capability bit for a touch screen.</summary>
    internal const uint TouchCapability = 4;

    /// <summary>The get_pointer request opcode.</summary>
    private const int GetPointerRequest = 0;

    /// <summary>The get_keyboard request opcode.</summary>
    private const int GetKeyboardRequest = 1;

    /// <summary>The get_touch request opcode.</summary>
    private const int GetTouchRequest = 2;

    /// <summary>The release request opcode, available since version 5.</summary>
    private const int ReleaseRequest = 3;

    /// <summary>The first protocol version that supports release.</summary>
    private const uint ReleaseVersion = 5;

    /// <summary>The capabilities event opcode.</summary>
    private const int CapabilitiesEvent = 0;

    /// <summary>Whether the seat has been retired.</summary>
    private bool _released;

    /// <summary>Initializes a new instance of the <see cref="WlSeat"/> class.</summary>
    /// <param name="connection">The owning connection.</param>
    internal WlSeat(WaylandConnection connection)
        : base(connection, connection.AllocateId())
    {
    }

    /// <summary>Gets or sets the handler called when the available devices change, with the capability bits.</summary>
    internal Action<uint>? CapabilitiesChanged { get; set; }

    /// <summary>Gets the pointer device.</summary>
    /// <returns>The pointer.</returns>
    internal WlPointer GetPointer()
    {
        var pointer = Connection.Add<WlPointer>(new(Connection));
        var writer = Request(GetPointerRequest);
        writer.WriteUInt(pointer.Id);
        writer.End();
        return pointer;
    }

    /// <summary>Gets the keyboard device.</summary>
    /// <returns>The keyboard.</returns>
    internal WlKeyboard GetKeyboard()
    {
        var keyboard = Connection.Add<WlKeyboard>(new(Connection));
        var writer = Request(GetKeyboardRequest);
        writer.WriteUInt(keyboard.Id);
        writer.End();
        return keyboard;
    }

    /// <summary>Gets the touch device.</summary>
    /// <returns>The touch device.</returns>
    internal WlTouch GetTouch()
    {
        var touch = Connection.Add<WlTouch>(new(Connection));
        var writer = Request(GetTouchRequest);
        writer.WriteUInt(touch.Id);
        writer.End();
        return touch;
    }

    /// <summary>Retires the seat and releases it when supported by its bound version.</summary>
    /// <param name="version">The bound seat version.</param>
    internal void Release(uint version)
    {
        if (_released)
        {
            return;
        }

        _released = true;
        CapabilitiesChanged = null;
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
        if (_released || opcode != CapabilitiesEvent)
        {
            return;
        }

        CapabilitiesChanged?.Invoke(body.ReadUInt());
    }
}
