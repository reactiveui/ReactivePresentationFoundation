// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using RPF.Wayland.Wire;

namespace RPF.Wayland.Protocol;

/// <summary>Creates the per-pointer cursor shape objects of the cursor-shape-v1 protocol.</summary>
internal sealed class WpCursorShapeManagerV1 : WaylandObject
{
    /// <summary>The interface name that the registry advertises.</summary>
    internal const string InterfaceName = "wp_cursor_shape_manager_v1";

    /// <summary>The destroy request opcode.</summary>
    private const int DestroyRequest = 0;

    /// <summary>The get_pointer request opcode.</summary>
    private const int GetPointerRequest = 1;

    /// <summary>Initializes a new instance of the <see cref="WpCursorShapeManagerV1"/> class.</summary>
    /// <param name="connection">The owning connection.</param>
    internal WpCursorShapeManagerV1(WaylandConnection connection)
        : base(connection, connection.AllocateId())
    {
    }

    /// <summary>Creates the cursor shape object of a pointer.</summary>
    /// <param name="pointer">The pointer.</param>
    /// <returns>The cursor shape device.</returns>
    internal WpCursorShapeDeviceV1 GetPointer(WlPointer pointer)
    {
        ArgumentNullException.ThrowIfNull(pointer);
        var device = Connection.Add<WpCursorShapeDeviceV1>(new(Connection));
        var writer = Request(GetPointerRequest);
        writer.WriteUInt(device.Id);
        writer.WriteUInt(pointer.Id);
        writer.End();
        return device;
    }

    /// <summary>Destroys the manager. Devices that it created stay valid.</summary>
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
