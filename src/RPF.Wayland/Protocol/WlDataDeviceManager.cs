// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using RPF.Wayland.Wire;

namespace RPF.Wayland.Protocol;

/// <summary>Creates data sources and per-seat data devices (wl_data_device_manager).</summary>
internal sealed class WlDataDeviceManager : WaylandObject
{
    /// <summary>The create_data_source request opcode.</summary>
    private const int CreateDataSourceRequest = 0;

    /// <summary>The get_data_device request opcode.</summary>
    private const int GetDataDeviceRequest = 1;

    /// <summary>Initializes a new instance of the <see cref="WlDataDeviceManager"/> class.</summary>
    /// <param name="connection">The owning connection.</param>
    internal WlDataDeviceManager(WaylandConnection connection)
        : base(connection, connection.AllocateId())
    {
    }

    /// <summary>Creates a data source.</summary>
    /// <returns>The source.</returns>
    internal WlDataSource CreateDataSource()
    {
        var source = Connection.Add<WlDataSource>(new(Connection));
        var writer = Request(CreateDataSourceRequest);
        writer.WriteUInt(source.Id);
        writer.End();
        return source;
    }

    /// <summary>Gets the data device for a seat.</summary>
    /// <param name="seat">The seat.</param>
    /// <returns>The data device.</returns>
    internal WlDataDevice GetDataDevice(WlSeat seat)
    {
        ArgumentNullException.ThrowIfNull(seat);
        var device = Connection.Add<WlDataDevice>(new(Connection));
        var writer = Request(GetDataDeviceRequest);
        writer.WriteUInt(device.Id);
        writer.WriteUInt(seat.Id);
        writer.End();
        return device;
    }

    /// <inheritdoc />
    internal override void Dispatch(int opcode, ref WireReader body)
    {
    }
}
