// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace System.Windows.Controls;

/// <summary>Provides data for the <see cref="DataGrid.RowEditEnding"/> event.</summary>
public class DataGridRowEditEndingEventArgs : EventArgs
{
    /// <summary>Initializes a new instance of the <see cref="DataGridRowEditEndingEventArgs"/> class.</summary>
    /// <param name="row">The row whose edit is ending.</param>
    /// <param name="editAction">The action that ends the edit.</param>
    public DataGridRowEditEndingEventArgs(DataGridRow row, DataGridEditAction editAction)
    {
        Row = row;
        EditAction = editAction;
    }

    /// <summary>Gets or sets a value indicating whether the edit-ending action should be cancelled.</summary>
    public bool Cancel { get; set; }

    /// <summary>Gets the action that ends the edit.</summary>
    public DataGridEditAction EditAction { get; }

    /// <summary>Gets the row whose edit is ending.</summary>
    public DataGridRow Row { get; }
}
