// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Automation.Provider;

namespace System.Windows.Automation.Peers;

/// <summary>Exposes a <see cref="TreeView"/> to automation clients.</summary>
public class TreeViewAutomationPeer : ItemsControlAutomationPeer, ISelectionProvider
{
    /// <summary>Initializes a new instance of the <see cref="TreeViewAutomationPeer"/> class.</summary>
    /// <param name="owner">The tree view.</param>
    public TreeViewAutomationPeer(TreeView owner)
        : base(owner)
    {
    }

    /// <inheritdoc/>
    public bool CanSelectMultiple => false;

    /// <inheritdoc/>
    public bool IsSelectionRequired => false;

    /// <inheritdoc/>
    public override object? GetPattern(PatternInterface patternInterface) => patternInterface == PatternInterface.Selection ? this : base.GetPattern(patternInterface);

    /// <inheritdoc/>
    public IRawElementProviderSimple[] GetSelection()
    {
        var selected = new List<IRawElementProviderSimple>();
        CollectSelected(this, selected);
        return [.. selected];
    }

    /// <summary>Creates no item peer: the peers of the item containers are exposed instead.</summary>
    /// <param name="item">The data item.</param>
    /// <returns>Always null.</returns>
    protected override ItemAutomationPeer? CreateItemAutomationPeer(object item) => null;

    /// <inheritdoc/>
    protected override AutomationControlType GetAutomationControlTypeCore() => AutomationControlType.Tree;

    /// <inheritdoc/>
    protected override string GetClassNameCore() => nameof(TreeView);

    /// <summary>Collects the selected item peers below a peer.</summary>
    /// <param name="parent">The peer whose children are searched.</param>
    /// <param name="selected">The providers found.</param>
    private void CollectSelected(AutomationPeer parent, List<IRawElementProviderSimple> selected)
    {
        var children = parent.GetChildren();
        for (var index = 0; index < children.Count; index++)
        {
            var child = children[index];
            if (child is TreeViewItemAutomationPeer { IsSelected: true } && ProviderFromPeer(child) is { } provider)
            {
                selected.Add(provider);
            }

            CollectSelected(child, selected);
        }
    }
}
