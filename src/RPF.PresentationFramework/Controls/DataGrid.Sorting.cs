// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.ComponentModel;

namespace System.Windows.Controls;

/// <summary>Sorting support of the <see cref="DataGrid"/>.</summary>
public partial class DataGrid
{
    /// <summary>Handles a click on a column header by sorting the items.</summary>
    /// <param name="column">The clicked column.</param>
    internal void ColumnHeaderClicked(DataGridColumn column)
    {
        if (!CanUserSortColumns || !column.CanUserSort)
        {
            return;
        }

        var args = new DataGridSortingEventArgs(column);
        OnSorting(args);
        if (args.Handled)
        {
            return;
        }

        var direction = column.SortDirection == ListSortDirection.Ascending ? ListSortDirection.Descending : ListSortDirection.Ascending;
        ApplySort(column, direction);
    }

    /// <summary>Sorts the items by a column and updates the sort indicators.</summary>
    /// <param name="column">The column to sort by.</param>
    /// <param name="direction">The sort direction.</param>
    private void ApplySort(DataGridColumn column, ListSortDirection direction)
    {
        var path = column.SortMemberPath;
        if (string.IsNullOrEmpty(path))
        {
            return;
        }

        using (Items.DeferRefresh())
        {
            Items.SortDescriptions.Clear();
            Items.SortDescriptions.Add(new(path, direction));
        }

        foreach (var other in _columns)
        {
            other.SortDirection = ReferenceEquals(other, column) ? direction : null;
        }
    }
}
