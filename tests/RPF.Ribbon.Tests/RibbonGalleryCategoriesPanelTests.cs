// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Controls;
using System.Windows.Controls.Ribbon;
using System.Windows.Controls.Ribbon.Primitives;
using System.Windows.Media;

namespace RPF.Ribbon.Tests;

/// <summary>Tests the panel that stacks and scrolls the categories of a gallery.</summary>
public sealed class RibbonGalleryCategoriesPanelTests
{
    /// <summary>The width the panels are laid out in.</summary>
    private const double Width = 190;

    /// <summary>The height the panels are laid out in.</summary>
    private const double Height = 400;

    /// <summary>The height of a block that is scrolled.</summary>
    private const double BlockHeight = 100;

    /// <summary>The height of the viewport of the scrolled panel.</summary>
    private const double ViewportHeight = 150;

    /// <summary>The number of blocks in the scrolled panel.</summary>
    private const int BlockCount = 5;

    /// <summary>The number of categories in the stacked gallery.</summary>
    private const int CategoryCount = 3;

    /// <summary>The number of items of a category.</summary>
    private const int ItemCount = 4;

    /// <summary>The distance a line of scrolling moves by until the heights of the items are known.</summary>
    private const double DefaultLine = 16;

    /// <summary>The height of the gallery that takes the space left over.</summary>
    private const double MenuHeight = 300;

    /// <summary>The name of the property of the star layout manager the panel is registered with.</summary>
    private const string StarLayoutManagerName = "System.Windows.Controls.Ribbon.Primitives.IContainsStarLayoutManager.StarLayoutManager";

    /// <summary>The distance of the block that is scrolled into view from the last block.</summary>
    private const int ScrolledBlockFromEnd = 2;

    /// <summary>The size of a small rectangle.</summary>
    private const double SmallSize = 10;

    /// <summary>The height of an item of the menu that is no gallery.</summary>
    private const double MenuItemHeight = 20;

    /// <summary>Verifies the panel stacks the categories one below the other, each as wide as the panel.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task StacksTheCategories()
    {
        var gallery = RibbonGalleryScene.CreateGallery(ItemCount, ItemCount, ItemCount);
        RibbonGalleryScene.Layout(gallery, Width, Height);
        var panel = RibbonGalleryScene.FindDescendant<RibbonGalleryCategoriesPanel>(gallery);
        var first = RibbonGalleryScene.CategoryAt(gallery, 0);
        var second = RibbonGalleryScene.CategoryAt(gallery, 1);
        var third = RibbonGalleryScene.CategoryAt(gallery, CategoryCount - 1);

        await Assert.That(VisualTreeHelper.GetOffset(first).Y).IsEqualTo(0);
        await Assert.That(VisualTreeHelper.GetOffset(second).Y).IsEqualTo(first.DesiredSize.Height);
        await Assert.That(VisualTreeHelper.GetOffset(third).Y).IsEqualTo(first.DesiredSize.Height + second.DesiredSize.Height);
        await Assert.That(second.RenderSize.Width).IsEqualTo(panel.RenderSize.Width);
        await Assert.That(panel.DesiredSize.Height).IsEqualTo(first.DesiredSize.Height + second.DesiredSize.Height + third.DesiredSize.Height);
    }

    /// <summary>Verifies the panel is the host of the categories of the gallery, and stands in for the gallery in star layout.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task IsTheHostOfTheCategories()
    {
        var gallery = RibbonGalleryScene.CreateGallery(ItemCount);
        RibbonGalleryScene.Layout(gallery, Width, Height);
        var panel = RibbonGalleryScene.FindDescendant<RibbonGalleryCategoriesPanel>(gallery);

        await Assert.That(RibbonGalleryScene.Read<Panel>(gallery, "ItemsHostSite")).IsSameReferenceAs(panel);
        await Assert.That(panel.TargetElement).IsSameReferenceAs(gallery);
        await Assert.That(new RibbonGalleryCategoriesPanel().TargetElement).IsNull();
    }

    /// <summary>Verifies the panel reports no scrolling until a scroll viewer takes it, and always scrolls vertically only.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task ReportsNoScrollingWithoutAScrollViewer()
    {
        var panel = new RibbonGalleryCategoriesPanel();
        var defaults = (panel.ExtentWidth, panel.ExtentHeight, panel.ViewportWidth, panel.ViewportHeight, panel.HorizontalOffset, panel.VerticalOffset);

        panel.CanHorizontallyScroll = true;
        panel.CanVerticallyScroll = false;

        await Assert.That(defaults).IsEqualTo((0.0, 0.0, 0.0, 0.0, 0.0, 0.0));
        await Assert.That(panel.CanHorizontallyScroll).IsFalse();
        await Assert.That(panel.CanVerticallyScroll).IsTrue();
        await Assert.That(panel.ScrollOwner).IsNull();
        await Assert.That(panel.MakeVisible(new Border(), new(0, 0, 1, 1))).IsEqualTo(Rect.Empty);
    }

