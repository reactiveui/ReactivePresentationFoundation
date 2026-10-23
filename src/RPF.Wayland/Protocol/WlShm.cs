// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using RPF.Wayland.Wire;

namespace RPF.Wayland.Protocol;

/// <summary>Creates shared-memory pools (wl_shm).</summary>
internal sealed class WlShm : WaylandObject
{
    /// <summary>The wl_shm.format value for 32-bit ARGB with premultiplied alpha.</summary>
    internal const uint Argb8888 = 0;

    /// <summary>The wl_shm.format value for 32-bit RGB with an unused alpha byte.</summary>
    internal const uint Xrgb8888 = 1;

    /// <summary>The create_pool request opcode.</summary>
    private const int CreatePoolRequest = 0;

    /// <summary>The format event opcode.</summary>
    private const int FormatEvent = 0;

    /// <summary>Initializes a new instance of the <see cref="WlShm"/> class.</summary>
    /// <param name="connection">The owning connection.</param>
    internal WlShm(WaylandConnection connection)
        : base(connection, connection.AllocateId())
    {
    }

    /// <summary>Gets the pixel formats the compositor accepts.</summary>
    internal HashSet<uint> Formats { get; } = [];

    /// <summary>Creates a pool over a shared memory file.</summary>
    /// <param name="descriptor">The memory file; the compositor receives its own duplicate.</param>
    /// <param name="size">The pool size in bytes.</param>
    /// <returns>The pool.</returns>
    internal WlShmPool CreatePool(int descriptor, int size)
    {
        var pool = Connection.Add<WlShmPool>(new(Connection));
        var writer = Request(CreatePoolRequest);
        writer.WriteUInt(pool.Id);
        writer.WriteInt(size);
        writer.End();
        Connection.FlushWithDescriptor(descriptor);
        return pool;
    }

    /// <inheritdoc />
    internal override void Dispatch(int opcode, ref WireReader body)
    {
        if (opcode != FormatEvent)
        {
            return;
        }

        _ = Formats.Add(body.ReadUInt());
    }
}
