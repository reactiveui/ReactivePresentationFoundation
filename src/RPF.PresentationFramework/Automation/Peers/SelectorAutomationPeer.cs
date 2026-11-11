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

    /// <summary>Gets the class name, which each concrete selector peer supplies.</summary>
    /// <returns>The class name.</returns>
    protected abstract override string GetClassNameCore();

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
