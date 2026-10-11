// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using RPF.Wayland.Wire;

namespace RPF.Wayland.Protocol;

/// <summary>A surface that is placed relative to a parent surface (wl_subsurface).</summary>
internal sealed class WlSubsurface : WaylandObject
{
    /// <summary>The destroy request opcode.</summary>
    private const int DestroyRequest = 0;

    /// <summary>The set_position request opcode.</summary>
    private const int SetPositionRequest = 1;

    /// <summary>The place_above request opcode.</summary>
    private const int PlaceAboveRequest = 2;

    /// <summary>The place_below request opcode.</summary>
    private const int PlaceBelowRequest = 3;

    /// <summary>The set_sync request opcode.</summary>
    private const int SetSyncRequest = 4;

    /// <summary>The set_desync request opcode.</summary>
    private const int SetDesyncRequest = 5;

    /// <summary>Initializes a new instance of the <see cref="WlSubsurface"/> class.</summary>
    /// <param name="connection">The owning connection.</param>
    internal WlSubsurface(WaylandConnection connection)
        : base(connection, connection.AllocateId())
    {
    }

    /// <summary>Sets the position of the subsurface in the coordinates of the parent, applied when the parent commits.</summary>
    /// <param name="x">The horizontal offset in surface units.</param>
    /// <param name="y">The vertical offset in surface units.</param>
    internal void SetPosition(int x, int y)
    {
        var writer = Request(SetPositionRequest);
        writer.WriteInt(x);
        writer.WriteInt(y);
        writer.End();
    }

    /// <summary>Places the subsurface above a sibling or the parent, applied when the parent commits.</summary>
    /// <param name="sibling">The surface to go above.</param>
    internal void PlaceAbove(WlSurface sibling)
    {
        ArgumentNullException.ThrowIfNull(sibling);
        var writer = Request(PlaceAboveRequest);
        writer.WriteUInt(sibling.Id);
        writer.End();
    }

    /// <summary>Places the subsurface below a sibling or the parent, applied when the parent commits.</summary>
    /// <param name="sibling">The surface to go below.</param>
    internal void PlaceBelow(WlSurface sibling)
    {
        ArgumentNullException.ThrowIfNull(sibling);
        var writer = Request(PlaceBelowRequest);
        writer.WriteUInt(sibling.Id);
        writer.End();
    }

    /// <summary>Makes commits of the subsurface wait for the parent to commit.</summary>
    internal void SetSync()
    {
        var writer = Request(SetSyncRequest);
        writer.End();
    }

    /// <summary>Makes commits of the subsurface show without waiting for the parent.</summary>
    internal void SetDesync()
    {
        var writer = Request(SetDesyncRequest);
        writer.End();
    }

    /// <summary>Removes the role of subsurface from the surface.</summary>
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
