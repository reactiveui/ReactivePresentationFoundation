// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using RPF.Wayland.Wire;

namespace RPF.Wayland.Protocol;

/// <summary>Creates the objects that tell the preferred scale of a surface (wp_fractional_scale_manager_v1).</summary>
internal sealed class WpFractionalScaleManagerV1 : WaylandObject
{
    /// <summary>The interface name that the registry advertises.</summary>
    internal const string InterfaceName = "wp_fractional_scale_manager_v1";

    /// <summary>The destroy request opcode.</summary>
    private const int DestroyRequest = 0;

    /// <summary>The get_fractional_scale request opcode.</summary>
    private const int GetFractionalScaleRequest = 1;

    /// <summary>Initializes a new instance of the <see cref="WpFractionalScaleManagerV1"/> class.</summary>
    /// <param name="connection">The owning connection.</param>
    internal WpFractionalScaleManagerV1(WaylandConnection connection)
        : base(connection, connection.AllocateId())
    {
    }

    /// <summary>Creates the scale object of a surface. A surface can have only one.</summary>
    /// <param name="surface">The surface.</param>
    /// <returns>The scale object.</returns>
    internal WpFractionalScaleV1 GetFractionalScale(WlSurface surface)
    {
        ArgumentNullException.ThrowIfNull(surface);
        var created = Connection.Add<WpFractionalScaleV1>(new(Connection));
        var writer = Request(GetFractionalScaleRequest);
        writer.WriteUInt(created.Id);
        writer.WriteUInt(surface.Id);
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
