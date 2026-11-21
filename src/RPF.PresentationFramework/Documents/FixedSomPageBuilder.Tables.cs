// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationFramework/System/Windows/Documents/FixedSOMPageConstructor.cs.
namespace System.Windows.Documents;

/// <summary>The part of the page builder that forms tables from the ruling lines and joins the blocks and tables of a page.</summary>
internal sealed partial class FixedSomPageBuilder
{
    /// <summary>The tolerance of the edges when rows are put in a table.</summary>
    private const double TableEdgeTolerance = 0.01;

    /// <summary>Gathers the boxes of a page into groups: a box that lies against and not above the previous box joins its group.</summary>
    /// <param name="boxes">The blocks and tables in the order they were made.</param>
    /// <returns>The groups in the order of their first box.</returns>
    private static List<FixedSomGroup> CreateGroups(List<IFixedSomBox> boxes)
    {
        List<FixedSomGroup> groups = [];
        if (boxes.Count == 0)
        {
            return groups;
        }

        var group = new FixedSomGroup();
        var previous = boxes[0];
        group.AddBox(previous);
        groups.Add(group);
        for (var index = 1; index < boxes.Count; index++)
        {
            var next = boxes[index];
            if (!(IsSpatiallyCombinable(previous.BoundingRect, next.BoundingRect, 0, GroupInflate) && next.BoundingRect.Top >= previous.BoundingRect.Top))
            {
                group = new();
                groups.Add(group);
            }

            group.AddBox(next);
            previous = next;
        }

        return groups;
    }

    /// <summary>Puts the rows that lie below each other with the same edges in one table.</summary>
    /// <param name="tableRows">The rows.</param>
    /// <returns>The tables.</returns>
    private static List<FixedSomTable> GatherRows(List<FixedSomTableRow> tableRows)
    {
        List<FixedSomTable> tables = [];
        for (var rowIndex = 0; rowIndex < tableRows.Count; rowIndex++)
        {
            var row = tableRows[rowIndex];
            var found = tables.Find(table => IsBelow(table.BoundingRect, row.BoundingRect));
            if (found is null)
            {
                found = new();
                tables.Add(found);
            }

            found.AddRow(row);
        }

        return tables;
    }

    /// <summary>Gets whether a row continues a table: it has the same edges and starts where the table ends.</summary>
    /// <param name="table">The bounds of the table.</param>
    /// <param name="row">The bounds of the row.</param>
    /// <returns>True when the row belongs below the table.</returns>
    private static bool IsBelow(Rect table, Rect row) =>
        Math.Abs(table.Left - row.Left) < TableEdgeTolerance
        && Math.Abs(table.Right - row.Right) < TableEdgeTolerance
        && Math.Abs(table.Bottom - row.Top) < TableEdgeTolerance;

    /// <summary>Puts the tables that lie in a cell of another table in that table.</summary>
    /// <param name="tables">The tables; the nested ones are removed.</param>
    private static void NestTables(List<FixedSomTable> tables)
    {
        for (var i = 0; i < tables.Count - 1; i++)
        {
            for (var j = i + 1; j < tables.Count; j++)
            {
                if (tables[i].BoundingRect.Contains(tables[j].BoundingRect) && tables[i].AddContainer(tables[j]))
                {
                    tables.RemoveAt(j);
                    j--;
                }
                else if (tables[j].BoundingRect.Contains(tables[i].BoundingRect) && tables[j].AddContainer(tables[i]))
                {
                    tables.RemoveAt(i);
                    i--;
                    if (i < 0)
                    {
                        break;
                    }
                }
            }
        }
    }

    /// <summary>Removes the empty tables of the cells of a table, and groups and sorts the boxes inside each cell.</summary>
    /// <param name="table">The table.</param>
    private static void GroupCells(FixedSomTable table)
    {
        for (var rowIndex = 0; rowIndex < table.Rows.Count; rowIndex++)
        {
            var cells = table.Rows[rowIndex].Cells;
            for (var cellIndex = 0; cellIndex < cells.Count; cellIndex++)
            {
                var cell = cells[cellIndex];
                _ = cell.Boxes.RemoveAll(static box => box is FixedSomTable { IsEmpty: true });
                var groups = CreateGroups(cell.Boxes);
                groups.Sort(FixedSomGroup.Compare);
                cell.SetGroups(groups);
            }
        }
    }

    /// <summary>Forms the tables that the ruling lines enclose and puts the blocks of text in their cells.</summary>
    private void DetectTables() => FillTables(FixedSomTableDetector.Detect(_lines));

    /// <summary>Joins blocks that lie together and tables that hold other tables, until nothing more can be joined.</summary>
    private void CombinePass()
    {
        if (_boxes.Count < 2)
        {
            return;
        }

        int previousCount;
        do
        {
            previousCount = _boxes.Count;
            for (var i = 0; i < _boxes.Count; i++)
            {
                if (_boxes[i] is FixedSomTable table)
                {
                    CombineTables(table, i);
                }
                else if (_boxes[i] is FixedSomBlock { IsFloatingImage: false } first)
                {
                    CombineBlocks(first, i);
                }
            }
        }
        while (_boxes.Count > 1 && _boxes.Count != previousCount);
    }

    /// <summary>Puts the tables that follow a table in it when they lie in one of its cells.</summary>
    /// <param name="table">The table.</param>
    /// <param name="index">The index of the table in the boxes of the page.</param>
    private void CombineTables(FixedSomTable table, int index)
    {
        for (var j = index + 1; j < _boxes.Count; j++)
        {
            if (_boxes[j] is FixedSomTable other && table.AddContainer(other))
            {
                _boxes.RemoveAt(j);
            }
        }
    }

    /// <summary>Joins the blocks after a block that lie against it.</summary>
    /// <param name="first">The block.</param>
    /// <param name="index">The index of the block in the boxes of the page.</param>
    private void CombineBlocks(FixedSomBlock first, int index)
    {
        for (var j = index + 1; j < _boxes.Count; j++)
        {
            if (_boxes[j] is FixedSomBlock { IsFloatingImage: false } second
                && second.Matrix.Equals(first.Matrix)
                && IsSpatiallyCombinable(first.BoundingRect, second.BoundingRect, 0, 0))
            {
                first.CombineWith(second);
                _boxes.RemoveAt(j);
            }
        }
    }

    /// <summary>Puts rows of cells in tables, puts the nested tables in the cells of the tables around them and the blocks of text in the cells.</summary>
    /// <param name="tableRows">The rows that the ruling lines enclose.</param>
    private void FillTables(List<FixedSomTableRow> tableRows)
    {
        var tables = GatherRows(tableRows);
        NestTables(tables);
        for (var index = 0; index < tables.Count; index++)
        {
            var table = tables[index];
            if (!table.IsSingleCelled && MoveBlocksIntoTable(table))
            {
                table.DeleteEmptyRows();
                table.DeleteEmptyColumns();
                GroupCells(table);
                _boxes.Add(table);
            }
        }
    }

    /// <summary>Takes the blocks of the page that lie in cells of a table out of the page and puts them in the cells.</summary>
    /// <param name="table">The table.</param>
    /// <returns>True when a block moved into the table.</returns>
    private bool MoveBlocksIntoTable(FixedSomTable table)
    {
        var containsAnything = false;
        for (var index = 0; index < _boxes.Count;)
        {
            if (_boxes[index] is FixedSomBlock block && table.AddContainer(block))
            {
                _boxes.RemoveAt(index);
                containsAnything = true;
            }
            else
            {
                index++;
            }
        }

        return containsAnything;
    }
}
