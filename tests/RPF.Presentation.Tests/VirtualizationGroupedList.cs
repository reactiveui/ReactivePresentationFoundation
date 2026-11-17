// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Data;

namespace RPF.Presentation.Tests;

/// <summary>A grouped list box shown in a content-scrolling scroll viewer, whose groups have a header of a fixed length and whose items have a fixed length.</summary>
internal sealed class VirtualizationGroupedList : ListBox
{
    /// <summary>The length of an item container along the stack.</summary>
    internal const double ItemLength = 20;

    /// <summary>The length of a group header along the stack.</summary>
    internal const double HeaderLength = 20;

    /// <summary>The length of the viewport along the stack.</summary>
    internal const double ViewportLength = 200;

    /// <summary>The width of the list.</summary>
    internal const double Breadth = 50;

    /// <summary>Initializes a new instance of the <see cref="VirtualizationGroupedList"/> class.</summary>
    /// <param name="groups">The number of groups.</param>
    /// <param name="perGroup">The number of items of each group.</param>
    /// <param name="virtualizeWhenGrouping">Whether the list virtualizes while it is grouped.</param>
    /// <param name="subgroupSize">The number of items of each subgroup, or zero for a list without subgroups.</param>
    internal VirtualizationGroupedList(int groups, int perGroup, bool virtualizeWhenGrouping = true, int subgroupSize = 0)
    {
        GroupCount = groups;
        SubgroupSize = subgroupSize;
        PerGroup = perGroup;
        for (var index = 0; index < groups * perGroup; index++)
        {
            Rows.Add(new(index, index / perGroup, subgroupSize == 0 ? 0 : index / subgroupSize));
        }

        View = new(Rows);
        View.GroupDescriptions.Add(new PropertyGroupDescription(nameof(GroupedRow.Key)));
        if (subgroupSize > 0)
        {
            View.GroupDescriptions.Add(new PropertyGroupDescription(nameof(GroupedRow.SubKey)));
        }

        GroupStyle.Add(new() { HeaderTemplate = new() { Factory = static _ => new Border { Height = HeaderLength } } });
        ItemTemplate = new() { Factory = static _ => new Border() };
        SetValue(VirtualizingPanel.IsVirtualizingWhenGroupingProperty, virtualizeWhenGrouping);
        Viewer = new()
        {
            CanContentScroll = true,
            Content = new ItemsPresenter(),
            HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled,
            VerticalScrollBarVisibility = ScrollBarVisibility.Visible,
            Template = new(typeof(ScrollViewer)) { Factory = CreatePresenter },
        };
        Template = new(typeof(ListBox)) { Factory = _ => Viewer };
        ItemsSource = View;
    }

    /// <summary>Gets the number of groups.</summary>
    internal int GroupCount { get; }

    /// <summary>Gets the number of items of each group.</summary>
    internal int PerGroup { get; }

    /// <summary>Gets the items.</summary>
    internal List<GroupedRow> Rows { get; } = [];

    /// <summary>Gets the grouped view of the items.</summary>
    internal ListCollectionView View { get; }

    /// <summary>Gets the scroll viewer of the template.</summary>
    internal ScrollViewer Viewer { get; }

    /// <summary>Gets every container created for the list.</summary>
    internal List<ListBoxItem> Created { get; } = [];

    /// <summary>Gets the number of items of each subgroup, or zero for a list without subgroups.</summary>
    internal int SubgroupSize { get; }

    /// <summary>Gets the length of one whole group: its header and its items.</summary>
    internal double GroupLength => SubgroupSize == 0 ? HeaderLength + (PerGroup * ItemLength) : HeaderLength + (Subgroups * (HeaderLength + (SubgroupSize * ItemLength)));

    /// <summary>Gets the number of subgroups of each group.</summary>
    private int Subgroups => Math.DivRem(PerGroup, SubgroupSize).Quotient;

    /// <summary>Lays the list out in the viewport.</summary>
    internal void Layout()
    {
        Measure(new(Breadth, ViewportLength));
        Arrange(new(0, 0, Breadth, ViewportLength));
        UpdateLayout();
    }

    /// <summary>Lays the list out, runs the pending background work and lays it out again.</summary>
    internal void LayoutAndPump()
    {
        Layout();
        Dispatcher.Invoke(static () => { }, DispatcherPriority.ApplicationIdle);
        Layout();
    }

    /// <summary>Counts the realized item containers.</summary>
    /// <returns>The number of items with a container.</returns>
    internal int CountRealized() => RealizedIndices().Count;

    /// <summary>Lists the indices of the realized items.</summary>
    /// <returns>The indices.</returns>
    internal List<int> RealizedIndices()
    {
        var indices = new List<int>();
        for (var index = 0; index < Rows.Count; index++)
        {
            if (ItemContainerGenerator.ContainerFromIndex(index) is not null)
            {
                indices.Add(index);
            }
        }

        return indices;
    }

    /// <summary>Finds the group item that presents a group.</summary>
    /// <param name="key">The key of the group.</param>
    /// <returns>The group item, or null when none is realized.</returns>
    internal GroupItem? GroupOf(int key)
    {
        // The group item shows its items host through the presenter of its template, so the group item is the nearest ancestor of the container.
        var parent = ItemContainerGenerator.ContainerFromIndex(key * PerGroup) is { } container ? VisualTreeHelper.GetParent(container) : null;
        while (parent is not null and not GroupItem)
        {
            parent = VisualTreeHelper.GetParent(parent);
        }

        return parent as GroupItem;
    }

    /// <inheritdoc/>
    protected override DependencyObject GetContainerForItemOverride()
    {
        var container = new ListBoxItem();
        Created.Add(container);
        return container;
    }

    /// <inheritdoc/>
    protected override void PrepareContainerForItemOverride(DependencyObject element, object item)
    {
        base.PrepareContainerForItemOverride(element, item);
        var container = (ListBoxItem)element;
        container.Width = Breadth;
        container.Height = ItemLength;
    }

    /// <summary>Builds the template of the scroll viewer: a presenter that shows its content and lets it scroll.</summary>
    /// <param name="owner">The scroll viewer.</param>
    /// <returns>The presenter.</returns>
    private static ScrollContentPresenter CreatePresenter(Control owner)
    {
        var presenter = new ScrollContentPresenter();
        _ = presenter.SetTemplateBinding(ContentPresenter.ContentProperty, new Binding { Source = owner, Path = new(ContentControl.ContentProperty) });
        _ = presenter.SetTemplateBinding(
            ScrollContentPresenter.CanContentScrollProperty,
            new Binding { Source = owner, Path = new(ScrollViewer.CanContentScrollProperty) });
        return presenter;
    }
}
