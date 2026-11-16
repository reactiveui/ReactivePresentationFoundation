// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using RPF.Wayland.Wire;

namespace RPF.Wayland.Protocol;

/// <summary>Negotiates who draws the title bar and border of a toplevel (zxdg_toplevel_decoration_v1).</summary>
internal sealed class ZxdgToplevelDecorationV1 : WaylandObject
{
    /// <summary>The mode value for decorations the client draws.</summary>
    internal const uint ClientSide = 1;

    /// <summary>The mode value for decorations the compositor draws.</summary>
    internal const uint ServerSide = 2;

    /// <summary>The destroy request opcode.</summary>
    private const int DestroyRequest = 0;

    /// <summary>The set_mode request opcode.</summary>
    private const int SetModeRequest = 1;

    /// <summary>The unset_mode request opcode.</summary>
    private const int UnsetModeRequest = 2;

    /// <summary>The configure event opcode.</summary>
    private const int ConfigureEvent = 0;

    /// <summary>Initializes a new instance of the <see cref="ZxdgToplevelDecorationV1"/> class.</summary>
    /// <param name="connection">The owning connection.</param>
    internal ZxdgToplevelDecorationV1(WaylandConnection connection)
        : base(connection, connection.AllocateId())
    {
    }

    /// <summary>Gets the mode the compositor announced last, or zero before the first announcement.</summary>
    internal uint Mode { get; private set; }

    /// <summary>Tells the compositor which mode the client prefers.</summary>
    /// <param name="mode"><see cref="ClientSide"/> or <see cref="ServerSide"/>.</param>
    internal void SetMode(uint mode)
    {
        var writer = Request(SetModeRequest);
        writer.WriteUInt(mode);
        writer.End();
    }

    /// <summary>Withdraws the preference, so that the compositor chooses.</summary>
    internal void UnsetMode() => Request(UnsetModeRequest).End();

    /// <summary>Destroys the decoration object.</summary>
    internal void Destroy()
    {
        var writer = Request(DestroyRequest);
        writer.End();
    }

    /// <inheritdoc />
    internal override void Dispatch(int opcode, ref WireReader body)
    {
        if (opcode != ConfigureEvent)
        {
            return;
        }

        Mode = body.ReadUInt();
    }
}
