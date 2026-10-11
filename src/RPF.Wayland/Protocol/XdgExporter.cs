// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using RPF.Wayland.Wire;

namespace RPF.Wayland.Protocol;

/// <summary>Exports top-level surfaces using zxdg_exporter_v2.</summary>
internal sealed class XdgExporter : WaylandObject
{
    /// <summary>Initializes a new instance of the <see cref="XdgExporter"/> class.</summary>
    /// <param name="connection">The connection.</param>
    internal XdgExporter(WaylandConnection connection)
        : base(connection, connection.AllocateId())
    {
    }

    /// <summary>Exports a top-level surface.</summary>
    /// <param name="surface">The surface.</param>
    /// <returns>The exported reference.</returns>
    internal XdgExported ExportToplevel(WlSurface surface)
    {
        ArgumentNullException.ThrowIfNull(surface);
        var exported = Connection.Add(new XdgExported(Connection));
        var writer = Request(1);
        writer.WriteUInt(exported.Id);
        writer.WriteUInt(surface.Id);
        writer.End();
        return exported;
    }

    /// <inheritdoc />
    internal override void Dispatch(int opcode, ref WireReader body)
    {
    }
}
