// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;
using System.Windows.Controls.Primitives;
using System.Windows.Data;

namespace OperationsDashboard.App;

/// <summary>Checks selection, viewport realization, and the virtualization lab's owned-window lifecycle.</summary>
internal static class VirtualizationApplicationProbe
{
    /// <summary>Exercises the actual dashboard launcher and each of the lab's tabs.</summary>
    /// <param name="main">The running dashboard.</param>
    /// <param name="values">The observations to write in the smoke receipt.</param>
    /// <returns>The asynchronous probe.</returns>
    internal static async Task RunAsync(MainWindow main, List<string> values)
    {
        var launcher = Visuals(main).OfType<ButtonBase>().Single(button => Equals(button.Content, "Virtualization lab"));
        Click(launcher);
        var lab = main.LiveViews.OfType<VirtualizationWindow>().Single();
        var closed = false;
        lab.Closed += (_, _) => closed = true;
        try
        {
            var loaded = await WaitForAsync(() => lab.IsLoaded && lab.IsVisible && lab.ActualHeight > 0);
            values.Add($"virtualization-open={loaded && ReferenceEquals(lab.Owner, main) && main.OwnedWindows.Cast<Window>().Contains(lab)}");

            var tabs = Find<TabControl>(lab, "VirtualizationTabs");
            var flat = await RunFlatAsync(tabs, values);
            var grouped = await RunGroupedAsync(tabs, values);
            var tree = await RunTreeAsync(tabs, values);
            values.Add($"virtualization-contrast={lab.Background is SolidColorBrush { Color.A: 255 } && flat.Contrast && grouped.Contrast && tree.Contrast}");
            values.Add($"virtualization-scenario={flat.Passed && grouped.Passed && tree.Passed}");
        }
        finally
        {
            lab.Close();
            var removed = await WaitForAsync(() => closed && !lab.IsVisible && !main.LiveViews.Contains(lab) &&
                !main.OwnedWindows.Cast<Window>().Contains(lab));
            values.Add($"virtualization-close={removed && main.IsVisible}");
        }
    }

    /// <summary>Checks three far-apart jumps through the flat list's buttons.</summary>
    /// <param name="tabs">The lab's tabs.</param>
    /// <param name="values">The receipt observations.</param>
    /// <returns>The observed navigation and status legibility.</returns>
    private static async Task<(bool Passed, bool Contrast)> RunFlatAsync(TabControl tabs, List<string> values)
    {
        var list = await SelectTabAsync<ListBox>(tabs, "Flat list", "VirtualizationFlatList");
        var status = Find<TextBlock>(tabs, "VirtualizationFlatStatus");
        var passed = list.Items.Count == 10_000;
        (string Action, string Key, int Index)[] jumps =
        [
            ("VirtualizationFlatFirst", "first", 0),
            ("VirtualizationFlatMiddle", "middle", list.Items.Count / 2),
            ("VirtualizationFlatLast", "last", list.Items.Count - 1),
        ];
        foreach (var (action, key, index) in jumps)
        {
            Click(Find<Button>(tabs, action));
            var selected = list.Items[index];
            var observed = await WaitForAsync(() => list.SelectedIndex == index && HasVisibleSelection(list, selected) &&
                status.Text.EndsWith($"Selected {selected}", StringComparison.Ordinal));
            var count = Visuals(list).OfType<ListBoxItem>().Count();
            Record(values, $"flat-{key}", observed, count);
            passed &= observed && count is > 0 and < 200;
        }

        return (passed, HasReadableStatus(status));
    }

