// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace System.Windows.Controls;

/// <summary>Provides data for the <see cref="DataGrid.CellEditEnding"/> event.</summary>
public class DataGridCellEditEndingEventArgs : EventArgs
{
    /// <summary>Initializes a new instance of the <see cref="DataGridCellEditEndingEventArgs"/> class.</summary>
    /// <param name="column">The column of the cell whose edit is ending.</param>
    /// <param name="row">The row of the cell whose edit is ending.</param>
    /// <param name="editingElement">The element that edits the cell.</param>
    /// <param name="editAction">The action that ends the edit.</param>
    public DataGridCellEditEndingEventArgs(DataGridColumn column, DataGridRow row, FrameworkElement editingElement, DataGridEditAction editAction)
    {
        Column = column;
        Row = row;
        EditingElement = editingElement;
        EditAction = editAction;
    }

    /// <summary>Gets or sets a value indicating whether the edit-ending action should be cancelled.</summary>
    public bool Cancel { get; set; }

    /// <summary>Gets the column of the cell whose edit is ending.</summary>
    public DataGridColumn Column { get; }

    /// <summary>Gets the action that ends the edit.</summary>
    public DataGridEditAction EditAction { get; }

    /// <summary>Gets the element that edits the cell.</summary>
    public FrameworkElement EditingElement { get; }

    /// <summary>Gets the row of the cell whose edit is ending.</summary>
    public DataGridRow Row { get; }
}
