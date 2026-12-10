// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Windows.Automation.Provider;

namespace RPF.Platform.Windows;

/// <summary>A managed <see cref="IGridItemProvider"/> over a native <c>IGridItemProvider</c>.</summary>
/// <param name="pattern">The native pattern.</param>
internal sealed class UiaNativeGridItem(UiaNativePattern pattern) : IGridItemProvider
{
    /// <summary>The slot of <c>IGridItemProvider::get_Row</c>.</summary>
    private const int RowSlot = 3;

    /// <summary>The slot of <c>IGridItemProvider::get_Column</c>.</summary>
    private const int ColumnSlot = 4;

    /// <summary>The slot of <c>IGridItemProvider::get_RowSpan</c>.</summary>
    private const int RowSpanSlot = 5;

    /// <summary>The slot of <c>IGridItemProvider::get_ColumnSpan</c>.</summary>
    private const int ColumnSpanSlot = 6;

    /// <summary>The slot of <c>IGridItemProvider::get_ContainingGrid</c>.</summary>
    private const int GridSlot = 7;

    /// <inheritdoc/>
    public int Row => pattern.GetInt(RowSlot);

    /// <inheritdoc/>
    public int Column => pattern.GetInt(ColumnSlot);

    /// <inheritdoc/>
    public int RowSpan => pattern.GetInt(RowSpanSlot);

    /// <inheritdoc/>
    public int ColumnSpan => pattern.GetInt(ColumnSpanSlot);

    /// <inheritdoc/>
    public IRawElementProviderSimple ContainingGrid
    {
        get
        {
            var grid = pattern.GetPointer(GridSlot);
            return grid == 0 ? null! : UiaNativeProvider.Wrap(pattern.Services, grid);
        }
    }
}
