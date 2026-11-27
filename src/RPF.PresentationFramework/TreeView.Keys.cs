// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationFramework/System/Windows/Controls/TreeView.cs.
namespace System.Windows.Controls;

/// <content>Keyboard navigation of the tree view: structural line navigation that realizes containers of a virtualizing host, page navigation and scrolling keys.</content>
public partial class TreeView
{
    /// <summary>The distance in device-independent pixels that a header may lie outside the viewport and still count as inside it.</summary>
    private const double PageTolerance = 0.5;

    /// <summary>Tells whether a key is one that scrolls with Control held: the arrows, Home, End, PageUp and PageDown, which are consecutive in the key enumeration.</summary>
    /// <param name="key">The key.</param>
    /// <returns>Whether the key scrolls.</returns>
    private static bool IsScrollKey(Key key) => key is >= Key.PageUp and <= Key.Down;

    /// <summary>Tells whether a key moves along the branches of the selected container: expands, collapses or goes to the parent.</summary>
    /// <param name="current">The selected container, or null.</param>
    /// <param name="key">The key.</param>
    /// <returns>Whether the key is Left or Right and a container is selected.</returns>
    private static bool IsBranchKey(TreeViewItem? current, Key key) => current is not null && key is Key.Left or Key.Right;

    /// <summary>Tells whether a key selects the first container when nothing is selected.</summary>
    /// <param name="key">The key.</param>
    /// <returns>Whether the key is Home, Up, Down, PageUp or PageDown.</returns>
    private static bool SelectsFirstWithoutSelection(Key key) => key is Key.Home or Key.Up or Key.Down or Key.PageUp or Key.PageDown;

    /// <summary>Tells whether a container lies before the edge of the page in the direction of the movement.</summary>
    /// <param name="index">The index of the container among the visible ones, or -1.</param>
    /// <param name="edge">The index of the edge of the page.</param>
    /// <param name="forward">Whether the movement goes toward the end.</param>
    /// <returns>Whether the container is known and not yet at the edge.</returns>
    private static bool IsBeforeEdge(int index, int edge, bool forward) => index >= 0 && (forward ? index < edge : index > edge);

    /// <summary>Scrolls a viewer by a line along an arrow key.</summary>
    /// <param name="scroller">The viewer.</param>
    /// <param name="key">The arrow key.</param>
    /// <param name="invert">Whether the flow direction is right to left, which swaps the horizontal keys.</param>
    private static void ScrollByLine(ScrollViewer scroller, Key key, bool invert)
    {
        if (key == Key.Up)
        {
            scroller.LineUp();
        }
        else if (key == Key.Down)
        {
            scroller.LineDown();
        }
        else if ((key == Key.Left) != invert)
        {
            scroller.LineLeft();
        }
        else
        {
            scroller.LineRight();
        }
    }

    /// <summary>Scrolls a viewer to an end or by a page along Home, End, PageUp or PageDown.</summary>
    /// <param name="scroller">The viewer.</param>
    /// <param name="key">The key.</param>
    private static void ScrollByEdgeOrPage(ScrollViewer scroller, Key key)
    {
        if (key == Key.Home)
        {
            scroller.ScrollToTop();
        }
        else if (key == Key.End)
        {
            scroller.ScrollToBottom();
        }
        else
        {
            ScrollPage(scroller, key == Key.PageDown);
        }
    }

    /// <summary>Scrolls a viewer by a page: vertically when the content is taller than the viewport, horizontally otherwise.</summary>
    /// <param name="scroller">The viewer.</param>
    /// <param name="forward">Whether to scroll toward the end.</param>
    private static void ScrollPage(ScrollViewer scroller, bool forward)
    {
        if (scroller.ExtentHeight <= scroller.ViewportHeight)
        {
            if (forward)
            {
                scroller.PageRight();
            }
            else
            {
                scroller.PageLeft();
            }

            return;
        }

        if (forward)
        {
            scroller.PageDown();
        }
        else
        {
            scroller.PageUp();
        }
    }

    /// <summary>Finds the header at the end of the page that the viewport shows.</summary>
    /// <param name="visible">The realized visible containers in order.</param>
    /// <param name="presenter">The content presenter of the viewer, or null.</param>
    /// <param name="forward">Whether to find the last header of the page instead of the first.</param>
    /// <param name="edge">Receives the index of the header in <paramref name="visible"/>.</param>
    /// <returns>Whether a header lies wholly in the viewport.</returns>
    private static bool TryGetPageEdge(List<TreeViewItem> visible, ScrollContentPresenter? presenter, bool forward, out int edge)
    {
        edge = -1;
        if (presenter is null || presenter.ActualHeight <= 0)
        {
            return false;
        }

        var step = forward ? -1 : 1;
        for (var index = forward ? visible.Count - 1 : 0; index >= 0 && index < visible.Count; index += step)
        {
            if (IsWhollyInViewport(visible[index], presenter))
            {
                edge = index;
                return true;
            }
        }

        return false;
    }

