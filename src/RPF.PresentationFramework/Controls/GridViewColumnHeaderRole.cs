// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Controls;

/// <summary>Defines the state or role of a <c>System.Windows.Controls.GridViewColumnHeader</c> control.</summary>
public enum GridViewColumnHeaderRole
{
    /// <summary>The column header displays above its associated column.</summary>
    Normal = 0,

    /// <summary>The column header is the object of a drag-and-drop operation to move a column.</summary>
    Floating = 1,

    /// <summary>The column header is the last header in the row of column headers and is used for padding.</summary>
    Padding = 2,
}
