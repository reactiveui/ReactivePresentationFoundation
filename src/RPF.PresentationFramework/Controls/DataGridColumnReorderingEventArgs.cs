// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace System.Windows.Controls;

/// <summary>Provides data for the <see cref="DataGrid.ColumnReordering"/> event.</summary>
public class DataGridColumnReorderingEventArgs : DataGridColumnEventArgs
{
    /// <summary>Initializes a new instance of the <see cref="DataGridColumnReorderingEventArgs"/> class.</summary>
    /// <param name="dataGridColumn">The column that is being reordered.</param>
    public DataGridColumnReorderingEventArgs(DataGridColumn dataGridColumn)
        : base(dataGridColumn)
    {
    }

    /// <summary>Gets or sets a value indicating whether the reordering should be cancelled.</summary>
    public bool Cancel { get; set; }

    /// <summary>Gets or sets the control that is displayed while the column is dragged.</summary>
    public Control? DragIndicator { get; set; }

    /// <summary>Gets or sets the control that marks the position where the column is dropped.</summary>
    public Control? DropLocationIndicator { get; set; }
}
