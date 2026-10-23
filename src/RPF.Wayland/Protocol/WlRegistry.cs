// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using RPF.Wayland.Wire;

namespace RPF.Wayland.Protocol;

/// <summary>Lists and binds the compositor's global objects (wl_registry).</summary>
internal sealed class WlRegistry : WaylandObject
{
    /// <summary>The bind request opcode.</summary>
    private const int BindRequest = 0;

    /// <summary>The global event opcode.</summary>
    private const int GlobalEvent = 0;

    /// <summary>The global_remove event opcode.</summary>
    private const int GlobalRemoveEvent = 1;

    /// <summary>Initializes a new instance of the <see cref="WlRegistry"/> class.</summary>
    /// <param name="connection">The owning connection.</param>
    internal WlRegistry(WaylandConnection connection)
        : base(connection, connection.AllocateId())
    {
    }

    /// <summary>Gets or sets the handler called when the compositor announces a global, with its name, interface and version.</summary>
    internal Action<uint, string, uint>? GlobalAdded { get; set; }

    /// <summary>Gets or sets the handler called when a global is removed, with its name.</summary>
    internal Action<uint>? GlobalRemoved { get; set; }

    /// <summary>Binds a global to a newly created client object.</summary>
    /// <param name="name">The global's numeric name.</param>
    /// <param name="interfaceName">The interface name.</param>
    /// <param name="version">The version to bind, no higher than the advertised one.</param>
    /// <param name="created">The object that will receive the global's events.</param>
    internal void Bind(uint name, ReadOnlySpan<byte> interfaceName, uint version, WaylandObject created)
    {
        ArgumentNullException.ThrowIfNull(created);
        var writer = Request(BindRequest);
        writer.WriteUInt(name);
        writer.WriteString(interfaceName);
        writer.WriteUInt(version);
        writer.WriteUInt(created.Id);
        writer.End();
    }

    /// <inheritdoc />
    internal override void Dispatch(int opcode, ref WireReader body)
    {
        _ = opcode switch
        {
            GlobalEvent => AnnounceGlobal(ref body),
            GlobalRemoveEvent => AnnounceRemoval(ref body),
            _ => false,
        };
    }

    /// <summary>Reads a global_remove event and notifies the handler.</summary>
    /// <param name="body">The event arguments.</param>
    /// <returns>Always <see langword="true"/>.</returns>
    private bool AnnounceRemoval(ref WireReader body)
    {
        GlobalRemoved?.Invoke(body.ReadUInt());
        return true;
    }

    /// <summary>Reads a global event and notifies the handler.</summary>
    /// <param name="body">The event arguments.</param>
    /// <returns>Always <see langword="true"/>.</returns>
    private bool AnnounceGlobal(ref WireReader body)
    {
        var name = body.ReadUInt();
        var interfaceName = Encoding.UTF8.GetString(body.ReadString());
        var version = body.ReadUInt();
        GlobalAdded?.Invoke(name, interfaceName, version);
        return true;
    }
}
