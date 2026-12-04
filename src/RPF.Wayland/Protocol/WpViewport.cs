// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using RPF.Wayland.Wire;

namespace RPF.Wayland.Protocol;

/// <summary>Crops and scales the content of a surface (wp_viewport).</summary>
internal sealed class WpViewport : WaylandObject
{
    /// <summary>The destroy request opcode.</summary>
    private const int DestroyRequest = 0;

    /// <summary>The set_source request opcode.</summary>
    private const int SetSourceRequest = 1;

    /// <summary>The set_destination request opcode.</summary>
    private const int SetDestinationRequest = 2;

    /// <summary>Initializes a new instance of the <see cref="WpViewport"/> class.</summary>
    /// <param name="connection">The owning connection.</param>
    internal WpViewport(WaylandConnection connection)
        : base(connection, connection.AllocateId())
    {
    }

    /// <summary>Selects the part of the buffer that is shown, applied when the surface commits.</summary>
    /// <param name="x">The left edge in surface units.</param>
    /// <param name="y">The top edge in surface units.</param>
    /// <param name="width">The width in surface units.</param>
    /// <param name="height">The height in surface units.</param>
    internal void SetSource(double x, double y, double width, double height)
    {
        var writer = Request(SetSourceRequest);
        writer.WriteFixed(x);
        writer.WriteFixed(y);
        writer.WriteFixed(width);
        writer.WriteFixed(height);
        writer.End();
    }

    /// <summary>Sets the size the surface takes, applied when the surface commits.</summary>
    /// <param name="width">The width in surface units.</param>
    /// <param name="height">The height in surface units.</param>
    internal void SetDestination(int width, int height)
    {
        var writer = Request(SetDestinationRequest);
        writer.WriteInt(width);
        writer.WriteInt(height);
        writer.End();
    }

    /// <summary>Removes the viewport from the surface, which returns to its buffer size.</summary>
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
