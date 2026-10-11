// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Windows.Automation;

namespace OperationsDashboard.App;

/// <summary>Shows how expanding asset branches and scrolling realizes sensor containers on demand.</summary>
internal static class VirtualizationTreeDemo
{
    /// <summary>The name of the scrolling viewport in the tree template.</summary>
    private const string ScrollViewerName = "PART_ScrollViewer";

    /// <summary>The number of sensor records available to each line.</summary>
    private const int SensorsPerLine = 1_200;

    /// <summary>Creates an asset tree with a live count of realized rows.</summary>
    /// <returns>The tree, its actions and its readout in a bounded layout.</returns>
    internal static FrameworkElement Create()
    {
        var tree = CreateTree();
        var firstSite = CreateSite("Alder Works", "AL");
        var firstLine = (TreeViewItem)firstSite.Items[0];
        tree.Items.Add(firstSite);
        tree.Items.Add(CreateSite("Birch Yard", "BI"));
        var totalCount = (1 + firstSite.Items.Count * (1 + SensorsPerLine)) * tree.Items.Count;

        var open = new Button
        {
            Name = "VirtualizationTreeOpen",
            Content = "Open first conveyor sensor",
            Margin = new Thickness(0, 0, 8, 4),
            Padding = new Thickness(8),
        };
        open.Click += (_, _) => OpenFirstSensor(tree, firstSite, firstLine);
        var collapse = new Button
        {
            Name = "VirtualizationTreeCollapse",
            Content = "Collapse Alder Works",
            Margin = new Thickness(0, 0, 0, 4),
            Padding = new Thickness(8),
        };
        collapse.Click += (_, _) => firstSite.IsExpanded = false;

        var actions = new WrapPanel { Margin = new Thickness(0, 0, 0, 8) };
        actions.Children.Add(open);
        actions.Children.Add(collapse);
        var status = new TextBlock
        {
            Name = "VirtualizationTreeStatus",
            Margin = new Thickness(0, 8, 0, 0),
            TextTrimming = TextTrimming.CharacterEllipsis,
        };

        var layout = new DockPanel { Name = "VirtualizationTreeDemo", Margin = new Thickness(12) };
        DockPanel.SetDock(actions, Dock.Top);
        DockPanel.SetDock(status, Dock.Bottom);
        layout.Children.Add(actions);
        layout.Children.Add(status);
        layout.Children.Add(new Border
        {
            BorderBrush = Brushes.LightSlateGray,
            BorderThickness = new Thickness(1),
            Child = tree,
        });

        tree.Loaded += (_, _) => RefreshStatus(tree, status, totalCount);
        tree.LayoutUpdated += (_, _) => RefreshStatus(tree, status, totalCount);
        tree.SelectedItemChanged += (_, _) => RefreshStatus(tree, status, totalCount);
        RefreshStatus(tree, status, totalCount);
        return layout;
    }

    /// <summary>Builds the scrolling viewport required by the tree's virtualizing panel.</summary>
    /// <returns>A tree configured for recycling and pixel scrolling.</returns>
    private static TreeView CreateTree()
    {
#if RPF_PORTABLE
        RPF.FrameworkElementFactoryTypeRegistry.Register(typeof(ScrollViewer));
        RPF.FrameworkElementFactoryTypeRegistry.Register(typeof(ItemsPresenter));
        RPF.FrameworkElementFactoryTypeRegistry.Register(typeof(VirtualizingStackPanel));
#endif
        var viewer = new FrameworkElementFactory(typeof(ScrollViewer), ScrollViewerName);
        viewer.SetValue(ScrollViewer.CanContentScrollProperty, true);
        viewer.SetValue(ScrollViewer.VerticalScrollBarVisibilityProperty, ScrollBarVisibility.Auto);
        viewer.SetValue(ScrollViewer.HorizontalScrollBarVisibilityProperty, ScrollBarVisibility.Disabled);
        viewer.SetValue(UIElement.FocusableProperty, false);
        viewer.AppendChild(new FrameworkElementFactory(typeof(ItemsPresenter)));
        var tree = new TreeView
        {
            Name = "VirtualizationTree",
            ItemsPanel = new ItemsPanelTemplate(new FrameworkElementFactory(typeof(VirtualizingStackPanel))),
            Template = new ControlTemplate(typeof(TreeView)) { VisualTree = viewer },
        };
        AutomationProperties.SetName(tree, "Sites, production lines and sensors");
        VirtualizingPanel.SetIsVirtualizing(tree, true);
        VirtualizingPanel.SetVirtualizationMode(tree, VirtualizationMode.Recycling);
        VirtualizingPanel.SetScrollUnit(tree, ScrollUnit.Pixel);
        VirtualizingPanel.SetCacheLengthUnit(tree, VirtualizationCacheLengthUnit.Pixel);
        VirtualizingPanel.SetCacheLength(tree, new VirtualizationCacheLength(60));
        return tree;
    }

