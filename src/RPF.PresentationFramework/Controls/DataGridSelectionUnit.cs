// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Controls;

/// <summary>Defines constants that specify whether cells, rows, or both, are used for selection in a <c>System.Windows.Controls.DataGrid</c> control.</summary>
public enum DataGridSelectionUnit
{
    /// <summary>Only cells are selectable. Clicking a cell selects the cell. Clicking a row or column header does nothing.</summary>
    Cell = 0,

    /// <summary>Only full rows are selectable. Clicking a cell or a row header selects the full row.</summary>
    FullRow = 1,

    /// <summary>Cells and rows are selectable. Clicking a cell selects only the cell. Clicking a row header selects the full row.</summary>
    CellOrRowHeader = 2,
}
