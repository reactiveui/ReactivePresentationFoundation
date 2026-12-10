// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Windows.Automation;
using System.Windows.Automation.Provider;

namespace RPF.Platform.Windows;

/// <summary>A managed <see cref="ITableProvider"/> over a native <c>ITableProvider</c>; the grid members go to the <c>IGridProvider</c> of the same object.</summary>
/// <param name="pattern">The native pattern.</param>
internal sealed class UiaNativeTable(UiaNativePattern pattern) : ITableProvider
{
    /// <summary>The slot of <c>ITableProvider::GetRowHeaders</c>.</summary>
    private const int RowHeadersSlot = 3;

    /// <summary>The slot of <c>ITableProvider::GetColumnHeaders</c>.</summary>
    private const int ColumnHeadersSlot = 4;

    /// <summary>The slot of <c>ITableProvider::get_RowOrColumnMajor</c>.</summary>
    private const int MajorSlot = 5;

    /// <summary>The grid interface of the object, once it was asked for.</summary>
    private UiaNativeGrid? _grid;

    /// <inheritdoc/>
    public RowOrColumnMajor RowOrColumnMajor => (RowOrColumnMajor)pattern.GetInt(MajorSlot);

    /// <inheritdoc/>
    public int RowCount => Grid().RowCount;

    /// <inheritdoc/>
    public int ColumnCount => Grid().ColumnCount;

    /// <inheritdoc/>
    public IRawElementProviderSimple GetItem(int row, int column) => Grid().GetItem(row, column);

    /// <inheritdoc/>
    public IRawElementProviderSimple[] GetRowHeaders() => pattern.GetProviders(RowHeadersSlot)!;

    /// <inheritdoc/>
    public IRawElementProviderSimple[] GetColumnHeaders() => pattern.GetProviders(ColumnHeadersSlot)!;

    /// <summary>Gets the grid interface of the native object.</summary>
    /// <returns>The grid.</returns>
    /// <exception cref="NotSupportedException">The native object has no grid interface.</exception>
    private UiaNativeGrid Grid() => _grid ??= pattern.Query(UiaGridPattern.Iid) is { } grid ? new(grid) : throw new NotSupportedException();
}
