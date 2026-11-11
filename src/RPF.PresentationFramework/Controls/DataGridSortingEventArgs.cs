// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace System.Windows.Controls;

/// <summary>Provides data for the <see cref="DataGrid.Sorting"/> event.</summary>
public class DataGridSortingEventArgs : DataGridColumnEventArgs
{
    /// <summary>Initializes a new instance of the <see cref="DataGridSortingEventArgs"/> class.</summary>
    /// <param name="column">The column that is being sorted.</param>
    public DataGridSortingEventArgs(DataGridColumn column)
        : base(column)
    {
    }

    /// <summary>Gets or sets a value indicating whether the event handler already performed the sort.</summary>
    public bool Handled { get; set; }
}
