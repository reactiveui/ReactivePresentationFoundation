// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Controls;

/// <summary>Defines constants that specify the visibility of row and column headers in a <c>System.Windows.Controls.DataGrid</c>.</summary>
[Flags]
public enum DataGridHeadersVisibility
{
    /// <summary>No headers are visible.</summary>
    None = 0,

    /// <summary>Only column headers are visible.</summary>
    Column = 1,

    /// <summary>Only row headers are visible.</summary>
    Row = 2,

    /// <summary>Both row and column headers are visible.</summary>
    [global::System.Diagnostics.CodeAnalysis.SuppressMessage("Style", "RCS1191", Justification = "Preserve the canonical WPF numeric literal for All.")]
    All = 3,
}
