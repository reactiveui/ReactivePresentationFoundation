// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Documents;

namespace RPF.Presentation.Tests;

/// <summary>
/// Verifies that a document viewer lays the pages of a fixed document out as a continuous grid, as WPF's document grid does: the extent covers every page,
/// only the pages in view have page views, and the view modes, the zoom and the page spacing change the rows.
/// </summary>
public sealed class DocumentGridMultiPageTests
{
    /// <summary>The width of a page.</summary>
    private const double PageWidth = 600;

    /// <summary>The height of a page.</summary>
    private const double PageHeight = 200;

    /// <summary>The default space around a page.</summary>
    private const double Spacing = 10;

    /// <summary>The distance between the tops of two rows of default pages.</summary>
    private const double RowStep = PageHeight + Spacing;

    /// <summary>The width and the height of the viewer.</summary>
    private const double HostSize = 600;

    /// <summary>The width of the host of the viewer.</summary>
    private const double HostWidth = 1200;

    /// <summary>The number of layout passes that settle the viewer.</summary>
    private const int LayoutPasses = 8;

    /// <summary>The number of pages of the long document.</summary>
    private const int LongDocument = 30;

    /// <summary>The number of pages of the very long document.</summary>
    private const int VeryLongDocument = 200;

    /// <summary>The most page views that the viewport of the tests can need.</summary>
    private const int MostViewsInView = 6;

    /// <summary>The distance that a measured size may be off.</summary>
    private const double Tolerance = 1.0;

    /// <summary>The percentage that is one.</summary>
    private const double Percent = 100;

    /// <summary>The name of the scroll viewer of the template.</summary>
    private const string ContentHostName = "PART_ContentHost";

    /// <summary>The number of times that the allocation test lays the grid out.</summary>
    private const int Repetitions = 200;

    /// <summary>The number of times that the allocation test lays the grid out before it measures.</summary>
    private const int WarmUps = 20;

    /// <summary>The number of pages of the document of pages of different sizes.</summary>
    private const int MixedDocument = 4;

    /// <summary>The width of the narrow pages.</summary>
    private const double NarrowWidth = 300;

    /// <summary>The height of the tall pages.</summary>
    private const double TallHeight = 400;

    /// <summary>The number of the sixth page.</summary>
    private const int SixthPage = 6;

    /// <summary>The number of the tenth page.</summary>
    private const int TenthPage = 10;

    /// <summary>The zoom of half the size.</summary>
    private const double HalfZoom = 50;

    /// <summary>The space that the test of the spacing uses.</summary>
    private const double WideSpacing = 20;

    /// <summary>The number of pages across for the column tests.</summary>
    private const int TwoColumns = 2;

    /// <summary>The number of pages of the document of the thumbnail test.</summary>
    private const int ThumbnailDocument = 12;

    /// <summary>The smallest zoom of the thumbnail view.</summary>
    private const double SmallestThumbnailZoom = 12.5;

    /// <summary>The number of pages of the short document.</summary>
    private const int ShortDocument = 3;

    /// <summary>The extent of every page of the long document.</summary>
    private const double LongExtent = LongDocument * RowStep;

    /// <summary>Every page of the long document contributes to the extent.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task EveryPageContributesToTheExtent()
    {
        var viewer = CreateViewer(LongDocument, out _);

        await Assert.That(viewer.PageCount).IsEqualTo(LongDocument);
        await Assert.That(viewer.ExtentHeight).IsEqualTo(LongExtent).Within(Tolerance);
        await Assert.That(viewer.ExtentWidth).IsEqualTo(PageWidth + Spacing).Within(Tolerance);
        await Assert.That(viewer.MasterPageNumber).IsEqualTo(1);
        await Assert.That(viewer.CanMoveDown).IsTrue();
        await Assert.That(viewer.CanMoveUp).IsFalse();
    }

