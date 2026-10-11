// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using RPF.Wayland.Wire;

namespace RPF.Wayland.Protocol;

/// <summary>Describes where a popup should appear relative to its parent (xdg_positioner).</summary>
internal sealed class XdgPositioner : WaylandObject
{
    /// <summary>The anchor and gravity value that aims at the top-left corner (xdg_positioner.anchor top_left).</summary>
    internal const uint TopLeft = 5;

    /// <summary>The gravity value that extends towards the bottom-right corner (xdg_positioner.gravity bottom_right).</summary>
    internal const uint BottomRight = 8;

    /// <summary>The constraint adjustment that slides along the x axis.</summary>
    internal const uint SlideX = 1;

    /// <summary>The constraint adjustment that slides along the y axis.</summary>
    internal const uint SlideY = 2;

    /// <summary>The constraint adjustment that flips across the x axis.</summary>
    internal const uint FlipX = 4;

    /// <summary>The constraint adjustment that flips across the y axis.</summary>
    internal const uint FlipY = 8;

    /// <summary>The constraint adjustment that resizes along the x axis.</summary>
    internal const uint ResizeX = 16;

    /// <summary>The constraint adjustment that resizes along the y axis.</summary>
    internal const uint ResizeY = 32;

    /// <summary>The destroy request opcode.</summary>
    private const int DestroyRequest = 0;

    /// <summary>The set_size request opcode.</summary>
    private const int SetSizeRequest = 1;

    /// <summary>The set_anchor_rect request opcode.</summary>
    private const int SetAnchorRectRequest = 2;

    /// <summary>The set_anchor request opcode.</summary>
    private const int SetAnchorRequest = 3;

    /// <summary>The set_gravity request opcode.</summary>
    private const int SetGravityRequest = 4;

    /// <summary>The set_constraint_adjustment request opcode.</summary>
    private const int SetConstraintAdjustmentRequest = 5;

    /// <summary>The set_offset request opcode.</summary>
    private const int SetOffsetRequest = 6;

    /// <summary>The set_reactive request opcode, since version 3.</summary>
    private const int SetReactiveRequest = 7;

    /// <summary>The set_parent_size request opcode, since version 3.</summary>
    private const int SetParentSizeRequest = 8;

    /// <summary>Initializes a new instance of the <see cref="XdgPositioner"/> class.</summary>
    /// <param name="connection">The owning connection.</param>
    internal XdgPositioner(WaylandConnection connection)
        : base(connection, connection.AllocateId())
    {
    }

    /// <summary>Sets the popup size.</summary>
    /// <param name="width">The width in surface units.</param>
    /// <param name="height">The height in surface units.</param>
    internal void SetSize(int width, int height)
    {
        var writer = Request(SetSizeRequest);
        writer.WriteInt(width);
        writer.WriteInt(height);
        writer.End();
    }

    /// <summary>Sets the rectangle on the parent that the popup is anchored to.</summary>
    /// <param name="x">The left edge in the parent's window geometry.</param>
    /// <param name="y">The top edge in the parent's window geometry.</param>
    /// <param name="width">The width.</param>
    /// <param name="height">The height.</param>
    internal void SetAnchorRect(int x, int y, int width, int height)
    {
        var writer = Request(SetAnchorRectRequest);
        writer.WriteInt(x);
        writer.WriteInt(y);
        writer.WriteInt(width);
        writer.WriteInt(height);
        writer.End();
    }

    /// <summary>Sets which point of the anchor rectangle the popup attaches to.</summary>
    /// <param name="anchor">The anchor value.</param>
    internal void SetAnchor(uint anchor)
    {
        var writer = Request(SetAnchorRequest);
        writer.WriteUInt(anchor);
        writer.End();
    }

    /// <summary>Sets which direction the popup extends from the anchor point.</summary>
    /// <param name="gravity">The gravity value.</param>
    internal void SetGravity(uint gravity)
    {
        var writer = Request(SetGravityRequest);
        writer.WriteUInt(gravity);
        writer.End();
    }

    /// <summary>Sets how the compositor may adjust the popup to keep it on screen.</summary>
    /// <param name="adjustment">The combined adjustment flags.</param>
    internal void SetConstraintAdjustment(uint adjustment)
    {
        var writer = Request(SetConstraintAdjustmentRequest);
        writer.WriteUInt(adjustment);
        writer.End();
    }

    /// <summary>Sets an offset from the anchor point.</summary>
    /// <param name="x">The horizontal offset.</param>
    /// <param name="y">The vertical offset.</param>
    internal void SetOffset(int x, int y)
    {
        var writer = Request(SetOffsetRequest);
        writer.WriteInt(x);
        writer.WriteInt(y);
        writer.End();
    }

    /// <summary>Lets the compositor reposition the popup when its parent moves.</summary>
    internal void SetReactive()
    {
        var writer = Request(SetReactiveRequest);
        writer.End();
    }

    /// <summary>Tells the compositor the parent's size so repositioning has a reference.</summary>
    /// <param name="width">The parent width.</param>
    /// <param name="height">The parent height.</param>
    internal void SetParentSize(int width, int height)
    {
        var writer = Request(SetParentSizeRequest);
        writer.WriteInt(width);
        writer.WriteInt(height);
        writer.End();
    }

    /// <summary>Destroys the positioner; popups already created keep their placement.</summary>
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