    /// <summary>Checks the first work orders in the last and first grouped sites.</summary>
    /// <param name="tabs">The lab's tabs.</param>
    /// <param name="values">The receipt observations.</param>
    /// <returns>The observed navigation and status legibility.</returns>
    private static async Task<(bool Passed, bool Contrast)> RunGroupedAsync(TabControl tabs, List<string> values)
    {
        var list = await SelectTabAsync<ListBox>(tabs, "Grouped list", "GroupedVirtualizationList");
        var sites = Find<ComboBox>(tabs, "GroupedVirtualizationSite");
        var jump = Find<Button>(tabs, "GroupedVirtualizationJump");
        var metrics = Find<TextBlock>(tabs, "GroupedVirtualizationMetrics");
        var selection = Find<TextBlock>(tabs, "GroupedVirtualizationSelection");
        var groups = list.Items.Groups;
        var passed = list.Items.Count == 2_400 && groups?.Count == 12 && sites.Items.Count == 12;
        foreach (var (key, index) in new[] { ("last", sites.Items.Count - 1), ("first", 0) })
        {
            sites.SelectedIndex = index;
            var site = sites.SelectedItem;
            var group = groups?.OfType<CollectionViewGroup>().SingleOrDefault(item => Equals(item.Name, site));
            var expected = group?.Items.FirstOrDefault();
            Click(jump);
            var observed = await WaitForAsync(() => expected is not null && HasVisibleSelection(list, expected) &&
                selection.Text == $"Selected · {site} · {expected}");
            var count = Visuals(list).OfType<ListBoxItem>().Count();
            var metricsMatch = metrics.Text == string.Create(
                CultureInfo.CurrentCulture, $"{count:N0} of {list.Items.Count:N0} row containers realized");
            Record(values, $"grouped-{key}", observed && metricsMatch, count);
            passed &= observed && metricsMatch && count is > 0 and < 120;
        }

        return (passed, HasReadableStatus(metrics) && HasReadableStatus(selection));
    }

    /// <summary>Checks that expansion realizes and selects the first sensor and that collapse hides its branch.</summary>
    /// <param name="tabs">The lab's tabs.</param>
    /// <param name="values">The receipt observations.</param>
    /// <returns>The observed tree transitions and status legibility.</returns>
    private static async Task<(bool Passed, bool Contrast)> RunTreeAsync(TabControl tabs, List<string> values)
    {
        var tree = await SelectTabAsync<TreeView>(tabs, "Tree", "VirtualizationTree");
        var status = Find<TextBlock>(tabs, "VirtualizationTreeStatus");
        var site = (TreeViewItem)tree.Items[0];
        var line = (TreeViewItem)site.Items[0];
        var sensor = line.Items[0];
        var initialCount = VisibleTreeRows(tree);
        var initiallyCollapsed = !site.IsExpanded && !line.IsExpanded && initialCount == tree.Items.Count;

        Click(Find<Button>(tabs, "VirtualizationTreeOpen"));
        var opened = await WaitForAsync(() => site.IsExpanded && line.IsExpanded &&
            Equals(tree.SelectedItem, sensor) &&
            line.ItemContainerGenerator.ContainerFromIndex(0) is TreeViewItem { IsSelected: true } row &&
            IsInViewport(tree, row) && status.Text.EndsWith($"Selected {sensor}", StringComparison.Ordinal));
        var expandedCount = VisibleTreeRows(tree);
        Record(values, "tree-expanded", initiallyCollapsed && opened, expandedCount);

        Click(Find<Button>(tabs, "VirtualizationTreeCollapse"));
        var collapsed = await WaitForAsync(() => !site.IsExpanded && !line.IsVisible && VisibleTreeRows(tree) == initialCount);
        var collapsedCount = VisibleTreeRows(tree);
        Record(values, "tree-collapsed", collapsed, collapsedCount);
        var passed = initiallyCollapsed && opened && collapsed && expandedCount > collapsedCount && expandedCount < 200;
        return (passed, HasReadableStatus(status));
    }

