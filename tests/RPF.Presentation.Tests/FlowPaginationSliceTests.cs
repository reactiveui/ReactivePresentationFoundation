// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Documents;
using System.Windows.Threading;
using static RPF.Presentation.Tests.FlowLayoutTestSupport;
using static RPF.Presentation.Tests.FlowPageTestSupport;

namespace RPF.Presentation.Tests;

/// <summary>Verifies that asynchronous pagination works in slices of time that let the dispatcher run other work, and that it gives the pages of the synchronous pagination.</summary>
[NotInParallel]
public sealed class FlowPaginationSliceTests
{
    /// <summary>The number of paragraphs of the long document.</summary>
    private const int Paragraphs = 40;

    /// <summary>The number of lines of a paragraph of the long document.</summary>
    private const int ParagraphLines = 2;

    /// <summary>The number of paragraphs that a change adds.</summary>
    private const int AddedParagraphs = 12;

    /// <summary>The least number of slices the pagination of the long document takes when a slice lasts no time: the start, the layout of each block and the end.</summary>
    private const int ManySlices = 10;

    /// <summary>The number of the page that the page request asks for.</summary>
    private const int RequestedPage = 2;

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

    /// <summary>The pagination of an asynchronous request takes many slices, other work at the same priority runs between them, and the page count is that of the synchronous pagination.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task AsynchronousPaginationRunsInSlices()
    {
        var paginator = SlicedPaginator(LongDocument());
        var expected = Paginate(LongDocument(), HundredWide, FourLinePage).PageCount;
        var completed = false;
        var sawUnfinished = false;
        var frame = new DispatcherFrame();
        paginator.ComputePageCountCompleted += (_, _) =>
        {
            completed = true;
            frame.Continue = false;
        };

        paginator.ComputePageCountAsync(new());
        _ = Dispatcher.CurrentDispatcher.BeginInvoke(() => sawUnfinished = !completed, DispatcherPriority.Background);
        Dispatcher.PushFrame(frame);

        await Assert.That(completed).IsTrue();
        await Assert.That(sawUnfinished).IsTrue();
        await Assert.That(FlowInternals.GetSliceCount(paginator)).IsGreaterThanOrEqualTo(ManySlices);
        await Assert.That(paginator.PageCount).IsEqualTo(expected);
    }

    /// <summary>A page that is requested asynchronously shows what the same page of the synchronous pagination shows.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task AsynchronousPagesShowTheTextOfSynchronousPages()
    {
        var paginator = SlicedPaginator(LongDocument());
        var synchronous = PageText(Paginate(LongDocument(), HundredWide, FourLinePage), RequestedPage);
        var frame = new DispatcherFrame();
        DocumentPage? received = null;
        paginator.GetPageCompleted += (_, e) =>
        {
            received = e.DocumentPage;
            frame.Continue = false;
        };

        paginator.GetPageAsync(RequestedPage, new());
        Dispatcher.PushFrame(frame);

        await Assert.That(received).IsNotNull();
        var builder = new System.Text.StringBuilder();
        foreach (var column in ColumnsOf(received!))
        {
            _ = builder.Append(ColumnText(column));
        }

        await Assert.That(builder.ToString()).IsEqualTo(synchronous);
    }

    /// <summary>A change of the document while the pagination is under way starts it again for the new document.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task AChangeDuringSlicedPaginationRestartsIt()
    {
        var document = LongDocument();
        var paginator = SlicedPaginator(document);
        var frame = new DispatcherFrame();
        paginator.ComputePageCountCompleted += (_, _) => frame.Continue = false;
        paginator.ComputePageCountAsync(new());
        _ = Dispatcher.CurrentDispatcher.BeginInvoke(
            () =>
            {
                for (var index = 0; index < AddedParagraphs; index++)
                {
                    document.Blocks.Add(LinesParagraph(1, 'q'));
                }
            },
            DispatcherPriority.Background);
        Dispatcher.PushFrame(frame);

        var expected = LongDocument();
        for (var index = 0; index < AddedParagraphs; index++)
        {
            expected.Blocks.Add(LinesParagraph(1, 'q'));
        }

        await Assert.That(paginator.PageCount).IsEqualTo(Paginate(expected, HundredWide, FourLinePage).PageCount);
    }