    /// <summary>Verifies a scroll viewer that scrolls the panel gets the extent and the viewport, and the offsets are limited to the extent.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task ScrollsInTheScrollViewer()
    {
        var (viewer, panel) = CreateScrolledPanel();

        panel.LineDown();
        var line = panel.VerticalOffset;
        panel.PageDown();
        var page = panel.VerticalOffset;
        panel.SetVerticalOffset(BlockHeight * BlockCount);
        var limited = panel.VerticalOffset;
        panel.SetVerticalOffset(-1);
        var floor = panel.VerticalOffset;
        panel.LineUp();

        await Assert.That(panel.ExtentHeight).IsEqualTo(BlockHeight * BlockCount);
        await Assert.That(panel.ViewportHeight).IsEqualTo(ViewportHeight);
        await Assert.That(panel.ScrollOwner).IsSameReferenceAs(viewer);
        await Assert.That(line).IsEqualTo(DefaultLine);
        await Assert.That(page).IsEqualTo(DefaultLine + ViewportHeight);
        await Assert.That(limited).IsEqualTo((BlockHeight * BlockCount) - ViewportHeight);
        await Assert.That(floor).IsEqualTo(0);
        await Assert.That(panel.VerticalOffset).IsEqualTo(0);
    }

    /// <summary>Verifies the wheel scrolls by the number of lines of the system, a line at a time, and the other directions do not scroll.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task MouseWheelScrollsByLines()
    {
        var (_, panel) = CreateScrolledPanel();

        panel.MouseWheelDown();
        var down = panel.VerticalOffset;
        panel.MouseWheelUp();
        var up = panel.VerticalOffset;
        panel.LineRight();
        panel.PageLeft();
        panel.MouseWheelLeft();
        panel.MouseWheelRight();
        panel.LineLeft();
        panel.PageRight();

        await Assert.That(down).IsEqualTo(SystemParameters.WheelScrollLines * DefaultLine);
        await Assert.That(up).IsEqualTo(0);
        await Assert.That(panel.HorizontalOffset).IsEqualTo(0);
    }

    /// <summary>Verifies the panel scrolls a child into view with the least movement, and tells what part of it is visible.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task MakesAChildVisible()
    {
        var (_, panel) = CreateScrolledPanel();
        var fourth = (Border)panel.Children[BlockCount - ScrolledBlockFromEnd];

        var visible = panel.MakeVisible(fourth, new(0, 0, SmallSize, BlockHeight));
        var offset = panel.VerticalOffset;
        var again = panel.MakeVisible(fourth, new(0, 0, SmallSize, SmallSize));

        await Assert.That(offset).IsEqualTo((BlockHeight * (BlockCount - 1)) - ViewportHeight);
        await Assert.That(visible.Height).IsEqualTo(BlockHeight);
        await Assert.That(again.IsEmpty).IsFalse();
        await Assert.That(panel.MakeVisible(fourth, Rect.Empty)).IsEqualTo(Rect.Empty);
    }

    /// <summary>Verifies a gallery in a menu takes the space the other items leave, and the delta of a line of scrolling becomes the average height of its items.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task GalleryInAMenuTakesTheSpaceLeftOver()
    {
        var menuPanel = new RibbonMenuItemsPanel();
        var gallery = RibbonGalleryScene.CreateGallery(ItemCount);
        _ = menuPanel.Children.Add(new Border { Height = MenuItemHeight });
        _ = menuPanel.Children.Add(gallery);

        gallery.UpdateDefaultStyle();
        _ = gallery.ApplyTemplate();
        menuPanel.Measure(new(Width, MenuHeight));
        menuPanel.Arrange(new(0, 0, Width, MenuHeight));
        var panel = RibbonGalleryScene.FindDescendant<RibbonGalleryCategoriesPanel>(gallery);

        await Assert.That(gallery.RenderSize.Height).IsEqualTo(MenuHeight - MenuItemHeight);
        await Assert.That(RibbonGalleryScene.Read<double>(panel, "InternalScrollDelta")).IsEqualTo(RibbonGalleryScene.ItemHeight);
    }

    /// <summary>Verifies an unloaded panel withdraws from the star layout manager, and a loaded one registers again.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task WithdrawsFromTheStarLayoutManagerWhenUnloaded()
    {
        var menuPanel = new RibbonMenuItemsPanel();
        var gallery = RibbonGalleryScene.CreateGallery(ItemCount);
        _ = menuPanel.Children.Add(gallery);
        gallery.UpdateDefaultStyle();
        _ = gallery.ApplyTemplate();
        menuPanel.Measure(new(Width, MenuHeight));
        var panel = RibbonGalleryScene.FindDescendant<RibbonGalleryCategoriesPanel>(gallery);
        var registered = RibbonGalleryScene.ReadExplicit<object>(panel, StarLayoutManagerName);

        panel.RaiseEvent(new(FrameworkElement.UnloadedEvent));
        var unloaded = RibbonGalleryScene.ReadExplicit<object>(panel, StarLayoutManagerName);
        panel.RaiseEvent(new(FrameworkElement.LoadedEvent));
        var loaded = RibbonGalleryScene.ReadExplicit<object>(panel, StarLayoutManagerName);

        await Assert.That(registered).IsSameReferenceAs(menuPanel);
        await Assert.That(unloaded).IsNull();
        await Assert.That(loaded).IsSameReferenceAs(menuPanel);
    }

    /// <summary>Creates a panel with blocks that a scroll viewer scrolls, and lays it out.</summary>
    /// <returns>The scroll viewer and the panel.</returns>
    private static (ScrollViewer Viewer, RibbonGalleryCategoriesPanel Panel) CreateScrolledPanel()
    {
        var panel = new RibbonGalleryCategoriesPanel();
        for (var index = 0; index < BlockCount; index++)
        {
            _ = panel.Children.Add(new Border { Height = BlockHeight });
        }

        var viewer = new ScrollViewer();
        panel.ScrollOwner = viewer;
        panel.Measure(new(Width, ViewportHeight));
        panel.Arrange(new(0, 0, Width, ViewportHeight));
        return (viewer, panel);
    }
}
