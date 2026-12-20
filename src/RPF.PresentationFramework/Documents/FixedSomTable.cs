// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationFramework/System/Windows/Documents/FixedSOMTable.cs.
namespace System.Windows.Documents;

/// <summary>A table of a fixed page: cells that ruling lines enclose, in rows, with the blocks of text that lie in them.</summary>
internal sealed class FixedSomTable : IFixedSomBox
{
    /// <summary>The share of the height and of the width of a box that may reach out of a cell.</summary>
    private const double OverlapRatio = 0.2;

    /// <summary>Empty columns that are narrower than this are deleted.</summary>
    private const double MinColumnWidth = 5;

    /// <summary>Empty rows that are lower than this are deleted.</summary>
    private const double MinRowHeight = 10;

    /// <summary>The number of right to left blocks.</summary>
    private int _rtlCount;

    /// <summary>The number of left to right blocks.</summary>
    private int _ltrCount;

    /// <summary>Gets the bounds of the rows of the table.</summary>
    public Rect BoundingRect { get; private set; } = Rect.Empty;

    /// <inheritdoc/>
    public bool IsRtl => _rtlCount > _ltrCount;

    /// <summary>Gets the rows of the table from top to bottom.</summary>
    internal List<FixedSomTableRow> Rows { get; } = [];

    /// <summary>Gets a value indicating whether no cell holds text or a non empty table.</summary>
    internal bool IsEmpty
    {
        get
        {
            for (var index = 0; index < Rows.Count; index++)
            {
                if (!Rows[index].IsEmpty)
                {
                    return false;
                }
            }

            return true;
        }
    }

    /// <summary>Gets a value indicating whether the table has one row of one cell.</summary>
    internal bool IsSingleCelled => Rows.Count == 1 && Rows[0].Cells.Count == 1;

    /// <summary>Adds a row to the table.</summary>
    /// <param name="row">The row.</param>
    internal void AddRow(FixedSomTableRow row)
    {
        Rows.Add(row);
        BoundingRect = BoundingRect.IsEmpty ? row.BoundingRect : Rect.Union(BoundingRect, row.BoundingRect);
    }

    /// <summary>Adds a block or a table to the cell that holds it.</summary>
    /// <param name="box">The block or table.</param>
    /// <returns>True when a cell holds the box; false when no cell does.</returns>
    internal bool AddContainer(IFixedSomBox box)
    {
        var bounds = box.BoundingRect;
        bounds.Inflate(-(bounds.Width * OverlapRatio), -(bounds.Height * OverlapRatio));
        if (!BoundingRect.Contains(bounds))
        {
            return false;
        }

        for (var rowIndex = 0; rowIndex < Rows.Count; rowIndex++)
        {
            var row = Rows[rowIndex];
            if (row.BoundingRect.Contains(bounds) && AddToCell(row, box, bounds))
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>Deletes the rows that hold no text and are low.</summary>
    internal void DeleteEmptyRows()
    {
        for (var index = 0; index < Rows.Count;)
        {
            if (Rows[index].IsEmpty && Rows[index].BoundingRect.Height < MinRowHeight)
            {
                Rows.RemoveAt(index);
            }
            else
            {
                index++;
            }
        }
    }

    /// <summary>Deletes the columns that hold no text and are narrow, and lets the cells next to a column that a row lacks span it.</summary>
    internal void DeleteEmptyColumns()
    {
        var indexInRow = new int[Rows.Count];
        while (true)
        {
            var scan = ScanColumn(indexInRow);
            if (scan.Delete)
            {
                for (var row = 0; row < Rows.Count; row++)
                {
                    Rows[row].Cells.RemoveAt(indexInRow[row]);
                }

                if (double.IsPositiveInfinity(scan.NextColumn))
                {
                    break;
                }

                continue;
            }

            if (double.IsPositiveInfinity(scan.NextColumn))
            {
                break;
            }

            AdvanceColumn(indexInRow, scan.NextColumn);
        }
    }

    /// <summary>Puts a box in the cell of a row that holds it.</summary>
    /// <param name="row">The row.</param>
    /// <param name="box">The block or table.</param>
    /// <param name="bounds">The bounds of the box without the part that may reach out of a cell.</param>
    /// <returns>True when a cell took the box.</returns>
    private bool AddToCell(FixedSomTableRow row, IFixedSomBox box, Rect bounds)
    {
        for (var index = 0; index < row.Cells.Count; index++)
        {
            var cell = row.Cells[index];
            if (!cell.BoundingRect.Contains(bounds))
            {
                continue;
            }

            cell.AddContainer(box);
            if (box is FixedSomBlock block)
            {
                if (block.IsRtl)
                {
                    _rtlCount++;
                }
                else
                {
                    _ltrCount++;
                }
            }

            return true;
        }

        return false;
    }

    /// <summary>Looks at the current column of every row.</summary>
    /// <param name="indexInRow">The index of the current cell of each row.</param>
    /// <returns>Whether the column is empty and narrow in every row, and the left edge of the next column.</returns>
    private (bool Delete, double NextColumn) ScanColumn(int[] indexInRow)
    {
        var nextColumn = double.PositiveInfinity;
        var delete = true;
        for (var row = 0; row < Rows.Count; row++)
        {
            var cells = Rows[row].Cells;
            var index = indexInRow[row];
            delete = delete && index < cells.Count;
            if (delete)
            {
                delete = cells[index].IsEmpty && cells[index].BoundingRect.Width < MinColumnWidth;
            }

            if (index + 1 >= cells.Count)
            {
                continue;
            }

            var cellStart = cells[index + 1].BoundingRect.Left;
            if (cellStart < nextColumn)
            {
                delete = double.IsPositiveInfinity(nextColumn) && delete;
                nextColumn = cellStart;
            }
            else if (cellStart > nextColumn)
            {
                delete = false;
            }
        }

        return (delete, nextColumn);
    }

    /// <summary>Moves each row to its cell in the next column, or widens the cell of a row that has no cell starting exactly there, as WPF compares it.</summary>
    /// <param name="indexInRow">The index of the current cell of each row.</param>
    /// <param name="nextColumn">The left edge of the next column.</param>
    private void AdvanceColumn(int[] indexInRow, double nextColumn)
    {
        for (var row = 0; row < Rows.Count; row++)
        {
            var cells = Rows[row].Cells;
            var index = indexInRow[row];
            if (index + 1 < cells.Count && FixedSomCompare.AreExactlyEqual(cells[index + 1].BoundingRect.Left, nextColumn))
            {
                indexInRow[row] = index + 1;
            }
            else if (index < cells.Count)
            {
                cells[index].ColumnSpan++;
            }
        }
    }
}
