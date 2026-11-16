// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Collections;
using System.Collections.Specialized;
using System.ComponentModel;
using System.Diagnostics.CodeAnalysis;

namespace System.Windows.Controls.Primitives;

/// <summary>Provides a base class for controls that select several items at once.</summary>
/// <remarks>
/// The first selected item is the <see cref="Selector.SelectedItem"/>. A change of <see cref="Selector.SelectedItem"/> or
/// <see cref="Selector.SelectedIndex"/> replaces the whole selection with that item.
/// </remarks>
[SuppressMessage("Design", "SST1496", Justification = "Preserve the canonical WPF public API, where MultiSelector is abstract without abstract members.")]
public abstract class MultiSelector : Selector
{
    /// <summary>Stores the selected items.</summary>
    private readonly MultiSelectorItemList _selectedItems;

    /// <summary>Counts the active Begin/EndUpdateSelectedItems scopes.</summary>
    private int _updateDepth;

    /// <summary>Stores whether a selector-driven change is committing the primary selection.</summary>
    private bool _committingPrimary;

    /// <summary>Initializes a new instance of the <see cref="MultiSelector"/> class.</summary>
    [SuppressMessage("Usage", "SST2403", Justification = "The selected items list needs its owning selector.")]
    protected MultiSelector() => _selectedItems = new(this);

    /// <summary>Gets the items that are selected.</summary>
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public IList SelectedItems => _selectedItems;

    /// <summary>Gets a value indicating whether the base selector keeps the selection flags of the containers; a multiple selector does it itself.</summary>
    internal override bool SynchronizesContainerSelection => false;

    /// <summary>Gets or sets a value indicating whether several items can be selected.</summary>
    protected bool CanSelectMultipleItems { get; set; } = true;

    /// <summary>Gets a value indicating whether the selected items are being updated by a caller.</summary>
    protected bool IsUpdatingSelectedItems => _updateDepth > 0;

    /// <summary>Selects all items.</summary>
    /// <exception cref="InvalidOperationException">Several items cannot be selected.</exception>
    public void SelectAll()
    {
        if (!CanSelectMultipleItems)
        {
            throw new NotSupportedException("The selector does not allow several selected items.");
        }

        var missing = new List<object>();
        for (var i = 0; i < Items.Count; i++)
        {
            var item = Items[i];
            if (item is not null && !_selectedItems.Contains(item))
            {
                missing.Add(item);
            }
        }

        ChangeSelectedItems(missing, null);
    }

    /// <summary>Clears the selection.</summary>
    public void UnselectAll() => ChangeSelectedItems(null, [.. _selectedItems.GetBackingList()]);

    /// <summary>Gets the selected items without copying them.</summary>
    /// <returns>The backing list of the selection.</returns>
    internal List<object> GetSelectionSnapshot() => _selectedItems.GetBackingList();

    /// <summary>Selects and unselects items in one transaction.</summary>
    /// <param name="toAdd">The items to select, or null.</param>
    /// <param name="toRemove">The items to unselect, or null.</param>
    internal void ChangeSelectedItems(List<object>? toAdd, List<object>? toRemove)
    {
        var backing = _selectedItems.GetBackingList();
        var removed = new List<object>();
        var added = new List<object>();
        if (toRemove is not null)
        {
            foreach (var item in toRemove)
            {
                if (backing.Remove(item))
                {
                    removed.Add(item);
                }
            }
        }

        AddValidated(toAdd, backing, added);
        if (added.Count == 0 && removed.Count == 0)
        {
            return;
        }

        CommitSelection(added, removed);
    }

    /// <summary>Called after the selection changed so derived controls can synchronize their visuals.</summary>
    /// <param name="added">The items that became selected.</param>
    /// <param name="removed">The items that became unselected.</param>
    internal virtual void OnSelectedItemsChangedInternal(List<object> added, List<object> removed)
    {
    }

    /// <summary>Suspends selection notifications while several changes are made.</summary>
    protected void BeginUpdateSelectedItems() => _updateDepth++;

    /// <summary>Resumes selection notifications after <see cref="BeginUpdateSelectedItems"/>.</summary>
    protected void EndUpdateSelectedItems()
    {
        if (_updateDepth == 0)
        {
            throw new InvalidOperationException("EndUpdateSelectedItems was called without a matching BeginUpdateSelectedItems.");
        }

        _updateDepth--;
    }

    /// <inheritdoc/>
    protected override void OnSelectionChanged(SelectionChangedEventArgs e)
    {
        if (_committingPrimary)
        {
            return;
        }

        SynchronizeWithPrimarySelection();
        base.OnSelectionChanged(e);
    }

    /// <inheritdoc/>
    protected override void OnItemsChanged(NotifyCollectionChangedEventArgs e)
    {
        base.OnItemsChanged(e);
        var backing = _selectedItems.GetBackingList();
        List<object>? stale = null;
        foreach (var item in backing)
        {
            if (!Items.Contains(item))
            {
                (stale ??= []).Add(item);
            }
        }

        if (stale is null)
        {
            return;
        }

        ChangeSelectedItems(null, stale);
    }

    /// <summary>Adds validated items to the selection.</summary>
    /// <param name="toAdd">The items to add, or null.</param>
    /// <param name="backing">The selection list.</param>
    /// <param name="added">Receives the items that were added.</param>
    private void AddValidated(List<object>? toAdd, List<object> backing, List<object> added)
    {
        if (toAdd is null)
        {
            return;
        }

        foreach (var item in toAdd)
        {
            ValidateAdd(item, backing.Count);
            backing.Add(item);
            added.Add(item);
        }
    }

    /// <summary>Checks that an item can be added to the selection.</summary>
    /// <param name="item">The item to add.</param>
    /// <param name="currentCount">The number of items already selected.</param>
    private void ValidateAdd(object item, int currentCount)
    {
        if (!CanSelectMultipleItems && currentCount > 0)
        {
            throw new InvalidOperationException("The selector does not allow several selected items.");
        }

        if (Items.Contains(item))
        {
            return;
        }

        throw new InvalidOperationException("The item is not part of the Items collection.");
    }

    /// <summary>Synchronizes the primary selection and raises the change notifications.</summary>
    /// <param name="added">The items that became selected.</param>
    /// <param name="removed">The items that became unselected.</param>
    private void CommitSelection(List<object> added, List<object> removed)
    {
        var backing = _selectedItems.GetBackingList();
        var primary = backing.Count > 0 ? backing[0] : null;
        var index = primary is null ? -1 : Items.IndexOf(primary);
        _committingPrimary = true;
        try
        {
            CommitSelectionAtIndex(index);
        }
        finally
        {
            _committingPrimary = false;
        }

        OnSelectedItemsChangedInternal(added, removed);
        if (IsUpdatingSelectedItems)
        {
            return;
        }

        base.OnSelectionChanged(new(SelectionChangedEvent, removed, added) { Source = this });
    }

    /// <summary>Resets the selected items to the primary selection after a selector-driven change.</summary>
    private void SynchronizeWithPrimarySelection()
    {
        var backing = _selectedItems.GetBackingList();
        var primary = SelectedItem;
        if (primary is null && backing.Count == 0)
        {
            return;
        }

        if (primary is not null && backing.Count == 1 && Equals(backing[0], primary))
        {
            return;
        }

        var removed = new List<object>(backing);
        backing.Clear();
        var added = new List<object>();
        if (primary is not null)
        {
            backing.Add(primary);
            added.Add(primary);
        }

        OnSelectedItemsChangedInternal(added, removed);
    }
}
