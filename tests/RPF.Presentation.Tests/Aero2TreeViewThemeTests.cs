// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
#if !NATIVE_WPF
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;
using ShapePath = System.Windows.Shapes.Path;

namespace RPF.Presentation.Tests;

/// <summary>
/// Checks the theme styles of <see cref="TreeView"/> and <see cref="TreeViewItem"/> from the Aero2 theme dictionary: the template trees, the
/// values the styles set, the virtualizing trigger, the triggers of the templates and the toggle button that expands an item.
/// </summary>
[NotInParallel]
public sealed class Aero2TreeViewThemeTests
{
    /// <summary>The side of the content of the probes.</summary>
    private const double ContentSize = 20;

    /// <summary>The side of the toggle button that expands an item.</summary>
    private const double ToggleSize = 16;

    /// <summary>The minimum width of the first column of an item.</summary>
    private const double ToggleColumn = 19;

    /// <summary>The side of the button that takes the focus away from the tree view.</summary>
    private const double ProbeSize = 10;

    /// <summary>The border of a tree view.</summary>
    private const string TreeBorder = "#FF828790";

    /// <summary>The stroke of the triangle of a collapsed item.</summary>
    private const string TriangleStroke = "#FF818181";

    /// <summary>The fill of the triangle of a collapsed item.</summary>
    private const string TriangleFill = "#FFFFFFFF";

    /// <summary>The stroke of the triangle under the mouse.</summary>
    private const string MouseOverStroke = "#FF27C7F7";

    /// <summary>The fill of the triangle under the mouse.</summary>
    private const string MouseOverFill = "#FFCCEEFB";

    /// <summary>The stroke of the triangle of an expanded item.</summary>
    private const string CheckedStroke = "#FF262626";

    /// <summary>The fill of the triangle of an expanded item.</summary>
    private const string CheckedFill = "#FF595959";

    /// <summary>The stroke of the triangle of an expanded item under the mouse.</summary>
    private const string CheckedMouseOverStroke = "#FF1CC4F7";

    /// <summary>The fill of the triangle of an expanded item under the mouse.</summary>
    private const string CheckedMouseOverFill = "#FF82DFFB";

    /// <summary>The angle of the triangle of a collapsed item.</summary>
    private const double CollapsedAngle = 135;

    /// <summary>The angle of the triangle of an expanded item.</summary>
    private const double ExpandedAngle = 180;

    /// <summary>The name of the toggle button of an item.</summary>
    private const string ExpanderName = nameof(Expander);

    /// <summary>The number of rows of the grid of an item and the number of columns an items presenter spans.</summary>
    private const int Two = 2;

    /// <summary>The number of children of the grid of an item.</summary>
    private const int ItemChildCount = 3;

    /// <summary>A tree view has a border around a scroll viewer that holds the items presenter, from the theme template.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task TreeViewTemplateIsABorderAroundAScrollViewerOfTheItems()
    {
        var tree = CreateTree();
        var border = (Border)VisualTreeHelper.GetChild(tree, 0);
        var viewer = (ScrollViewer)border.Child;

        await Assert.That(DependencyPropertyHelper.GetValueSource(tree, Control.TemplateProperty).BaseValueSource).IsEqualTo(BaseValueSource.DefaultStyle);
        await Assert.That(border.Name).IsEqualTo("Bd");
        await Assert.That(border.SnapsToDevicePixels).IsTrue();
        await Assert.That(Aero2ButtonThemeTests.ColorOf(border.BorderBrush)).IsEqualTo(TreeBorder);
        await Assert.That(border.BorderThickness).IsEqualTo(new(1));
        await Assert.That(viewer.Name).IsEqualTo("_tv_scrollviewer_");
        await Assert.That(viewer.Focusable).IsFalse();
        await Assert.That(viewer.CanContentScroll).IsFalse();
        await Assert.That(viewer.Padding).IsEqualTo(new(1));
        await Assert.That(viewer.Background).IsSameReferenceAs(tree.Background);
        await Assert.That(viewer.Content).IsTypeOf<ItemsPresenter>();
        await Assert.That(((ItemsPresenter)viewer.Content).TemplatedParent).IsSameReferenceAs(tree);
    }

