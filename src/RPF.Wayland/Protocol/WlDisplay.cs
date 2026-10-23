// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using RPF.Wayland.Wire;

namespace RPF.Wayland.Protocol;

/// <summary>The singleton connection object (wl_display).</summary>
internal sealed class WlDisplay : WaylandObject
{
    /// <summary>The sync request opcode.</summary>
    private const int SyncRequest = 0;

    /// <summary>The get_registry request opcode.</summary>
    private const int GetRegistryRequest = 1;

    /// <summary>The error event opcode.</summary>
    private const int ErrorEvent = 0;

    /// <summary>The delete_id event opcode.</summary>
    private const int DeleteIdEvent = 1;

    /// <summary>Initializes a new instance of the <see cref="WlDisplay"/> class.</summary>
    /// <param name="connection">The owning connection.</param>
    internal WlDisplay(WaylandConnection connection)
        : base(connection, WaylandConnection.DisplayId)
    {
    }

    /// <summary>Asks the compositor to answer once it has handled all earlier requests.</summary>
    /// <returns>The callback that fires on completion.</returns>
    internal WlCallback Sync()
    {
        var callback = Connection.Add<WlCallback>(new(Connection));
        var writer = Request(SyncRequest);
        writer.WriteUInt(callback.Id);
        writer.End();
        return callback;
    }

    /// <summary>Requests the global registry.</summary>
    /// <returns>The registry.</returns>
    internal WlRegistry GetRegistry()
    {
        var registry = Connection.Add<WlRegistry>(new(Connection));
        var writer = Request(GetRegistryRequest);
        writer.WriteUInt(registry.Id);
        writer.End();
        return registry;
    }

    /// <inheritdoc />
    internal override void Dispatch(int opcode, ref WireReader body)
    {
        _ = opcode switch
        {
            ErrorEvent => throw ReadError(ref body),
            DeleteIdEvent => DeleteId(ref body),
            _ => false,
        };
    }

    /// <summary>Reads the error event into an exception.</summary>
    /// <param name="body">The event arguments.</param>
    /// <returns>The exception to throw.</returns>
    private static WaylandProtocolException ReadError(ref WireReader body)
    {
        var objectId = body.ReadUInt();
        var code = body.ReadUInt();
        var message = Encoding.UTF8.GetString(body.ReadString());
        return new($"The compositor reported error {code} on object {objectId}: {message}");
    }

    /// <summary>Frees an object id the compositor has released.</summary>
    /// <param name="body">The event arguments.</param>
    /// <returns>Always <see langword="true"/>.</returns>
    private bool DeleteId(ref WireReader body)
    {
        Connection.Unregister(body.ReadUInt());
        return true;
    }
}
