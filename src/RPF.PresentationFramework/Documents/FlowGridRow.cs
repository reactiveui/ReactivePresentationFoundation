// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Documents;

/// <summary>A row on the grid of a table.</summary>
/// <param name="Element">The row.</param>
/// <param name="Group">The row group of the row.</param>
/// <param name="GroupIndex">The index of the row group.</param>
/// <param name="FirstCell">The index of the first cell of the row in the cells of the grid.</param>
/// <param name="CellCount">The number of cells that start in the row.</param>
internal readonly record struct FlowGridRow(TableRow Element, TableRowGroup Group, int GroupIndex, int FirstCell, int CellCount);
