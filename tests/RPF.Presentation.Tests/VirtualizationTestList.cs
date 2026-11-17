// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Collections.ObjectModel;

namespace RPF.Presentation.Tests;

/// <summary>A list box shown in a content-scrolling scroll viewer over a virtualizing stack panel, recording its container hooks.</summary>
internal sealed class VirtualizationTestList : ListBox
{
    /// <summary>The length of a container along the stack.</summary>
    internal const double ItemLength = 20;

    /// <summary>The length of a container across the stack.</summary>
    internal const double ItemBreadth = 50;

    /// <summary>The size of the viewport along the stack.</summary>
    internal const double ViewportLength = 200;

    /// <summary>The number of containers that fit in the viewport.</summary>
    internal const int ViewportItems = 10;

    /// <summary>Initializes a new instance of the <see cref="VirtualizationTestList"/> class.</summary>
    /// <param name="count">The number of items.</param>
    /// <param name="orientation">The orientation of the stack.</param>
    /// <param name="scroll">Whether the items are shown in a scroll viewer.</param>
    /// <param name="defaultPanel">Whether the list keeps the items panel it has by default.</param>
    internal VirtualizationTestList(int count, Orientation orientation = Orientation.Vertical, bool scroll = true, bool defaultPanel = false)
    {
        Orientation = orientation;
        for (var index = 0; index < count; index++)
        {
            Source.Add(index);
        }

        if (!defaultPanel)
        {
            var factory = new FrameworkElementFactory(typeof(VirtualizingStackPanel));
            factory.SetValue(VirtualizingStackPanel.OrientationProperty, orientation);
            FrameworkElementFactoryTypeRegistry.Register(typeof(VirtualizingStackPanel));
            ItemsPanel = new(factory);
        }

        ItemTemplate = new() { Factory = static _ => new Border() };
        if (scroll)
        {
            Viewer = new()
            {
                CanContentScroll = true,
                Content = new ItemsPresenter(),
                HorizontalScrollBarVisibility = orientation == Orientation.Horizontal ? ScrollBarVisibility.Visible : ScrollBarVisibility.Disabled,
                VerticalScrollBarVisibility = orientation == Orientation.Vertical ? ScrollBarVisibility.Visible : ScrollBarVisibility.Disabled,
                Template = new(typeof(ScrollViewer)) { Factory = CreatePresenter },
            };
            Template = new(typeof(ListBox)) { Factory = _ => Viewer };
        }
        else
        {
            // The default list box template shows the items in a scroll viewer, as WPF's theme template does.
            Template = new(typeof(ListBox)) { Factory = static _ => new ItemsPresenter() };
        }

        ItemsSource = Source;
    }

    /// <summary>Gets the items.</summary>
    internal ObservableCollection<int> Source { get; } = [];

    /// <summary>Gets the scroll viewer of the template, or null without one.</summary>
    internal ScrollViewer? Viewer { get; }

    /// <summary>Gets the orientation of the stack.</summary>
    internal Orientation Orientation { get; }

    /// <summary>Gets every container created for the list.</summary>
    internal List<ListBoxItem> Created { get; } = [];

    /// <summary>Gets the items containers were prepared for, in order.</summary>
    internal List<object> Prepared { get; } = [];

    /// <summary>Gets the items containers were cleared for, in order.</summary>
    internal List<object> Cleared { get; } = [];

    /// <summary>Gets or sets a function that gives the length of the container of an item, for variable-length scenarios.</summary>
    internal Func<int, double>? LengthOf { get; set; }

    /// <summary>Gets the virtualizing panel that hosts the containers, or null before the first layout.</summary>
    internal VirtualizingStackPanel? Panel => ItemsHostOf(this);

    /// <summary>Lays the list out in the viewport.</summary>
    internal void Layout()
    {
        var size = Orientation == Orientation.Vertical ? new Size(ItemBreadth, ViewportLength) : new Size(ViewportLength, ItemBreadth);
        Measure(size);
        Arrange(new(size));
        UpdateLayout();
    }

    /// <summary>Lays the list out, runs the pending background work and lays it out again.</summary>
    internal void LayoutAndPump()
    {
        Layout();
        Dispatcher.Invoke(static () => { }, DispatcherPriority.ApplicationIdle);
        Layout();
    }

    /// <summary>Counts the realized containers among the items.</summary>
    /// <returns>The number of items with a container.</returns>
    internal int CountRealized()
    {
        var count = 0;
        for (var index = 0; index < Source.Count; index++)
        {
            count += ItemContainerGenerator.ContainerFromIndex(index) is null ? 0 : 1;
        }

        return count;
    }

    /// <summary>Lists the indices of the realized items.</summary>
    /// <returns>The indices.</returns>
    internal List<int> RealizedIndices()
    {
        var indices = new List<int>();
        for (var index = 0; index < Source.Count; index++)
        {
            if (ItemContainerGenerator.ContainerFromIndex(index) is not null)
            {
                indices.Add(index);
            }
        }

        return indices;
    }

    /// <summary>Checks that every realized container represents the item at its index and is a child of the panel.</summary>
    /// <returns>Whether the realized containers are consistent.</returns>
    internal bool RealizedContainersAreConsistent()
    {
        var realized = 0;
        for (var index = 0; index < Source.Count; index++)
        {
            if (ItemContainerGenerator.ContainerFromIndex(index) is not ListBoxItem container)
            {
                continue;
            }

            realized++;
            if (!Equals(ItemContainerGenerator.ItemFromContainer(container), Source[index]) || !ReferenceEquals(VisualTreeHelper.GetParent(container), Panel))
            {
                return false;
            }
        }

        return Panel is { } panel && VisualTreeHelper.GetChildrenCount(panel) == realized;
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
        Prepared.Add(item);
        base.PrepareContainerForItemOverride(element, item);
        var length = LengthOf?.Invoke((int)item) ?? ItemLength;
        var container = (ListBoxItem)element;
        container.Width = Orientation == Orientation.Vertical ? ItemBreadth : length;
        container.Height = Orientation == Orientation.Vertical ? length : ItemBreadth;
    }

    /// <inheritdoc/>
    protected override void ClearContainerForItemOverride(DependencyObject element, object item)
    {
        Cleared.Add(item);
        base.ClearContainerForItemOverride(element, item);
    }

    /// <summary>Finds the items host of a list from its realized containers.</summary>
    /// <param name="list">The list.</param>
    /// <returns>The panel, or null when nothing is realized.</returns>
    private static VirtualizingStackPanel? ItemsHostOf(VirtualizationTestList list)
    {
        for (var index = 0; index < list.Source.Count; index++)
        {
            if (list.ItemContainerGenerator.ContainerFromIndex(index) is { } container)
            {
                return VisualTreeHelper.GetParent(container) as VirtualizingStackPanel;
            }
        }

        return null;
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
