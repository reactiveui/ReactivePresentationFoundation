// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using RPF.Wayland.Wire;

namespace RPF.Wayland.Protocol;

/// <summary>Adds window semantics to a surface and sequences configure handshakes (xdg_surface).</summary>
internal sealed class XdgSurface : WaylandObject
{
    /// <summary>The destroy request opcode.</summary>
    private const int DestroyRequest = 0;

    /// <summary>The get_toplevel request opcode.</summary>
    private const int GetToplevelRequest = 1;

    /// <summary>The get_popup request opcode.</summary>
    private const int GetPopupRequest = 2;

    /// <summary>The set_window_geometry request opcode.</summary>
    private const int SetWindowGeometryRequest = 3;

    /// <summary>The ack_configure request opcode.</summary>
    private const int AckConfigureRequest = 4;

    /// <summary>The configure event opcode.</summary>
    private const int ConfigureEvent = 0;

    /// <summary>Whether the destructor has been sent, so queued events cannot issue more requests.</summary>
    private bool _destroyed;

    /// <summary>Initializes a new instance of the <see cref="XdgSurface"/> class.</summary>
    /// <param name="connection">The owning connection.</param>
    internal XdgSurface(WaylandConnection connection)
        : base(connection, connection.AllocateId())
    {
    }

    /// <summary>Gets or sets the handler called when the compositor ends a batch of configure events, with the serial to acknowledge.</summary>
    internal Action<uint>? Configured { get; set; }

    /// <summary>Makes the surface a top-level window.</summary>
    /// <returns>The top-level.</returns>
    internal XdgToplevel GetToplevel()
    {
        var toplevel = Connection.Add<XdgToplevel>(new(Connection));
        var writer = Request(GetToplevelRequest);
        writer.WriteUInt(toplevel.Id);
        writer.End();
        return toplevel;
    }

    /// <summary>Makes the surface a popup of a parent xdg surface.</summary>
    /// <param name="parent">The parent xdg surface.</param>
    /// <param name="positioner">The placement.</param>
    /// <returns>The popup.</returns>
    internal XdgPopup GetPopup(XdgSurface parent, XdgPositioner positioner)
    {
        ArgumentNullException.ThrowIfNull(parent);
        ArgumentNullException.ThrowIfNull(positioner);
        var popup = Connection.Add<XdgPopup>(new(Connection));
        var writer = Request(GetPopupRequest);
        writer.WriteUInt(popup.Id);
        writer.WriteUInt(parent.Id);
        writer.WriteUInt(positioner.Id);
        writer.End();
        return popup;
    }

    /// <summary>Declares the visible window rectangle inside the surface.</summary>
    /// <param name="x">The left edge.</param>
    /// <param name="y">The top edge.</param>
    /// <param name="width">The width in surface units.</param>
    /// <param name="height">The height in surface units.</param>
    internal void SetWindowGeometry(int x, int y, int width, int height)
    {
        var writer = Request(SetWindowGeometryRequest);
        writer.WriteInt(x);
        writer.WriteInt(y);
        writer.WriteInt(width);
        writer.WriteInt(height);
        writer.End();
    }

    /// <summary>Acknowledges a configure batch.</summary>
    /// <param name="serial">The serial from <see cref="Configured"/>.</param>
    internal void AckConfigure(uint serial)
    {
        var writer = Request(AckConfigureRequest);
        writer.WriteUInt(serial);
        writer.End();
    }

    /// <summary>Destroys the xdg surface.</summary>
    internal void Destroy()
    {
        if (_destroyed)
        {
            return;
        }

        _destroyed = true;
        Configured = null;
        var writer = Request(DestroyRequest);
        writer.End();
    }

    /// <inheritdoc />
    internal override void Dispatch(int opcode, ref WireReader body)
    {
        if (_destroyed || opcode != ConfigureEvent)
        {
            return;
        }

        Configured?.Invoke(body.ReadUInt());
    }
}
