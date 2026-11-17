// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Windows.Data;

namespace RPF.Presentation.Tests;

/// <summary>Checks that a list box without a custom style provides its own scroll viewer.</summary>
public sealed class ListBoxDefaultScrollTemplateTests
{
    /// <summary>The default scroll viewer's template-part name.</summary>
    private const string ViewerName = "PART_ScrollViewer";

    /// <summary>Items used for the grouped and ungrouped list.</summary>
    private static readonly string[] Items = ["one", "two", "three"];

    /// <summary>Checks default scrolling and the grouping trigger without an application style.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task DefaultScrollingFollowsGroupingVirtualization()
    {
        var view = new ListCollectionView(Items);
        var list = new ListBox { ItemsSource = view };
        ItemsLayout.Run(list);
        var viewer = (ScrollViewer)list.Template!.FindName(ViewerName, list)!;
        await Assert.That(viewer.CanContentScroll).IsTrue();
        await Assert.That(viewer.HorizontalScrollBarVisibility).IsEqualTo(ScrollBarVisibility.Auto);
        await Assert.That(viewer.VerticalScrollBarVisibility).IsEqualTo(ScrollBarVisibility.Auto);

        view.GroupDescriptions.Add(new PropertyGroupDescription(string.Empty));
        ItemsLayout.Run(list);
        await Assert.That(viewer.CanContentScroll).IsFalse();
        VirtualizingPanel.SetIsVirtualizingWhenGrouping(list, true);
        ItemsLayout.Run(list);
        await Assert.That(viewer.CanContentScroll).IsTrue();
    }

    /// <summary>Checks the default template and attached scrolling settings.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task DefaultTemplateHostsItemsInConfiguredScrollViewer()
    {
        var list = new ListBox { ItemsSource = new[] { "one", "two", "three" } };
        ScrollViewer.SetCanContentScroll(list, true);
        ScrollViewer.SetVerticalScrollBarVisibility(list, ScrollBarVisibility.Auto);
        ItemsLayout.Run(list);

        var viewer = list.Template?.FindName(ViewerName, list) as ScrollViewer;
        await Assert.That(viewer).IsNotNull();
        await Assert.That(viewer!.CanContentScroll).IsTrue();
        await Assert.That(viewer.VerticalScrollBarVisibility).IsEqualTo(ScrollBarVisibility.Auto);
        await Assert.That(viewer.Content).IsTypeOf<ItemsPresenter>();
        var presenter = (ItemsPresenter)viewer.Content;
        await Assert.That(presenter.TemplatedParent).IsSameReferenceAs(list);
        await Assert.That(System.Windows.Media.VisualTreeHelper.GetChildrenCount(presenter)).IsEqualTo(1);
        var host = (FrameworkElement)System.Windows.Media.VisualTreeHelper.GetChild(presenter, 0);
        await Assert.That(host.Visibility).IsEqualTo(Visibility.Visible);
        await Assert.That(list.ItemContainerGenerator.ContainerFromIndex(0)).IsNotNull();

        list.Template = null;
        ItemsLayout.Run(list);
        await Assert.That(list.ItemContainerGenerator.ContainerFromIndex(0)).IsNotNull();
        list.ClearValue(Control.TemplateProperty);
        ItemsLayout.Run(list);
        var restored = list.Template?.FindName(ViewerName, list) as ScrollViewer;
        await Assert.That(restored).IsNotNull();
        await Assert.That(list.ItemContainerGenerator.ContainerFromIndex(0)).IsNotNull();
    }
}
