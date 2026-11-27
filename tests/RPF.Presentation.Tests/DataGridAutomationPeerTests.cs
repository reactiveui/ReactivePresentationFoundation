// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Automation;
using System.Windows.Automation.Peers;
using System.Windows.Automation.Provider;
using System.Windows.Controls.Primitives;
using System.Windows.Media;

namespace RPF.Presentation.Tests;

/// <summary>Verifies the automation peers of the data grid.</summary>
public sealed class DataGridAutomationPeerTests
{
    /// <summary>Stores the number two.</summary>
    private const int Two = 2;

    /// <summary>Stores the number one hundred.</summary>
    private const int Hundred = 100;

    /// <summary>The visuals of the grid create their peers.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task VisualsCreateTheirPeers()
    {
        var grid = CreateGrid();
        ItemsLayout.Run(grid);
        var row = (DataGridRow)grid.ItemContainerGenerator.ContainerFromIndex(0)!;

        await Assert.That(UIElementAutomationPeer.CreatePeerForElement(grid)).IsTypeOf<DataGridAutomationPeer>();
        await Assert.That(UIElementAutomationPeer.CreatePeerForElement(row)).IsTypeOf<DataGridRowAutomationPeer>();
        await Assert.That(UIElementAutomationPeer.CreatePeerForElement(new DataGridCell())).IsTypeOf<DataGridCellAutomationPeer>();
        await Assert.That(UIElementAutomationPeer.CreatePeerForElement(new DataGridColumnHeader())).IsTypeOf<DataGridColumnHeaderAutomationPeer>();
        await Assert.That(UIElementAutomationPeer.CreatePeerForElement(new DataGridRowHeader())).IsTypeOf<DataGridRowHeaderAutomationPeer>();
        await Assert.That(UIElementAutomationPeer.CreatePeerForElement(new DataGridDetailsPresenter())).IsTypeOf<DataGridDetailsPresenterAutomationPeer>();
        await Assert.That(UIElementAutomationPeer.CreatePeerForElement(new DataGridColumnHeadersPresenter())).IsTypeOf<DataGridColumnHeadersPresenterAutomationPeer>();
    }

    /// <summary>The grid peer reports its patterns, size and control type.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task GridPeerReportsGridPatterns()
    {
        var grid = CreateGrid();
        var peer = UIElementAutomationPeer.CreatePeerForElement(grid)!;
        var provider = (IGridProvider)peer.GetPattern(PatternInterface.Grid)!;
        var table = (ITableProvider)peer.GetPattern(PatternInterface.Table)!;

        await Assert.That(peer.GetAutomationControlType()).IsEqualTo(AutomationControlType.DataGrid);
        await Assert.That(provider.RowCount).IsEqualTo(Two);
        await Assert.That(provider.ColumnCount).IsEqualTo(Two);
        await Assert.That(table.RowOrColumnMajor).IsEqualTo(RowOrColumnMajor.RowMajor);
    }

    /// <summary>GetItem returns the peer of a cell.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task GetItemReturnsCellPeer()
    {
        var grid = CreateGrid();
        var provider = (IGridProvider)UIElementAutomationPeer.CreatePeerForElement(grid)!.GetPattern(PatternInterface.Grid)!;

        await Assert.That(provider.GetItem(1, 1)).IsNotNull();
        var gridPeer = (DataGridAutomationPeer)UIElementAutomationPeer.CreatePeerForElement(grid)!;
        var item = (IGridItemProvider)new DataGridItemAutomationPeer(grid.Items[1]!, gridPeer).GetChildren()[1];

        await Assert.That(item.Row).IsEqualTo(1);
        await Assert.That(item.Column).IsEqualTo(1);
        await Assert.That(item.ColumnSpan).IsEqualTo(1);
        await Assert.That(((ITableItemProvider)item).GetColumnHeaderItems().Length).IsEqualTo(1);
        await Assert.That(() => provider.GetItem(Two, 0)).Throws<ArgumentOutOfRangeException>();
    }

    /// <summary>Selecting a row item peer selects the row.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task RowItemPeerSelectsRow()
    {
        var grid = CreateGrid();
        var gridPeer = UIElementAutomationPeer.CreatePeerForElement(grid)!;
        var rowPeer = new DataGridItemAutomationPeer(grid.Items[1]!, (DataGridAutomationPeer)gridPeer);

        var selection = (ISelectionItemProvider)rowPeer.GetPattern(PatternInterface.SelectionItem)!;
        selection.Select();

        await Assert.That(rowPeer).IsTypeOf<DataGridItemAutomationPeer>();
        await Assert.That(grid.SelectedIndex).IsEqualTo(1);
        await Assert.That(selection.IsSelected).IsTrue();
        await Assert.That(((ISelectionProvider)gridPeer.GetPattern(PatternInterface.Selection)!).GetSelection().Length).IsEqualTo(1);
    }

