// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Controls;

/// <summary>Defines constants that specify whether single or multiple item selections are supported by a <c>System.Windows.Controls.DataGrid</c> control.</summary>
public enum DataGridSelectionMode
{
    /// <summary>Only one item in the <c>System.Windows.Controls.DataGrid</c> can be selected at a time.</summary>
    [global::System.Diagnostics.CodeAnalysis.SuppressMessage("Naming", "CA1720", Justification = "Preserve the canonical WPF Single enum member name.")]
    Single = 0,

    /// <summary>Multiple items in the <c>System.Windows.Controls.DataGrid</c> can be selected at the same time.</summary>
    Extended = 1,
}