    /// <summary>Tells whether the header of a container lies wholly inside the viewport.</summary>
    /// <param name="item">The container.</param>
    /// <param name="presenter">The content presenter of the viewer.</param>
    /// <returns>Whether the header is inside.</returns>
    private static bool IsWhollyInViewport(TreeViewItem item, ScrollContentPresenter presenter)
    {
        var header = item.HeaderElement;
        if (header.ActualHeight <= 0 || header.TransformToAncestor(presenter) is not { } transform)
        {
            return false;
        }

        var bounds = transform.TransformBounds(new(0, 0, header.ActualWidth, header.ActualHeight));
        return bounds.Top >= -PageTolerance && bounds.Bottom <= presenter.ActualHeight + PageTolerance;
    }

    /// <summary>Gets the container of a child of an items control, realizing it through a virtualizing host when needed.</summary>
    /// <param name="owner">The parent.</param>
    /// <param name="index">The item index.</param>
    /// <returns>The container, or null when the item has none or cannot be navigated to.</returns>
    private static TreeViewItem? ChildAt(ItemsControl owner, int index)
    {
        if (index < 0 || index >= owner.Items.Count)
        {
            return null;
        }

        var element = owner.ItemContainerGenerator.ContainerFromIndex(index) ?? owner.BringItemIndexIntoView(index);
        return element is TreeViewItem { Visibility: Visibility.Visible, IsEnabled: true } child ? child : null;
    }

    /// <summary>Finds the first navigable container of an items control.</summary>
    /// <param name="owner">The parent.</param>
    /// <returns>The container, or null.</returns>
    private static TreeViewItem? FirstChild(ItemsControl owner)
    {
        for (var index = 0; index < owner.Items.Count; index++)
        {
            if (ChildAt(owner, index) is { } child)
            {
                return child;
            }
        }

        return null;
    }

    /// <summary>Finds the last navigable container before an index.</summary>
    /// <param name="owner">The parent.</param>
    /// <param name="end">The exclusive end index.</param>
    /// <returns>The container, or null.</returns>
    private static TreeViewItem? LastChildBefore(ItemsControl owner, int end)
    {
        for (var index = end - 1; index >= 0; index--)
        {
            if (ChildAt(owner, index) is { } child)
            {
                return child;
            }
        }

        return null;
    }

    /// <summary>Gets the last visible descendant of a container, or the container when it is collapsed or has no navigable child.</summary>
    /// <param name="item">The container.</param>
    /// <returns>The last visible container of its subtree.</returns>
    private static TreeViewItem DeepestLast(TreeViewItem item)
    {
        while (item.IsExpanded && LastChildBefore(item, item.Items.Count) is { } child)
        {
            item = child;
        }

        return item;
    }

    /// <summary>Gets the parent items control of a container.</summary>
    /// <param name="item">The container.</param>
    /// <returns>The parent, or null.</returns>
    private static ItemsControl? ParentOf(TreeViewItem item) => item.ParentItemsControl ?? ItemsControlFromItemContainer(item);

    /// <summary>Finds the next navigable sibling of a container.</summary>
    /// <param name="item">The container.</param>
    /// <returns>The sibling, or null when it is the last one.</returns>
    private static TreeViewItem? NextSibling(TreeViewItem item)
    {
        if (ParentOf(item) is not { } parent)
        {
            return null;
        }

        var index = parent.ItemContainerGenerator.IndexFromContainer(item);
        for (var next = index + 1; index >= 0 && next < parent.Items.Count; next++)
        {
            if (ChildAt(parent, next) is { } sibling)
            {
                return sibling;
            }
        }

        return null;
    }

    /// <summary>Finds the container that follows another one in the visible order.</summary>
    /// <param name="item">The container.</param>
    /// <returns>The next container, or null at the end.</returns>
    private static TreeViewItem? NextVisible(TreeViewItem item)
    {
        if (item.IsExpanded && FirstChild(item) is { } first)
        {
            return first;
        }

        for (var node = item; node is not null; node = ParentOf(node) as TreeViewItem)
        {
            if (NextSibling(node) is { } sibling)
            {
                return sibling;
            }
        }

        return null;
    }

    /// <summary>Finds the container that precedes another one in the visible order.</summary>
    /// <param name="item">The container.</param>
    /// <returns>The previous container, or null at the start.</returns>
    private static TreeViewItem? PreviousVisible(TreeViewItem item)
    {
        if (ParentOf(item) is not { } parent)
        {
            return null;
        }

        var index = parent.ItemContainerGenerator.IndexFromContainer(item);
        return index >= 0 && LastChildBefore(parent, index) is { } sibling ? DeepestLast(sibling) : parent as TreeViewItem;
    }

