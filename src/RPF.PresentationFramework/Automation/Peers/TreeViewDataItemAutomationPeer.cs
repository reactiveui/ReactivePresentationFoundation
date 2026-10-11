// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Portions adapted from .NET WPF, licensed to the .NET Foundation under the MIT license.
using System.Windows.Automation.Provider;

namespace System.Windows.Automation.Peers;

/// <summary>Exposes a data item of a <see cref="TreeView"/> or <see cref="TreeViewItem"/> to UI Automation.</summary>
/// <remarks>
/// RPF does not virtualize tree items, so every data item has a container and the peer forwards the expand, collapse, selection
/// and scroll operations to the <see cref="TreeViewItemAutomationPeer"/> of that container. The tree view peer does not create
/// these peers itself; they are available to callers that need a peer for an item rather than for its container.
/// </remarks>
public class TreeViewDataItemAutomationPeer : ItemAutomationPeer, ISelectionItemProvider, IScrollItemProvider, IExpandCollapseProvider
{
    /// <summary>Initializes a new instance of the <see cref="TreeViewDataItemAutomationPeer"/> class.</summary>
    /// <param name="item">The data item that this peer represents.</param>
    /// <param name="itemsControlAutomationPeer">The peer of the tree view that owns the item.</param>
    /// <param name="parentDataItemAutomationPeer">The data peer of the parent item, or null for a top-level item.</param>
    public TreeViewDataItemAutomationPeer(object item, ItemsControlAutomationPeer itemsControlAutomationPeer, TreeViewDataItemAutomationPeer? parentDataItemAutomationPeer)
        : base(item, itemsControlAutomationPeer) => ParentDataItemAutomationPeer = parentDataItemAutomationPeer;

    /// <summary>Gets the data peer of the parent item, or null for a top-level item.</summary>
    public TreeViewDataItemAutomationPeer? ParentDataItemAutomationPeer { get; }

    /// <inheritdoc/>
    ExpandCollapseState IExpandCollapseProvider.ExpandCollapseState => GetWrapperPeer() is TreeViewItemAutomationPeer wrapper
        ? wrapper.ExpandCollapseState
        : ThrowNotAvailable<ExpandCollapseState>();

    /// <inheritdoc/>
    bool ISelectionItemProvider.IsSelected => GetWrapperPeer() is TreeViewItemAutomationPeer { IsSelected: true };

    /// <inheritdoc/>
    IRawElementProviderSimple ISelectionItemProvider.SelectionContainer => GetWrapperPeer() is TreeViewItemAutomationPeer wrapper
        ? wrapper.SelectionContainer
        : ThrowNotAvailable<IRawElementProviderSimple>();

    /// <inheritdoc/>
    public override object? GetPattern(PatternInterface patternInterface) => patternInterface switch
    {
        PatternInterface.ExpandCollapse or PatternInterface.SelectionItem or PatternInterface.ScrollItem => this,
        PatternInterface.ItemContainer or PatternInterface.SynchronizedInput when GetWrapperPeer() is TreeViewItemAutomationPeer wrapper => wrapper.GetPattern(patternInterface) ?? wrapper,
        _ => base.GetPattern(patternInterface),
    };

    /// <inheritdoc/>
    void IExpandCollapseProvider.Expand() => GetWrapper<TreeViewItemAutomationPeer>().Expand();

    /// <inheritdoc/>
    void IExpandCollapseProvider.Collapse() => GetWrapper<TreeViewItemAutomationPeer>().Collapse();

    /// <inheritdoc/>
    void ISelectionItemProvider.Select() => GetWrapper<TreeViewItemAutomationPeer>().Select();

    /// <inheritdoc/>
    void ISelectionItemProvider.AddToSelection() => GetWrapper<TreeViewItemAutomationPeer>().AddToSelection();

    /// <inheritdoc/>
    void ISelectionItemProvider.RemoveFromSelection() => GetWrapper<TreeViewItemAutomationPeer>().RemoveFromSelection();

    /// <inheritdoc/>
    void IScrollItemProvider.ScrollIntoView() => RealizeCore();

    /// <inheritdoc/>
    internal override AutomationPeer? GetWrapperPeer()
    {
        return ParentDataItemAutomationPeer is null ? base.GetWrapperPeer() : GetNestedWrapperPeer();
    }

    /// <inheritdoc/>
    internal override void RealizeCore()
    {
        ParentDataItemAutomationPeer?.RealizeCore();
        if (GetWrapperPeer() is not TreeViewItemAutomationPeer { Owner: TreeViewItem container })
        {
            return;
        }

        container.BringIntoView();
    }

    /// <inheritdoc/>
    internal override bool IsItemInAutomationTree()
 => ParentDataItemAutomationPeer is null ? base.IsItemInAutomationTree() : IsInParentContainer();

    /// <inheritdoc/>
    protected override string GetClassNameCore() => nameof(TreeViewItem);

    /// <inheritdoc/>
    protected override AutomationControlType GetAutomationControlTypeCore() => AutomationControlType.TreeItem;

    /// <inheritdoc/>
    protected override int GetPositionInSetCore()
 => ParentDataItemAutomationPeer is null ? base.GetPositionInSetCore() : GetIndexInParentContainer();

    /// <inheritdoc/>
    protected override int GetSizeOfSetCore()
 => ParentDataItemAutomationPeer is null ? base.GetSizeOfSetCore() : GetParentContainer()?.Items.Count ?? 0;

    /// <summary>Throws because the item has no container.</summary>
    /// <typeparam name="T">The type of the value that the caller expected.</typeparam>
    /// <returns>Never returns.</returns>
    private static T ThrowNotAvailable<T>() => throw new ElementNotAvailableException();

    /// <summary>Gets the peer of the container of a nested item.</summary>
    /// <returns>The peer, or null when the container is not realized.</returns>
    private AutomationPeer? GetNestedWrapperPeer() => GetParentContainer() is { } parent && Item is { } item && parent.ItemContainerGenerator.ContainerFromItem(item) is TreeViewItem container
        ? UIElementAutomationPeer.CreatePeerForElement(container)
        : null;

    /// <summary>Determines whether the parent container still holds the item.</summary>
    /// <returns>True when the item is in the parent container.</returns>
    private bool IsInParentContainer() => Item is { } item && GetParentContainer() is { } parent && parent.Items.Contains(item);

    /// <summary>Gets the one-based index of the item in its parent container.</summary>
    /// <returns>The index, or 0 when the parent is not realized.</returns>
    private int GetIndexInParentContainer() => Item is { } item && GetParentContainer() is { } parent ? parent.Items.IndexOf(item) + 1 : 0;

    /// <summary>Gets the container of the parent data item.</summary>
    /// <returns>The container, or null when the parent item is not realized.</returns>
    private TreeViewItem? GetParentContainer() => ParentDataItemAutomationPeer?.GetWrapperPeer() is TreeViewItemAutomationPeer { Owner: TreeViewItem parent } ? parent : null;

    /// <summary>Gets the peer of the item's container.</summary>
    /// <typeparam name="T">The expected peer type.</typeparam>
    /// <returns>The container peer.</returns>
    private T GetWrapper<T>()
        where T : AutomationPeer => GetWrapperPeer() as T ?? ThrowNotAvailable<T>();
}
