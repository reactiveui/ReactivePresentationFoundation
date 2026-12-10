// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Windows.Automation.Provider;

namespace RPF.Platform.Windows;

/// <summary>A managed <see cref="ITableItemProvider"/> over a native <c>ITableItemProvider</c>; the grid item members go to the <c>IGridItemProvider</c> of the same object.</summary>
/// <param name="pattern">The native pattern.</param>
internal sealed class UiaNativeTableItem(UiaNativePattern pattern) : ITableItemProvider
{
    /// <summary>The slot of <c>ITableItemProvider::GetRowHeaderItems</c>.</summary>
    private const int RowHeadersSlot = 3;

    /// <summary>The slot of <c>ITableItemProvider::GetColumnHeaderItems</c>.</summary>
    private const int ColumnHeadersSlot = 4;

    /// <summary>The grid item interface of the object, once it was asked for.</summary>
    private UiaNativeGridItem? _item;

    /// <inheritdoc/>
    public int Row => Item().Row;

    /// <inheritdoc/>
    public int Column => Item().Column;

    /// <inheritdoc/>
    public int RowSpan => Item().RowSpan;

    /// <inheritdoc/>
    public int ColumnSpan => Item().ColumnSpan;

    /// <inheritdoc/>
    public IRawElementProviderSimple ContainingGrid => Item().ContainingGrid;

    /// <inheritdoc/>
    public IRawElementProviderSimple[] GetRowHeaderItems() => pattern.GetProviders(RowHeadersSlot)!;

    /// <inheritdoc/>
    public IRawElementProviderSimple[] GetColumnHeaderItems() => pattern.GetProviders(ColumnHeadersSlot)!;

    /// <summary>Gets the grid item interface of the native object.</summary>
    /// <returns>The grid item.</returns>
    /// <exception cref="NotSupportedException">The native object has no grid item interface.</exception>
    private UiaNativeGridItem Item() => _item ??= pattern.Query(UiaGridItemPattern.Iid) is { } item ? new(item) : throw new NotSupportedException();
}
