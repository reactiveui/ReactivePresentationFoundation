// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using RPF.Wayland.Wire;

namespace RPF.Wayland.Protocol;

/// <summary>A window icon that collects buffers of several sizes with the xdg-toplevel-icon-v1 protocol.</summary>
internal sealed class XdgToplevelIconV1 : WaylandObject
{
    /// <summary>The destroy request opcode.</summary>
    private const int DestroyRequest = 0;

    /// <summary>The set_name request opcode.</summary>
    private const int SetNameRequest = 1;

    /// <summary>The add_buffer request opcode.</summary>
    private const int AddBufferRequest = 2;

    /// <summary>Initializes a new instance of the <see cref="XdgToplevelIconV1"/> class.</summary>
    /// <param name="connection">The owning connection.</param>
    internal XdgToplevelIconV1(WaylandConnection connection)
        : base(connection, connection.AllocateId())
    {
    }

    /// <summary>Names a themed icon that the compositor looks up.</summary>
    /// <param name="name">The icon name of the freedesktop icon naming specification.</param>
    internal void SetName(string name)
    {
        ArgumentException.ThrowIfNullOrEmpty(name);
        var writer = Request(SetNameRequest);
        writer.WriteString(name);
        writer.End();
    }

    /// <summary>Adds the pixels of one icon size. The buffer is a square shared-memory buffer of premultiplied ARGB pixels.</summary>
    /// <param name="buffer">The buffer.</param>
    /// <param name="scale">The buffer scale of the icon, one for a buffer whose side is the icon size.</param>
    internal void AddBuffer(WlBuffer buffer, int scale)
    {
        ArgumentNullException.ThrowIfNull(buffer);
        var writer = Request(AddBufferRequest);
        writer.WriteUInt(buffer.Id);
        writer.WriteInt(scale);
        writer.End();
    }

    /// <summary>Destroys the icon object. A toplevel that already received the icon keeps it.</summary>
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
