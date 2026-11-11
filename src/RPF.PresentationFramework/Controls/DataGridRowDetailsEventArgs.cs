// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace System.Windows.Controls;

/// <summary>Provides data for the row details events of a <see cref="DataGrid"/>.</summary>
/// <summary>Provides data for row details events.</summary>
/// <param name="row">The row that contains the details.</param>
/// <param name="detailsElement">The element that displays the details.</param>
public class DataGridRowDetailsEventArgs(DataGridRow row, FrameworkElement detailsElement) : EventArgs
{
    /// <summary>Gets the element that displays the row details.</summary>
    public FrameworkElement DetailsElement { get; protected set; } = detailsElement;

    /// <summary>Gets the row that contains the details.</summary>
    public DataGridRow Row { get; protected set; } = row;
}
