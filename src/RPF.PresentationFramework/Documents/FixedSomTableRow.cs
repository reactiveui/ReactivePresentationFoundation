// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationFramework/System/Windows/Documents/FixedSOMTableRow.cs.
namespace System.Windows.Documents;

/// <summary>A row of a table of a fixed page: cells that lie side by side between the same ruling lines.</summary>
internal sealed class FixedSomTableRow
{
    /// <summary>Gets the bounds of the cells of the row.</summary>
    internal Rect BoundingRect { get; private set; } = Rect.Empty;

    /// <summary>Gets the cells of the row from left to right.</summary>
    internal List<FixedSomTableCell> Cells { get; } = [];

    /// <summary>Gets a value indicating whether no cell of the row holds text or a non empty table.</summary>
    internal bool IsEmpty
    {
        get
        {
            for (var index = 0; index < Cells.Count; index++)
            {
                if (!Cells[index].IsEmpty)
                {
                    return false;
                }
            }

            return true;
        }
    }

    /// <summary>Adds a cell to the row.</summary>
    /// <param name="cell">The cell.</param>
    internal void AddCell(FixedSomTableCell cell)
    {
        Cells.Add(cell);
        BoundingRect = BoundingRect.IsEmpty ? cell.BoundingRect : Rect.Union(BoundingRect, cell.BoundingRect);
    }
}
