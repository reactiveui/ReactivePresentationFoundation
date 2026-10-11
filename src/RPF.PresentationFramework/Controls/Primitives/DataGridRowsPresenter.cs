// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Portions adapted from .NET WPF, licensed to the .NET Foundation under the MIT license.
namespace System.Windows.Controls.Primitives;

/// <summary>Arranges and virtualizes the <see cref="DataGridRow"/> elements of a <see cref="DataGrid"/>.</summary>
/// <remarks>
/// The panel is the items host of its <see cref="DataGrid"/>: the grid asks it how wide the rows are offered, which the cells panels need to know which columns are in view,
/// and it keeps rows with validation errors realized when they are cleaned up.
/// </remarks>
public class DataGridRowsPresenter : VirtualizingStackPanel
{
    /// <summary>Gets the size that the last measure was offered.</summary>
    internal Size AvailableSize { get; private set; }

    /// <inheritdoc/>
    protected override void OnIsItemsHostChanged(bool oldIsItemsHost, bool newIsItemsHost)
    {
        base.OnIsItemsHostChanged(oldIsItemsHost, newIsItemsHost);
        if (ItemsControl.GetItemsOwner(this) is not DataGrid grid)
        {
            return;
        }

        grid.SetRowsHost(newIsItemsHost ? this : null);
    }

    /// <inheritdoc/>
    protected override void OnViewportSizeChanged(Size oldViewportSize, Size newViewportSize)
    {
        base.OnViewportSizeChanged(oldViewportSize, newViewportSize);
        if (ItemsControl.GetItemsOwner(this) is DataGrid grid)
        {
            grid.NotifyViewportSizeChanged(oldViewportSize, newViewportSize);
        }
    }

    /// <inheritdoc/>
    protected override Size MeasureOverride(Size availableSize)
    {
        AvailableSize = availableSize;
        return base.MeasureOverride(availableSize);
    }

    /// <inheritdoc/>
    protected override void OnCleanUpVirtualizedItem(CleanUpVirtualizedItemEventArgs e)
    {
        if (e.UIElement is { } element && Validation.GetHasError(element))
        {
            e.Cancel = true;
            return;
        }

        base.OnCleanUpVirtualizedItem(e);
    }
}
