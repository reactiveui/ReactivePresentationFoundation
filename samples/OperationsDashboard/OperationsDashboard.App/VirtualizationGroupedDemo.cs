// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.ComponentModel;
using System.Windows.Automation;
using System.Windows.Data;

namespace OperationsDashboard.App;

/// <summary>Composes a site-grouped work order list with a recycling viewport.</summary>
internal static class VirtualizationGroupedDemo
{
    /// <summary>The number of work orders generated per site.</summary>
    private const int WorkOrdersPerSite = 200;

    /// <summary>Creates a grouped list where jumping to an off-screen site selects and realizes its first order.</summary>
    /// <returns>The self-contained demonstration.</returns>
    internal static FrameworkElement Create()
    {
        string[] sites =
        [
            "Alder Works", "Birch Yard", "Cedar Mill", "Dover Depot", "Elm Foundry", "Fenwick Plant",
            "Grove Works", "Hawthorn Yard", "Ivy Mill", "Juniper Depot", "Kestrel Foundry", "Linden Plant",
        ];
        var orders = CreateWorkOrders(sites);
        var view = new ListCollectionView(orders);
        view.GroupDescriptions.Add(new SiteGroupDescription());
        var workOrders = CreateList(view);
        var destination = new ComboBox
        {
            Name = "GroupedVirtualizationSite",
            ItemsSource = sites,
            SelectedIndex = sites.Length - 1,
            MinWidth = 152,
            Margin = new(0, 0, 8, 8),
        };
        AutomationProperties.SetName(destination, "Destination site");
        var jump = new Button
        {
            Name = "GroupedVirtualizationJump",
            Content = "Jump to site",
            Padding = new(10, 4, 10, 4),
            Margin = new(0, 0, 0, 8),
        };
        var metrics = new TextBlock
        {
            Name = "GroupedVirtualizationMetrics",
            Foreground = Brushes.DarkSlateGray,
            Text = "Loading work orders…",
        };
        var selection = new TextBlock
        {
            Name = "GroupedVirtualizationSelection",
            Foreground = Brushes.Black,
            Text = "Select a work order to see its site.",
            TextTrimming = TextTrimming.CharacterEllipsis,
        };

        workOrders.Loaded += (_, _) => RefreshMetrics(workOrders, metrics);
        workOrders.LayoutUpdated += (_, _) => RefreshMetrics(workOrders, metrics);
        workOrders.AddHandler(ScrollViewer.ScrollChangedEvent, new ScrollChangedEventHandler((_, _) => RefreshMetrics(workOrders, metrics)));
        workOrders.SelectionChanged += (_, _) =>
        {
            selection.Text = workOrders.SelectedItem is WorkOrder order
                ? $"Selected · {order.Site} · {order}"
                : "Select a work order to see its site.";
        };
        jump.Click += (_, _) =>
        {
            if (destination.SelectedIndex >= 0)
            {
                var order = orders[destination.SelectedIndex * WorkOrdersPerSite];
                workOrders.SelectedItem = order;
                workOrders.ScrollIntoView(order);
            }
        };

        var actions = new WrapPanel();
        actions.Children.Add(destination);
        actions.Children.Add(jump);
        var footer = new StackPanel { Margin = new(0, 8, 0, 0) };
        footer.Children.Add(metrics);
        footer.Children.Add(selection);
        var layout = new DockPanel();
        DockPanel.SetDock(actions, Dock.Top);
        DockPanel.SetDock(footer, Dock.Bottom);
        layout.Children.Add(actions);
        layout.Children.Add(footer);
        layout.Children.Add(new Border
        {
            Background = Brushes.White,
            BorderBrush = Brushes.LightSlateGray,
            BorderThickness = new(1),
            Child = workOrders,
        });
        return layout;
    }

    /// <summary>Creates equal-sized site groups with stable work order identities for repeatable jumps.</summary>
    /// <param name="sites">The sites in display order.</param>
    /// <returns>The work orders ordered by site.</returns>
    private static List<WorkOrder> CreateWorkOrders(string[] sites)
    {
        string[] jobs = ["Inspect drive belt", "Verify pressure alarm", "Check motor vibration", "Calibrate flow meter", "Test interlock"];
        var orders = new List<WorkOrder>(sites.Length * WorkOrdersPerSite);
        foreach (var site in sites)
        {
            for (var index = 0; index < WorkOrdersPerSite; index++)
            {
                orders.Add(new(orders.Count + 1, site, jobs[index % jobs.Length]));
            }
        }

        return orders;
    }

