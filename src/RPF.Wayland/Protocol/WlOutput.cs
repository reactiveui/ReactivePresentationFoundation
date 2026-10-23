// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using RPF.Wayland.Wire;

namespace RPF.Wayland.Protocol;

/// <summary>A display the compositor drives (wl_output).</summary>
internal sealed class WlOutput : WaylandObject
{
    /// <summary>The mode flag for the current mode.</summary>
    private const uint CurrentMode = 1;

    /// <summary>The mode event opcode.</summary>
    private const int ModeEvent = 1;

    /// <summary>The scale event opcode.</summary>
    private const int ScaleEvent = 3;

    /// <summary>Initializes a new instance of the <see cref="WlOutput"/> class.</summary>
    /// <param name="connection">The owning connection.</param>
    internal WlOutput(WaylandConnection connection)
        : base(connection, connection.AllocateId())
    {
    }

    /// <summary>Gets the integer scale factor, one until the compositor reports otherwise.</summary>
    internal int Scale { get; private set; } = 1;

    /// <summary>Gets the current mode width in physical pixels, or zero when unknown.</summary>
    internal int ModeWidth { get; private set; }

    /// <summary>Gets the current mode height in physical pixels, or zero when unknown.</summary>
    internal int ModeHeight { get; private set; }

    /// <inheritdoc />
    internal override void Dispatch(int opcode, ref WireReader body)
    {
        _ = opcode switch
        {
            ModeEvent => ReadMode(ref body),
            ScaleEvent => ReadScale(ref body),
            _ => false,
        };
    }

    /// <summary>Reads a scale event.</summary>
    /// <param name="body">The event arguments.</param>
    /// <returns>Always <see langword="true"/>.</returns>
    private bool ReadScale(ref WireReader body)
    {
        Scale = body.ReadInt();
        return true;
    }

    /// <summary>Reads a mode event and keeps the current mode.</summary>
    /// <param name="body">The event arguments.</param>
    /// <returns>Always <see langword="true"/>.</returns>
    private bool ReadMode(ref WireReader body)
    {
        var flags = body.ReadUInt();
        var width = body.ReadInt();
        var height = body.ReadInt();
        var current = (flags & CurrentMode) != 0;
        ModeWidth = current ? width : ModeWidth;
        ModeHeight = current ? height : ModeHeight;
        return true;
    }
}
