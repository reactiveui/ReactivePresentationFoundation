// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using RPF.Wayland.Wire;

namespace RPF.Wayland.Protocol;

/// <summary>Creates the viewports that crop and scale surfaces (wp_viewporter).</summary>
internal sealed class WpViewporter : WaylandObject
{
    /// <summary>The interface name that the registry advertises.</summary>
    internal const string InterfaceName = "wp_viewporter";

    /// <summary>The destroy request opcode.</summary>
    private const int DestroyRequest = 0;

    /// <summary>The get_viewport request opcode.</summary>
    private const int GetViewportRequest = 1;

    /// <summary>Initializes a new instance of the <see cref="WpViewporter"/> class.</summary>
    /// <param name="connection">The owning connection.</param>
    internal WpViewporter(WaylandConnection connection)
        : base(connection, connection.AllocateId())
    {
    }

    /// <summary>Creates the viewport of a surface.</summary>
    /// <param name="surface">The surface.</param>
    /// <returns>The viewport.</returns>
    internal WpViewport GetViewport(WlSurface surface)
    {
        ArgumentNullException.ThrowIfNull(surface);
        var viewport = Connection.Add<WpViewport>(new(Connection));
        var writer = Request(GetViewportRequest);
        writer.WriteUInt(viewport.Id);
        writer.WriteUInt(surface.Id);
        writer.End();
        return viewport;
    }

    /// <summary>Destroys the global. Viewports that it created stay valid.</summary>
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
