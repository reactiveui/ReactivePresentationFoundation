// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace System.Windows.Controls;

/// <summary>Provides data for the <see cref="DataGrid.PreparingCellForEdit"/> event.</summary>
public class DataGridPreparingCellForEditEventArgs : EventArgs
{
    /// <summary>Initializes a new instance of the <see cref="DataGridPreparingCellForEditEventArgs"/> class.</summary>
    /// <param name="column">The column of the cell that is being prepared.</param>
    /// <param name="row">The row of the cell that is being prepared.</param>
    /// <param name="editingEventArgs">The event that triggered the edit.</param>
    /// <param name="editingElement">The element that edits the cell.</param>
    public DataGridPreparingCellForEditEventArgs(DataGridColumn column, DataGridRow row, RoutedEventArgs editingEventArgs, FrameworkElement editingElement)
    {
        Column = column;
        Row = row;
        EditingEventArgs = editingEventArgs;
        EditingElement = editingElement;
    }

    /// <summary>Gets the column of the cell that is being prepared.</summary>
    public DataGridColumn Column { get; }

    /// <summary>Gets the element that edits the cell.</summary>
    public FrameworkElement EditingElement { get; }

    /// <summary>Gets the event that triggered the edit.</summary>
    public RoutedEventArgs EditingEventArgs { get; }

    /// <summary>Gets the row of the cell that is being prepared.</summary>
    public DataGridRow Row { get; }
}