    /// <summary>Only the pages that are in view have page views, however long the document is.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task OnlyThePagesInViewHaveViews()
    {
        var viewer = CreateViewer(VeryLongDocument, out _);

        var views = viewer.PageViews;
        await Assert.That(viewer.PageCount).IsEqualTo(VeryLongDocument);
        await Assert.That(views.Count).IsGreaterThan(1);
        await Assert.That(views.Count).IsLessThanOrEqualTo(MostViewsInView);
        for (var i = 0; i < views.Count; i++)
        {
            await Assert.That(views[i].PageNumber).IsEqualTo(i);
        }
    }

    /// <summary>The views follow the vertical offset, and the master page is the first page in view.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task MasterPageFollowsTheVerticalOffset()
    {
        var viewer = CreateViewer(VeryLongDocument, out var host);

        viewer.VerticalOffset = SixthPage * RowStep;
        Layout(host);

        await Assert.That(viewer.VerticalOffset).IsEqualTo(SixthPage * RowStep).Within(Tolerance);
        await Assert.That(viewer.MasterPageNumber).IsEqualTo(SixthPage + 1);
        await Assert.That(viewer.PageViews[0].PageNumber).IsEqualTo(SixthPage);
        await Assert.That(viewer.PageViews.Count).IsLessThanOrEqualTo(MostViewsInView);
    }

    /// <summary>Going to a page scrolls to the row of the page.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task GoToPageScrollsToTheRowOfThePage()
    {
        var viewer = CreateViewer(LongDocument, out var host);

        viewer.GoToPage(TenthPage);
        Layout(host);

        await Assert.That(viewer.VerticalOffset).IsEqualTo((TenthPage - 1) * RowStep).Within(Tolerance);
        await Assert.That(viewer.MasterPageNumber).IsEqualTo(TenthPage);
        await Assert.That(viewer.PageViews[0].PageNumber).IsEqualTo(TenthPage - 1);
    }

    /// <summary>Going to the last page scrolls as far as the extent allows and shows the last page.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task LastPageScrollsToTheEnd()
    {
        var viewer = CreateViewer(LongDocument, out var host);

        viewer.LastPage();
        Layout(host);

        await Assert.That(viewer.VerticalOffset).IsEqualTo(viewer.ExtentHeight - viewer.ViewportHeight).Within(Tolerance);
        await Assert.That(viewer.CanMoveDown).IsFalse();
        await Assert.That(viewer.PageViews[viewer.PageViews.Count - 1].PageNumber).IsEqualTo(LongDocument - 1);
        await Assert.That(viewer.MasterPageNumber).IsLessThanOrEqualTo(LongDocument);
    }

    /// <summary>The next and the previous page step by one row.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task NextAndPreviousPageStepOneRow()
    {
        var viewer = CreateViewer(LongDocument, out var host);

        viewer.NextPage();
        Layout(host);
        await Assert.That(viewer.VerticalOffset).IsEqualTo(RowStep).Within(Tolerance);
        await Assert.That(viewer.MasterPageNumber).IsEqualTo(TwoColumns);

        viewer.PreviousPage();
        Layout(host);
        await Assert.That(viewer.VerticalOffset).IsEqualTo(0.0).Within(Tolerance);
        await Assert.That(viewer.MasterPageNumber).IsEqualTo(1);
    }

    /// <summary>Pages across puts several pages on a row.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task MaxPagesAcrossPutsPagesInColumns()
    {
        var viewer = CreateViewer(LongDocument, out var host);

        viewer.MaxPagesAcross = TwoColumns;
        Layout(host);

        await Assert.That(viewer.ExtentWidth).IsEqualTo(TwoColumns * (PageWidth + Spacing)).Within(Tolerance);
        await Assert.That(viewer.ExtentHeight).IsEqualTo((double)LongDocument / TwoColumns * RowStep).Within(Tolerance);
        await Assert.That(viewer.PageViews.Count % TwoColumns).IsEqualTo(0);
        await Assert.That(viewer.PageViews[0].PageNumber).IsEqualTo(0);
        await Assert.That(viewer.PageViews[1].PageNumber).IsEqualTo(1);
        await Assert.That(viewer.MaxPagesAcross).IsEqualTo(TwoColumns);
    }

