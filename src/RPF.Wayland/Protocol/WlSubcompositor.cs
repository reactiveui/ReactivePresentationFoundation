// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using RPF.Wayland.Wire;

namespace RPF.Wayland.Protocol;

/// <summary>Gives surfaces the role of a subsurface (wl_subcompositor).</summary>
internal sealed class WlSubcompositor : WaylandObject
{
    /// <summary>The interface name that the registry advertises.</summary>
    internal const string InterfaceName = "wl_subcompositor";

    /// <summary>The destroy request opcode.</summary>
    private const int DestroyRequest = 0;

    /// <summary>The get_subsurface request opcode.</summary>
    private const int GetSubsurfaceRequest = 1;

    /// <summary>Initializes a new instance of the <see cref="WlSubcompositor"/> class.</summary>
    /// <param name="connection">The owning connection.</param>
    internal WlSubcompositor(WaylandConnection connection)
        : base(connection, connection.AllocateId())
    {
    }

    /// <summary>Makes a surface a subsurface of another.</summary>
    /// <param name="surface">The surface that becomes the subsurface.</param>
    /// <param name="parent">The parent surface.</param>
    /// <returns>The subsurface.</returns>
    internal WlSubsurface GetSubsurface(WlSurface surface, WlSurface parent)
    {
        ArgumentNullException.ThrowIfNull(surface);
        ArgumentNullException.ThrowIfNull(parent);
        var subsurface = Connection.Add<WlSubsurface>(new(Connection));
        var writer = Request(GetSubsurfaceRequest);
        writer.WriteUInt(subsurface.Id);
        writer.WriteUInt(surface.Id);
        writer.WriteUInt(parent.Id);
        writer.End();
        return subsurface;
    }

    /// <summary>Destroys the global. Subsurfaces that it created stay valid.</summary>
    internal void Destroy()
    {
        var writer = Request(DestroyRequest);
        writer.End();
    }

    /// <inheritdoc />
    internal override void Dispatch(int opcode, ref WireReader body)
    {
    }
}
