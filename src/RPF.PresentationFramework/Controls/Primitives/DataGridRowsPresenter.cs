// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Portions adapted from .NET WPF, licensed to the .NET Foundation under the MIT license.
using System.Diagnostics.CodeAnalysis;

namespace System.Windows.Controls.Primitives;

/// <summary>Arranges and virtualizes the <see cref="DataGridRow"/> elements of a <see cref="DataGrid"/>.</summary>
/// <remarks>
/// RPF's <see cref="DataGrid"/> does not host its rows in a panel, so this panel works as a stand-alone virtualizing stack panel
/// that keeps rows with validation errors realized when they are cleaned up.
/// </remarks>
public class DataGridRowsPresenter : VirtualizingStackPanel
{
    /// <inheritdoc/>
    [SuppressMessage("Style", "SST1181", Justification = "Preserves the canonical WPF override.")]
    protected override void OnIsItemsHostChanged(bool oldIsItemsHost, bool newIsItemsHost) => base.OnIsItemsHostChanged(oldIsItemsHost, newIsItemsHost);

    /// <inheritdoc/>
    [SuppressMessage("Style", "SST1181", Justification = "Preserves the canonical WPF override.")]
    protected override void OnViewportSizeChanged(Size oldViewportSize, Size newViewportSize) => base.OnViewportSizeChanged(oldViewportSize, newViewportSize);

    /// <inheritdoc/>
    [SuppressMessage("Style", "SST1181", Justification = "Preserves the canonical WPF override.")]
    protected override Size MeasureOverride(Size availableSize) => base.MeasureOverride(availableSize);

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