    /// <summary>The zoom scales the pages but not the spacing.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ZoomScalesTheExtent()
    {
        var viewer = CreateViewer(LongDocument, out var host);

        viewer.Zoom = HalfZoom;
        Layout(host);

        const double scale = HalfZoom / Percent;
        await Assert.That(viewer.ExtentHeight).IsEqualTo(LongDocument * ((PageHeight * scale) + Spacing)).Within(Tolerance);
        await Assert.That(viewer.ExtentWidth).IsEqualTo((PageWidth * scale) + Spacing).Within(Tolerance);
        await Assert.That(viewer.Zoom).IsEqualTo(HalfZoom);
    }

    /// <summary>The spacing between pages is part of the extent.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task PageSpacingAddsToTheExtent()
    {
        var viewer = CreateViewer(LongDocument, out var host);

        viewer.VerticalPageSpacing = WideSpacing;
        viewer.HorizontalPageSpacing = 0;
        Layout(host);

        await Assert.That(viewer.ExtentHeight).IsEqualTo(LongDocument * (PageHeight + WideSpacing)).Within(Tolerance);
        await Assert.That(viewer.ExtentWidth).IsEqualTo(PageWidth).Within(Tolerance);
    }

    /// <summary>Fitting to the width scales the pages to the width of the viewport.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task FitToWidthFillsTheViewportWidth()
    {
        var viewer = CreateViewer(LongDocument, out var host);

        viewer.FitToWidth();
        Layout(host);

        await Assert.That(viewer.ExtentWidth).IsEqualTo(viewer.ViewportWidth).Within(Tolerance);
        await Assert.That(viewer.Zoom).IsEqualTo((viewer.ViewportWidth - Spacing) / PageWidth * Percent).Within(Tolerance);
    }

    /// <summary>Fitting to the height scales a page to the height of the viewport.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task FitToHeightFillsTheViewportHeight()
    {
        var viewer = CreateViewer(LongDocument, out var host);

        viewer.FitToHeight();
        Layout(host);

        await Assert.That(viewer.ExtentHeight).IsEqualTo(LongDocument * viewer.ViewportHeight).Within(Tolerance * LongDocument);
        await Assert.That(viewer.Zoom).IsEqualTo((viewer.ViewportHeight - Spacing) / PageHeight * Percent).Within(Tolerance);
    }

    /// <summary>Fitting a number of pages across scales them to the width of the viewport.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task FitToMaxPagesAcrossFillsTheViewportWidth()
    {
        var viewer = CreateViewer(LongDocument, out var host);

        viewer.FitToMaxPagesAcross(TwoColumns);
        Layout(host);

        await Assert.That(viewer.MaxPagesAcross).IsEqualTo(TwoColumns);
        await Assert.That(viewer.ExtentWidth).IsEqualTo(viewer.ViewportWidth).Within(Tolerance);
        await Assert.That(viewer.PageViews[0].PageNumber).IsEqualTo(0);
        await Assert.That(viewer.PageViews[1].PageNumber).IsEqualTo(1);
    }

    /// <summary>The thumbnail view shows the pages of a short document together.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ViewThumbnailsShowsPagesTogether()
    {
        var viewer = CreateViewer(ThumbnailDocument, out var host);

        viewer.ViewThumbnails();
        Layout(host);

        await Assert.That(viewer.MaxPagesAcross).IsGreaterThan(1);
        await Assert.That(viewer.Zoom).IsGreaterThanOrEqualTo(SmallestThumbnailZoom);
        await Assert.That(viewer.Zoom).IsLessThan(Percent);
        await Assert.That(viewer.PageViews.Count).IsEqualTo(ThumbnailDocument);
        await Assert.That(viewer.ExtentHeight).IsLessThanOrEqualTo(viewer.ViewportHeight + Tolerance);
    }

