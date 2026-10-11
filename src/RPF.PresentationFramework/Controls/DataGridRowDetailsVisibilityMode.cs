// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Controls;

/// <summary>Defines constants that specify when <c>System.Windows.Controls.DataGrid</c> row details are displayed.</summary>
public enum DataGridRowDetailsVisibilityMode
{
    /// <summary>The row details section is not displayed for any rows.</summary>
    Collapsed = 0,

    /// <summary>The row details section is displayed for all rows.</summary>
    Visible = 1,

    /// <summary>The row details section is displayed only for selected rows.</summary>
    VisibleWhenSelected = 2,
}
