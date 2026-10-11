// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace System.Windows.Controls;

/// <summary>Provides data for events that concern a <see cref="DataGridRow"/>.</summary>
public class DataGridRowEventArgs : EventArgs
{
    /// <summary>Initializes a new instance of the <see cref="DataGridRowEventArgs"/> class.</summary>
    /// <param name="row">The row that the event concerns.</param>
    public DataGridRowEventArgs(DataGridRow row) => Row = row;

    /// <summary>Gets the row that the event concerns.</summary>
    public DataGridRow Row { get; protected set; }
}
