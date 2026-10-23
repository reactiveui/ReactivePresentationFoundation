// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using RPF.Wayland.Wire;

namespace RPF.Wayland.Protocol;

/// <summary>The desktop-shell entry point that answers liveness pings (xdg_wm_base).</summary>
internal sealed class XdgWmBase : WaylandObject
{
    /// <summary>The create_positioner request opcode.</summary>
    private const int CreatePositionerRequest = 1;

    /// <summary>The get_xdg_surface request opcode.</summary>
    private const int GetXdgSurfaceRequest = 2;

    /// <summary>The pong request opcode.</summary>
    private const int PongRequest = 3;

    /// <summary>The ping event opcode.</summary>
    private const int PingEvent = 0;

    /// <summary>Initializes a new instance of the <see cref="XdgWmBase"/> class.</summary>
    /// <param name="connection">The owning connection.</param>
    internal XdgWmBase(WaylandConnection connection)
        : base(connection, connection.AllocateId())
    {
    }

    /// <summary>Creates a positioner describing where a popup should appear.</summary>
    /// <returns>The positioner.</returns>
    internal XdgPositioner CreatePositioner()
    {
        var positioner = Connection.Add<XdgPositioner>(new(Connection));
        var writer = Request(CreatePositionerRequest);
        writer.WriteUInt(positioner.Id);
        writer.End();
        return positioner;
    }

    /// <summary>Gives a surface the xdg role.</summary>
    /// <param name="surface">The base surface.</param>
    /// <returns>The xdg surface.</returns>
    internal XdgSurface GetXdgSurface(WlSurface surface)
    {
        ArgumentNullException.ThrowIfNull(surface);
        var created = Connection.Add<XdgSurface>(new(Connection));
        var writer = Request(GetXdgSurfaceRequest);
        writer.WriteUInt(created.Id);
        writer.WriteUInt(surface.Id);
        writer.End();
        return created;
    }

    /// <inheritdoc />
    internal override void Dispatch(int opcode, ref WireReader body)
    {
        if (opcode != PingEvent)
        {
            return;
        }

        var writer = Request(PongRequest);
        writer.WriteUInt(body.ReadUInt());
        writer.End();
    }
}
