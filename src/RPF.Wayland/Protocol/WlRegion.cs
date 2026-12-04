// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using RPF.Wayland.Wire;

namespace RPF.Wayland.Protocol;

/// <summary>A set of rectangles that describes where a surface takes input (wl_region).</summary>
internal sealed class WlRegion : WaylandObject
{
    /// <summary>The destroy request opcode.</summary>
    private const int DestroyRequest = 0;

    /// <summary>The add request opcode.</summary>
    private const int AddRequest = 1;

    /// <summary>Initializes a new instance of the <see cref="WlRegion"/> class.</summary>
    /// <param name="connection">The owning connection.</param>
    internal WlRegion(WaylandConnection connection)
        : base(connection, connection.AllocateId())
    {
    }

    /// <summary>Adds a rectangle to the region.</summary>
    /// <param name="x">The left edge.</param>
    /// <param name="y">The top edge.</param>
    /// <param name="width">The width.</param>
    /// <param name="height">The height.</param>
    internal void Add(int x, int y, int width, int height)
    {
        var writer = Request(AddRequest);
        writer.WriteInt(x);
        writer.WriteInt(y);
        writer.WriteInt(width);
        writer.WriteInt(height);
        writer.End();
    }

    /// <summary>Destroys the region. Surfaces that use it keep the area it described.</summary>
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
