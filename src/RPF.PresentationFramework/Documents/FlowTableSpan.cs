// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Documents;

/// <summary>The place of a table cell in its table: the first row and column and how many it spans.</summary>
/// <param name="Row">The index of the first row among all rows of the table.</param>
/// <param name="Column">The index of the first column.</param>
/// <param name="RowSpan">The number of rows.</param>
/// <param name="ColumnSpan">The number of columns.</param>
internal readonly record struct FlowTableSpan(int Row, int Column, int RowSpan, int ColumnSpan);
