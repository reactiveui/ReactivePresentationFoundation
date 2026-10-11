// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Controls;

namespace System.Windows.Automation.Peers;

/// <summary>Exposes a row of a <see cref="GridView"/> to automation clients.</summary>
public class GridViewItemAutomationPeer : ListBoxItemAutomationPeer
{
    /// <summary>Stores the peer of the list view that contains the row.</summary>
    private readonly ListViewAutomationPeer _listViewPeer;

    /// <summary>Stores the cell peers created by the last child read.</summary>
    private Dictionary<UIElement, GridViewCellAutomationPeer>? _dataChildren;

    /// <summary>Initializes a new instance of the <see cref="GridViewItemAutomationPeer"/> class.</summary>
    /// <param name="owner">The data item.</param>
    /// <param name="listviewAP">The peer of the list view.</param>
    public GridViewItemAutomationPeer(object owner, ListViewAutomationPeer listviewAP)
        : base(owner, listviewAP) => _listViewPeer = listviewAP;

    /// <inheritdoc/>
    protected override string GetClassNameCore() => nameof(ListViewItem);

    /// <inheritdoc/>
    protected override AutomationControlType GetAutomationControlTypeCore() => AutomationControlType.DataItem;

    /// <inheritdoc/>
    protected override List<AutomationPeer> GetChildrenCore()
    {
        if (_listViewPeer.Owner is not ListView listView
            || Item is not { } item
            || listView.ItemContainerGenerator.ContainerFromItem(item) is not ListViewItem container
            || GridViewAutomationPeer.FindVisualByType(container, typeof(GridViewRowPresenter)) is not GridViewRowPresenter rowPresenter)
        {
            return [];
        }

        var oldChildren = _dataChildren;
        var cells = rowPresenter.ActualCells;
        _dataChildren = [];
        var list = new List<AutomationPeer>(cells.Count);
        var row = listView.ItemContainerGenerator.IndexFromContainer(container);
        for (var column = 0; column < cells.Count; column++)
        {
            var peer = GetCellPeer(oldChildren, cells[column]);
            peer.Column = column;
            peer.Row = row;
            list.Add(peer);
            _dataChildren[cells[column]] = peer;
        }

        return list;
    }

    /// <summary>Reuses or creates the peer of a cell.</summary>
    /// <param name="cache">The previously created peers.</param>
    /// <param name="cell">The cell element.</param>
    /// <returns>The cell peer.</returns>
    private GridViewCellAutomationPeer GetCellPeer(Dictionary<UIElement, GridViewCellAutomationPeer>? cache, UIElement cell)
    {
        if (cache is not null && cache.TryGetValue(cell, out var cached))
        {
            return cached;
        }

        return cell is TextBlock text ? new(text, _listViewPeer) : new((ContentPresenter)cell, _listViewPeer);
    }
}
