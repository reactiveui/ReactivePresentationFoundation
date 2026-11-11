// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace System.Windows.Controls;

/// <summary>Provides data for the clipboard events of a <see cref="DataGridColumn"/> cell.</summary>
public class DataGridCellClipboardEventArgs : EventArgs
{
    /// <summary>Initializes a new instance of the <see cref="DataGridCellClipboardEventArgs"/> class.</summary>
    /// <param name="item">The data item of the row.</param>
    /// <param name="column">The column of the cell.</param>
    /// <param name="content">The clipboard content of the cell.</param>
    public DataGridCellClipboardEventArgs(object item, DataGridColumn column, object? content)
    {
        Item = item;
        Column = column;
        Content = content;
    }

    /// <summary>Gets the column of the cell.</summary>
    public DataGridColumn Column { get; }

    /// <summary>Gets or sets the clipboard content of the cell.</summary>
    public object? Content { get; set; }

    /// <summary>Gets the data item of the row.</summary>
    public object Item { get; }
}
