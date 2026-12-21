// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Documents;

/// <summary>The area that a floater or figure takes from the flow of text: the margin box of the anchored block and the sides of it that text may wrap around.</summary>
/// <param name="Top">The top of the area.</param>
/// <param name="Bottom">The bottom of the area.</param>
/// <param name="Left">The left edge of the area.</param>
/// <param name="Right">The right edge of the area.</param>
/// <param name="Wrap">The sides of the area that text may flow around.</param>
/// <param name="Side">Where the block sits in its column, which decides which blocks that clear floaters have to avoid it.</param>
/// <param name="IsGhost">Whether the area is the part of a figure that reaches into this column from another one, and not a block of this column.</param>
/// <param name="BothSides">Whether a centered floater requires usable space on both sides.</param>
/// <param name="Origin">The top of the column of the part of a figure that the layout assumed; NaN for an area that is not such a part.</param>
internal readonly record struct FlowExclusion(
    double Top,
    double Bottom,
    double Left,
    double Right,
    WrapDirection Wrap,
    HorizontalAlignment Side,
    bool IsGhost = false,
    double Origin = double.NaN,
    bool BothSides = false)
{
    /// <summary>Moves the area.</summary>
    /// <param name="x">The distance to move to the right.</param>
    /// <param name="y">The distance to move down.</param>
    /// <returns>The moved area.</returns>
    internal FlowExclusion Offset(double x, double y) => this with { Top = Top + y, Bottom = Bottom + y, Left = Left + x, Right = Right + x };

    /// <summary>Checks whether a block that clears floaters on some sides has to move below this area.</summary>
    /// <param name="clear">The sides the block clears.</param>
    /// <returns>Whether the area is on one of the sides.</returns>
    internal bool IsCleared(WrapDirection clear) => Side switch
    {
        HorizontalAlignment.Left => clear is WrapDirection.Left or WrapDirection.Both,
        HorizontalAlignment.Right => clear is WrapDirection.Right or WrapDirection.Both,
        _ => clear != WrapDirection.None,
    };
}