    /// <summary>The style gives the tree view its colors, the scrolling settings and the centered content alignment.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task TreeViewStyleSetsTheThemeValues()
    {
        var tree = CreateTree();
        var viewer = ThemeTemplateTree.FindDescendant<ScrollViewer>(tree)!;

        await Assert.That(tree.Background).IsSameReferenceAs(SystemColors.WindowBrush);
        await Assert.That(Aero2ButtonThemeTests.ColorOf(tree.BorderBrush)).IsEqualTo(TreeBorder);
        await Assert.That(tree.BorderThickness).IsEqualTo(new(1));
        await Assert.That(tree.Padding).IsEqualTo(new(1));
        await Assert.That(tree.Foreground).IsSameReferenceAs(SystemColors.ControlTextBrush);
        await Assert.That(ScrollViewer.GetHorizontalScrollBarVisibility(tree)).IsEqualTo(ScrollBarVisibility.Auto);
        await Assert.That(ScrollViewer.GetVerticalScrollBarVisibility(tree)).IsEqualTo(ScrollBarVisibility.Auto);
        await Assert.That(ScrollViewer.GetPanningMode(tree)).IsEqualTo(PanningMode.Both);
        await Assert.That(Stylus.GetIsFlicksEnabled(tree)).IsFalse();
        await Assert.That(tree.VerticalContentAlignment).IsEqualTo(VerticalAlignment.Center);
        await Assert.That(viewer.HorizontalScrollBarVisibility).IsEqualTo(ScrollBarVisibility.Auto);
        await Assert.That(viewer.VerticalScrollBarVisibility).IsEqualTo(ScrollBarVisibility.Auto);
    }

    /// <summary>A disabled tree view has the control color of the system as its background; enabling it restores the window color.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task DisabledTreeViewHasTheControlBrush()
    {
        var tree = CreateTree();
        var viewer = ThemeTemplateTree.FindDescendant<ScrollViewer>(tree)!;
        var border = Aero2ButtonThemeTests.Part<Border>(tree, "Bd");
        tree.IsEnabled = false;
        var disabled = (Border: border.Background, Viewer: viewer.Background);
        tree.IsEnabled = true;

        await Assert.That(disabled.Border).IsSameReferenceAs(SystemColors.ControlBrush);
        await Assert.That(disabled.Viewer).IsSameReferenceAs(SystemColors.WindowBrush);
        await Assert.That(border.Background).IsNull();
    }

    /// <summary>A tree view that virtualizes its items has a virtualizing stack panel and scrolls by item; turning virtualization off restores the plain stack panel.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task VirtualizingTreeViewHasAVirtualizingPanelAndScrollsByContent()
    {
        var tree = CreateTree();
        var viewer = ThemeTemplateTree.FindDescendant<ScrollViewer>(tree)!;
        var plain = (ThemeTemplateTree.ItemsHost(tree).GetType(), viewer.CanContentScroll);
        VirtualizingPanel.SetIsVirtualizing(tree, true);
        ItemsLayout.Run(tree);
        var virtualizing = (ThemeTemplateTree.ItemsHost(tree).GetType(), viewer.CanContentScroll);
        VirtualizingPanel.SetIsVirtualizing(tree, false);
        ItemsLayout.Run(tree);
        var restored = (ThemeTemplateTree.ItemsHost(tree).GetType(), viewer.CanContentScroll);

        await Assert.That(plain).IsEqualTo((typeof(StackPanel), false));
        await Assert.That(virtualizing).IsEqualTo((typeof(VirtualizingStackPanel), true));
        await Assert.That(restored).IsEqualTo((typeof(StackPanel), false));
    }

