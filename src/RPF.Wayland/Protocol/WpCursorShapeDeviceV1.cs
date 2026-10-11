// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using RPF.Wayland.Wire;

namespace RPF.Wayland.Protocol;

/// <summary>Sets the shape of the cursor of a pointer with the cursor-shape-v1 protocol.</summary>
internal sealed class WpCursorShapeDeviceV1 : WaylandObject
{
    /// <summary>The destroy request opcode.</summary>
    private const int DestroyRequest = 0;

    /// <summary>The set_shape request opcode.</summary>
    private const int SetShapeRequest = 1;

    /// <summary>Initializes a new instance of the <see cref="WpCursorShapeDeviceV1"/> class.</summary>
    /// <param name="connection">The owning connection.</param>
    internal WpCursorShapeDeviceV1(WaylandConnection connection)
        : base(connection, connection.AllocateId())
    {
    }

    /// <summary>Shows a shape while the pointer is over a surface of this client.</summary>
    /// <param name="serial">The serial of the pointer enter event.</param>
    /// <param name="shape">The shape from the wp_cursor_shape_device_v1 shape enumeration.</param>
    internal void SetShape(uint serial, uint shape)
    {
        var writer = Request(SetShapeRequest);
        writer.WriteUInt(serial);
        writer.WriteUInt(shape);
        writer.End();
    }

    /// <summary>Destroys the device.</summary>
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
