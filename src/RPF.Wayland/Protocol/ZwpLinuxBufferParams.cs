// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using RPF.Wayland.Wire;

namespace RPF.Wayland.Protocol;

/// <summary>Collects the arguments of a fallible DMA-BUF import request.</summary>
/// <param name="connection">The owning connection.</param>
internal sealed class ZwpLinuxBufferParams(WaylandConnection connection) : WaylandObject(connection, connection.AllocateId())
{
    /// <summary>Records that the caller has stopped waiting for an import result.</summary>
    private bool _retired;

    /// <summary>Gets the compositor's buffer after a successful import.</summary>
    internal WlBuffer? Buffer { get; private set; }

    /// <summary>Sends the plane and asks the compositor to import it.</summary>
    /// <param name="plane">The descriptor and layout of the plane.</param>
    /// <param name="width">The buffer width.</param>
    /// <param name="height">The buffer height.</param>
    internal void Create(DmaBufferPlane plane, int width, int height)
    {
        const int AddPlane = 1;
        const int CreateBuffer = 2;
        var writer = Request(AddPlane);
        writer.WriteUInt(0);
        writer.WriteUInt(plane.Offset);
        writer.WriteUInt(plane.Stride);
        writer.WriteUInt((uint)(plane.Modifier >> 32));
        writer.WriteUInt(unchecked((uint)plane.Modifier));
        writer.End();
        Connection.FlushWithDescriptor(plane.Descriptor);

        writer = Request(CreateBuffer);
        writer.WriteInt(width);
        writer.WriteInt(height);
        writer.WriteUInt(plane.Format);
        writer.WriteUInt(0);
        writer.End();
    }

    /// <summary>Releases the parameters without destroying the imported buffer.</summary>
    internal void Destroy()
    {
        _retired = true;
        var writer = Request(0);
        writer.End();
    }

    /// <inheritdoc />
    internal override void Dispatch(int opcode, ref WireReader body)
    {
        const int Created = 0;
        if (opcode != Created)
        {
            return;
        }

        var buffer = Connection.Add(new WlBuffer(Connection, body.ReadUInt()));
        if (_retired)
        {
            buffer.Destroy();
        }
        else
        {
            Buffer = buffer;
        }
    }
}
