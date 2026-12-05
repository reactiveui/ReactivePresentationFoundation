// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationFramework/System/Windows/Controls/DataGrid.cs.
using System.Windows.Threading;

namespace System.Windows.Controls;

/// <content>Computes <see cref="NewItemMargin"/>: the indent of the rows of a grouped grid, which the row of the new item does not have, so that it lines up with them.</content>
public partial class DataGrid
{
    /// <summary>Stores whether a computation of the margin is queued.</summary>
    private bool _newItemMarginComputationPending;

    /// <summary>Queues the computation of <see cref="NewItemMargin"/> after the rows or the grouping changed.</summary>
    internal void EnqueueNewItemMarginComputation()
    {
        if (_newItemMarginComputationPending)
        {
            return;
        }

        _newItemMarginComputationPending = true;
        _ = Dispatcher.BeginInvoke(ComputeNewItemMargin, DispatcherPriority.Input);
    }

    /// <inheritdoc/>
    internal override void OnIsGroupingChanged() => EnqueueNewItemMarginComputation();

    /// <summary>Sets <see cref="NewItemMargin"/> to the left edge of the first realized row that is not the new item, relative to the scroll viewer, while the grid is grouped.</summary>
    private void ComputeNewItemMargin()
    {
        _newItemMarginComputationPending = false;
        var marginLeft = 0.0;
        if (IsGrouping && _scrollHost is { } host)
        {
            for (var i = 0; i < Items.Count; i++)
            {
                if (RowAt(i) is not { IsNewItem: false } row)
                {
                    continue;
                }

                marginLeft = row.TranslatePoint(default, host).X;
                break;
            }
        }

        NewItemMargin = new(marginLeft, 0, 0, 0);
    }
}
