namespace OperationsDashboard.App;

/// <summary>Builds a flat telemetry list that exposes container realization as the user scrolls.</summary>
internal static class VirtualizationFlatDemo
{
    /// <summary>The number of telemetry records available to the list.</summary>
    private const int ReadingCount = 10_000;

    /// <summary>The number of conveyors represented in the telemetry records.</summary>
    private const int ConveyorCount = 48;

    /// <summary>Creates a scrollable telemetry list with a live readout of its realized containers.</summary>
    /// <returns>The view to place in a bounded layout slot.</returns>
    internal static FrameworkElement Create()
    {
        var root = new DockPanel { Name = "VirtualizationFlatDemo", Margin = new Thickness(12) };
        var actions = new WrapPanel { Margin = new Thickness(0, 0, 0, 8) };
        var status = new TextBlock
        {
            Name = "VirtualizationFlatStatus",
            Margin = new Thickness(0, 8, 0, 0),
            TextWrapping = TextWrapping.Wrap,
        };
        var list = new ListBox { Name = "VirtualizationFlatList", SelectionMode = SelectionMode.Single };
        ScrollViewer.SetCanContentScroll(list, true);
        ScrollViewer.SetVerticalScrollBarVisibility(list, ScrollBarVisibility.Auto);
        VirtualizingPanel.SetIsVirtualizing(list, true);
        VirtualizingPanel.SetVirtualizationMode(list, VirtualizationMode.Recycling);
        VirtualizingPanel.SetScrollUnit(list, ScrollUnit.Item);
        VirtualizingPanel.SetCacheLengthUnit(list, VirtualizationCacheLengthUnit.Item);
        VirtualizingPanel.SetCacheLength(list, new VirtualizationCacheLength(2));
        var readings = new string[ReadingCount];
        for (var index = 0; index < readings.Length; index++)
        {
            readings[index] = string.Create(CultureInfo.CurrentCulture, $"Reading {index + 1:N0} · Conveyor {(index % ConveyorCount) + 1:00}");
        }

        list.ItemsSource = readings;
        AddJumpButton(actions, list, "VirtualizationFlatFirst", "Select first reading", 0);
        AddJumpButton(actions, list, "VirtualizationFlatMiddle", "Select middle reading", readings.Length / 2);
        AddJumpButton(actions, list, "VirtualizationFlatLast", "Select last reading", readings.Length - 1);

        DockPanel.SetDock(actions, Dock.Top);
        DockPanel.SetDock(status, Dock.Bottom);
        root.Children.Add(actions);
        root.Children.Add(status);
        root.Children.Add(list);

        list.Loaded += (_, _) => RefreshStatus(list, status);
        list.LayoutUpdated += (_, _) => RefreshStatus(list, status);
        list.SelectionChanged += (_, _) => RefreshStatus(list, status);
        RefreshStatus(list, status);
        return root;
    }

    /// <summary>Adds an action that selects and reveals a reading through the list's public API.</summary>
    /// <param name="actions">The panel hosting the actions.</param>
    /// <param name="list">The list to navigate.</param>
    /// <param name="name">The control name used for inspection.</param>
    /// <param name="label">The visible action label.</param>
    /// <param name="index">The source index to select.</param>
    private static void AddJumpButton(Panel actions, ListBox list, string name, string label, int index)
    {
        var button = new Button { Name = name, Content = label, Margin = new Thickness(0, 0, 8, 4), Padding = new Thickness(8) };
        button.Click += (_, _) =>
        {
            list.SelectedIndex = index;
            list.ScrollIntoView(list.Items[index]);
        };
        actions.Children.Add(button);
    }

    /// <summary>Displays source positions for containers currently attached to the virtualizing panel.</summary>
    /// <param name="list">The list being inspected.</param>
    /// <param name="status">The readout reporting the current layout and selection.</param>
    private static void RefreshStatus(ListBox list, TextBlock status)
    {
        var count = 0;
        var first = int.MaxValue;
        var last = -1;
        if (FindItemsHost(list) is { } panel)
        {
            var childCount = VisualTreeHelper.GetChildrenCount(panel);
            for (var childIndex = 0; childIndex < childCount; childIndex++)
            {
                var child = VisualTreeHelper.GetChild(panel, childIndex);
                var index = list.ItemContainerGenerator.IndexFromContainer(child);
                if (index < 0)
                {
                    continue;
                }

                count++;
                first = Math.Min(first, index);
                last = Math.Max(last, index);
            }
        }

        var range = count == 0 ? "none" : string.Create(CultureInfo.CurrentCulture, $"{first + 1:N0}–{last + 1:N0}");
        var selection = list.SelectedItem as string ?? "none";
        var text = string.Create(CultureInfo.CurrentCulture, $"Realized containers {count:N0} of {list.Items.Count:N0} · Row range {range}\nSelected {selection}");
        if (status.Text != text)
        {
            status.Text = text;
        }
    }

    /// <summary>Locates the items host through the control's applied visual tree.</summary>
    /// <param name="element">The current visual in the search.</param>
    /// <returns>The virtualizing panel, if it has been created.</returns>
    private static VirtualizingStackPanel? FindItemsHost(DependencyObject element)
    {
        if (element is VirtualizingStackPanel panel)
        {
            return panel;
        }

        var childCount = VisualTreeHelper.GetChildrenCount(element);
        for (var i = 0; i < childCount; i++)
        {
            if (FindItemsHost(VisualTreeHelper.GetChild(element, i)) is { } itemsHost)
            {
                return itemsHost;
            }
        }

        return null;
    }
}
