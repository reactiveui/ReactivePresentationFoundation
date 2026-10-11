// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Documents;

/// <summary>A cell on the grid of a table.</summary>
/// <param name="Element">The cell.</param>
/// <param name="Row">The index of the first row.</param>
/// <param name="Column">The index of the first column.</param>
/// <param name="ColumnSpan">The number of columns.</param>
/// <param name="RowSpan">The number of rows.</param>
internal readonly record struct FlowGridCell(TableCell Element, int Row, int Column, int ColumnSpan, int RowSpan);