    /// <summary>Applies a scrolling template and uses virtualizing panels both at the root and inside groups.</summary>
    /// <param name="view">The site-grouped work order view.</param>
    /// <returns>The list with pixel scrolling and recycling enabled.</returns>
    private static ListBox CreateList(ListCollectionView view)
    {
#if RPF_PORTABLE
        RPF.FrameworkElementFactoryTypeRegistry.Register(typeof(ScrollViewer));
        RPF.FrameworkElementFactoryTypeRegistry.Register(typeof(ItemsPresenter));
        RPF.FrameworkElementFactoryTypeRegistry.Register(typeof(VirtualizingStackPanel));
        RPF.FrameworkElementFactoryTypeRegistry.Register(typeof(TextBlock));
#endif
        var scroller = new FrameworkElementFactory(typeof(ScrollViewer), "PART_ScrollViewer");
        scroller.SetValue(ScrollViewer.CanContentScrollProperty, true);
        scroller.SetValue(ScrollViewer.HorizontalScrollBarVisibilityProperty, ScrollBarVisibility.Disabled);
        scroller.SetValue(ScrollViewer.VerticalScrollBarVisibilityProperty, ScrollBarVisibility.Auto);
        scroller.SetValue(UIElement.FocusableProperty, false);
        scroller.AppendChild(new(typeof(ItemsPresenter), "ItemsPresenter"));
        var panel = new ItemsPanelTemplate(new FrameworkElementFactory(typeof(VirtualizingStackPanel)));
        var row = new Style(typeof(ListBoxItem));
        row.Setters.Add(new Setter(FrameworkElement.HeightProperty, 28d));
        row.Setters.Add(new Setter(Control.PaddingProperty, new Thickness(12, 0, 8, 0)));
        row.Setters.Add(new Setter(Control.VerticalContentAlignmentProperty, VerticalAlignment.Center));
        var list = new ListBox
        {
            Name = "GroupedVirtualizationList",
            // Keep a finite viewport even when the demo is hosted in a stacking layout.
            MaxHeight = 460,
            Foreground = Brushes.Black,
            ItemContainerStyle = row,
            ItemsPanel = panel,
            Template = new(typeof(ListBox)) { VisualTree = scroller },
        };
        AutomationProperties.SetName(list, "Work orders grouped by site");
        VirtualizingPanel.SetIsVirtualizing(list, true);
        VirtualizingPanel.SetIsVirtualizingWhenGrouping(list, true);
        VirtualizingPanel.SetVirtualizationMode(list, VirtualizationMode.Recycling);
        VirtualizingPanel.SetScrollUnit(list, ScrollUnit.Pixel);
        var header = new FrameworkElementFactory(typeof(TextBlock));
        header.SetValue(FrameworkElement.HeightProperty, 30d);
        header.SetValue(TextBlock.PaddingProperty, new Thickness(12, 4, 8, 4));
        header.SetValue(TextBlock.BackgroundProperty, Brushes.AliceBlue);
        header.SetValue(TextBlock.ForegroundProperty, Brushes.MidnightBlue);
        header.SetValue(TextBlock.FontWeightProperty, FontWeights.SemiBold);
        header.SetBinding(TextBlock.TextProperty, new Binding { Converter = new GroupHeaderConverter() });
        list.GroupStyle.Add(new GroupStyle
        {
            HeaderTemplate = new DataTemplate { VisualTree = header },
            Panel = panel,
        });
        list.ItemsSource = view;
        return list;
    }

    /// <summary>Displays the number of row containers present after the viewport scrolls.</summary>
    /// <param name="list">The list containing the realized visuals.</param>
    /// <param name="metrics">The text displaying the count.</param>
    private static void RefreshMetrics(ListBox list, TextBlock metrics)
    {
        var text = $"{CountRealizedRows(list):N0} of {list.Items.Count:N0} row containers realized";
        if (metrics.Text != text)
        {
            metrics.Text = text;
        }
    }

    /// <summary>Counts leaf containers by walking only the realized visual tree.</summary>
    /// <param name="root">The current visual subtree root.</param>
    /// <returns>The number of realized row containers in the subtree.</returns>
    private static int CountRealizedRows(DependencyObject root)
    {
        if (root is ListBoxItem)
        {
            return 1;
        }

        var count = 0;
        var children = VisualTreeHelper.GetChildrenCount(root);
        for (var index = 0; index < children; index++)
        {
            count += CountRealizedRows(VisualTreeHelper.GetChild(root, index));
        }

        return count;
    }

    /// <summary>Represents one immutable work order in the grouped view.</summary>
    /// <param name="id">The order number assigned across all sites.</param>
    /// <param name="site">The site responsible for the order.</param>
    /// <param name="job">The maintenance task.</param>
    private sealed class WorkOrder(int id, string site, string job)
    {
        /// <summary>Gets the site responsible for the order.</summary>
        internal string Site { get; } = site;

        /// <inheritdoc/>
        public override string ToString() => string.Create(CultureInfo.InvariantCulture, $"WO-{id:D4}   {job}");
    }

    /// <summary>Groups work orders by their assigned site.</summary>
    private sealed class SiteGroupDescription : GroupDescription
    {
        /// <inheritdoc/>
        public override object GroupNameFromItem(object item, int level, CultureInfo culture) => ((WorkOrder)item).Site;
    }

    /// <summary>Formats the immutable group name and work order count as one accessible header.</summary>
    private sealed class GroupHeaderConverter : IValueConverter
    {
        /// <inheritdoc/>
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture) =>
            value is CollectionViewGroup group
                ? string.Create(culture, $"{group.Name}   ·   {group.ItemCount:N0} work orders")
                : string.Empty;

        /// <inheritdoc/>
        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture) => Binding.DoNothing;
    }
}
