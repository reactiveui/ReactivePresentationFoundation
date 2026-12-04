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

    /// <summary>The release request opcode, which wl_output has since version 3.</summary>
    private const int ReleaseRequest = 0;

    /// <summary>The first version of wl_output that has the release request.</summary>
    private const uint ReleaseVersion = 3;

    /// <summary>The left edge that wl_output.geometry reported.</summary>
    private int _geometryX;

    /// <summary>The top edge that wl_output.geometry reported.</summary>
    private int _geometryY;

    /// <summary>The left edge that xdg_output reported.</summary>
    private int _logicalX;

    /// <summary>The top edge that xdg_output reported.</summary>
    private int _logicalY;

    /// <summary>The width that xdg_output reported.</summary>
    private int _logicalWidth;

    /// <summary>The height that xdg_output reported.</summary>
    private int _logicalHeight;

    /// <summary>Whether xdg_output reported the position.</summary>
    private bool _hasLogicalPosition;

    /// <summary>Whether xdg_output reported the size.</summary>
    private bool _hasLogicalSize;

    /// <summary>Initializes a new instance of the <see cref="WlOutput"/> class.</summary>
    /// <param name="connection">The owning connection.</param>
    internal WlOutput(WaylandConnection connection)
        : base(connection, connection.AllocateId())
    {
    }

    /// <summary>Gets or sets the callback that runs when the compositor has finished a group of changes to the output.</summary>
    internal Action? Changed { get; set; }

    /// <summary>Gets or sets the registry name of the global this output is bound to, which tells which output a removed global was.</summary>
    internal uint GlobalName { get; set; }

    /// <summary>Gets or sets the version this output was bound at.</summary>
    internal uint BoundVersion { get; set; }

    /// <summary>Gets or sets the object that reports the logical geometry of this output, or null while the compositor offers none.</summary>
    internal ZxdgOutputV1? XdgOutput { get; set; }

    /// <summary>Gets the integer scale factor, one until the compositor reports otherwise.</summary>
    internal int Scale { get; private set; } = 1;

    /// <summary>Gets the left edge of the output in the logical compositor space: the one of xdg_output when the compositor reported it, else the one of wl_output.geometry.</summary>
    internal int X => _hasLogicalPosition ? _logicalX : _geometryX;

    /// <summary>Gets the top edge of the output in the logical compositor space: the one of xdg_output when the compositor reported it, else the one of wl_output.geometry.</summary>
    internal int Y => _hasLogicalPosition ? _logicalY : _geometryY;

    /// <summary>Gets the transform of the output, a wl_output.transform value.</summary>
    internal int Transform { get; private set; }

    /// <summary>Gets the width of the output in logical units: the one of xdg_output when the compositor reported it, else the mode width over the scale, swapped for a quarter turn.</summary>
    internal int LogicalWidth => _hasLogicalSize ? _logicalWidth : ModeSide(rotatedSide: ModeHeight, side: ModeWidth);

    /// <summary>Gets the height of the output in logical units: the one of xdg_output when the compositor reported it, else the mode height over the scale.</summary>
    internal int LogicalHeight => _hasLogicalSize ? _logicalHeight : ModeSide(rotatedSide: ModeWidth, side: ModeHeight);

    /// <summary>Gets the current mode width in physical pixels, or zero when unknown.</summary>
    internal int ModeWidth { get; private set; }

    /// <summary>Gets the current mode height in physical pixels, or zero when unknown.</summary>
    internal int ModeHeight { get; private set; }

    /// <summary>Takes the logical position that xdg_output reported, which replaces the one of wl_output.geometry.</summary>
    /// <param name="x">The left edge in the logical compositor space.</param>
    /// <param name="y">The top edge in the logical compositor space.</param>
    internal void ApplyLogicalPosition(int x, int y)
    {
        _logicalX = x;
        _logicalY = y;
        _hasLogicalPosition = true;
    }

    /// <summary>Takes the logical size that xdg_output reported, which replaces the mode over the scale.</summary>
    /// <param name="width">The width in logical units.</param>
    /// <param name="height">The height in logical units.</param>
    internal void ApplyLogicalSize(int width, int height)
    {
        _logicalWidth = width;
        _logicalHeight = height;
        _hasLogicalSize = true;
    }

    /// <summary>Gives the output back to the compositor, which stops sending events for it.</summary>
    /// <param name="version">The version the output was bound at.</param>
    internal void Release(uint version)
    {
        Changed = null;
        if (version < ReleaseVersion)
        {
            return;
        }

        Request(ReleaseRequest).End();
    }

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

    /// <summary>Divides a side of the mode by the scale, taking the other side when the output is rotated by a quarter turn.</summary>
    /// <param name="rotatedSide">The side of the mode that a rotated output shows in this direction.</param>
    /// <param name="side">The side of the mode that an unrotated output shows in this direction.</param>
    /// <returns>The size in logical units.</returns>
    private int ModeSide(int rotatedSide, int side) => ((Transform & QuarterTurn) != 0 ? rotatedSide : side) / Math.Max(1, Scale);

    /// <summary>Reads a geometry event: the position and the transform; the physical size, the subpixel layout and the names are not used.</summary>
    /// <param name="body">The event arguments.</param>
    /// <returns>Always <see langword="true"/>.</returns>
    private bool ReadGeometry(ref WireReader body)
    {
        _geometryX = body.ReadInt();
        _geometryY = body.ReadInt();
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