    /// <summary>Handles the keys of the tree view that do not move the selection by line: scrolling with Control, and the expansion of a subtree.</summary>
    /// <param name="current">The selected container.</param>
    /// <param name="e">The key.</param>
    /// <returns>Whether the key was consumed by this method, handled or not.</returns>
    private bool NavigateSpecial(TreeViewItem? current, KeyEventArgs e)
    {
        if ((e.Modifiers & ModifierKeys.Control) != 0)
        {
            var scrolls = IsScrollKey(e.Key);
            e.Handled |= scrolls && HandleScrollKeys(e.Key);
            return scrolls;
        }

        if (e.Key != Key.Multiply)
        {
            return false;
        }

        e.Handled |= current is not null && ExpandSubtree(current);
        return true;
    }

    /// <summary>Scrolls the viewer of the tree view by the key, as the Control key does in WPF.</summary>
    /// <param name="key">The key.</param>
    /// <returns>Whether the tree view has a scroll viewer to scroll.</returns>
    private bool HandleScrollKeys(Key key)
    {
        if (FindScrollHost(out _) is not { } scroller)
        {
            return false;
        }

        if (key is Key.Up or Key.Down or Key.Left or Key.Right)
        {
            ScrollByLine(scroller, key, FlowDirection == FlowDirection.RightToLeft);
        }
        else
        {
            ScrollByEdgeOrPage(scroller, key);
        }

        return true;
    }

    /// <summary>Finds the scroll viewer of the template, the nearest one above the items host that is inside the tree view.</summary>
    /// <param name="presenter">Receives the content presenter of that viewer, or null.</param>
    /// <returns>The viewer, or null when the tree view has none.</returns>
    private ScrollViewer? FindScrollHost(out ScrollContentPresenter? presenter)
    {
        presenter = null;
        DependencyObject? element = ItemsHostPanel;
        while (element is not null && !ReferenceEquals(element, this))
        {
            presenter ??= element as ScrollContentPresenter;
            if (element is ScrollViewer viewer)
            {
                return viewer;
            }

            element = VisualTreeHelper.GetParent(element);
        }

        presenter = null;
        return null;
    }

    /// <summary>Moves by a page from a container, as the page navigation of an items control does.</summary>
    /// <param name="current">The selected container.</param>
    /// <param name="forward">Whether to move toward the end.</param>
    /// <returns>The last (or first) header that fits in the viewport, or one page further when the container is already there.</returns>
    private TreeViewItem NavigateByPage(TreeViewItem current, bool forward)
    {
        var scroller = FindScrollHost(out var presenter);
        var visible = new List<TreeViewItem>();
        AppendVisible(this, visible);
        if (!TryGetPageEdge(visible, presenter, forward, out var edge))
        {
            return EdgeOfTree(forward) ?? current;
        }

        var index = visible.IndexOf(current);
        if (scroller is null || IsBeforeEdge(index, edge, forward))
        {
            return visible[edge];
        }

        // The container is already at the edge of the page: scroll one page and take the edge of the new one.
        var offset = scroller.VerticalOffset;
        ScrollPage(scroller, forward);
        scroller.UpdateLayout();
        if (Math.Abs(scroller.VerticalOffset - offset) <= PageTolerance)
        {
            return EdgeOfTree(forward) ?? current;
        }

        visible.Clear();
        AppendVisible(this, visible);
        return TryGetPageEdge(visible, presenter, forward, out edge) ? visible[edge] : current;
    }

    /// <summary>Gets the last container of the tree, or the first one.</summary>
    /// <param name="last">Whether to take the last container.</param>
    /// <returns>The container, or null for an empty tree.</returns>
    private TreeViewItem? EdgeOfTree(bool last) => last ? LastVisible() : FirstVisible();

    /// <summary>Finds the container that a key other than Home and End selects when a container is selected.</summary>
    /// <param name="current">The selected container.</param>
    /// <param name="key">The key.</param>
    /// <returns>The container to select, or null when the key selects none.</returns>
    private TreeViewItem? FindRelativeTarget(TreeViewItem current, Key key) => key switch
    {
        Key.Down => NextVisible(current) ?? current,
        Key.Up => PreviousVisible(current) ?? current,
        Key.PageUp or Key.PageDown => NavigateByPage(current, key == Key.PageDown),
        Key.Left or Key.Right => NavigateBranch(current, ToLogicalHorizontalKey(key, current.FlowDirection)),
        _ => null,
    };

    /// <summary>Finds the first visible container of the tree.</summary>
    /// <returns>The container, or null for an empty tree.</returns>
    private TreeViewItem? FirstVisible()
    {
        RefreshItemContainers();
        return FirstChild(this);
    }

    /// <summary>Finds the last visible container of the tree.</summary>
    /// <returns>The container, or null for an empty tree.</returns>
    private TreeViewItem? LastVisible()
    {
        RefreshItemContainers();
        return LastChildBefore(this, Items.Count) is { } last ? DeepestLast(last) : null;
    }
}
