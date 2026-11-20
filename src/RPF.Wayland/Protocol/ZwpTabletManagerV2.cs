// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using RPF.Wayland.Wire;

namespace RPF.Wayland.Protocol;

/// <summary>Creates the tablet seat of a seat in the tablet-unstable-v2 protocol.</summary>
internal sealed class ZwpTabletManagerV2 : WaylandObject
{
    /// <summary>The interface name that the registry advertises.</summary>
    internal const string InterfaceName = "zwp_tablet_manager_v2";

    /// <summary>The get_tablet_seat request opcode.</summary>
    private const int GetTabletSeatRequest = 0;

    /// <summary>The destroy request opcode.</summary>
    private const int DestroyRequest = 1;

    /// <summary>Initializes a new instance of the <see cref="ZwpTabletManagerV2"/> class.</summary>
    /// <param name="connection">The owning connection.</param>
    internal ZwpTabletManagerV2(WaylandConnection connection)
        : base(connection, connection.AllocateId())
    {
    }

    /// <summary>Creates the tablet seat of a seat.</summary>
    /// <param name="seat">The seat.</param>
    /// <returns>The tablet seat.</returns>
    internal ZwpTabletSeatV2 GetTabletSeat(WlSeat seat)
    {
        ArgumentNullException.ThrowIfNull(seat);
        var tabletSeat = Connection.Add<ZwpTabletSeatV2>(new(Connection));
        var writer = Request(GetTabletSeatRequest);
        writer.WriteUInt(tabletSeat.Id);
        writer.WriteUInt(seat.Id);
        writer.End();
        return tabletSeat;
    }

    /// <summary>Destroys the manager. Tablet seats that it created stay valid.</summary>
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
