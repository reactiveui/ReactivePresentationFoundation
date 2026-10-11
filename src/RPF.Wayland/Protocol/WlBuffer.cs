// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using RPF.Wayland.Wire;

namespace RPF.Wayland.Protocol;

/// <summary>Pixel content a surface can show (wl_buffer).</summary>
internal sealed class WlBuffer : WaylandObject
{
    /// <summary>The destroy request opcode.</summary>
    private const int DestroyRequest = 0;

    /// <summary>The release event opcode.</summary>
    private const int ReleaseEvent = 0;

    /// <summary>Initializes a new instance of the <see cref="WlBuffer"/> class.</summary>
    /// <param name="connection">The owning connection.</param>
    internal WlBuffer(WaylandConnection connection)
        : this(connection, connection.AllocateId())
    {
    }

    /// <summary>Initializes a new instance of the <see cref="WlBuffer"/> class.</summary>
    /// <param name="connection">The owning connection.</param>
    /// <param name="id">The assigned object id.</param>
    internal WlBuffer(WaylandConnection connection, uint id)
        : base(connection, id)
    {
    }

    /// <summary>Gets or sets the handler called when the compositor no longer reads the buffer.</summary>
    internal Action? Released { get; set; }

    /// <summary>Destroys the buffer.</summary>
    internal void Destroy()
    {
        var writer = Request(DestroyRequest);
        writer.End();
        if (Id >= WaylandConnection.FirstServerId)
        {
            Connection.Unregister(Id);
        }
    }

    /// <inheritdoc />
    internal override void Dispatch(int opcode, ref WireReader body)
    {
        if (opcode != ReleaseEvent)
        {
            return;
        }

        Released?.Invoke();
    }
}
