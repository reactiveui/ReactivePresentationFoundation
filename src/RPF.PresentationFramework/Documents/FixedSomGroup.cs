// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationFramework/System/Windows/Documents/FixedSOMGroup.cs.
namespace System.Windows.Documents;

/// <summary>Blocks of a fixed page that lie together, such as a column; groups are read one after the other.</summary>
internal sealed class FixedSomGroup : IFixedSomBox
{
    /// <summary>The number of left to right blocks.</summary>
    private int _ltrCount;

    /// <summary>The number of right to left blocks.</summary>
    private int _rtlCount;

    /// <summary>Gets the bounds of all boxes.</summary>
    public Rect BoundingRect { get; private set; } = Rect.Empty;

    /// <inheritdoc/>
    public bool IsRtl => _rtlCount > _ltrCount;

    /// <summary>Gets the blocks and tables of the group in the order they were added.</summary>
    internal List<IFixedSomBox> Boxes { get; } = [];

    /// <summary>Compares two groups in reading order.</summary>
    /// <param name="first">The first group.</param>
    /// <param name="second">The second group.</param>
    /// <returns>A negative number when the first group is read first, a positive number when it is read last.</returns>
    internal static int Compare(FixedSomGroup first, FixedSomGroup second)
    {
        var horizontal = FixedSomCompare.Horizontal(first.BoundingRect, second.BoundingRect, first.IsRtl && second.IsRtl);
        return FixedSomCompare.Vertical(first.BoundingRect, second.BoundingRect) switch
        {
            FixedSomSpatial.Before => -1,
            FixedSomSpatial.After => 1,
            FixedSomSpatial.OverlapBefore => horizontal <= FixedSomSpatial.Equal ? -1 : 1,
            FixedSomSpatial.OverlapAfter => horizontal >= FixedSomSpatial.Equal ? 1 : -1,
            _ => CompareHorizontal(horizontal),
        };
    }

    /// <summary>Adds a block or a table to the group.</summary>
    /// <param name="box">The block or table.</param>
    internal void AddBox(IFixedSomBox box)
    {
        if (box is not FixedSomBlock { IsWhiteSpace: true } and not FixedSomBlock { IsFloatingImage: true })
        {
            if (box.IsRtl)
            {
                _rtlCount++;
            }
            else
            {
                _ltrCount++;
            }
        }

        Boxes.Add(box);
        BoundingRect = BoundingRect.IsEmpty ? box.BoundingRect : Rect.Union(BoundingRect, box.BoundingRect);
    }

    /// <summary>Orders two groups that start at the same height by their horizontal comparison.</summary>
    /// <param name="horizontal">The horizontal comparison.</param>
    /// <returns>The order of the first group relative to the second.</returns>
    private static int CompareHorizontal(FixedSomSpatial horizontal) => horizontal switch
    {
        FixedSomSpatial.After or FixedSomSpatial.OverlapAfter => 1,
        FixedSomSpatial.Before or FixedSomSpatial.OverlapBefore => -1,
        _ => 0,
    };
}
