// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Windows.Controls;
using System.Windows.Controls.Primitives;

namespace System.Windows.Automation.Peers;

/// <summary>Exposes a <see cref="DataGridRow"/> to automation clients.</summary>
public sealed class DataGridRowAutomationPeer : FrameworkElementAutomationPeer
{
    /// <summary>The maximum number of ancillary header and details peers.</summary>
    private const int AncillaryPeerCount = 2;

    /// <summary>Initializes a new instance of the <see cref="DataGridRowAutomationPeer"/> class.</summary>
    /// <param name="owner">The row.</param>
    public DataGridRowAutomationPeer(DataGridRow owner)
        : base(owner)
    {
    }

    /// <summary>Gets the peer of the row header, or null when the header is hidden.</summary>
    internal AutomationPeer? RowHeaderAutomationPeer => ((DataGridRow)Owner).RowHeaderElement is { } header ? CreatePeerForElement(header) : null;

    /// <inheritdoc/>
    protected override AutomationControlType GetAutomationControlTypeCore() => AutomationControlType.DataItem;

    /// <inheritdoc/>
    protected override string GetClassNameCore() => Owner.GetType().Name;

    /// <inheritdoc/>
    protected override List<AutomationPeer> GetChildrenCore()
    {
        var row = (DataGridRow)Owner;
        var itemPeer = EventsSource as DataGridItemAutomationPeer;
        var presenter = row.CellsPresenter;
        var cells = itemPeer is not null ? presenter?.InternalItemsHost?.Children : null;
        var children = cells is not null ? new List<AutomationPeer>(cells.Count + AncillaryPeerCount) : [];
        AddPeer(children, row.RowHeaderElement);
        if (itemPeer is not null && presenter is not null)
        {
            AddCellPeers(children, itemPeer, presenter, cells);
        }

        AddPeer(children, row.DetailsElement);
        return children;
    }

    /// <summary>Adds the peers of the realized cells.</summary>
    /// <param name="children">The list to extend.</param>
    /// <param name="itemPeer">The canonical item peer.</param>
    /// <param name="presenter">The cells presenter.</param>
    /// <param name="cells">The realized panel children, when available.</param>
    private static void AddCellPeers(List<AutomationPeer> children, DataGridItemAutomationPeer itemPeer, DataGridCellsPresenter presenter, UIElementCollection? cells)
    {
        if (cells is not null)
        {
            for (var index = 0; index < cells.Count; index++)
            {
                if (cells[index] is DataGridCell { Column: { } column })
                {
                    children.Add(itemPeer.GetOrCreateCellItemPeer(column));
                }
            }

            return;
        }

        for (var index = 0; index < presenter.Items.Count; index++)
        {
            if (presenter.ItemContainerGenerator.ContainerFromIndex(index) is DataGridCell { Column: { } column })
            {
                children.Add(itemPeer.GetOrCreateCellItemPeer(column));
            }
        }
    }

    /// <summary>Adds the peer of an element when it has one.</summary>
    /// <param name="children">The list to extend.</param>
    /// <param name="element">The element, or null.</param>
    private static void AddPeer(List<AutomationPeer> children, UIElement? element)
    {
        if (element is null || CreatePeerForElement(element) is not { } peer)
        {
            return;
        }

        children.Add(peer);
    }
}
