// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using RPF.Wayland.Wire;

namespace RPF.Wayland.Protocol;

/// <summary>Creates the logical geometry objects of outputs (zxdg_output_manager_v1).</summary>
internal sealed class ZxdgOutputManagerV1 : WaylandObject
{
    /// <summary>The interface name that the registry advertises.</summary>
    internal const string InterfaceName = "zxdg_output_manager_v1";

    /// <summary>The newest version this client supports, which sends no done event because wl_output.done ends a group of changes.</summary>
    internal const uint Version = 3;

    /// <summary>The destroy request opcode.</summary>
    private const int DestroyRequest = 0;

    /// <summary>The get_xdg_output request opcode.</summary>
    private const int GetXdgOutputRequest = 1;

    /// <summary>Initializes a new instance of the <see cref="ZxdgOutputManagerV1"/> class.</summary>
    /// <param name="connection">The owning connection.</param>
    internal ZxdgOutputManagerV1(WaylandConnection connection)
        : base(connection, connection.AllocateId())
    {
    }

    /// <summary>Creates the logical geometry object of an output.</summary>
    /// <param name="output">The output.</param>
    /// <returns>The object, which reports the position and the size of the output in the compositor space.</returns>
    internal ZxdgOutputV1 GetXdgOutput(WlOutput output)
    {
        ArgumentNullException.ThrowIfNull(output);
        var created = Connection.Add<ZxdgOutputV1>(new(Connection));
        var writer = Request(GetXdgOutputRequest);
        writer.WriteUInt(created.Id);
        writer.WriteUInt(output.Id);
        writer.End();
        return created;
    }

    /// <summary>Destroys the manager. The objects that it created stay valid.</summary>
    internal void Destroy() => Request(DestroyRequest).End();

    /// <inheritdoc />
    internal override void Dispatch(int opcode, ref WireReader body)
    {
    }
}
