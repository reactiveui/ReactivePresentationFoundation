// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationFramework/System/Windows/Controls/DataGrid.cs.

using System.Windows.Controls.Primitives;
using System.Windows.Input;

namespace System.Windows.Controls;

/// <summary>Column reordering and frozen columns of the <see cref="DataGrid"/>.</summary>
public partial class DataGrid
{
    /// <summary>Raises <see cref="ColumnHeaderDragStarted"/> for the presenter of the column headers.</summary>
    /// <param name="e">The event data.</param>
    internal void NotifyColumnHeaderDragStarted(DragStartedEventArgs e) => OnColumnHeaderDragStarted(e);

    /// <summary>Raises <see cref="ColumnHeaderDragDelta"/> for the presenter of the column headers.</summary>
    /// <param name="e">The event data.</param>
    internal void NotifyColumnHeaderDragDelta(DragDeltaEventArgs e) => OnColumnHeaderDragDelta(e);

    /// <summary>Raises <see cref="ColumnHeaderDragCompleted"/> for the presenter of the column headers.</summary>
    /// <param name="e">The event data.</param>
    internal void NotifyColumnHeaderDragCompleted(DragCompletedEventArgs e) => OnColumnHeaderDragCompleted(e);

    /// <summary>Raises <see cref="ColumnReordering"/> for the presenter of the column headers.</summary>
    /// <param name="e">The event data.</param>
    internal void NotifyColumnReordering(DataGridColumnReorderingEventArgs e) => OnColumnReordering(e);

    /// <summary>Raises <see cref="ColumnReordered"/> for the presenter of the column headers.</summary>
    /// <param name="e">The event data.</param>
    internal void NotifyColumnReordered(DataGridColumnEventArgs e) => OnColumnReordered(e);

    /// <summary>Raises <see cref="ColumnDisplayIndexChanged"/> for the collection of the columns.</summary>
    /// <param name="column">The column whose display index changed.</param>
    internal void NotifyColumnDisplayIndexChanged(DataGridColumn column) => OnColumnDisplayIndexChanged(new(column));

    /// <summary>Checks the display index of a column against the columns of the grid.</summary>
    /// <param name="column">The column.</param>
    /// <param name="displayIndex">The display index.</param>
    internal void ValidateColumnDisplayIndex(DataGridColumn column, int displayIndex) => _columns.ValidateDisplayIndex(column, displayIndex, false);

    /// <summary>Moves the other columns after the display index of a column changed.</summary>
    /// <param name="column">The column.</param>
    /// <param name="oldIndex">The previous display index.</param>
    /// <param name="newIndex">The new display index.</param>
    internal void ApplyColumnDisplayIndexChange(DataGridColumn column, int oldIndex, int newIndex) => _columns.OnColumnDisplayIndexChanged(column, oldIndex, newIndex);

    /// <summary>Sets <see cref="DataGridColumn.IsFrozen"/> of every column: the first <see cref="FrozenColumnCount"/> columns in display order are frozen.</summary>
    internal void UpdateFrozenColumns()
    {
        var frozen = FrozenColumnCount;
        foreach (var column in _columns)
        {
            column.SetFrozen(column.DisplayIndex >= 0 && column.DisplayIndex < frozen);
        }
    }

    /// <summary>Keeps <see cref="FrozenColumnCount"/> within the number of columns.</summary>
    /// <param name="d">The grid.</param>
    /// <param name="baseValue">The value that was set.</param>
    /// <returns>The effective value.</returns>
    private static int CoerceFrozenColumnCount(DependencyObject d, int baseValue) => Math.Min(baseValue, ((DataGrid)d)._columns.Count);

    /// <summary>Checks that <see cref="FrozenColumnCount"/> is not negative.</summary>
    /// <param name="value">The value.</param>
    /// <returns>True when the value is valid.</returns>
    private static bool ValidateFrozenColumnCount(object? value) => value is int count && count >= 0;

    /// <summary>Applies a change of <see cref="FrozenColumnCount"/>.</summary>
    /// <param name="d">The grid.</param>
    /// <param name="e">The change.</param>
    private static void OnFrozenColumnCountChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var grid = (DataGrid)d;
        grid.UpdateFrozenColumns();
        grid.RefreshVisuals();
        grid.InvalidateColumnWidths();
    }

    /// <summary>Cancels the drag of a column header when Escape is pressed; an RPF addition to WPF.</summary>
    /// <param name="e">The key event.</param>
    /// <returns>True when a drag was canceled.</returns>
    private bool HandleColumnDragKey(KeyEventArgs e) => e.Key == Key.Escape && _headers?.CancelColumnHeaderDrag() == true;
}