    /// <summary>A tree view item has a grid of the toggle button, the border of the header and the items presenter, from the theme template.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task ItemTemplateIsAGridOfToggleHeaderAndItems()
    {
        var (_, item, header) = CreateTreeWithChild();
        var grid = (Grid)VisualTreeHelper.GetChild(item, 0);
        var toggle = (ToggleButton)VisualTreeHelper.GetChild(grid, 0);
        var border = (Border)VisualTreeHelper.GetChild(grid, 1);
        var presenter = (ContentPresenter)border.Child;
        var items = (ItemsPresenter)VisualTreeHelper.GetChild(grid, Two);

        await Assert.That(DependencyPropertyHelper.GetValueSource(item, Control.TemplateProperty).BaseValueSource).IsEqualTo(BaseValueSource.DefaultStyle);
        await Assert.That(VisualTreeHelper.GetChildrenCount(grid)).IsEqualTo(ItemChildCount);
        await Assert.That(toggle.Name).IsEqualTo(ExpanderName);
        await Assert.That(toggle.Focusable).IsFalse();
        await Assert.That(toggle.ClickMode).IsEqualTo(ClickMode.Press);
        await Assert.That((toggle.Width, toggle.Height)).IsEqualTo((ToggleSize, ToggleSize));
        await Assert.That(border.Name).IsEqualTo("Bd");
        await Assert.That(Grid.GetColumn(border)).IsEqualTo(1);
        await Assert.That(border.SnapsToDevicePixels).IsTrue();
        await Assert.That(border.Padding).IsEqualTo(new(1, 0, 0, 0));
        await Assert.That(presenter.Name).IsEqualTo("PART_Header");
        await Assert.That(presenter.ContentSource).IsEqualTo("Header");
        await Assert.That(presenter.Content).IsSameReferenceAs(header);
        await Assert.That(items.Name).IsEqualTo("ItemsHost");
        await Assert.That((Grid.GetRow(items), Grid.GetColumn(items), Grid.GetColumnSpan(items))).IsEqualTo((1, 1, Two));
        await Assert.That(grid.ColumnDefinitions.Count).IsEqualTo(ItemChildCount);
        await Assert.That(grid.ColumnDefinitions[0].MinWidth).IsEqualTo(ToggleColumn);
        await Assert.That(grid.RowDefinitions.Count).IsEqualTo(Two);
        await Assert.That(item.TranslatePoint(default, item)).IsEqualTo(new(0, 0));
        await Assert.That(header.TranslatePoint(default, item).X).IsEqualTo(ToggleColumn + 1);
    }

    /// <summary>The style gives a tree view item a transparent background, the control text color and the alignments of its parent.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task ItemStyleSetsTheThemeValues()
    {
        var (tree, item, _) = CreateTreeWithChild();
        tree.HorizontalContentAlignment = HorizontalAlignment.Right;
        ItemsLayout.Run(tree);

        await Assert.That(item.Background).IsSameReferenceAs(Brushes.Transparent);
        await Assert.That(item.Padding).IsEqualTo(new(1, 0, 0, 0));
        await Assert.That(item.Foreground).IsSameReferenceAs(SystemColors.ControlTextBrush);
        await Assert.That(item.HorizontalContentAlignment).IsEqualTo(HorizontalAlignment.Right);
        await Assert.That(item.VerticalContentAlignment).IsEqualTo(VerticalAlignment.Center);
        await Assert.That(item.IsTabStop).IsFalse();
    }

    /// <summary>Pressing the toggle button of an item expands it, which shows its items; pressing again collapses it.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task TogglingExpandsAndCollapsesTheItem()
    {
        var (tree, item, _) = CreateTreeWithChild();
        _ = item.Items.Add(new TreeViewItem());
        ItemsLayout.Run(tree);
        var toggle = Aero2ButtonThemeTests.Part<ToggleButton>(item, ExpanderName);
        var items = Aero2ButtonThemeTests.Part<ItemsPresenter>(item, "ItemsHost");
        var collapsed = (item.IsExpanded, toggle.IsChecked, items.Visibility);
        toggle.DispatchPointerPressed(new(1, 1));
        toggle.DispatchPointerReleased(new(1, 1));
        ItemsLayout.Run(tree);
        var expanded = (item.IsExpanded, toggle.IsChecked, items.Visibility);
        item.IsExpanded = false;
        var again = (toggle.IsChecked, items.Visibility);

        await Assert.That(collapsed).IsEqualTo((false, (bool?)false, Visibility.Collapsed));
        await Assert.That(expanded).IsEqualTo((true, (bool?)true, Visibility.Visible));
        await Assert.That(again).IsEqualTo(((bool?)false, Visibility.Collapsed));
    }

