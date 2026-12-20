// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationFramework/System/Windows/Documents/FixedSOMTableCell.cs.
namespace System.Windows.Documents;

/// <summary>A cell of a table of a fixed page: the blocks and tables that lie inside the ruling lines of the cell.</summary>
internal sealed class FixedSomTableCell
{
    /// <summary>Whether a table was added to the cell.</summary>
    private bool _containsTable;

    /// <summary>Initializes a new instance of the <see cref="FixedSomTableCell"/> class.</summary>
    /// <param name="left">The x value of the left line.</param>
    /// <param name="top">The y value of the top line.</param>
    /// <param name="right">The x value of the right line.</param>
    /// <param name="bottom">The y value of the bottom line.</param>
    internal FixedSomTableCell(double left, double top, double right, double bottom) => BoundingRect = new(new Point(left, top), new Point(right, bottom));

    /// <summary>Gets the bounds of the cell; they grow when a box that reaches out of the lines is added.</summary>
    internal Rect BoundingRect { get; private set; }

    /// <summary>
    /// Gets the blocks and tables of the cell; once the cell is grouped, its groups in reading order, followed by the boxes that are added after, as the
    /// semantic boxes of a cell of WPF are (the cells of nested tables are not grouped).
    /// </summary>
    internal List<IFixedSomBox> Boxes { get; } = [];

    /// <summary>Gets or sets the number of columns that the cell spans.</summary>
    internal int ColumnSpan { get; set; } = 1;

    /// <summary>Gets a value indicating whether the cell holds neither text nor a non empty table.</summary>
    internal bool IsEmpty => !Boxes.Exists(static box => box is FixedSomTable { IsEmpty: false } or FixedSomBlock { IsWhiteSpace: false });

    /// <summary>Replaces the boxes of the cell with its groups, as <c>_CreateGroups</c> of WPF replaces the semantic boxes of the cell.</summary>
    /// <param name="groups">The groups in reading order.</param>
    internal void SetGroups(List<FixedSomGroup> groups)
    {
        Boxes.Clear();
        for (var index = 0; index < groups.Count; index++)
        {
            Boxes.Add(groups[index]);
        }
    }

    /// <summary>Adds a block or a table to the cell, or to a table that the cell holds when it fits there.</summary>
    /// <param name="box">The block or table.</param>
    internal void AddContainer(IFixedSomBox box)
    {
        if (!_containsTable || !AddToInnerTable(box))
        {
            Boxes.Add(box);
            BoundingRect = BoundingRect.IsEmpty ? box.BoundingRect : Rect.Union(BoundingRect, box.BoundingRect);
        }

        _containsTable |= box is FixedSomTable;
    }

    /// <summary>Adds a box to the first table of the cell that takes it.</summary>
    /// <param name="box">The box.</param>
    /// <returns>True when a table took the box.</returns>
    private bool AddToInnerTable(IFixedSomBox box)
    {
        for (var index = 0; index < Boxes.Count; index++)
        {
            if (Boxes[index] is not FixedSomTable table || !table.AddContainer(box))
            {
                continue;
            }

            return true;
        }

        return false;
    }
}
