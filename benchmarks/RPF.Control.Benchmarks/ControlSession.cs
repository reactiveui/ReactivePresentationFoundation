// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace RPF.Control.Benchmarks;

/// <summary>Retains live controls and visual content throughout a count-specific sweep.</summary>
internal sealed class ControlSession
{
    /// <summary>The content width.</summary>
    private const double ContentWidth = 100;

    /// <summary>The minimum content height.</summary>
    private const double ContentHeight = 40;

    /// <summary>The count of different content heights.</summary>
    private const int HeightVariants = 3;

    /// <summary>The viewport used for all layout passes.</summary>
    private static readonly Size Viewport = new(640, 480);

    /// <summary>The final layout bounds.</summary>
    private static readonly Rect Bounds = new(0, 0, Viewport.Width, Viewport.Height);

    /// <summary>The list with generated item containers.</summary>
    private readonly ListBox _list = new();

    /// <summary>The tab control with explicit visual content.</summary>
    private readonly TabControl _tabs = new();

    /// <summary>The persistent content of each tab.</summary>
    private readonly Border[] _contents;

    /// <summary>The reusable collection mutation item.</summary>
    private readonly TabItem _temporaryTab = new() { Header = "Temporary", Content = new Border { Width = ContentWidth, Height = ContentHeight } };

    /// <summary>The retained item count.</summary>
    private readonly int _count;

    /// <summary>Initializes a new instance of the <see cref="ControlSession"/> class.</summary>
    /// <param name="count">The list item and tab count.</param>
    internal ControlSession(int count)
    {
        _count = count;
        _contents = new Border[count];
        for (var i = 0; i < count; i++)
        {
            _ = _list.Items.Add($"Item {i}");
            var content = new Border { Width = ContentWidth, Height = ContentHeight + (i % HeightVariants) };
            _contents[i] = content;
            _ = _tabs.Items.Add(new TabItem { Header = $"Tab {i}", Content = content });
        }

        _list.SelectedIndex = 0;
        _tabs.SelectedIndex = 0;
        _ = Layout(_list);
        _ = Layout(_tabs);
        Workloads =
        [
            new(nameof(ListBox), "selection_change", ChangeListSelection),
            new(nameof(ListBox), "retained_layout", LayoutList),
            new(nameof(ListBox), "invalidated_retained_layout", RemeasureList),
            new(nameof(ListBox), "append_remove_layout", MutateList),
            new(nameof(TabControl), "selection_change", ChangeTabSelection),
            new(nameof(TabControl), "retained_layout", LayoutTabs),
            new(nameof(TabControl), "invalidated_retained_layout", RemeasureTabs),
            new(nameof(TabControl), "append_remove_layout", MutateTabs),
            new(nameof(TabControl), "switch_visual_content_layout", SwitchTabContent)
        ];
    }

    /// <summary>Gets the independently labeled operations.</summary>
    internal ControlWorkload[] Workloads { get; }

    /// <summary>Completes layout using a fixed viewport.</summary>
    /// <param name="control">The retained control.</param>
    /// <returns>The observed render height.</returns>
    internal static long Layout(UIElement control)
    {
        control.Measure(Viewport);
        control.Arrange(Bounds);
        return (long)control.RenderSize.Height;
    }

    /// <summary>Fails preflight if an invariant does not hold.</summary>
    /// <param name="condition">The expected condition.</param>
    /// <param name="invariant">The invariant description.</param>
    internal static void Require(bool condition, string invariant)
    {
        if (condition)
        {
            return;
        }

        throw new InvalidOperationException($"Control benchmark preflight failed: {invariant}.");
    }

    /// <summary>Checks selection, visual identity, collection restoration, and selected content.</summary>
    internal void Preflight()
    {
        var host = VisualTreeHelper.GetChild(_list, 0);
        var firstContainer = VisualTreeHelper.GetChild(host, 0);
        Require(firstContainer is ListBoxItem, "ListBox generated container type");
        _ = ChangeListSelection();
        Require(_list.SelectedIndex == 1 && Equals(_list.SelectedItem, _list.Items[1]), "ListBox selection");
        _ = RemeasureList();
        _ = MutateList();
        Require(_list.Items.Count == _count && _list.SelectedIndex == 1, "ListBox collection restoration");
        Require(ReferenceEquals(firstContainer, VisualTreeHelper.GetChild(host, 0)), "ListBox retained container identity");

        var previous = _contents[_tabs.SelectedIndex];
        _ = SwitchTabContent();
        var selected = _contents[_tabs.SelectedIndex];
        Require(_tabs.SelectedIndex == 1 && ReferenceEquals(_tabs.SelectedContent, selected), "TabControl selected visual content");
        Require(VisualTreeHelper.GetParent(previous) is null && VisualTreeHelper.GetParent(selected) is not null, "TabControl selected content attachment");
        _ = RemeasureTabs();
        _ = MutateTabs();
        Require(_tabs.Items.Count == _count && _tabs.SelectedIndex == 1 && ReferenceEquals(_tabs.SelectedContent, selected), "TabControl collection restoration");
        Require(_list.IsMeasureValid && _list.IsArrangeValid && _tabs.IsMeasureValid && _tabs.IsArrangeValid, "Control layout validity");
    }

    /// <summary>Changes single list selection without requesting layout.</summary>
    /// <returns>The new index.</returns>
    private long ChangeListSelection() => _list.SelectedIndex = (_list.SelectedIndex + 1) % _count;

    /// <summary>Changes tab selection without requesting layout.</summary>
    /// <returns>The new index.</returns>
    private long ChangeTabSelection() => _tabs.SelectedIndex = (_tabs.SelectedIndex + 1) % _count;

    /// <summary>Measures and arranges the valid retained list tree.</summary>
    /// <returns>The observed render height.</returns>
    private long LayoutList() => Layout(_list);

    /// <summary>Measures and arranges the valid retained tab tree.</summary>
    /// <returns>The observed render height.</returns>
    private long LayoutTabs() => Layout(_tabs);

    /// <summary>Re-enters list layout while retaining generated containers.</summary>
    /// <returns>The observed render height.</returns>
    private long RemeasureList()
    {
        _list.InvalidateMeasure();
        return Layout(_list);
    }

    /// <summary>Re-enters tab layout while retaining item and content identities.</summary>
    /// <returns>The observed render height.</returns>
    private long RemeasureTabs()
    {
        _tabs.InvalidateMeasure();
        return Layout(_tabs);
    }

    /// <summary>Appends, lays out, removes, and lays out one generated list item.</summary>
    /// <returns>The restored item count.</returns>
    private long MutateList()
    {
        _ = _list.Items.Add("Temporary");
        _ = Layout(_list);
        _list.Items.RemoveAt(_count);
        _ = Layout(_list);
        return _list.Items.Count;
    }

    /// <summary>Appends, lays out, removes, and lays out one reused tab item.</summary>
    /// <returns>The restored item count.</returns>
    private long MutateTabs()
    {
        _ = _tabs.Items.Add(_temporaryTab);
        _ = Layout(_tabs);
        _tabs.Items.RemoveAt(_count);
        _ = Layout(_tabs);
        return _tabs.Items.Count;
    }

    /// <summary>Switches selected visual content and completes its layout.</summary>
    /// <returns>The selected index plus observed render height.</returns>
    private long SwitchTabContent() => ChangeTabSelection() + Layout(_tabs);
}