    /// <summary>An item without items hides its toggle button but keeps its place.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task ItemWithoutItemsHidesTheToggle()
    {
        var (_, item, _) = CreateTreeWithChild();
        var toggle = Aero2ButtonThemeTests.Part<ToggleButton>(item, ExpanderName);
        var leaf = new TreeViewItem { Header = new Border { Width = ContentSize, Height = ContentSize } };
        _ = item.Items.Add(leaf);
        item.IsExpanded = true;
        ItemsLayout.Run(item);
        var withItems = toggle.Visibility;
        var leafToggle = Aero2ButtonThemeTests.Part<ToggleButton>(leaf, ExpanderName);
        var hidden = leafToggle.Visibility;

        await Assert.That(withItems).IsEqualTo(Visibility.Visible);
        await Assert.That(hidden).IsEqualTo(Visibility.Hidden);
    }

    /// <summary>The triangle of the toggle button has the brushes and the angle of its state: collapsed, under the mouse, expanded and both.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task ToggleTriangleFollowsTheStateOfTheItem()
    {
        var (tree, item, _) = CreateTreeWithChild();
        _ = item.Items.Add(new TreeViewItem());
        ItemsLayout.Run(tree);
        var toggle = Aero2ButtonThemeTests.Part<ToggleButton>(item, ExpanderName);
        var path = Aero2ButtonThemeTests.Part<ShapePath>(toggle, "ExpandPath");
        var normal = Describe(path);
        toggle.DispatchPointerMoved(new(1, 1));
        var hover = Describe(path);
        item.IsExpanded = true;
        ItemsLayout.Run(tree);
        var expandedHover = Describe(path);
        toggle.DispatchPointerExited(new(-1, -1));
        new StackPanel().DispatchPointerMoved(new(1, 1));
        var expanded = Describe(path);

        await Assert.That(normal).IsEqualTo((TriangleFill, TriangleStroke, CollapsedAngle));
        await Assert.That(hover).IsEqualTo((MouseOverFill, MouseOverStroke, CollapsedAngle));
        await Assert.That(expandedHover).IsEqualTo((CheckedMouseOverFill, CheckedMouseOverStroke, ExpandedAngle));
        await Assert.That(expanded).IsEqualTo((CheckedFill, CheckedStroke, ExpandedAngle));
    }

    /// <summary>A selected item whose tree view has no keyboard focus has the inactive selection brush and text color of the system.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task SelectedItemOfAnInactiveSelectionHasTheInactiveBrushes()
    {
        var (_, item, _) = CreateTreeWithChild();
        var border = Aero2ButtonThemeTests.Part<Border>(item, "Bd");
        item.IsSelected = true;

        await Assert.That(item.IsSelectionActive).IsFalse();
        await Assert.That(border.Background).IsSameReferenceAs(SystemColors.InactiveSelectionHighlightBrush);
        await Assert.That(item.Foreground).IsSameReferenceAs(SystemColors.InactiveSelectionHighlightTextBrush);
    }

    /// <summary>A selected item of a tree view that has the keyboard focus has the highlight brush and text color of the system; losing the focus makes them inactive.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task SelectedItemOfAnActiveSelectionHasTheHighlightBrushes()
    {
        var result = await PopupTests.OnUiThread(static unusedFactory =>
        {
            var (tree, item, _) = CreateTreeWithChild(false);
            var other = new Button { Width = ProbeSize, Height = ProbeSize };
            var panel = new StackPanel();
            _ = panel.Children.Add(tree);
            _ = panel.Children.Add(other);
            var owner = new Window { Content = panel };
            owner.Show();
            ItemsLayout.Run(tree);
            var border = Aero2ButtonThemeTests.Part<Border>(item, "Bd");
            item.IsSelected = true;
            var focused = item.Focus();
            var active = (item.IsSelectionActive, ReferenceEquals(border.Background, SystemColors.HighlightBrush), ReferenceEquals(item.Foreground, SystemColors.HighlightTextBrush));
            var moved = other.Focus();
            var inactive = (item.IsSelectionActive, ReferenceEquals(border.Background, SystemColors.InactiveSelectionHighlightBrush));
            owner.Close();
            return (focused, active, moved, inactive);
        });

        await Assert.That(result.focused).IsTrue();
        await Assert.That(result.active).IsEqualTo((true, true, true));
        await Assert.That(result.moved).IsTrue();
        await Assert.That(result.inactive).IsEqualTo((false, true));
    }

