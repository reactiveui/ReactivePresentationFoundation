// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace System.Windows.Controls;

/// <summary>Provides data for events that concern a <see cref="DataGridColumn"/>.</summary>
public class DataGridColumnEventArgs : EventArgs
{
    /// <summary>Initializes a new instance of the <see cref="DataGridColumnEventArgs"/> class.</summary>
    /// <param name="column">The column that the event concerns.</param>
    public DataGridColumnEventArgs(DataGridColumn column) => Column = column;

    /// <summary>Gets the column that the event concerns.</summary>
    public DataGridColumn Column { get; }
}
