// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Controls;
using System.Windows.Controls.Ribbon;
using System.Windows.Controls.Ribbon.Primitives;
using System.Windows.Media;

namespace RPF.Ribbon.Tests;

/// <summary>Tests the panel that lays out the items of a gallery category in columns of one width.</summary>
public sealed class RibbonGalleryItemsPanelTests
{
    /// <summary>The width of the gallery.</summary>
    private const double GalleryWidth = 190;

    /// <summary>The height of the gallery.</summary>
    private const double GalleryHeight = 400;

    /// <summary>The width of an item that is wider than the others.</summary>
    private const double WideItemWidth = 60;

    /// <summary>The height of an item that is higher than the others.</summary>
    private const double TallItemHeight = 30;

    /// <summary>The number of items of the category in most tests.</summary>
    private const int ItemCount = 7;

    /// <summary>The number of columns when the width allows two.</summary>
    private const int TwoColumns = 2;

    /// <summary>The number of columns when the width allows five.</summary>
    private const int FiveColumns = 5;

    /// <summary>Verifies the panel puts as many columns of the width of the widest item as fit, and starts a new row after them.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task ColumnsFitTheWidth()
    {
        var gallery = RibbonGalleryScene.CreateGallery(ItemCount);
        var category = RibbonGalleryScene.CategoryAt(Prepare(gallery), 0);
        var panel = RibbonGalleryScene.FindDescendant<RibbonGalleryItemsPanel>(gallery);
        var viewport = RibbonGalleryScene.FindDescendant<ScrollViewer>(gallery).ViewportWidth;
        var columns = (int)(viewport / RibbonGalleryScene.ItemWidth);
        var rows = (ItemCount + columns - 1) / columns;
        var lastOffset = VisualTreeHelper.GetOffset(RibbonGalleryScene.ItemAt(category, ItemCount - 1));
        var secondRowStart = VisualTreeHelper.GetOffset(RibbonGalleryScene.ItemAt(category, columns));
        var lastColumn = (ItemCount - 1) % columns;
        var lastRow = (ItemCount - 1) / columns;

        await Assert.That(panel).IsNotNull();
        await Assert.That(panel.DesiredSize).IsEqualTo(new(columns * RibbonGalleryScene.ItemWidth, rows * RibbonGalleryScene.ItemHeight));
        await Assert.That(secondRowStart).IsEqualTo(new(0, RibbonGalleryScene.ItemHeight));
        await Assert.That(lastOffset).IsEqualTo(new(lastColumn * RibbonGalleryScene.ItemWidth, lastRow * RibbonGalleryScene.ItemHeight));
    }

    /// <summary>Verifies the maximum number of columns limits the columns, whatever the width is.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task MaximumColumnCountLimitsTheColumns()
    {
        var gallery = RibbonGalleryScene.CreateGallery(ItemCount);
        gallery.MaxColumnCount = TwoColumns;
        var category = RibbonGalleryScene.CategoryAt(Prepare(gallery), 0);

        await Assert.That(VisualTreeHelper.GetOffset(RibbonGalleryScene.ItemAt(category, 1))).IsEqualTo(new(RibbonGalleryScene.ItemWidth, 0));
        await Assert.That(VisualTreeHelper.GetOffset(RibbonGalleryScene.ItemAt(category, TwoColumns))).IsEqualTo(new(0, RibbonGalleryScene.ItemHeight));
    }

    /// <summary>Verifies the minimum number of columns is kept even when the width allows fewer.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task MinimumColumnCountIsKept()
    {
        var gallery = RibbonGalleryScene.CreateGallery(ItemCount);
        gallery.MinColumnCount = FiveColumns;
        RibbonGalleryScene.Layout(gallery, TwoColumns * RibbonGalleryScene.ItemWidth, GalleryHeight);
        var category = RibbonGalleryScene.CategoryAt(gallery, 0);

        await Assert.That(VisualTreeHelper.GetOffset(RibbonGalleryScene.ItemAt(category, FiveColumns - 1))).IsEqualTo(new((FiveColumns - 1) * RibbonGalleryScene.ItemWidth, 0));
        await Assert.That(VisualTreeHelper.GetOffset(RibbonGalleryScene.ItemAt(category, FiveColumns))).IsEqualTo(new(0, RibbonGalleryScene.ItemHeight));
    }