    /// <summary>Pages of different sizes make rows of different heights once the pages are loaded.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task PagesOfDifferentSizesChangeTheRows()
    {
        var sizes = new Size[MixedDocument];
        for (var i = 0; i < MixedDocument; i++)
        {
            sizes[i] = i % TwoColumns == 0 ? new(PageWidth, PageHeight) : new(NarrowWidth, TallHeight);
        }

        var viewer = CreateViewer(sizes, out var host);
        await Assert.That(viewer.PageViews[1].DocumentPage.Size).IsEqualTo(sizes[1]);

        viewer.VerticalOffset = viewer.ExtentHeight;
        Layout(host);

        await Assert.That(viewer.PageViews[viewer.PageViews.Count - 1].DocumentPage.Size).IsEqualTo(sizes[MixedDocument - 1]);
        await Assert.That(viewer.ExtentHeight).IsEqualTo((TwoColumns * (PageHeight + Spacing)) + (TwoColumns * (TallHeight + Spacing))).Within(Tolerance);
        await Assert.That(viewer.ExtentWidth).IsEqualTo(PageWidth + Spacing).Within(Tolerance);
    }

    /// <summary>Scrolling through the document never has views for more than the pages in view.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ScrollingKeepsTheViewsToThePagesInView()
    {
        var viewer = CreateViewer(VeryLongDocument, out var host);

        var step = viewer.ViewportHeight;
        for (var offset = 0.0; offset < viewer.ExtentHeight; offset += step)
        {
            viewer.VerticalOffset = offset;
            Layout(host);
            await Assert.That(viewer.PageViews.Count).IsLessThanOrEqualTo(MostViewsInView);
            await Assert.That(viewer.PageViews.Count).IsGreaterThan(0);
        }

        await Assert.That(viewer.PageViews[viewer.PageViews.Count - 1].PageNumber).IsEqualTo(VeryLongDocument - 1);
    }

    /// <summary>A new document starts at its first page.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ANewDocumentStartsAtTheFirstPage()
    {
        var viewer = CreateViewer(LongDocument, out var host);
        viewer.GoToPage(TenthPage);
        Layout(host);

        viewer.Document = CreateDocument(ShortDocument);
        Layout(host);

        await Assert.That(viewer.PageCount).IsEqualTo(ShortDocument);
        await Assert.That(viewer.MasterPageNumber).IsEqualTo(1);
        await Assert.That(viewer.VerticalOffset).IsEqualTo(0.0).Within(Tolerance);
        await Assert.That(viewer.ExtentHeight).IsEqualTo(ShortDocument * RowStep).Within(Tolerance);
        await Assert.That(viewer.PageViews.Count).IsEqualTo(ShortDocument);
    }

    /// <summary>Laying the grid out again when nothing changed allocates no more than laying out an element that has no content, however long the document is.</summary>
    /// <returns>The assertion task.</returns>
    /// <remarks>The test runs alone: a resource dictionary that another test changes makes every element look its resources up again in its next pass.</remarks>
    [Test]
    [NotInParallel]
    public async Task LayoutOfTheGridWithoutChangesAllocatesNoMoreThanAnEmptyElement()
    {
        var viewer = new DocumentViewer { Document = CreateDocument(VeryLongDocument) };
        var host = new Grid { Width = HostWidth, Height = HostSize };
        var reference = new Border();
        _ = host.Children.Add(viewer);
        _ = host.Children.Add(reference);
        Layout(host);
        RemoveHighlights(viewer);
        var scrollViewer = (ScrollViewer?)viewer.Template!.FindName(ContentHostName, viewer);
        var grid = (FrameworkElement)scrollViewer!.Content;
        var size = new Size(viewer.ViewportWidth, viewer.ViewportHeight);
        var rect = new Rect(default, size);
        var gridBytes = MeasureLayOutAllocation(grid, size, rect);
        var referenceBytes = MeasureLayOutAllocation(reference, size, rect);
        await Assert.That(gridBytes).IsLessThanOrEqualTo(referenceBytes);
    }

