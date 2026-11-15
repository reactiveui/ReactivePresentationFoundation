// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Collections.ObjectModel;

namespace System.Windows.Controls;

/// <summary>Parity members for the item container generator.</summary>
public sealed partial class ItemContainerGenerator
{
    /// <summary>Identifies the attached property a container has while it is linked to an item: the item it was generated or accepted for.</summary>
    internal static readonly DependencyProperty ItemForItemContainerProperty =
        DependencyProperty.RegisterAttached("ItemForItemContainer", typeof(object), typeof(ItemContainerGenerator), new FrameworkPropertyMetadata((object?)null));

    /// <summary>The number of open batches deferring status notifications.</summary>
    private int _batchDepth;

    /// <summary>Whether a status notification is waiting for the batch to end.</summary>
    private bool _statusPending;

    /// <summary>Gets a snapshot of the items this generator produces containers for.</summary>
    public ReadOnlyCollection<object> Items
    {
        get
        {
            _owner.RefreshItemContainersForGenerator();
            var items = new List<object>(_owner.Items.Count);
            foreach (var item in _owner.Items)
            {
                items.Add(item);
            }

            return new(items);
        }
    }

    /// <summary>Gets the item index of a container.</summary>
    /// <param name="container">The container.</param>
    /// <param name="returnLocalIndex">Whether to return the index local to this generator.</param>
    /// <returns>The index, or -1 when the container was not generated here.</returns>
    public int IndexFromContainer(DependencyObject container, bool returnLocalIndex)
    {
        _ = returnLocalIndex;
        return IndexFromContainer(container);
    }

    /// <summary>Defers status change notifications until the returned scope is disposed.</summary>
    /// <returns>The batch scope.</returns>
    public IDisposable GenerateBatches()
    {
        _batchDepth++;
        return new BatchScope(this);
    }

    /// <summary>Raises the status event unless a batch is deferring it.</summary>
    private void RaiseStatusChanged()
    {
        if (_batchDepth > 0)
        {
            _statusPending = true;
            return;
        }

        StatusChanged?.Invoke(this, EventArgs.Empty);
    }

    /// <summary>Ends one batch and flushes a deferred notification.</summary>
    private void EndBatch()
    {
        _batchDepth--;
        if (_batchDepth > 0 || !_statusPending)
        {
            return;
        }

        _statusPending = false;
        StatusChanged?.Invoke(this, EventArgs.Empty);
    }

    /// <summary>Ends a batch when disposed.</summary>
    /// <param name="generator">The owning generator.</param>
    private sealed class BatchScope(ItemContainerGenerator generator) : IDisposable
    {
        /// <inheritdoc/>
        public void Dispose() => generator.EndBatch();
    }
}
