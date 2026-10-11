// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using RPF.Wayland.Wire;

namespace RPF.Wayland.Protocol;

/// <summary>Creates window icons and gives them to toplevels with the xdg-toplevel-icon-v1 protocol.</summary>
internal sealed class XdgToplevelIconManagerV1 : WaylandObject
{
    /// <summary>The interface name that the registry advertises.</summary>
    internal const string InterfaceName = "xdg_toplevel_icon_manager_v1";

    /// <summary>The destroy request opcode.</summary>
    private const int DestroyRequest = 0;

    /// <summary>The create_icon request opcode.</summary>
    private const int CreateIconRequest = 1;

    /// <summary>The set_icon request opcode.</summary>
    private const int SetIconRequest = 2;

    /// <summary>The icon_size event opcode.</summary>
    private const int IconSizeEvent = 0;

    /// <summary>The done event opcode.</summary>
    private const int DoneEvent = 1;

    /// <summary>The object id that stands for no object on the wire.</summary>
    private const uint NullObject = 0;

    /// <summary>Initializes a new instance of the <see cref="XdgToplevelIconManagerV1"/> class.</summary>
    /// <param name="connection">The owning connection.</param>
    internal XdgToplevelIconManagerV1(WaylandConnection connection)
        : base(connection, connection.AllocateId())
    {
    }

    /// <summary>Gets the square icon sides in pixels that the compositor announced, in the order of the announcement.</summary>
    internal List<int> IconSizes { get; } = [];

    /// <summary>Gets a value indicating whether the compositor has finished announcing the icon sizes.</summary>
    internal bool Done { get; private set; }

    /// <summary>Creates an icon object that collects buffers.</summary>
    /// <returns>The icon, which accepts buffers until it is given to a toplevel.</returns>
    internal XdgToplevelIconV1 CreateIcon()
    {
        var icon = Connection.Add<XdgToplevelIconV1>(new(Connection));
        var writer = Request(CreateIconRequest);
        writer.WriteUInt(icon.Id);
        writer.End();
        return icon;
    }

    /// <summary>Gives a toplevel an icon, or removes its icon.</summary>
    /// <param name="toplevel">The toplevel.</param>
    /// <param name="icon">The icon, or null to restore the icon that the compositor picks.</param>
    internal void SetIcon(XdgToplevel toplevel, XdgToplevelIconV1? icon)
    {
        ArgumentNullException.ThrowIfNull(toplevel);
        var writer = Request(SetIconRequest);
        writer.WriteUInt(toplevel.Id);
        writer.WriteUInt(icon?.Id ?? NullObject);
        writer.End();
    }

    /// <summary>Destroys the manager. Icons that it created stay valid.</summary>
    internal void Destroy()
    {
        var writer = Request(DestroyRequest);
        writer.End();
    }

    /// <inheritdoc />
    internal override void Dispatch(int opcode, ref WireReader body)
    {
        if (opcode == IconSizeEvent)
        {
            IconSizes.Add(body.ReadInt());
            return;
        }

        Done |= opcode == DoneEvent;
    }
}