    /// <summary>Takes the highlight adorners of the pages in view away, because the adorner layer allocates for each adorner whenever the layout completes.</summary>
    /// <param name="viewer">The viewer.</param>
    private static void RemoveHighlights(DocumentViewer viewer)
    {
        foreach (var view in viewer.PageViews)
        {
            if (view.DocumentPage?.Visual is not UIElement page || AdornerLayer.GetAdornerLayer(page) is not { } layer || layer.GetAdorners(page) is not { } adorners)
            {
                continue;
            }

            foreach (var adorner in adorners)
            {
                layer.Remove(adorner);
            }
        }
    }

    /// <summary>Counts the bytes that repeated passes of the layout of an element allocate.</summary>
    /// <param name="element">The element.</param>
    /// <param name="size">The size.</param>
    /// <param name="rect">The final rectangle.</param>
    /// <returns>The allocated bytes.</returns>
    private static long MeasureLayOutAllocation(FrameworkElement element, Size size, Rect rect)
    {
        for (var i = 0; i < WarmUps; i++)
        {
            LayOutGrid(element, size, rect);
        }

        var before = GC.GetAllocatedBytesForCurrentThread();
        for (var i = 0; i < Repetitions; i++)
        {
            LayOutGrid(element, size, rect);
        }

        return GC.GetAllocatedBytesForCurrentThread() - before;
    }

    /// <summary>Lays the grid out as a new pass of the layout does.</summary>
    /// <param name="grid">The grid.</param>
    /// <param name="size">The size.</param>
    /// <param name="rect">The final rectangle.</param>
    private static void LayOutGrid(FrameworkElement grid, Size size, Rect rect)
    {
        grid.InvalidateMeasure();
        grid.Measure(size);
        grid.Arrange(rect);
    }

    /// <summary>Creates a fixed document of pages of the default size.</summary>
    /// <param name="pages">The number of pages.</param>
    /// <returns>The document.</returns>
    private static FixedDocument CreateDocument(int pages)
    {
        var sizes = new Size[pages];
        Array.Fill(sizes, new(PageWidth, PageHeight));
        return CreateDocument(sizes);
    }

    /// <summary>Creates a fixed document.</summary>
    /// <param name="sizes">The size of each page.</param>
    /// <returns>The document.</returns>
    private static FixedDocument CreateDocument(Size[] sizes)
    {
        var document = new FixedDocument();
        for (var i = 0; i < sizes.Length; i++)
        {
            var page = new FixedPage { Width = sizes[i].Width, Height = sizes[i].Height };
            _ = document.Pages.Add(new PageContent { Child = page });
        }

        return document;
    }

    /// <summary>Creates a viewer of a document of pages of the default size and lays it out.</summary>
    /// <param name="pages">The number of pages.</param>
    /// <param name="host">Receives the grid that hosts the viewer.</param>
    /// <returns>The viewer.</returns>
    private static DocumentViewer CreateViewer(int pages, out Grid host)
    {
        var sizes = new Size[pages];
        Array.Fill(sizes, new(PageWidth, PageHeight));
        return CreateViewer(sizes, out host);
    }

    /// <summary>Creates a viewer of a document and lays it out.</summary>
    /// <param name="sizes">The size of each page.</param>
    /// <param name="host">Receives the grid that hosts the viewer.</param>
    /// <returns>The viewer.</returns>
    private static DocumentViewer CreateViewer(Size[] sizes, out Grid host)
    {
        var viewer = new DocumentViewer { Document = CreateDocument(sizes) };
        host = new Grid { Width = HostWidth, Height = HostSize };
        _ = host.Children.Add(new AdornerDecorator { Child = viewer });
        Layout(host);
        return viewer;
    }

    /// <summary>Lays out the grid that hosts a viewer until the layout settles.</summary>
    /// <param name="host">The host.</param>
    private static void Layout(Grid host)
    {
        for (var pass = 0; pass < LayoutPasses; pass++)
        {
            host.InvalidateMeasure();
            host.Measure(new(HostWidth, HostSize));
            host.Arrange(new(0, 0, HostWidth, HostSize));
            host.UpdateLayout();
        }
    }
}
