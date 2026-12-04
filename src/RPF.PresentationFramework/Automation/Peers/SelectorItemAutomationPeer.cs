// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Automation.Provider;
using System.Windows.Controls.Primitives;

namespace System.Windows.Automation.Peers;

/// <summary>Exposes a selectable data item of a <see cref="Selector"/> to automation clients.</summary>
public abstract class SelectorItemAutomationPeer : ItemAutomationPeer, ISelectionItemProvider
{
    /// <summary>Initializes a new instance of the <see cref="SelectorItemAutomationPeer"/> class.</summary>
    /// <param name="owner">The data item.</param>
    /// <param name="selectorAutomationPeer">The peer of the selector that owns the item.</param>
    protected SelectorItemAutomationPeer(object owner, SelectorAutomationPeer selectorAutomationPeer)
        : base(owner, selectorAutomationPeer)
    {
    }

    /// <inheritdoc/>
    bool ISelectionItemProvider.IsSelected => IsItemSelected();

    /// <inheritdoc/>
    IRawElementProviderSimple ISelectionItemProvider.SelectionContainer => ProviderFromPeer(ItemsControlAutomationPeer)!;

    /// <summary>Gets the selector that owns the item.</summary>
    private Selector? OwnerSelector => ItemsControlAutomationPeer.Owner as Selector;

    /// <inheritdoc/>
    public override object? GetPattern(PatternInterface patternInterface) => patternInterface == PatternInterface.SelectionItem ? this : base.GetPattern(patternInterface);

    /// <inheritdoc/>
    void ISelectionItemProvider.Select()
    {
        EnsureEnabled();
        if (OwnerSelector is not { } selector || Item is not { } item)
        {
            return;
        }

        if (selector is ListBox { SelectionMode: not SelectionMode.Single } listBox)
        {
            listBox.UnselectAll();
            _ = listBox.SelectedItems.Add(item);
            return;
        }

        selector.SelectedItem = item;
    }

    /// <inheritdoc/>
    void ISelectionItemProvider.AddToSelection()
    {
        EnsureEnabled();
        if (OwnerSelector is not { } selector || Item is not { } item)
        {
            return;
        }

        if (selector is ListBox { SelectionMode: not SelectionMode.Single } listBox)
        {
            if (!listBox.SelectedItems.Contains(item))
            {
                _ = listBox.SelectedItems.Add(item);
            }

            return;
        }

        if (selector.SelectedItem is not null && !Equals(selector.SelectedItem, item))
        {
            throw new InvalidOperationException("The selector does not allow more than one selected item.");
        }

        selector.SelectedItem = item;
    }

    /// <inheritdoc/>
    void ISelectionItemProvider.RemoveFromSelection()
    {
        EnsureEnabled();
        if (OwnerSelector is not { } selector || Item is not { } item)
        {
            return;
        }

        if (selector is ListBox { SelectionMode: not SelectionMode.Single } listBox)
        {
            listBox.SelectedItems.Remove(item);
        }
        else if (Equals(selector.SelectedItem, item))
        {
            selector.SelectedItem = null;
        }
    }

    /// <summary>Raises the property change of the selected state.</summary>
    /// <param name="isSelected">The new selected state.</param>
    internal void RaiseAutomationIsSelectedChanged(bool isSelected) =>
        RaisePropertyChangedEvent(SelectionItemPatternIdentifiers.IsSelectedProperty, !isSelected, isSelected);

    /// <summary>Gets a value that indicates whether the item is selected.</summary>
    /// <returns>True when the selector has selected the item.</returns>
    private bool IsItemSelected() => Item is { } item && OwnerSelector is { } selector
        && (selector is ListBox { SelectionMode: not SelectionMode.Single } listBox ? listBox.SelectedItems.Contains(item) : Equals(selector.SelectedItem, item));

    /// <summary>Throws when the item is disabled.</summary>
    private void EnsureEnabled()
    {
        if (IsEnabled())
        {
            return;
        }

        throw new ElementNotEnabledException();
    }
}
