// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
#if !NATIVE_WPF
using System.Windows.Documents;
using System.Windows.Threading;
using static RPF.Presentation.Tests.FlowDocumentPageViewerStyleTests;
using static RPF.Presentation.Tests.FlowLayoutTestSupport;

namespace RPF.Presentation.Tests;

/// <summary>Verifies that the page viewer gives the paginator its room: page size, zoom, background pagination and the position that stays visible.</summary>
[NotInParallel]
public sealed class FlowDocumentPageViewerReflowTests
{
    /// <summary>The number of paragraphs of the long document.</summary>
    private const int Paragraphs = 80;

    /// <summary>The number of characters of a paragraph.</summary>
    private const int ParagraphLength = 40;

    /// <summary>The zoom that halves the room of the page.</summary>
    private const double DoubleZoom = 200;

    /// <summary>The width that the viewer is made narrower to.</summary>
    private const double NarrowWidth = 260;

    /// <summary>The height that the viewer is made shorter to, which leaves room for fewer lines on a page.</summary>
    private const double ShortHeight = 200;

    /// <summary>The page width of the document of the size test.</summary>
    private const double SetPageWidth = 300;

    /// <summary>The page height of the document of the size test.</summary>
    private const double SetPageHeight = 500;

    /// <summary>The number of the page the position test goes to.</summary>
    private const int ThirdPage = 3;

    /// <summary>The number of times a test lets the dispatcher and the layout run after a change.</summary>
    private const int SettleRounds = 4;

    /// <summary>The factor by which the page size of the paginator shrinks when the zoom doubles.</summary>
    private const double ZoomFactor = 2;

    /// <summary>The distance below which two sizes are the same.</summary>
    private const double SizeTolerance = 1;

    /// <summary>The default width of a page of a flow document.</summary>
    private const double DefaultPageWidth = 816;

    /// <summary>The previous text measurement service.</summary>
    private ITextMeasurer? _previousMeasurer;

    /// <summary>Installs deterministic character measurement.</summary>
    [Before(Test)]
    public void BeforeTest()
    {
        _previousMeasurer = TextServices.Measurer;
        TextServices.Measurer = new CharacterMeasurer();
    }

    /// <summary>Restores the previous text measurement service.</summary>
    [After(Test)]
    public void AfterTest() => TextServices.Measurer = _previousMeasurer;

    /// <summary>The page size of the paginator is the size the page view has, not the default page of 816 pixels.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ThePaginatorGetsTheSizeOfThePageView()
    {
        var viewer = Host(new FlowDocumentPageViewer { Document = CreateDocument() });
        Settle(viewer);

        var size = viewer.Document!.DocumentPaginator.PageSize;
        var view = viewer.PageViews[0];

        await Assert.That(size.Width).IsNotEqualTo(DefaultPageWidth);
        await Assert.That(Math.Abs(view.ActualWidth - size.Width)).IsLessThan(SizeTolerance);
        await Assert.That(Math.Abs(view.ActualHeight - size.Height)).IsLessThan(SizeTolerance);
    }

    /// <summary>Zooming in leaves the page less room, so the page size of the paginator shrinks by the zoom.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ZoomDividesThePageSize()
    {
        var viewer = Host(new FlowDocumentPageViewer { Document = CreateDocument(), MaxZoom = DoubleZoom });
        Settle(viewer);
        var before = viewer.Document!.DocumentPaginator.PageSize;

        viewer.Zoom = DoubleZoom;
        Settle(viewer);
        var after = viewer.Document.DocumentPaginator.PageSize;

        await Assert.That(Math.Abs((after.Width * ZoomFactor) - before.Width)).IsLessThan(SizeTolerance);
        await Assert.That(Math.Abs((after.Height * ZoomFactor) - before.Height)).IsLessThan(SizeTolerance);
    }

    /// <summary>The page width and height of the document are used whatever room the viewer has.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task TheSizeOfTheDocumentIsHonoured()
    {
        var document = CreateDocument();
        document.PageWidth = SetPageWidth;
        document.PageHeight = SetPageHeight;
        var viewer = Host(new FlowDocumentPageViewer { Document = document });
        Settle(viewer);

        var page = viewer.PageViews[0].DocumentPage;

        await Assert.That(page.Size.Width).IsEqualTo(SetPageWidth);
        await Assert.That(page.Size.Height).IsEqualTo(SetPageHeight);
    }

    /// <summary>When the viewer becomes narrower the page that is shown stays until the new page is computed in the background.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ResizingRepaginatesInTheBackground()
    {
        var viewer = Host(new FlowDocumentPageViewer { Document = CreateDocument() });
        Settle(viewer);
        var shown = viewer.PageViews[0].DocumentPage;
        var pages = viewer.PageCount;

        ((Grid)viewer.Parent).Width = NarrowWidth;
        ((Grid)viewer.Parent).Height = ShortHeight;
        Layout(viewer);

        await Assert.That(viewer.PageViews[0].DocumentPage).IsSameReferenceAs(shown);

        Settle(viewer);

        await Assert.That(viewer.PageViews[0].DocumentPage).IsNotSameReferenceAs(shown);
        await Assert.That(viewer.PageCount).IsGreaterThan(pages);
    }

    /// <summary>The content at the top of the page stays on the page that is shown when the viewer is resized.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task TheContentPositionStaysVisibleWhenTheViewerIsResized()
    {
        var document = CreateDocument();
        var viewer = Host(new FlowDocumentPageViewer { Document = document });
        Settle(viewer);
        viewer.GoToPage(ThirdPage);
        Settle(viewer);
        var paginator = (DynamicDocumentPaginator)viewer.Document!.DocumentPaginator;
        var start = paginator.GetPagePosition(viewer.PageViews[0].DocumentPage);

        ((Grid)viewer.Parent).Width = NarrowWidth;
        ((Grid)viewer.Parent).Height = ShortHeight;
        Settle(viewer);

        await Assert.That(viewer.MasterPageNumber).IsNotEqualTo(ThirdPage);
        await Assert.That(viewer.MasterPageNumber - 1).IsEqualTo(paginator.GetPageNumber(start));
    }

    /// <summary>Creates a document of many short paragraphs.</summary>
    /// <returns>The document.</returns>
    private static FlowDocument CreateDocument()
    {
        var document = new FlowDocument { FontSize = FontSize };
        for (var index = 0; index < Paragraphs; index++)
        {
            document.Blocks.Add(new Paragraph(new Run(new string((char)('a' + (index % ParagraphLength)), ParagraphLength))) { Margin = default });
        }

        return document;
    }

    /// <summary>Lets the dispatcher run the background work and lays the viewer out, until the pages and the layout settle.</summary>
    /// <param name="viewer">The viewer.</param>
    private static void Settle(FlowDocumentPageViewer viewer)
    {
        for (var round = 0; round < SettleRounds; round++)
        {
            Layout(viewer);
            var frame = new DispatcherFrame();
            _ = Dispatcher.CurrentDispatcher.BeginInvoke(() => frame.Continue = false, DispatcherPriority.ContextIdle);
            Dispatcher.PushFrame(frame);
        }

        Layout(viewer);
    }
}
#endif
