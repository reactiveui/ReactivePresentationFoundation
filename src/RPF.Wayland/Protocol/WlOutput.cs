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

    /// <summary>The geometry event opcode.</summary>
    private const int GeometryEvent = 0;

    /// <summary>The mode event opcode.</summary>
    private const int ModeEvent = 1;

    /// <summary>The bit of a transform that rotates the output by a quarter turn.</summary>
    private const int QuarterTurn = 1;

    /// <summary>The done event opcode, which ends a group of changes.</summary>
    private const int DoneEvent = 2;

    /// <summary>The scale event opcode.</summary>
    private const int ScaleEvent = 3;

    /// <summary>Initializes a new instance of the <see cref="WlOutput"/> class.</summary>
    /// <param name="connection">The owning connection.</param>
    internal WlOutput(WaylandConnection connection)
        : base(connection, connection.AllocateId())
    {
    }

    /// <summary>Gets or sets the callback that runs when the compositor has finished a group of changes to the output.</summary>
    internal Action? Changed { get; set; }

    /// <summary>Gets the integer scale factor, one until the compositor reports otherwise.</summary>
    internal int Scale { get; private set; } = 1;

    /// <summary>Gets the left edge of the output in the global compositor space, as the compositor reports it.</summary>
    internal int X { get; private set; }

    /// <summary>Gets the top edge of the output in the global compositor space, as the compositor reports it.</summary>
    internal int Y { get; private set; }

    /// <summary>Gets the transform of the output, a wl_output.transform value.</summary>
    internal int Transform { get; private set; }

    /// <summary>Gets the width of the output in logical units: the mode width over the scale, swapped with the height when the output is rotated by a quarter turn.</summary>
    internal int LogicalWidth => ((Transform & QuarterTurn) != 0 ? ModeHeight : ModeWidth) / Math.Max(1, Scale);

    /// <summary>Gets the height of the output in logical units.</summary>
    internal int LogicalHeight => ((Transform & QuarterTurn) != 0 ? ModeWidth : ModeHeight) / Math.Max(1, Scale);

    /// <summary>Gets the current mode width in physical pixels, or zero when unknown.</summary>
    internal int ModeWidth { get; private set; }

    /// <summary>Gets the current mode height in physical pixels, or zero when unknown.</summary>
    internal int ModeHeight { get; private set; }

    /// <inheritdoc />
    internal override void Dispatch(int opcode, ref WireReader body)
    {
        _ = opcode switch
        {
            GeometryEvent => ReadGeometry(ref body),
            ModeEvent => ReadMode(ref body),
            ScaleEvent => ReadScale(ref body),
            DoneEvent => ReadDone(),
            _ => false,
        };
    }

    /// <summary>Reads a geometry event: the position and the transform; the physical size, the subpixel layout and the names are not used.</summary>
    /// <param name="body">The event arguments.</param>
    /// <returns>Always <see langword="true"/>.</returns>
    private bool ReadGeometry(ref WireReader body)
    {
        X = body.ReadInt();
        Y = body.ReadInt();
        _ = body.ReadInt();
        _ = body.ReadInt();
        _ = body.ReadInt();
        _ = body.ReadString();
        _ = body.ReadString();
        Transform = body.ReadInt();
        return true;
    }

    /// <summary>Reads a done event: the output has its final position, mode and scale.</summary>
    /// <returns>Always <see langword="true"/>.</returns>
    private bool ReadDone()
    {
        Changed?.Invoke();
        return true;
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
