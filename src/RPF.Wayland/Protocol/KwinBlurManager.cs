// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using RPF.Wayland.Wire;

namespace RPF.Wayland.Protocol;

/// <summary>Asks the compositor to blur what is behind a surface (org_kde_kwin_blur_manager of KDE Plasma).</summary>
internal sealed class KwinBlurManager : WaylandObject
{
    /// <summary>The interface name that the registry advertises.</summary>
    internal const string InterfaceName = "org_kde_kwin_blur_manager";

    /// <summary>The create request opcode.</summary>
    private const int CreateRequest = 0;

    /// <summary>The unset request opcode.</summary>
    private const int UnsetRequest = 1;

    /// <summary>Initializes a new instance of the <see cref="KwinBlurManager"/> class.</summary>
    /// <param name="connection">The owning connection.</param>
    internal KwinBlurManager(WaylandConnection connection)
        : base(connection, connection.AllocateId())
    {
    }

    /// <summary>Creates the blur object of a surface. The blur starts when the object is committed and the surface is committed.</summary>
    /// <param name="surface">The surface.</param>
    /// <returns>The blur object.</returns>
    internal KwinBlur Create(WlSurface surface)
    {
        ArgumentNullException.ThrowIfNull(surface);
        var blur = Connection.Add<KwinBlur>(new(Connection));
        var writer = Request(CreateRequest);
        writer.WriteUInt(blur.Id);
        writer.WriteUInt(surface.Id);
        writer.End();
        return blur;
    }

    /// <summary>Removes the blur of a surface. The change applies with the next commit of the surface.</summary>
    /// <param name="surface">The surface.</param>
    internal void Unset(WlSurface surface)
    {
        ArgumentNullException.ThrowIfNull(surface);
        var writer = Request(UnsetRequest);
        writer.WriteUInt(surface.Id);
        writer.End();
    }

    /// <inheritdoc />
    internal override void Dispatch(int opcode, ref WireReader body)
    {
    }
}