    /// <summary>Cell selection goes through the cell item peer when cells are the selection unit.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task CellItemPeerSelectsCell()
    {
        var grid = CreateGrid();
        grid.SelectionUnit = DataGridSelectionUnit.Cell;
        var gridPeer = (DataGridAutomationPeer)UIElementAutomationPeer.CreatePeerForElement(grid)!;
        var cell = new DataGridItemAutomationPeer(grid.Items[0]!, gridPeer).GetChildren()[1];
        var selection = (ISelectionItemProvider)cell.GetPattern(PatternInterface.SelectionItem)!;

        selection.Select();

        await Assert.That(selection.IsSelected).IsTrue();
        await Assert.That(grid.SelectedCells.Count).IsEqualTo(1);
    }

    /// <summary>A column header item peer reports header patterns and resizes the column.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task HeaderItemPeerResizesColumn()
    {
        var grid = CreateGrid();
        var presenter = new DataGridColumnHeadersPresenterAutomationPeer(new DataGridColumnHeadersPresenter());
        var header = new DataGridColumnHeaderItemAutomationPeer(grid.Columns[0], grid.Columns[0], presenter);
        var transform = (ITransformProvider)header.GetPattern(PatternInterface.Transform)!;

        transform.Resize(Hundred, 1);

        await Assert.That(header).IsTypeOf<DataGridColumnHeaderItemAutomationPeer>();
        await Assert.That(header.GetAutomationControlType()).IsEqualTo(AutomationControlType.HeaderItem);
        await Assert.That(grid.Columns[0].Width.Value).IsEqualTo(Hundred);
        await Assert.That(() => transform.Move(0, 0)).Throws<InvalidOperationException>();
    }

    /// <summary>The grid peer supplies the scroll pattern of the scroll viewer of its template, and its events come from the grid peer.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task GridPeerSuppliesTheScrollPattern()
    {
        var grid = CreateGrid();
        var peer = UIElementAutomationPeer.CreatePeerForElement(grid)!;

        var scroll = peer.GetPattern(PatternInterface.Scroll) as IScrollProvider;

        await Assert.That(scroll).IsNotNull();
        await Assert.That(scroll!.VerticallyScrollable || scroll.HorizontallyScrollable || scroll.VerticalViewSize > 0).IsTrue();
        await Assert.That(new DataGridAutomationPeer(new DataGrid()).GetPattern(PatternInterface.Scroll)).IsNull();
    }

    /// <summary>The column headers presenter peer has the scroll pattern only where its items are in a scroll viewer, like the WPF peer.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task HeadersPresenterPeerFollowsTheItemsControlRule()
    {
        var grid = CreateGrid();
        var presenter = FindPresenter(grid)!;
        var peer = UIElementAutomationPeer.CreatePeerForElement(presenter)!;

        var scroll = peer.GetPattern(PatternInterface.Scroll);

        await Assert.That(peer).IsTypeOf<DataGridColumnHeadersPresenterAutomationPeer>();
        await Assert.That(peer.GetPattern(PatternInterface.ItemContainer)).IsNotNull();
        await Assert.That(scroll).IsNull();
    }

    /// <summary>Finds the presenter of the column headers in the template of a grid.</summary>
    /// <param name="root">The root of the search.</param>
    /// <returns>The presenter, or null.</returns>
    private static DataGridColumnHeadersPresenter? FindPresenter(DependencyObject root)
    {
        for (var index = 0; index < VisualTreeHelper.GetChildrenCount(root); index++)
        {
            var child = VisualTreeHelper.GetChild(root, index);
            if ((child as DataGridColumnHeadersPresenter ?? FindPresenter(child)) is { } found)
            {
                return found;
            }
        }

        return null;
    }

    /// <summary>Creates a grid with two columns and two rows, in a panel, so that it takes its theme template and its parts exist.</summary>
    /// <returns>The grid.</returns>
    private static DataGrid CreateGrid()
    {
        var grid = new DataGrid { ItemsSource = new[] { new Person { Name = "Ada" }, new Person { Name = "Bob" } } };
        var host = new StackPanel();
        _ = host.Children.Add(grid);
        ItemsLayout.Run(host);
        return grid;
    }

    /// <summary>Stores a row of the grid.</summary>
    private sealed class Person
    {
        /// <summary>Gets or sets the name.</summary>
        public string Name { get; set; } = string.Empty;

        /// <summary>Gets or sets a value indicating whether the person is active.</summary>
        public bool Active { get; set; }
    }
}
