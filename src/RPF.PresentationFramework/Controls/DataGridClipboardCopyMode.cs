// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Controls;

/// <summary>Defines constants that specify whether users can copy data from a <c>System.Windows.Controls.DataGrid</c> control to the Clipboard and whether
/// column header values are included.</summary>
public enum DataGridClipboardCopyMode
{
    /// <summary>Clipboard support is disabled.</summary>
    None = 0,

    /// <summary>Users can copy the text values of selected cells to the Clipboard, and column header values are not included.</summary>
    ExcludeHeader = 1,

    /// <summary>Users can copy the text values of selected cells to the Clipboard, and column header values are included.</summary>
    IncludeHeader = 2,
}
