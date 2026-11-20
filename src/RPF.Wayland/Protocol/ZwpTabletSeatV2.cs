// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using RPF.Wayland.Wire;

namespace RPF.Wayland.Protocol;

/// <summary>The tablets, tools and pads of a seat (zwp_tablet_seat_v2).</summary>
internal sealed class ZwpTabletSeatV2 : WaylandObject
{
    /// <summary>The destroy request opcode.</summary>
    private const int DestroyRequest = 0;

    /// <summary>The tool_added event opcode.</summary>
    private const int ToolAddedEvent = 1;

    /// <summary>Whether the tablet seat has been retired.</summary>
    private bool _released;

    /// <summary>Initializes a new instance of the <see cref="ZwpTabletSeatV2"/> class.</summary>
    /// <param name="connection">The owning connection.</param>
    internal ZwpTabletSeatV2(WaylandConnection connection)
        : base(connection, connection.AllocateId())
    {
    }

    /// <summary>Gets or sets the handler called when a tool is announced, which has to connect the handlers of the tool.</summary>
    internal Action<ZwpTabletToolV2>? ToolAdded { get; set; }

    /// <summary>Retires the tablet seat and destroys it.</summary>
    internal void Release()
    {
        if (_released)
        {
            return;
        }

        _released = true;
        ToolAdded = null;
        var writer = Request(DestroyRequest);
        writer.End();
    }

    /// <inheritdoc />
    /// <remarks>Tablets and pads are announced with ids that are not registered, so the events of these objects are ignored.</remarks>
    internal override void Dispatch(int opcode, ref WireReader body)
    {
        if (_released || opcode != ToolAddedEvent)
        {
            return;
        }

        var tool = Connection.Add<ZwpTabletToolV2>(new(Connection, body.ReadUInt()));
        ToolAdded?.Invoke(tool);
    }
}
