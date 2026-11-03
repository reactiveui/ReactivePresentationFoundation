// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using RPF.Wayland.Interop;
using RPF.Wayland.Wire;

namespace RPF.Wayland.Protocol;

/// <summary>A keyboard device (wl_keyboard).</summary>
internal sealed class WlKeyboard : WaylandObject
{
    /// <summary>The release request opcode, available since version 3.</summary>
    private const int ReleaseRequest = 0;

    /// <summary>The first protocol version that supports release.</summary>
    private const uint ReleaseVersion = 3;

    /// <summary>The keymap event opcode.</summary>
    private const int KeymapEvent = 0;

    /// <summary>The modifiers event opcode.</summary>
    private const int ModifiersEvent = 4;

    /// <summary>The enter event opcode.</summary>
    private const int EnterEvent = 1;

    /// <summary>The leave event opcode.</summary>
    private const int LeaveEvent = 2;

    /// <summary>The key event opcode.</summary>
    private const int KeyEvent = 3;

    /// <summary>The repeat_info event opcode.</summary>
    private const int RepeatInfoEvent = 5;

    /// <summary>The wl_keyboard.key_state value for released.</summary>
    private const uint KeyReleased = 0;

    /// <summary>Whether the device has been retired.</summary>
    private bool _released;

    /// <summary>Initializes a new instance of the <see cref="WlKeyboard"/> class.</summary>
    /// <param name="connection">The owning connection.</param>
    internal WlKeyboard(WaylandConnection connection)
        : base(connection, connection.AllocateId())
    {
    }

    /// <summary>Gets or sets the handler called when keyboard focus enters a surface, with the surface id.</summary>
    internal Action<uint>? Entered { get; set; }

    /// <summary>Gets or sets the handler called when keyboard focus leaves a surface, with the surface id.</summary>
    internal Action<uint>? Left { get; set; }

    /// <summary>Gets or sets the handler called when a key changes, with the evdev key code and whether it is now pressed.</summary>
    internal Action<uint, bool>? KeyChanged { get; set; }

    /// <summary>Gets or sets the handler called with the keymap descriptor and size; the descriptor is closed afterwards.</summary>
    internal Action<int, int>? KeymapReceived { get; set; }

    /// <summary>Gets or sets the handler called with the depressed, latched and locked modifier masks and the layout group.</summary>
    internal Action<uint, uint, uint, uint>? ModifiersChanged { get; set; }

    /// <summary>Gets or sets the handler called when the compositor reports repeat settings, with the rate per second and the delay in milliseconds.</summary>
    internal Action<int, int>? RepeatInfoChanged { get; set; }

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
        KeyChanged = null;
        KeymapReceived = null;
        ModifiersChanged = null;
        RepeatInfoChanged = null;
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
        if (_released && opcode != KeymapEvent)
        {
            return;
        }

        _ = opcode switch
        {
            KeymapEvent => AnnounceKeymap(ref body),
            ModifiersEvent => AnnounceModifiers(ref body),
            EnterEvent => AnnounceEnter(ref body),
            LeaveEvent => AnnounceLeave(ref body),
            KeyEvent => AnnounceKey(ref body),
            RepeatInfoEvent => AnnounceRepeat(ref body),
            _ => false,
        };
    }

    /// <summary>Hands the keymap descriptor to the handler and closes it afterwards, so later descriptors stay in step.</summary>
    /// <param name="body">The event arguments.</param>
    /// <returns>Always <see langword="true"/>.</returns>
    private bool AnnounceKeymap(ref WireReader body)
    {
        _ = body.ReadUInt();
        var size = body.ReadUInt();
        var descriptor = Connection.TakeDescriptor();
        try
        {
            if (!_released)
            {
                KeymapReceived?.Invoke(descriptor, checked((int)size));
            }
        }
        finally
        {
            _ = LibC.Close(descriptor);
        }

        return true;
    }

    /// <summary>Reads a modifiers event.</summary>
    /// <param name="body">The event arguments.</param>
    /// <returns>Always <see langword="true"/>.</returns>
    private bool AnnounceModifiers(ref WireReader body)
    {
        _ = body.ReadUInt();
        var depressed = body.ReadUInt();
        var latched = body.ReadUInt();
        var locked = body.ReadUInt();
        ModifiersChanged?.Invoke(depressed, latched, locked, body.ReadUInt());
        return true;
    }

    /// <summary>Reads an enter event.</summary>
    /// <param name="body">The event arguments.</param>
    /// <returns>Always <see langword="true"/>.</returns>
    private bool AnnounceEnter(ref WireReader body)
    {
        Connection.InputSerial = body.ReadUInt();
        Entered?.Invoke(body.ReadUInt());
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

    /// <summary>Reads a key event.</summary>
    /// <param name="body">The event arguments.</param>
    /// <returns>Always <see langword="true"/>.</returns>
    private bool AnnounceKey(ref WireReader body)
    {
        Connection.InputSerial = body.ReadUInt();
        _ = body.ReadUInt();
        var key = body.ReadUInt();
        KeyChanged?.Invoke(key, body.ReadUInt() != KeyReleased);
        return true;
    }

    /// <summary>Reads a repeat_info event.</summary>
    /// <param name="body">The event arguments.</param>
    /// <returns>Always <see langword="true"/>.</returns>
    private bool AnnounceRepeat(ref WireReader body)
    {
        var rate = body.ReadInt();
        RepeatInfoChanged?.Invoke(rate, body.ReadInt());
        return true;
    }
}
