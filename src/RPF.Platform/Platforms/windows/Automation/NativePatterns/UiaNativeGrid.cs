// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Windows.Automation.Provider;

namespace RPF.Platform.Windows;

/// <summary>A managed <see cref="IGridProvider"/> over a native <c>IGridProvider</c>.</summary>
/// <param name="pattern">The native pattern.</param>
internal sealed class UiaNativeGrid(UiaNativePattern pattern) : IGridProvider
{
    /// <summary>The slot of <c>IGridProvider::GetItem</c>.</summary>
    private const int ItemSlot = 3;

    /// <summary>The slot of <c>IGridProvider::get_RowCount</c>.</summary>
    private const int RowsSlot = 4;

    /// <summary>The slot of <c>IGridProvider::get_ColumnCount</c>.</summary>
    private const int ColumnsSlot = 5;

    /// <inheritdoc/>
    public int RowCount => pattern.GetInt(RowsSlot);

    /// <inheritdoc/>
    public int ColumnCount => pattern.GetInt(ColumnsSlot);

    /// <inheritdoc/>
    public IRawElementProviderSimple GetItem(int row, int column)
    {
        var item = pattern.GetPointerWith(ItemSlot, row, column);
        return item == 0 ? null! : UiaNativeProvider.Wrap(pattern.Services, item);
    }
}
