// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using RPF.Wayland.Wire;

namespace RPF.Wayland.Protocol;

/// <summary>Creates surfaces (wl_compositor).</summary>
internal sealed class WlCompositor : WaylandObject
{
    /// <summary>The create_surface request opcode.</summary>
    private const int CreateSurfaceRequest = 0;

    /// <summary>The create_region request opcode.</summary>
    private const int CreateRegionRequest = 1;

    /// <summary>Initializes a new instance of the <see cref="WlCompositor"/> class.</summary>
    /// <param name="connection">The owning connection.</param>
    internal WlCompositor(WaylandConnection connection)
        : base(connection, connection.AllocateId())
    {
    }

    /// <summary>Creates a surface.</summary>
    /// <returns>The surface.</returns>
    internal WlSurface CreateSurface()
    {
        var surface = Connection.Add<WlSurface>(new(Connection));
        var writer = Request(CreateSurfaceRequest);
        writer.WriteUInt(surface.Id);
        writer.End();
        return surface;
    }

    /// <summary>Creates an empty region.</summary>
    /// <returns>The region.</returns>
    internal WlRegion CreateRegion()
    {
        var region = Connection.Add<WlRegion>(new(Connection));
        var writer = Request(CreateRegionRequest);
        writer.WriteUInt(region.Id);
        writer.End();
        return region;
    }

    /// <inheritdoc />
    internal override void Dispatch(int opcode, ref WireReader body)
    {
    }
}
