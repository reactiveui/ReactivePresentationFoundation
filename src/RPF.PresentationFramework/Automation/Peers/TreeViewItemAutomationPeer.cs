// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Automation.Provider;

namespace System.Windows.Automation.Peers;

/// <summary>Exposes a <see cref="TreeViewItem"/> to automation clients.</summary>
public class TreeViewItemAutomationPeer : ItemsControlAutomationPeer, IExpandCollapseProvider, ISelectionItemProvider, IScrollItemProvider
{
    /// <summary>Initializes a new instance of the <see cref="TreeViewItemAutomationPeer"/> class.</summary>
    /// <param name="owner">The tree view item.</param>
    public TreeViewItemAutomationPeer(TreeViewItem owner)
        : base(owner)
    {
    }

    /// <inheritdoc/>
    public ExpandCollapseState ExpandCollapseState
    {
        get
        {
            var item = (TreeViewItem)Owner;
            if (item.Items.IsEmpty)
            {
                return ExpandCollapseState.LeafNode;
            }

            return item.IsExpanded ? ExpandCollapseState.Expanded : ExpandCollapseState.Collapsed;
        }
    }

    /// <inheritdoc/>
    public bool IsSelected => ((TreeViewItem)Owner).IsSelected;

    /// <inheritdoc/>
    public IRawElementProviderSimple SelectionContainer
    {
        get
        {
            for (var parent = ResolveParent(); parent is not null; parent = parent.GetParent())
            {
                if (parent is TreeViewAutomationPeer)
                {
                    return ProviderFromPeer(parent)!;
                }
            }

            return null!;
        }
    }

    /// <inheritdoc/>
    internal override bool NameIsContentText => true;

    /// <inheritdoc/>
    public override object? GetPattern(PatternInterface patternInterface) => patternInterface switch
    {
        PatternInterface.ExpandCollapse when !((TreeViewItem)Owner).Items.IsEmpty => this,
        PatternInterface.SelectionItem or PatternInterface.ScrollItem => this,
        _ => base.GetPattern(patternInterface),
    };

    /// <inheritdoc/>
    public void AddToSelection() => Select();

    /// <inheritdoc/>
    public void Collapse() => SetExpanded(false);

    /// <inheritdoc/>
    public void Expand() => SetExpanded(true);

    /// <inheritdoc/>
    public void RemoveFromSelection() => SetSelected(false);

    /// <inheritdoc/>
    public void Select() => SetSelected(true);

    /// <inheritdoc/>
    void IScrollItemProvider.ScrollIntoView() => ((TreeViewItem)Owner).BringIntoView();

    /// <summary>Creates no item peer: the peers of the item containers are exposed instead.</summary>
    /// <param name="item">The data item.</param>
    /// <returns>Always null.</returns>
    protected override ItemAutomationPeer? CreateItemAutomationPeer(object item) => null;

    /// <inheritdoc/>
    protected override AutomationControlType GetAutomationControlTypeCore() => AutomationControlType.TreeItem;

    /// <inheritdoc/>
    protected override string GetClassNameCore() => nameof(TreeViewItem);

    /// <inheritdoc/>
    protected override string GetNameCore() => base.GetNameCore() is { Length: > 0 } name ? name : AutomationText.FromContent(((TreeViewItem)Owner).Header);

    /// <summary>Expands or collapses the item for a client.</summary>
    /// <param name="expanded">The requested state.</param>
    private void SetExpanded(bool expanded)
    {
        if (IsEnabled())
        {
            ((TreeViewItem)Owner).IsExpanded = expanded;
            return;
        }

        throw new ElementNotEnabledException();
    }

    /// <summary>Selects or unselects the item for a client.</summary>
    /// <param name="selected">The requested state.</param>
    private void SetSelected(bool selected)
    {
        if (IsEnabled())
        {
            ((TreeViewItem)Owner).IsSelected = selected;
            return;
        }

        throw new ElementNotEnabledException();
    }
}
