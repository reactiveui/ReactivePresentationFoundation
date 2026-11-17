// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Controls.Primitives;
using System.Windows.Data;

namespace RPF.Presentation.Tests;

/// <summary>Verifies the items controls use the items panels and virtualization settings WPF gives them by default.</summary>
[NotInParallel]
public sealed class VirtualizationDefaultsTests
{
    /// <summary>The number of items of the large list.</summary>
    private const int LargeCount = 10_000;

    /// <summary>The number of containers realized at the top of a default list: the viewport and one item after it.</summary>
    private const int TopRealized = VirtualizationTestList.ViewportItems + 1;

    /// <summary>The number of rows of the small grid.</summary>
    private const int RowCount = 3;

    /// <summary>The items of the grouped list.</summary>
    private static readonly int[] GroupedItems = [1, 2, RowCount];

    /// <summary>Verifies a list box hosts its items in a virtualizing stack panel and virtualizes in a scroll viewer without any setting.</summary>
    /// <returns>The asynchronous test.</returns>
    [Test]
    public async Task ListBoxVirtualizesByDefault()
    {
        var list = new VirtualizationTestList(LargeCount, defaultPanel: true);
        list.Layout();

        await Assert.That(list.Panel).IsNotNull();
        await Assert.That(VirtualizingPanel.GetIsVirtualizing(list)).IsTrue();
        await Assert.That(list.CountRealized()).IsEqualTo(TopRealized);
    }

    /// <summary>Verifies a list view inherits the default virtualizing items panel of the list box.</summary>
    /// <returns>The asynchronous test.</returns>
    [Test]
    public async Task ListViewHostsItsItemsInAVirtualizingStackPanel()
    {
        var list = new ListView { ItemsSource = new int[RowCount] };
        ItemsLayout.Run(list);

        await Assert.That(HostOf(list)).IsTypeOf<VirtualizingStackPanel>();
        await Assert.That(list.ItemContainerGenerator.ContainerFromIndex(RowCount - 1)).IsNotNull();
    }

    /// <summary>Verifies a list box without a scroll owner realizes every item, as WPF does when the items have unlimited room.</summary>
    /// <returns>The asynchronous test.</returns>
    [Test]
    public async Task ListBoxWithoutAScrollViewerRealizesEveryItem()
    {
        var list = new ListBox { ItemsSource = new int[RowCount] };
        ItemsLayout.Run(list);

        await Assert.That(HostOf(list)).IsTypeOf<VirtualizingStackPanel>();
        await Assert.That(list.ItemContainerGenerator.ContainerFromIndex(RowCount - 1)).IsNotNull();
    }

    /// <summary>Verifies a data grid hosts its rows in a rows presenter that recycles them.</summary>
    /// <returns>The asynchronous test.</returns>
    [Test]
    public async Task DataGridHostsItsRowsInARowsPresenter()
    {
        var grid = new DataGrid { ItemsSource = new int[RowCount] };
        ItemsLayout.Run(grid);

        await Assert.That(HostOf(grid)).IsTypeOf<DataGridRowsPresenter>();
        await Assert.That(VirtualizingPanel.GetIsVirtualizing(grid)).IsTrue();
        await Assert.That(VirtualizingPanel.GetVirtualizationMode(grid)).IsEqualTo(VirtualizationMode.Recycling);
    }

    /// <summary>Verifies the row virtualization switch of a data grid turns <see cref="VirtualizingPanel.IsVirtualizingProperty"/> off and on.</summary>
    /// <returns>The asynchronous test.</returns>
    [Test]
    public async Task DataGridRowVirtualizationSwitchesIsVirtualizing()
    {
        var grid = new DataGrid { EnableRowVirtualization = false };
        var off = VirtualizingPanel.GetIsVirtualizing(grid);
        grid.EnableRowVirtualization = true;

        await Assert.That(off).IsFalse();
        await Assert.That(VirtualizingPanel.GetIsVirtualizing(grid)).IsTrue();
    }

    /// <summary>Verifies a tree view does not virtualize by default and scrolls in pixels.</summary>
    /// <returns>The asynchronous test.</returns>
    [Test]
    public async Task TreeViewDoesNotVirtualizeByDefault()
    {
        var tree = new TreeView { ItemsSource = new int[RowCount] };
        _ = new StackPanel().Children.Add(tree);
        ItemsLayout.Run(tree);

        await Assert.That(VirtualizingPanel.GetIsVirtualizing(tree)).IsFalse();
        await Assert.That(VirtualizingPanel.GetScrollUnit(tree)).IsEqualTo(ScrollUnit.Pixel);
        await Assert.That(HostOf(tree)).IsTypeOf<StackPanel>();
    }

    /// <summary>Verifies a tree view hosts its items in a virtualizing stack panel once it virtualizes, as the WPF theme triggers do, and passes the setting on.</summary>
    /// <returns>The asynchronous test.</returns>
    [Test]
    public async Task VirtualizingTreeViewHostsItsItemsInAVirtualizingStackPanel()
    {
        var parent = new TreeViewItem { Header = "parent", IsExpanded = true };
        _ = parent.Items.Add(new TreeViewItem { Header = "child" });
        var tree = new TreeView();
        _ = tree.Items.Add(parent);
        _ = new StackPanel().Children.Add(tree);
        ItemsLayout.Run(tree);
        VirtualizingPanel.SetIsVirtualizing(tree, true);
        ItemsLayout.Run(tree);
        tree.Dispatcher.Pump();
        ItemsLayout.Run(tree);
        var item = parent;

        await Assert.That(HostOf(tree)).IsTypeOf<VirtualizingStackPanel>();
        await Assert.That(VirtualizingPanel.GetIsVirtualizing(item)).IsTrue();
        await Assert.That(HostOf(item)).IsTypeOf<VirtualizingStackPanel>();
    }

    /// <summary>Verifies a combo box keeps the stack panel of an items control by default, as WPF does.</summary>
    /// <returns>The asynchronous test.</returns>
    [Test]
    public async Task ComboBoxKeepsTheDefaultStackPanel()
    {
        var combo = new ComboBox();

        await Assert.That(ReferenceEquals(combo.ItemsPanel, ItemsControl.ItemsPanelProperty.DefaultMetadata.DefaultValue)).IsTrue();
    }

    /// <summary>Verifies grouping makes the default scroll unit pixels and an explicit scroll unit wins.</summary>
    /// <returns>The asynchronous test.</returns>
    [Test]
    public async Task GroupingCoercesTheDefaultScrollUnitToPixel()
    {
        var view = new ListCollectionView(GroupedItems);
        var plain = new ListBox { ItemsSource = view };
        var flat = VirtualizingPanel.GetScrollUnit(plain);
        view.GroupDescriptions.Add(new PropertyGroupDescription(string.Empty));
        ItemsLayout.Run(plain);
        var grouped = VirtualizingPanel.GetScrollUnit(plain);
        VirtualizingPanel.SetScrollUnit(plain, ScrollUnit.Item);

        await Assert.That(flat).IsEqualTo(ScrollUnit.Item);
        await Assert.That(grouped).IsEqualTo(ScrollUnit.Pixel);
        await Assert.That(VirtualizingPanel.GetScrollUnit(plain)).IsEqualTo(ScrollUnit.Item);
    }

    /// <summary>Gets the panel that hosts the containers of an items control.</summary>
    /// <param name="control">The laid out items control.</param>
    /// <returns>The visual parent of the first container.</returns>
    private static DependencyObject? HostOf(ItemsControl control) => VisualTreeHelper.GetParent(control.ItemContainerGenerator.ContainerFromIndex(0)!);
}