    /// <summary>A document whose only block is a section is laid out in many slices, not in one, and the pages are those of the synchronous pagination.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ASectionIsLaidOutInSlices()
    {
        var paginator = SlicedPaginator(SectionDocument());
        var expected = Paginate(SectionDocument(), HundredWide, FourLinePage);
        var frame = new DispatcherFrame();
        paginator.ComputePageCountCompleted += (_, _) => frame.Continue = false;

        paginator.ComputePageCountAsync(new());
        Dispatcher.PushFrame(frame);

        await Assert.That(FlowInternals.GetSliceCount(paginator)).IsGreaterThanOrEqualTo(ManySlices);
        await Assert.That(paginator.PageCount).IsEqualTo(expected.PageCount);
        await Assert.That(PageText(paginator, RequestedPage)).IsEqualTo(PageText(expected, RequestedPage));
    }

    /// <summary>A list of many items is laid out in many slices, and its pages are those of the synchronous pagination, markers included.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task AListIsLaidOutInSlices()
    {
        var paginator = SlicedPaginator(ListDocument());
        var expected = Paginate(ListDocument(), HundredWide, FourLinePage);
        var frame = new DispatcherFrame();
        paginator.ComputePageCountCompleted += (_, _) => frame.Continue = false;

        paginator.ComputePageCountAsync(new());
        Dispatcher.PushFrame(frame);

        await Assert.That(FlowInternals.GetSliceCount(paginator)).IsGreaterThanOrEqualTo(ManySlices);
        await Assert.That(paginator.PageCount).IsEqualTo(expected.PageCount);
        await Assert.That(PageText(paginator, RequestedPage)).IsEqualTo(PageText(expected, RequestedPage));
    }

    /// <summary>Gets the paginator of a document with slices that last no time, so that every piece of work is a slice of its own.</summary>
    /// <param name="document">The document.</param>
    /// <returns>The paginator.</returns>
    private static DocumentPaginator SlicedPaginator(FlowDocument document)
    {
        var paginator = Paginate(document, HundredWide, FourLinePage);
        FlowInternals.SetSliceBudget(paginator, TimeSpan.Zero);
        return paginator;
    }

    /// <summary>Creates a document of paragraphs with two lines of a hundred pixels, which needs several pages of four lines.</summary>
    /// <returns>The document.</returns>
    private static FlowDocument LongDocument()
    {
        var document = Document();
        for (var index = 0; index < Paragraphs; index++)
        {
            document.Blocks.Add(NumberedParagraph(index));
        }

        return document;
    }

    /// <summary>Creates a document with one section that holds the paragraphs of the long document.</summary>
    /// <returns>The document.</returns>
    private static FlowDocument SectionDocument()
    {
        var section = new Section();
        for (var index = 0; index < Paragraphs; index++)
        {
            section.Blocks.Add(NumberedParagraph(index));
        }

        return Document(section);
    }

    /// <summary>Creates a document with one list that holds a paragraph in each item.</summary>
    /// <returns>The document.</returns>
    private static FlowDocument ListDocument()
    {
        var list = new List { MarkerStyle = TextMarkerStyle.Decimal };
        for (var index = 0; index < Paragraphs; index++)
        {
            list.ListItems.Add(new(NumberedParagraph(index)));
        }

        return Document(list);
    }

    /// <summary>Creates the paragraph of the long document at an index.</summary>
    /// <param name="index">The index.</param>
    /// <returns>The paragraph.</returns>
    private static Paragraph NumberedParagraph(int index) => LinesParagraph(ParagraphLines, (char)('a' + (index % CharactersPerHundred)));
}