    /// <summary>A disabled item has the gray text color of the system; enabling it restores the text color.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task DisabledItemHasTheGrayTextBrush()
    {
        var (_, item, _) = CreateTreeWithChild();
        item.IsEnabled = false;
        var disabled = item.Foreground;
        item.IsEnabled = true;

        await Assert.That(disabled).IsSameReferenceAs(SystemColors.GrayTextBrush);
        await Assert.That(item.Foreground).IsSameReferenceAs(SystemColors.ControlTextBrush);
    }

    /// <summary>The tree view and its item draw only what the borders of their templates draw: the tree border and the selection background of the item.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task TreeViewAndItemRenderTheBordersOfTheirTemplates()
    {
        var (tree, item, _) = CreateTreeWithChild();
        var box = Aero2ButtonThemeTests.Part<Border>(tree, "Bd");
        var header = Aero2ButtonThemeTests.Part<Border>(item, "Bd");
        using var own = new DrawingRecorder();
        tree.RenderDrawing(own);
        item.RenderDrawing(own);
        var normalBox = Aero2ButtonThemeTests.Record(box);
        var normalHeader = Aero2ButtonThemeTests.Record(header);
        item.IsSelected = true;
        var selectedHeader = Aero2ButtonThemeTests.Record(header);

        await Assert.That(own.Commands.Count).IsEqualTo(0);
        await Assert.That((normalBox.Pen, normalBox.Thickness)).IsEqualTo((TreeBorder, 1.0));
        await Assert.That(normalHeader.Background).IsEqualTo(Aero2ButtonThemeTests.ColorOf(Brushes.Transparent));
        await Assert.That(selectedHeader.Background).IsEqualTo(Aero2ButtonThemeTests.ColorOf(SystemColors.InactiveSelectionHighlightBrush));
    }

    /// <summary>Describes the fill, the stroke and the rotation of the triangle of a toggle button.</summary>
    /// <param name="path">The triangle.</param>
    /// <returns>The colors and the angle.</returns>
    private static (string? Fill, string? Stroke, double Angle) Describe(ShapePath path) =>
        (Aero2ButtonThemeTests.ColorOf(path.Fill), Aero2ButtonThemeTests.ColorOf(path.Stroke), ((RotateTransform)path.RenderTransform).Angle);

    /// <summary>Creates a tree view with one item, hosted in a panel and laid out.</summary>
    /// <returns>The tree view.</returns>
    private static TreeView CreateTree()
    {
        var tree = new TreeView();
        _ = tree.Items.Add(new TreeViewItem { Header = new Border { Width = ContentSize, Height = ContentSize } });
        _ = new StackPanel().Children.Add(tree);
        ItemsLayout.Run(tree);
        return tree;
    }

    /// <summary>Creates a tree view with one item and its header, hosted in a panel and laid out.</summary>
    /// <param name="hosted">Whether the tree view is put in a panel and laid out.</param>
    /// <returns>The tree view, the item and the header.</returns>
    private static (TreeView Tree, TreeViewItem Item, Border Header) CreateTreeWithChild(bool hosted = true)
    {
        var header = new Border { Width = ContentSize, Height = ContentSize };
        var item = new TreeViewItem { Header = header };
        var tree = new TreeView();
        _ = tree.Items.Add(item);
        if (hosted)
        {
            _ = new StackPanel().Children.Add(tree);
            ItemsLayout.Run(tree);
        }

        return (tree, item, header);
    }
}
#endif
