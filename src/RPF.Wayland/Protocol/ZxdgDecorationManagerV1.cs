// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using RPF.Wayland.Wire;

namespace RPF.Wayland.Protocol;

/// <summary>Creates the decoration objects of toplevel windows with the xdg-decoration-unstable-v1 protocol.</summary>
internal sealed class ZxdgDecorationManagerV1 : WaylandObject
{
    /// <summary>The interface name that the registry advertises.</summary>
    internal const string InterfaceName = "zxdg_decoration_manager_v1";

    /// <summary>The destroy request opcode.</summary>
    private const int DestroyRequest = 0;

    /// <summary>The get_toplevel_decoration request opcode.</summary>
    private const int GetToplevelDecorationRequest = 1;

    /// <summary>Initializes a new instance of the <see cref="ZxdgDecorationManagerV1"/> class.</summary>
    /// <param name="connection">The owning connection.</param>
    internal ZxdgDecorationManagerV1(WaylandConnection connection)
        : base(connection, connection.AllocateId())
    {
    }

    /// <summary>Creates the decoration object of a toplevel. It must be created before the toplevel has a buffer attached or committed.</summary>
    /// <param name="toplevel">The toplevel.</param>
    /// <returns>The decoration object.</returns>
    internal ZxdgToplevelDecorationV1 GetToplevelDecoration(XdgToplevel toplevel)
    {
        ArgumentNullException.ThrowIfNull(toplevel);
        var decoration = Connection.Add<ZxdgToplevelDecorationV1>(new(Connection));
        var writer = Request(GetToplevelDecorationRequest);
        writer.WriteUInt(decoration.Id);
        writer.WriteUInt(toplevel.Id);
        writer.End();
        return decoration;
    }

    /// <summary>Destroys the manager. Decoration objects that it created stay valid.</summary>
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
