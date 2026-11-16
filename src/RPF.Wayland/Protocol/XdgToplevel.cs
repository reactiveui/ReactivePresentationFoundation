// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Buffers.Binary;
using RPF.Wayland.Wire;

namespace RPF.Wayland.Protocol;

/// <summary>A top-level desktop window (xdg_toplevel).</summary>
internal sealed class XdgToplevel : WaylandObject
{
    /// <summary>The state value for the focused window.</summary>
    internal const uint StateActivated = 4;

    /// <summary>The state value for a maximized top-level.</summary>
    private const uint StateMaximized = 1;

    /// <summary>The state value for a fullscreen top-level.</summary>
    private const uint StateFullscreen = 2;

    /// <summary>The destroy request opcode.</summary>
    private const int DestroyRequest = 0;

    /// <summary>The set_title request opcode.</summary>
    private const int SetTitleRequest = 2;

    /// <summary>The set_app_id request opcode.</summary>
    private const int SetAppIdRequest = 3;

    /// <summary>The move request opcode.</summary>
    private const int MoveRequest = 5;

    /// <summary>The set_max_size request opcode.</summary>
    private const int SetMaxSizeRequest = 7;

    /// <summary>The set_min_size request opcode.</summary>
    private const int SetMinSizeRequest = 8;

    /// <summary>The resize request opcode.</summary>
    private const int ResizeRequest = 6;

    /// <summary>The set_maximized request opcode.</summary>
    private const int SetMaximizedRequest = 9;

    /// <summary>The unset_maximized request opcode.</summary>
    private const int UnsetMaximizedRequest = 10;

    /// <summary>The set_minimized request opcode.</summary>
    private const int SetMinimizedRequest = 13;

    /// <summary>The configure event opcode.</summary>
    private const int ConfigureEvent = 0;

    /// <summary>The close event opcode.</summary>
    private const int CloseEvent = 1;

    /// <summary>The width of one state entry in bytes.</summary>
    private const int StateSize = sizeof(uint);

    /// <summary>Initializes a new instance of the <see cref="XdgToplevel"/> class.</summary>
    /// <param name="connection">The owning connection.</param>
    internal XdgToplevel(WaylandConnection connection)
        : base(connection, connection.AllocateId())
    {
    }

    /// <summary>Gets or sets the handler for size, activation and compositor-controlled sizing.</summary>
    internal Action<int, int, bool, bool>? Configured { get; set; }

    /// <summary>Gets or sets the handler called on every configure event with whether the toplevel is maximized.</summary>
    internal Action<bool>? MaximizedChanged { get; set; }

    /// <summary>Gets or sets the handler called when the user asks to close the window.</summary>
    internal Action? CloseRequested { get; set; }

    /// <summary>Sets the window title.</summary>
    /// <param name="title">The title.</param>
    internal void SetTitle(ReadOnlySpan<byte> title)
    {
        var writer = Request(SetTitleRequest);
        writer.WriteString(title);
        writer.End();
    }

    /// <summary>Sets the application id the shell uses to find the desktop entry and icon.</summary>
    /// <param name="appId">The application id.</param>
    internal void SetAppId(string appId)
    {
        var writer = Request(SetAppIdRequest);
        writer.WriteString(appId);
        writer.End();
    }

    /// <summary>Sets the maximum window size in surface coordinates; zero removes a constraint.</summary>
    /// <param name="width">The maximum width.</param>
    /// <param name="height">The maximum height.</param>
    internal void SetMaxSize(int width, int height)
    {
        var writer = Request(SetMaxSizeRequest);
        writer.WriteInt(width);
        writer.WriteInt(height);
        writer.End();
    }

    /// <summary>Sets the minimum window size in surface coordinates; zero removes a constraint.</summary>
    /// <param name="width">The minimum width.</param>
    /// <param name="height">The minimum height.</param>
    internal void SetMinSize(int width, int height)
    {
        var writer = Request(SetMinSizeRequest);
        writer.WriteInt(width);
        writer.WriteInt(height);
        writer.End();
    }

    /// <summary>Asks the compositor to maximize the toplevel.</summary>
    internal void SetMaximized() => Request(SetMaximizedRequest).End();

    /// <summary>Asks the compositor to restore the toplevel from the maximized state.</summary>
    internal void UnsetMaximized() => Request(UnsetMaximizedRequest).End();

    /// <summary>Asks the compositor to minimize the toplevel.</summary>
    internal void SetMinimized() => Request(SetMinimizedRequest).End();

    /// <summary>Starts an interactive move of the toplevel with the pointer press that has the serial.</summary>
    /// <param name="seat">The seat that owns the pointer.</param>
    /// <param name="serial">The serial of the button press.</param>
    internal void Move(WlSeat seat, uint serial)
    {
        ArgumentNullException.ThrowIfNull(seat);
        var writer = Request(MoveRequest);
        writer.WriteUInt(seat.Id);
        writer.WriteUInt(serial);
        writer.End();
    }

    /// <summary>Starts an interactive resize of the toplevel with the pointer press that has the serial.</summary>
    /// <param name="seat">The seat that owns the pointer.</param>
    /// <param name="serial">The serial of the button press.</param>
    /// <param name="edges">The xdg_toplevel resize_edge value.</param>
    internal void Resize(WlSeat seat, uint serial, uint edges)
    {
        ArgumentNullException.ThrowIfNull(seat);
        var writer = Request(ResizeRequest);
        writer.WriteUInt(seat.Id);
        writer.WriteUInt(serial);
        writer.WriteUInt(edges);
        writer.End();
    }

    /// <summary>Destroys the top-level.</summary>
    internal void Destroy()
    {
        var writer = Request(DestroyRequest);
        writer.End();
    }

    /// <inheritdoc />
    internal override void Dispatch(int opcode, ref WireReader body)
    {
        _ = opcode switch
        {
            ConfigureEvent => AnnounceConfigure(ref body),
            CloseEvent => AnnounceClose(),
            _ => false,
        };
    }

    /// <summary>Checks a state array for a value.</summary>
    /// <param name="states">The packed state values.</param>
    /// <param name="state">The state to find.</param>
    /// <returns>Whether the state is present.</returns>
    private static bool ContainsState(ReadOnlySpan<byte> states, uint state)
    {
        for (var offset = 0; offset + StateSize <= states.Length; offset += StateSize)
        {
            if (BinaryPrimitives.ReadUInt32LittleEndian(states[offset..]) == state)
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>Notifies the handler that the user asked to close the window.</summary>
    /// <returns>Always <see langword="true"/>.</returns>
    private bool AnnounceClose()
    {
        CloseRequested?.Invoke();
        return true;
    }

    /// <summary>Reads a configure event and notifies the handler.</summary>
    /// <param name="body">The event arguments.</param>
    /// <returns>Always <see langword="true"/>.</returns>
    private bool AnnounceConfigure(ref WireReader body)
    {
        var width = body.ReadInt();
        var height = body.ReadInt();
        var states = body.ReadArray();
        var activated = ContainsState(states, StateActivated);
        var compositorSized = ContainsState(states, StateMaximized) || ContainsState(states, StateFullscreen);
        MaximizedChanged?.Invoke(ContainsState(states, StateMaximized));
        Configured?.Invoke(width, height, activated, compositorSized);
        return true;
    }
}