    /// <summary>Switches tabs and waits for the selected control to be attached with a finite viewport.</summary>
    /// <typeparam name="T">The control in the selected tab.</typeparam>
    /// <param name="tabs">The tab control.</param>
    /// <param name="header">The lab's tab caption.</param>
    /// <param name="name">The control's name.</param>
    /// <returns>The arranged view.</returns>
    private static async Task<T> SelectTabAsync<T>(TabControl tabs, string header, string name)
        where T : FrameworkElement
    {
        tabs.SelectedItem = tabs.Items.OfType<TabItem>().Single(item => Equals(item.Header, header));
        if (!await WaitForAsync(() => NamedVisual<T>(tabs, name) is { IsVisible: true } view &&
            FindViewport(view) is { ActualWidth: > 0, ActualHeight: > 0 }))
        {
            var view = NamedVisual<T>(tabs, name);
            var visuals = view is null ? "view missing" : string.Join(", ", Visuals(view).OfType<FrameworkElement>()
                .Where(item => item is ScrollViewer or ScrollContentPresenter || item.Name.Contains("Scroll", StringComparison.Ordinal))
                .Select(item => $"{item.GetType().Name}:{item.Name}:{item.ActualWidth}x{item.ActualHeight}"));
            throw new TimeoutException($"The {header} tab did not arrange the {name} viewport; view={view?.IsVisible}:{view?.ActualWidth}x{view?.ActualHeight}; {visuals}.");
        }

        return Find<T>(tabs, name);
    }

    /// <summary>Checks generator-backed selection in an actually visible list row.</summary>
    /// <param name="list">The flat or grouped list.</param>
    /// <param name="expected">The expected source item.</param>
    /// <returns>Whether the selected item has a visible, selected container.</returns>
    private static bool HasVisibleSelection(ListBox list, object expected) =>
        ReferenceEquals(list.SelectedItem, expected) &&
        Visuals(list).OfType<ListBoxItem>().Any(row => row.IsSelected &&
            ReferenceEquals(row.Content, expected) && IsInViewport(list, row));

    /// <summary>Checks that a realized row intersects the scrollable content's clipping area.</summary>
    /// <param name="owner">The scrolling list or tree.</param>
    /// <param name="row">The realized row.</param>
    /// <returns>Whether the row has visible area inside the viewport.</returns>
    private static bool IsInViewport(FrameworkElement owner, FrameworkElement row)
    {
        if (!row.IsVisible || row.ActualWidth <= 0 || row.ActualHeight <= 0 ||
            FindViewport(owner) is not { ActualWidth: > 0, ActualHeight: > 0 } viewport ||
            !row.IsDescendantOf(viewport))
        {
            return false;
        }

        var position = row.TranslatePoint(new Point(0, 0), viewport);
        return position.X < viewport.ActualWidth && position.X + row.ActualWidth > 0 &&
            position.Y < viewport.ActualHeight && position.Y + row.ActualHeight > 0;
    }

    /// <summary>Locates the actual scroll content presenter in the control template.</summary>
    /// <param name="owner">The list or tree containing the presenter.</param>
    /// <returns>The content viewport, if attached.</returns>
    private static ScrollContentPresenter? FindViewport(FrameworkElement owner) =>
        Visuals(owner).OfType<ScrollContentPresenter>().FirstOrDefault();

    /// <summary>Counts realized tree rows in expanded branches, including rows beyond the viewport cache boundary.</summary>
    /// <param name="tree">The asset tree.</param>
    /// <returns>The number of visible tree item visuals.</returns>
    private static int VisibleTreeRows(TreeView tree) => Visuals(tree).OfType<TreeViewItem>().Count(row => row.IsVisible);

    /// <summary>Checks the status text against the first opaque background in its visual ancestry.</summary>
    /// <param name="status">The status readout.</param>
    /// <returns>Whether the text meets a 4.5:1 contrast ratio.</returns>
    private static bool HasReadableStatus(TextBlock status)
    {
        if (!status.IsVisible || status.ActualHeight <= 0 || status.Foreground is not SolidColorBrush { Color.A: 255 } foreground)
        {
            return false;
        }

        for (DependencyObject? element = status; element is not null; element = VisualTreeHelper.GetParent(element))
        {
            var background = element switch
            {
                TextBlock text => text.Background,
                Border border => border.Background,
                Panel panel => panel.Background,
                Control control => control.Background,
                _ => null,
            };
            if (background is SolidColorBrush { Color.A: 255 } opaque)
            {
                return HasTextContrast(foreground.Color, opaque.Color);
            }
        }

        return HasTextContrast(foreground.Color, SystemColors.WindowColor);
    }

