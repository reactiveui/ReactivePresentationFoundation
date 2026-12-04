// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Automation.Provider;
using System.Windows.Controls.Primitives;

namespace System.Windows.Automation.Peers;

/// <summary>Provides the selection behavior shared by selector peers.</summary>
public abstract class SelectorAutomationPeer : ItemsControlAutomationPeer, ISelectionProvider
{
    /// <summary>Initializes a new instance of the <see cref="SelectorAutomationPeer"/> class.</summary>
    /// <param name="owner">The selector.</param>
    protected SelectorAutomationPeer(Selector owner)
        : base(owner)
    {
    }

    /// <inheritdoc/>
    public virtual bool CanSelectMultiple => false;

    /// <inheritdoc/>
    public virtual bool IsSelectionRequired => false;

    /// <inheritdoc/>
    public override object? GetPattern(PatternInterface patternInterface) => patternInterface == PatternInterface.Selection ? this : base.GetPattern(patternInterface);

    /// <inheritdoc/>
    public IRawElementProviderSimple[] GetSelection()
    {
        var selected = new List<IRawElementProviderSimple>();
        var owner = (Selector)Owner;
        if (owner is ListBox listBox)
        {
            for (var index = 0; index < listBox.SelectedItems.Count; index++)
            {
                AddSelected(listBox.SelectedItems[index], selected);
            }
        }
        else
        {
            AddSelected(owner.SelectedItem, selected);
        }

        return [.. selected];
    }

    /// <summary>Raises the selection events of the selector for a committed change of selection.</summary>
    /// <param name="e">The change of selection.</param>
    internal void RaiseSelectionEvents(SelectionChangedEventArgs e)
    {
        // Without item peers the client never asked for the items, so it is only told that the selection changed.
        if (ItemPeers.Count == 0)
        {
            RaiseAutomationEvent(AutomationEvents.SelectionPatternOnInvalidated);
            return;
        }

        var added = e.AddedItems;
        var removed = e.RemovedItems;
        if (CountSelected() == 1 && added.Count == 1)
        {
            RaiseItemEvent(added[0], AutomationEvents.SelectionItemPatternOnElementSelected, true);
            RaiseRemovedProperty(removed);
            return;
        }

        if (added.Count + removed.Count > AutomationInteropProvider.InvalidateLimit)
        {
            RaiseAutomationEvent(AutomationEvents.SelectionPatternOnInvalidated);
            return;
        }

        for (var index = 0; index < added.Count; index++)
        {
            RaiseItemEvent(added[index], AutomationEvents.SelectionItemPatternOnElementAddedToSelection, true);
        }

        for (var index = 0; index < removed.Count; index++)
        {
            RaiseItemEvent(removed[index], AutomationEvents.SelectionItemPatternOnElementRemovedFromSelection, false);
        }
    }

    /// <summary>Gets the class name, which each concrete selector peer supplies.</summary>
    /// <returns>The class name.</returns>
    protected abstract override string GetClassNameCore();

    /// <summary>Counts the items that are selected now.</summary>
    /// <returns>The number of selected items.</returns>
    private int CountSelected()
    {
        if (Owner is ListBox listBox)
        {
            return listBox.SelectedItems.Count;
        }

        return ((Selector)Owner).SelectedItem is null ? 0 : 1;
    }

    /// <summary>Tells the peers of the removed items that they are no longer selected.</summary>
    /// <param name="removed">The removed items.</param>
    private void RaiseRemovedProperty(IList removed)
    {
        for (var index = 0; index < removed.Count; index++)
        {
            if (removed[index] is { } item && FindOrCreateItemAutomationPeer(item) is SelectorItemAutomationPeer peer)
            {
                peer.RaiseAutomationIsSelectedChanged(false);
            }
        }
    }

    /// <summary>Raises an automation event and the selected-state change on the peer of an item.</summary>
    /// <param name="item">The item.</param>
    /// <param name="automationEvent">The event.</param>
    /// <param name="isSelected">The new selected state of the item.</param>
    private void RaiseItemEvent(object? item, AutomationEvents automationEvent, bool isSelected)
    {
        if (item is null || FindOrCreateItemAutomationPeer(item) is not SelectorItemAutomationPeer peer)
        {
            return;
        }

        peer.RaiseAutomationEvent(automationEvent);
        peer.RaiseAutomationIsSelectedChanged(isSelected);
    }

    /// <summary>Adds the provider of a selected item's peer.</summary>
    /// <param name="item">The selected item.</param>
    /// <param name="selected">The providers found.</param>
    private void AddSelected(object? item, List<IRawElementProviderSimple> selected)
    {
        if (item is null || FindOrCreateItemAutomationPeer(item) is not SelectorItemAutomationPeer peer || ProviderFromPeer(peer) is not { } provider)
        {
            return;
        }

        selected.Add(provider);
    }
}
