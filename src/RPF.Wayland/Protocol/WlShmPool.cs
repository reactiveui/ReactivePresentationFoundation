// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using RPF.Wayland.Wire;

namespace RPF.Wayland.Protocol;

/// <summary>A block of shared memory that buffers are carved from (wl_shm_pool).</summary>
internal sealed class WlShmPool : WaylandObject
{
    /// <summary>The create_buffer request opcode.</summary>
    private const int CreateBufferRequest = 0;

    /// <summary>The destroy request opcode.</summary>
    private const int DestroyRequest = 1;

    /// <summary>Initializes a new instance of the <see cref="WlShmPool"/> class.</summary>
    /// <param name="connection">The owning connection.</param>
    internal WlShmPool(WaylandConnection connection)
        : base(connection, connection.AllocateId())
    {
    }

    /// <summary>Creates a buffer inside the pool.</summary>
    /// <param name="offset">The byte offset of the first pixel.</param>
    /// <param name="width">The width in pixels.</param>
    /// <param name="height">The height in pixels.</param>
    /// <param name="stride">The row length in bytes.</param>
    /// <param name="format">The wl_shm pixel format.</param>
    /// <returns>The buffer.</returns>
    internal WlBuffer CreateBuffer(int offset, int width, int height, int stride, uint format)
    {
        var buffer = Connection.Add<WlBuffer>(new(Connection));
        var writer = Request(CreateBufferRequest);
        writer.WriteUInt(buffer.Id);
        writer.WriteInt(offset);
        writer.WriteInt(width);
        writer.WriteInt(height);
        writer.WriteInt(stride);
        writer.WriteUInt(format);
        writer.End();
        return buffer;
    }

    /// <summary>Destroys the pool; buffers already created stay valid.</summary>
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
