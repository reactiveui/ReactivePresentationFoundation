// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using RPF.Wayland.Wire;

namespace RPF.Wayland;

/// <summary>Represents one protocol object bound to an id on a connection.</summary>
/// <remarks>Objects reach the event table only when passed to <see cref="WaylandConnection.Add{T}"/>, after construction completes.</remarks>
internal abstract class WaylandObject
{
    /// <summary>Initializes a new instance of the <see cref="WaylandObject"/> class.</summary>
    /// <param name="connection">The owning connection.</param>
    /// <param name="id">The object id.</param>
    protected WaylandObject(WaylandConnection connection, uint id)
    {
        ArgumentNullException.ThrowIfNull(connection);
        Connection = connection;
        Id = id;
    }

    /// <summary>Gets the connection that owns this object.</summary>
    internal WaylandConnection Connection { get; }

    /// <summary>Gets the object id on the wire.</summary>
    internal uint Id { get; }

    /// <summary>Handles one event addressed to this object.</summary>
    /// <param name="opcode">The event opcode.</param>
    /// <param name="body">The event arguments.</param>
    internal abstract void Dispatch(int opcode, ref WireReader body);

    /// <summary>Begins a request on this object.</summary>
    /// <param name="opcode">The request opcode.</param>
    /// <returns>The writer positioned after the header.</returns>
    protected WireWriter Request(int opcode)
    {
        var writer = Connection.Writer;
        writer.Begin(Id, opcode);
        return writer;
    }
}