    /// <summary>Verifies a category takes the limits of the columns of its gallery, and a limit of its own wins.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task CategoryTakesTheColumnLimitsOfTheGalleryUnlessItSetsItsOwn()
    {
        var gallery = RibbonGalleryScene.CreateGallery(ItemCount, ItemCount);
        gallery.MaxColumnCount = TwoColumns;
        var own = RibbonGalleryScene.CategoryAt(Prepare(gallery), 1);
        var inherited = RibbonGalleryScene.CategoryAt(gallery, 0).MaxColumnCount;
        own.MaxColumnCount = FiveColumns;
        RibbonGalleryScene.Relayout(gallery, GalleryWidth, GalleryHeight);
        var first = VisualTreeHelper.GetOffset(RibbonGalleryScene.ItemAt(RibbonGalleryScene.CategoryAt(gallery, 0), TwoColumns)).Y;
        var second = VisualTreeHelper.GetOffset(RibbonGalleryScene.ItemAt(own, TwoColumns)).Y;

        await Assert.That(inherited).IsEqualTo(TwoColumns);
        await Assert.That(own.MaxColumnCount).IsEqualTo(FiveColumns);
        await Assert.That(first).IsEqualTo(RibbonGalleryScene.ItemHeight);
        await Assert.That(second).IsEqualTo(0);
    }

    /// <summary>Verifies every column is as wide as the widest item of the gallery, whichever category the item is in.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task ColumnWidthIsSharedByTheCategoriesOfTheGallery()
    {
        var gallery = RibbonGalleryScene.CreateGallery(ItemCount, ItemCount);
        ((RibbonGalleryItem)((RibbonGalleryCategory)gallery.Items[1]).Items[0]).MinWidth = WideItemWidth;
        RibbonGalleryScene.Layout(gallery, GalleryWidth, GalleryHeight);
        var first = RibbonGalleryScene.CategoryAt(gallery, 0);

        await Assert.That(VisualTreeHelper.GetOffset(RibbonGalleryScene.ItemAt(first, 1)).X).IsEqualTo(WideItemWidth);
        await Assert.That(RibbonGalleryScene.ItemAt(first, 1).RenderSize.Width).IsEqualTo(WideItemWidth);
    }

    /// <summary>Verifies a category that is a scope of its own keeps the width of its own widest item.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task CategoryThatIsAScopeOfItsOwnKeepsItsOwnColumnWidth()
    {
        var gallery = RibbonGalleryScene.CreateGallery(ItemCount, ItemCount);
        ((RibbonGalleryCategory)gallery.Items[0]).IsSharedColumnSizeScope = true;
        ((RibbonGalleryItem)((RibbonGalleryCategory)gallery.Items[1]).Items[0]).MinWidth = WideItemWidth;
        RibbonGalleryScene.Layout(gallery, GalleryWidth, GalleryHeight);
        var first = RibbonGalleryScene.CategoryAt(gallery, 0);
        var second = RibbonGalleryScene.CategoryAt(gallery, 1);

        await Assert.That(VisualTreeHelper.GetOffset(RibbonGalleryScene.ItemAt(first, 1)).X).IsEqualTo(RibbonGalleryScene.ItemWidth);
        await Assert.That(VisualTreeHelper.GetOffset(RibbonGalleryScene.ItemAt(second, 1)).X).IsEqualTo(WideItemWidth);
    }

    /// <summary>Verifies a row is as high as its highest item and the panel as high as all the rows.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task RowsAreAsHighAsTheirHighestItem()
    {
        var gallery = RibbonGalleryScene.CreateGallery(ItemCount);
        var category = RibbonGalleryScene.CategoryAt(Prepare(gallery), 0);
        RibbonGalleryScene.ItemAt(category, 1).Height = TallItemHeight;
        RibbonGalleryScene.Relayout(gallery, GalleryWidth, GalleryHeight);
        gallery.UpdateLayout();
        var panel = RibbonGalleryScene.FindDescendant<RibbonGalleryItemsPanel>(gallery);
        var columns = (int)(RibbonGalleryScene.FindDescendant<ScrollViewer>(gallery).ViewportWidth / RibbonGalleryScene.ItemWidth);
        var rows = (ItemCount + columns - 1) / columns;
        var firstRow = VisualTreeHelper.GetOffset(RibbonGalleryScene.ItemAt(category, columns)).Y;

        await Assert.That(firstRow).IsEqualTo(TallItemHeight);
        await Assert.That(panel.DesiredSize.Height).IsEqualTo(TallItemHeight + ((rows - 1) * RibbonGalleryScene.ItemHeight));
        await Assert.That(RibbonGalleryScene.ItemAt(category, 0).RenderSize.Height).IsEqualTo(TallItemHeight);
    }

