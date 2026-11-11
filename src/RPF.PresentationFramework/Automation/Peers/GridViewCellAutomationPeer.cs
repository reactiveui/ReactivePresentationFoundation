// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Automation.Provider;
using System.Windows.Controls;
using System.Windows.Media;

namespace System.Windows.Automation.Peers;

/// <summary>Exposes a cell of a <see cref="GridView"/> row to automation clients.</summary>
public class GridViewCellAutomationPeer : FrameworkElementAutomationPeer, ITableItemProvider
{
    /// <summary>Stores the peer of the list view that contains the cell.</summary>
    private readonly ListViewAutomationPeer _listViewPeer;

    /// <summary>Initializes a new instance of the <see cref="GridViewCellAutomationPeer"/> class.</summary>
    /// <param name="owner">The cell presenter.</param>
    /// <param name="parent">The peer of the list view.</param>
    internal GridViewCellAutomationPeer(ContentPresenter owner, ListViewAutomationPeer parent)
        : base(owner) => _listViewPeer = parent ?? throw new ArgumentNullException(nameof(parent));

    /// <summary>Initializes a new instance of the <see cref="GridViewCellAutomationPeer"/> class.</summary>
    /// <param name="owner">The cell text.</param>
    /// <param name="parent">The peer of the list view.</param>
    internal GridViewCellAutomationPeer(TextBlock owner, ListViewAutomationPeer parent)
        : base(owner) => _listViewPeer = parent ?? throw new ArgumentNullException(nameof(parent));

    /// <inheritdoc/>
    int IGridItemProvider.Row => Row;

    /// <inheritdoc/>
    int IGridItemProvider.Column => Column;

    /// <inheritdoc/>
    int IGridItemProvider.RowSpan => 1;

    /// <inheritdoc/>
    int IGridItemProvider.ColumnSpan => 1;

    /// <inheritdoc/>
    IRawElementProviderSimple IGridItemProvider.ContainingGrid => ProviderFromPeer(_listViewPeer)!;

    /// <summary>Gets or sets the column index of the cell.</summary>
    internal int Column { get; set; }

    /// <summary>Gets or sets the row index of the cell.</summary>
    internal int Row { get; set; }

    /// <inheritdoc/>
    public override object? GetPattern(PatternInterface patternInterface) =>
        patternInterface is PatternInterface.GridItem or PatternInterface.TableItem ? this : base.GetPattern(patternInterface);

    /// <inheritdoc/>
    IRawElementProviderSimple[] ITableItemProvider.GetRowHeaderItems() => [];

    /// <inheritdoc/>
    IRawElementProviderSimple[] ITableItemProvider.GetColumnHeaderItems()
    {
        if (_listViewPeer.Owner is not ListView { View: GridView { HeaderRowPresenter: { } presenter } })
        {
            return [];
        }

        var headers = presenter.ActualColumnHeaders;
        return Column < headers.Count && UIElementAutomationPeer.FromElement(headers[Column]) is { } peer ? [ProviderFromPeer(peer)!] : [];
    }

    /// <inheritdoc/>
    protected override string GetClassNameCore() => Owner.GetType().Name;

    /// <inheritdoc/>
    protected override AutomationControlType GetAutomationControlTypeCore() => Owner is TextBlock ? AutomationControlType.Text : AutomationControlType.Custom;

    /// <inheritdoc/>
    protected override bool IsControlElementCore() => Owner is TextBlock ? Owner.IsVisible : HasPeerBelow(Owner);

    /// <summary>Determines whether a visual has a descendant that has an automation peer.</summary>
    /// <param name="parent">The visual to search below.</param>
    /// <returns>True when a descendant has a peer.</returns>
    private static bool HasPeerBelow(Visual parent)
    {
        var count = VisualTreeHelper.GetChildrenCount(parent);
        for (var i = 0; i < count; i++)
        {
            if (VisualTreeHelper.GetChild(parent, i) is not Visual child)
            {
                continue;
            }

            var found = child is UIElement { IsVisible: true } element && CreatePeerForElement(element) is not null;
            if (found || (child is not UIElement && HasPeerBelow(child)))
            {
                return true;
            }
        }

        return false;
    }
}
