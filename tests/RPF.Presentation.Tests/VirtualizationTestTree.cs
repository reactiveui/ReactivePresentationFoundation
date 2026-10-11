// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Data;

namespace RPF.Presentation.Tests;

/// <summary>A tree view with one expanded root item that has many children, shown in a content-scrolling scroll viewer.</summary>
internal sealed class VirtualizationTestTree : TreeView
{
    /// <summary>The length of an item along the stack: the minimum height of a header.</summary>
    internal const double ItemLength = 20;

    /// <summary>The length of the viewport along the stack.</summary>
    internal const double ViewportLength = 200;

    /// <summary>The width of the tree.</summary>
    internal const double Breadth = 80;

    /// <summary>Initializes a new instance of the <see cref="VirtualizationTestTree"/> class.</summary>
    /// <param name="children">The number of children of the root item.</param>
    /// <param name="virtualizing">Whether the tree virtualizes.</param>
    /// <param name="expanded">Whether the root item is expanded.</param>
    internal VirtualizationTestTree(int children, bool virtualizing = true, bool expanded = true)
    {
        var items = new List<int>(children);
        for (var index = 0; index < children; index++)
        {
            items.Add(index);
        }

        var template = new DataTemplate { Factory = static _ => new Border { Height = ItemLength } };
        Root = new() { HeaderTemplate = template, Header = "root", ItemTemplate = template, ItemsSource = items, IsExpanded = expanded };
        SetValue(VirtualizingPanel.IsVirtualizingProperty, virtualizing);
        Viewer = new()
        {
            CanContentScroll = true,
            Content = new ItemsPresenter(),
            HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled,
            VerticalScrollBarVisibility = ScrollBarVisibility.Visible,
            Template = new(typeof(ScrollViewer)) { Factory = CreatePresenter },
        };
        Template = new(typeof(TreeView)) { Factory = _ => Viewer };
        _ = Items.Add(Root);
        ChildCount = children;
    }

    /// <summary>Gets the root item.</summary>
    internal TreeViewItem Root { get; }

    /// <summary>Gets the scroll viewer of the template.</summary>
    internal ScrollViewer Viewer { get; }

    /// <summary>Gets the number of children of the root item.</summary>
    internal int ChildCount { get; }

    /// <summary>Lays the tree out in the viewport.</summary>
    internal void Layout()
    {
        Measure(new(Breadth, ViewportLength));
        Arrange(new(0, 0, Breadth, ViewportLength));
        UpdateLayout();
    }

    /// <summary>Lays the tree out, runs the pending background work and lays it out again.</summary>
    internal void LayoutAndPump()
    {
        Layout();
        Dispatcher.Invoke(static () => { }, DispatcherPriority.ApplicationIdle);
        Layout();
    }

    /// <summary>Lists the indices of the children of the root item that have a container.</summary>
    /// <returns>The indices.</returns>
    internal List<int> RealizedChildren()
    {
        var indices = new List<int>();
        for (var index = 0; index < ChildCount; index++)
        {
            if (Root.ItemContainerGenerator.ContainerFromIndex(index) is not null)
            {
                indices.Add(index);
            }
        }

        return indices;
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
