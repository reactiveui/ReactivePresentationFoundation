// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace System.Windows.Controls;

/// <summary>Provides data for the <see cref="DataGrid.BeginningEdit"/> event.</summary>
public class DataGridBeginningEditEventArgs : EventArgs
{
    /// <summary>Initializes a new instance of the <see cref="DataGridBeginningEditEventArgs"/> class.</summary>
    /// <param name="column">The column of the cell that is about to be edited.</param>
    /// <param name="row">The row of the cell that is about to be edited.</param>
    /// <param name="editingEventArgs">The event that triggered the edit.</param>
    public DataGridBeginningEditEventArgs(DataGridColumn column, DataGridRow row, RoutedEventArgs editingEventArgs)
    {
        Column = column;
        Row = row;
        EditingEventArgs = editingEventArgs;
    }

    /// <summary>Gets or sets a value indicating whether the edit should be cancelled.</summary>
    public bool Cancel { get; set; }

    /// <summary>Gets the column of the cell that is about to be edited.</summary>
    public DataGridColumn Column { get; }

    /// <summary>Gets the event that triggered the edit.</summary>
    public RoutedEventArgs EditingEventArgs { get; }

    /// <summary>Gets the row of the cell that is about to be edited.</summary>
    public DataGridRow Row { get; }
}