    /// <summary>Verifies the columns stretch over the width when the gallery asks for it, and the items are as wide as a stretched column.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task ColumnsStretchToFillTheWidth()
    {
        var gallery = RibbonGalleryScene.CreateGallery(ItemCount);
        gallery.ColumnsStretchToFill = true;
        var category = RibbonGalleryScene.CategoryAt(Prepare(gallery), 0);
        var viewport = RibbonGalleryScene.FindDescendant<ScrollViewer>(gallery).ViewportWidth;
        var columns = (int)(viewport / RibbonGalleryScene.ItemWidth);
        var stretched = viewport / columns;
        var second = RibbonGalleryScene.ItemAt(category, 1);

        await Assert.That(VisualTreeHelper.GetOffset(second).X).IsEqualTo(stretched);
        await Assert.That(second.RenderSize.Width).IsEqualTo(stretched);
    }

    /// <summary>Verifies a category that is a scope of its own stretches its columns when it asks for it, whatever the gallery does.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task CategoryStretchesItsOwnColumns()
    {
        var gallery = RibbonGalleryScene.CreateGallery(ItemCount);
        var category = RibbonGalleryScene.CategoryAt(Prepare(gallery), 0);
        category.IsSharedColumnSizeScope = true;
        category.ColumnsStretchToFill = true;
        RibbonGalleryScene.Relayout(gallery, GalleryWidth, GalleryHeight);
        var viewport = RibbonGalleryScene.FindDescendant<ScrollViewer>(gallery).ViewportWidth;
        var stretched = viewport / (int)(viewport / RibbonGalleryScene.ItemWidth);

        await Assert.That(VisualTreeHelper.GetOffset(RibbonGalleryScene.ItemAt(category, 1)).X).IsEqualTo(stretched);
    }

    /// <summary>Verifies the panel has no size without items, and does not arrange anything.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task EmptyPanelNeedsNoSpace()
    {
        var gallery = RibbonGalleryScene.CreateGallery(0);
        var category = RibbonGalleryScene.CategoryAt(Prepare(gallery), 0);
        var panel = RibbonGalleryScene.FindDescendant<RibbonGalleryItemsPanel>(category);

        await Assert.That(panel.DesiredSize).IsEqualTo(default(Size));
        await Assert.That(RibbonGalleryScene.Read<double>(panel, "MaxColumnWidth")).IsEqualTo(0);
    }

    /// <summary>Verifies a panel without gallery does not arrange its children, and measures them as one column of the width of the widest.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task PanelWithoutGalleryMeasuresButDoesNotArrange()
    {
        var panel = new RibbonGalleryItemsPanel();
        for (var index = 0; index < TwoColumns; index++)
        {
            _ = panel.Children.Add(RibbonGalleryScene.CreateItem(0, index));
        }

        panel.Measure(new(GalleryWidth, GalleryHeight));
        panel.Arrange(new(0, 0, GalleryWidth, GalleryHeight));

        await Assert.That(panel.DesiredSize).IsEqualTo(new(TwoColumns * RibbonGalleryScene.ItemWidth, RibbonGalleryScene.ItemHeight));
        await Assert.That(RibbonGalleryScene.ItemAt0(panel).RenderSize).IsEqualTo(default(Size));
    }

    /// <summary>Applies the template of a gallery and lays it out without the headers of its categories.</summary>
    /// <param name="gallery">The gallery.</param>
    /// <returns>The same gallery.</returns>
    private static RibbonGallery Prepare(RibbonGallery gallery)
    {
        RibbonGalleryScene.Layout(gallery, GalleryWidth, GalleryHeight);

        // As in WPF, the scroll viewer takes its viewport from its scroll content presenter after the layout.
        gallery.UpdateLayout();
        return gallery;
    }
}