    /// <summary>Compares text and background luminance.</summary>
    /// <param name="foreground">The text color.</param>
    /// <param name="background">The background color.</param>
    /// <returns>Whether the colors meet the expected contrast.</returns>
    private static bool HasTextContrast(Color foreground, Color background)
    {
        static double Linearize(byte channel)
        {
            var value = channel / 255d;
            return value <= 0.04045 ? value / 12.92 : Math.Pow((value + 0.055) / 1.055, 2.4);
        }

        static double Luminance(Color color) =>
            (0.2126 * Linearize(color.R)) + (0.7152 * Linearize(color.G)) + (0.0722 * Linearize(color.B));

        var text = Luminance(foreground);
        var fill = Luminance(background);
        return (Math.Max(text, fill) + 0.05) / (Math.Min(text, fill) + 0.05) >= 4.5;
    }

    /// <summary>Waits for asynchronous layout or container generation without blocking the UI dispatcher.</summary>
    /// <param name="condition">The UI state to observe.</param>
    /// <returns>Whether the expected state appeared before the deadline.</returns>
    private static async Task<bool> WaitForAsync(Func<bool> condition)
    {
        var elapsed = Stopwatch.StartNew();
        while (!condition())
        {
            if (elapsed.Elapsed >= TimeSpan.FromSeconds(2))
            {
                return false;
            }

            await Task.Delay(25);
        }

        return true;
    }

    /// <summary>Records the outcome and actual number of realized containers for a step.</summary>
    /// <param name="values">The receipt observations.</param>
    /// <param name="step">The scenario step.</param>
    /// <param name="observed">Whether the expected state was observed.</param>
    /// <param name="count">The number of realized containers.</param>
    private static void Record(List<string> values, string step, bool observed, int count)
    {
        values.Add($"virtualization-{step}={observed}");
        values.Add(string.Create(CultureInfo.InvariantCulture, $"virtualization-{step}-count={count}"));
    }

    /// <summary>Raises the real control's action.</summary>
    /// <param name="button">The button to invoke.</param>
    private static void Click(ButtonBase button) => button.RaiseEvent(new RoutedEventArgs(ButtonBase.ClickEvent, button));

    /// <summary>Finds a required visual by name.</summary>
    /// <typeparam name="T">The expected element type.</typeparam>
    /// <param name="root">The visual subtree to inspect.</param>
    /// <param name="name">The visual name.</param>
    /// <returns>The named element.</returns>
    private static T Find<T>(DependencyObject root, string name)
        where T : FrameworkElement =>
        NamedVisual<T>(root, name) ?? throw new InvalidOperationException($"Cannot find {name}.");

    /// <summary>Finds an attached visual by name.</summary>
    /// <typeparam name="T">The expected element type.</typeparam>
    /// <param name="root">The visual subtree to inspect.</param>
    /// <param name="name">The visual name.</param>
    /// <returns>The named element, if attached.</returns>
    private static T? NamedVisual<T>(DependencyObject root, string name)
        where T : FrameworkElement =>
        Visuals(root).OfType<T>().FirstOrDefault(item => item.Name == name);

    /// <summary>Enumerates attached descendants without forcing container creation.</summary>
    /// <param name="root">The visual subtree to inspect.</param>
    /// <returns>The root and its descendants.</returns>
    private static IEnumerable<DependencyObject> Visuals(DependencyObject root)
    {
        yield return root;
        var count = VisualTreeHelper.GetChildrenCount(root);
        for (var index = 0; index < count; index++)
        {
            foreach (var child in Visuals(VisualTreeHelper.GetChild(root, index)))
            {
                yield return child;
            }
        }
    }
}