    /// <summary>Creates a site with three expandable production lines.</summary>
    /// <param name="name">The displayed site name.</param>
    /// <param name="siteCode">The site portion of its sensor identifiers.</param>
    /// <returns>The site branch.</returns>
    private static TreeViewItem CreateSite(string name, string siteCode)
    {
        var site = new TreeViewItem { Header = name };
        site.Items.Add(CreateLine("Conveyor line", siteCode, "CV"));
        site.Items.Add(CreateLine("Packing line", siteCode, "PK"));
        site.Items.Add(CreateLine("Utilities", siteCode, "UT"));
        return site;
    }

    /// <summary>Creates a line whose sensor data is realized by the container generator.</summary>
    /// <param name="name">The displayed line name.</param>
    /// <param name="siteCode">The site portion of its sensor identifiers.</param>
    /// <param name="lineCode">The line portion of its sensor identifiers.</param>
    /// <returns>The line branch.</returns>
    private static TreeViewItem CreateLine(string name, string siteCode, string lineCode)
    {
        string[] measurements = ["Bearing vibration", "Motor temperature", "Line pressure", "Drive speed"];
        var sensors = new string[SensorsPerLine];
        for (var index = 0; index < sensors.Length; index++)
        {
            sensors[index] = string.Create(CultureInfo.CurrentCulture, $"{measurements[index % measurements.Length]} · {siteCode}-{lineCode}-{index + 1:0000}");
        }

        return new TreeViewItem { Header = name, ItemsSource = sensors };
    }

    /// <summary>Expands the first line and selects its first sensor after layout realizes it.</summary>
    /// <param name="tree">The asset tree.</param>
    /// <param name="site">The containing site branch.</param>
    /// <param name="line">The containing line branch.</param>
    private static void OpenFirstSensor(TreeView tree, TreeViewItem site, TreeViewItem line)
    {
        site.IsExpanded = true;
        line.IsExpanded = true;
        if (tree.Template?.FindName(ScrollViewerName, tree) is ScrollViewer viewer)
        {
            viewer.ScrollToTop();
        }

        tree.UpdateLayout();
        if (line.ItemContainerGenerator.ContainerFromIndex(0) is TreeViewItem sensor)
        {
            sensor.IsSelected = true;
        }
    }

    /// <summary>Displays the current generator-backed row count and the selected asset.</summary>
    /// <param name="tree">The tree being inspected.</param>
    /// <param name="status">The readout.</param>
    /// <param name="totalCount">The number of rows provided by the full hierarchy.</param>
    private static void RefreshStatus(TreeView tree, TextBlock status, int totalCount)
    {
        var selected = (tree.SelectedItem as TreeViewItem)?.Header ?? tree.SelectedItem;
        var realizedCount = CountContainers(tree, tree);
        var text = string.Create(CultureInfo.CurrentCulture, $"Realized containers {realizedCount:N0} of {totalCount:N0} · Selected {selected ?? "none"}");
        if (status.Text != text)
        {
            status.Text = text;
        }
    }

    /// <summary>Counts attached containers from expanded branches, including rows in the cache.</summary>
    /// <param name="visual">The visual to inspect.</param>
    /// <param name="owner">The item container generator responsible for the current branch.</param>
    /// <returns>The number of realized rows in this part of the tree.</returns>
    private static int CountContainers(DependencyObject visual, ItemsControl owner)
    {
        var count = 0;
        if (visual is TreeViewItem item)
        {
            if (owner.ItemContainerGenerator.IndexFromContainer(item) < 0)
            {
                return 0;
            }

            count++;
            if (!item.IsExpanded)
            {
                return count;
            }

            owner = item;
        }

        var childCount = VisualTreeHelper.GetChildrenCount(visual);
        for (var index = 0; index < childCount; index++)
        {
            count += CountContainers(VisualTreeHelper.GetChild(visual, index), owner);
        }

        return count;
    }
}
