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

    /// <summary>Each expired slice copies at most one paragraph. Editing the source discards the partial copy.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task EditingBetweenCopiedBlocksRestartsFromTheCurrentRevision()
    {
        var document = LongDocument();
        var paginator = SlicedPaginator(document);
        var before = FlowInternals.CopiedBlockCount;
        var frame = new DispatcherFrame();
        var copied = 0L;
        var completions = 0;
        paginator.ComputePageCountCompleted += (_, _) =>
        {
            completions++;
            frame.Continue = false;
        };
        paginator.ComputePageCountAsync(new());
        _ = Dispatcher.CurrentDispatcher.BeginInvoke(CheckCopy, DispatcherPriority.Background);
        Dispatcher.PushFrame(frame);

        var expected = LongDocument();
        ReplaceFirstBlock(expected);
        var synchronous = Paginate(expected, HundredWide, FourLinePage);
        await Assert.That(copied).IsEqualTo(1L);
        await Assert.That(completions).IsEqualTo(1);
        await Assert.That(paginator.PageCount).IsEqualTo(synchronous.PageCount);
        await Assert.That(PageText(paginator, 0)).IsEqualTo(PageText(synchronous, 0));

        void CheckCopy()
        {
            if (completions != 0)
            {
                return;
            }

            copied = FlowInternals.CopiedBlockCount - before;
            if (copied == 0)
            {
                _ = Dispatcher.CurrentDispatcher.BeginInvoke(CheckCopy, DispatcherPriority.Background);
                return;
            }

            ReplaceFirstBlock(document);
        }

        static void ReplaceFirstBlock(FlowDocument source)
        {
            _ = source.Blocks.Remove(source.Blocks[0]);
            source.Blocks.Insert(0, new BlockUIContainer(new SizedChild(new(HundredWide, FourLinePage))));
        }
    }

    /// <summary>Only the unchanged prefix may supply columns when a document has a figure.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task LateEditRetainsColumnsAfterAnUnchangedFigure()
    {
        const double FigureWidth = 40;
        var document = LongDocument();
        var figure = new Figure { Width = new(FigureWidth), HorizontalAnchor = FigureHorizontalAnchor.ColumnLeft, Padding = default, Margin = default };
        figure.Blocks.Add(TextParagraph("fig"));
        var anchor = new Paragraph { Margin = default };
        anchor.Inlines.Add(figure);
        anchor.Inlines.Add(new Run("caption"));
        document.Blocks.Insert(1, anchor);
        var paginator = SlicedPaginator(document);
        paginator.ComputePageCount();

        document.Blocks.Add(TextParagraph("appended"));
        await CheckColumnsAsync();
        await Assert.That(FlowInternals.GetReusedBands(paginator)).IsGreaterThan(0);

        figure.Blocks.Add(TextParagraph("more"));
        await CheckColumnsAsync();
        await Assert.That(FlowInternals.GetReusedBands(paginator)).IsEqualTo(0);

        _ = document.Blocks.Remove(anchor);
        await CheckColumnsAsync();

        async Task CheckColumnsAsync()
        {
            ComputeInSlices(paginator);
            var fresh = FlowInternals.CreateFreshPaginator(document);
            fresh.PageSize = paginator.PageSize;
            await Assert.That(paginator.PageCount).IsEqualTo(fresh.PageCount);
            await Assert.That(FlowInternals.DescribeColumns(paginator)).IsEqualTo(FlowInternals.DescribeColumns(fresh));
            await Assert.That(PageText(paginator, 0)).IsEqualTo(PageText(fresh, 0));
        }
    }

    /// <summary>Reusing the prefix of a changed document must remeasure a child inside an anchored block.</summary>
    /// <param name="figure">Whether the anchor is a figure instead of a split floater.</param>
    /// <param name="inline">Whether the hosted child belongs to an inline.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(true, true)]
    [Arguments(true, false)]
    [Arguments(false, true)]
    [Arguments(false, false)]
    public async Task ResizedAnchoredChildMatchesFreshPages(bool figure, bool inline)
    {
        const double Width = 40;
        const double ChildWidth = 20;
        const double Small = 10;
        const double Large = 38;
        const int Prefix = 6;
        const int ExtraLines = 9;
        var child = new SizedChild(new(ChildWidth, Small));
        AnchoredBlock anchored = figure
            ? new Figure { Width = new(Width), HorizontalAnchor = FigureHorizontalAnchor.ColumnLeft }
            : new Floater { Width = Width, HorizontalAlignment = HorizontalAlignment.Left };
        anchored.Padding = default;
        anchored.Margin = default;
        anchored.Blocks.Add(inline
            ? new Paragraph(new InlineUIContainer(child)) { Margin = default }
            : new BlockUIContainer(child) { Margin = default });
        var caption = new Run("ink");
        anchored.Blocks.Add(new Paragraph(caption) { Margin = default });
        if (!figure)
        {
            for (var i = 0; i < ExtraLines; i++)
            {
                anchored.Blocks.Add(TextParagraph($"p{i}"));
            }
        }

        var document = LongDocument();
        var anchor = new Paragraph(anchored) { Margin = default };
        anchor.Inlines.Add(new Run("side"));
        document.Blocks.Insert(Prefix, anchor);
        var paginator = SlicedPaginator(document);
        paginator.ComputePageCount();
        child.Resize(new(ChildWidth, Large));
        document.Blocks.Add(TextParagraph("tail"));
        await VerifyPagesAsync();
        caption.Text = "revised text in anchor";
        await VerifyPagesAsync();

        async Task VerifyPagesAsync()
        {
            ComputeInSlices(paginator);

            var fresh = FlowInternals.CreateFreshPaginator(document);
            fresh.PageSize = paginator.PageSize;
            await Assert.That(paginator.PageCount).IsEqualTo(fresh.PageCount);
            await Assert.That(FlowInternals.DescribeColumns(paginator)).IsEqualTo(FlowInternals.DescribeColumns(fresh));
            await Assert.That(FlowInternals.GetReusedBlocks(paginator)).IsLessThanOrEqualTo(Prefix);
            await Assert.That(FlowInternals.GetReusedBlocks(paginator)).IsGreaterThan(0);
            for (var i = 0; i < paginator.PageCount; i++)
            {
                await Assert.That(PageText(paginator, i)).IsEqualTo(PageText(fresh, i));
            }
        }
    }

    /// <summary>Columns beyond the last text line keep the floater text exactly once across yields.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task TrailingFloaterColumnsSurviveSuspension()
    {
        const int LinesInFloater = 12;
        const double FloaterWidth = 40;
        var floater = new Floater { Width = FloaterWidth, HorizontalAlignment = HorizontalAlignment.Left };
        for (var i = 0; i < LinesInFloater; i++)
        {
            floater.Blocks.Add(TextParagraph($"f{i}"));
        }

        var anchor = new Paragraph { Margin = default };
        anchor.Inlines.Add(floater);
        anchor.Inlines.Add(new Run("xy"));
        var document = Document(anchor);
        var paginator = SlicedPaginator(document);
        var frame = new DispatcherFrame();
        paginator.ComputePageCountCompleted += (_, _) => frame.Continue = false;
        paginator.ComputePageCountAsync(frame);
        Dispatcher.PushFrame(frame);

        var fresh = FlowInternals.CreateFreshPaginator(document);
        fresh.PageSize = paginator.PageSize;
        await Assert.That(paginator.PageCount).IsGreaterThan(1);
        await Assert.That(paginator.PageCount).IsEqualTo(fresh.PageCount);
        await Assert.That(FlowInternals.DescribeColumns(paginator)).IsEqualTo(FlowInternals.DescribeColumns(fresh));
        for (var i = 0; i < paginator.PageCount; i++)
        {
            await Assert.That(PageText(paginator, i)).IsEqualTo(PageText(fresh, i));
        }
    }

    /// <summary>A single very tall column gives the dispatcher time between batches of lines.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ALongSingleColumnResumesInsideTheScan()
    {
        const int LinesInColumn = 512;
        const double TallPage = FourLinePage * LinesInColumn;
        const int MinimumTurns = 10;
        var document = Document(LinesParagraph(LinesInColumn));
        var paginator = SlicedPaginator(document);
        paginator.ComputePageCount();
        paginator.PageSize = new(HundredWide, TallPage);
        var before = FlowInternals.GetSliceCount(paginator);
        var frame = new DispatcherFrame();
        paginator.ComputePageCountCompleted += (_, _) => frame.Continue = false;
        paginator.ComputePageCountAsync(frame);
        Dispatcher.PushFrame(frame);

        var expected = FlowInternals.CreateFreshPaginator(document);
        expected.PageSize = paginator.PageSize;
        await Assert.That(paginator.PageCount).IsEqualTo(1);
        await Assert.That(FlowInternals.GetSliceCount(paginator) - before).IsGreaterThanOrEqualTo(MinimumTurns);
        await Assert.That(PageText(paginator, 0)).IsEqualTo(PageText(expected, 0));
    }

    /// <summary>A height-only replan yields between columns even when the entire layout is current.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task HeightChangePlansColumnsAcrossDispatcherTurns()
    {
        const double TwoLinePage = FourLinePage / 2;
        var paginator = SlicedPaginator(LongDocument());
        paginator.ComputePageCount();
        var slices = FlowInternals.GetSliceCount(paginator);
        paginator.PageSize = new(HundredWide, TwoLinePage);
        var frame = new DispatcherFrame();
        paginator.ComputePageCountCompleted += (_, _) => frame.Continue = false;
        paginator.ComputePageCountAsync(new());
        Dispatcher.PushFrame(frame);

        var expected = Paginate(LongDocument(), HundredWide, TwoLinePage);
        await Assert.That(paginator.PageCount).IsEqualTo(expected.PageCount);
        await Assert.That(FlowInternals.GetSliceCount(paginator) - slices).IsGreaterThanOrEqualTo(expected.PageCount);
        await Assert.That(FlowInternals.DescribeColumns(paginator)).IsEqualTo(FlowInternals.DescribeColumns(expected));
    }

    /// <summary>Editing after the first described paragraph discards the partial layout description.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task EditingBetweenDescribedParagraphsRestartsTheModel()
    {
        var document = LongDocument();
        var paginator = SlicedPaginator(document);
        var before = FlowInternals.DescribedUnitCount;
        var observed = 0L;
        var frame = new DispatcherFrame();
        var completed = false;
        paginator.ComputePageCountCompleted += (_, _) =>
        {
            completed = true;
            frame.Continue = false;
        };
        paginator.ComputePageCountAsync(frame);
        _ = Dispatcher.CurrentDispatcher.BeginInvoke(Observe, DispatcherPriority.Background);
        Dispatcher.PushFrame(frame);

        var reference = LongDocument();
        reference.Blocks[1].BreakPageBefore = true;
        var expected = Paginate(reference, HundredWide, FourLinePage);
        await Assert.That(observed).IsEqualTo((long)ParagraphLines);
        await Assert.That(paginator.PageCount).IsEqualTo(expected.PageCount);
        await Assert.That(FlowInternals.DescribeColumns(paginator)).IsEqualTo(FlowInternals.DescribeColumns(expected));
        await Assert.That(PageText(paginator, 0)).IsEqualTo(PageText(expected, 0));

        void Observe()
        {
            if (completed)
            {
                return;
            }

            observed = FlowInternals.DescribedUnitCount - before;
            if (observed == 0)
            {
                _ = Dispatcher.CurrentDispatcher.BeginInvoke(Observe, DispatcherPriority.Background);
                return;
            }

            document.Blocks[1].BreakPageBefore = true;
        }
    }

    /// <summary>Reusing the page buffer after clearing or refilling a document preserves its single empty page.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ClearingAndRefillingReplacesAllPageRanges()
    {
        var document = LongDocument();
        var paginator = SlicedPaginator(document);
        ComputeInSlices(paginator);
        await Assert.That(paginator.PageCount).IsGreaterThan(1);

        document.Blocks.Clear();
        ComputeInSlices(paginator);
        await Assert.That(paginator.PageCount).IsEqualTo(1);
        await Assert.That(PageText(paginator, 0)).IsEmpty();

        document.Blocks.Add(TextParagraph("refilled"));
        ComputeInSlices(paginator);
        await Assert.That(paginator.PageCount).IsEqualTo(1);
        await Assert.That(PageText(paginator, 0)).IsEqualTo("refilled");
    }

    /// <summary>A partially grouped page stays private and a revision change invalidates its ranges.</summary>
    /// <param name="edit">Whether to change the first page break after grouping starts.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task GroupsColumnsAcrossTurnsBeforePublishing(bool edit)
    {
        const double Width = HundredWide * 2;
        var document = ColumnsWithBreak();
        var paginator = Paginate(document, Width, FourLinePage);
        FlowInternals.SetSliceBudget(paginator, TimeSpan.Zero);
        var frame = new DispatcherFrame();
        var observed = false;
        var premature = false;
        var completions = 0;
        paginator.ComputePageCountCompleted += (_, _) =>
        {
            completions++;
            frame.Continue = false;
        };
        paginator.ComputePageCountAsync(frame);
        _ = Dispatcher.CurrentDispatcher.BeginInvoke(Observe, DispatcherPriority.Background);
        Dispatcher.PushFrame(frame);

        var reference = ColumnsWithBreak();
        reference.Blocks[1].BreakPageBefore = !edit;
        var expected = Paginate(reference, Width, FourLinePage);
        await Assert.That(observed).IsTrue();
        await Assert.That(premature).IsFalse();
        await Assert.That(completions).IsEqualTo(1);
        await Assert.That(paginator.PageCount).IsEqualTo(expected.PageCount);
        await Assert.That(FlowInternals.DescribeColumns(paginator)).IsEqualTo(FlowInternals.DescribeColumns(expected));
        for (var index = 0; index < expected.PageCount; index++)
        {
            await Assert.That(PageText(paginator, index)).IsEqualTo(PageText(expected, index));
        }

        void Observe()
        {
            if (completions != 0)
            {
                return;
            }

            if (FlowInternals.GetGroupedColumns(paginator) != 1)
            {
                _ = Dispatcher.CurrentDispatcher.BeginInvoke(Observe, DispatcherPriority.Background);
                return;
            }

            observed = true;
            premature = paginator.IsPageCountValid;
            if (edit)
            {
                document.Blocks[1].BreakPageBefore = false;
            }
        }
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

    /// <summary>Pumps a single request without leaving handlers on a reused paginator.</summary>
    /// <param name="paginator">The paginator to advance.</param>
    private static void ComputeInSlices(DocumentPaginator paginator)
    {
        var frame = new DispatcherFrame();
        AsyncCompletedEventHandler completed = (_, _) => frame.Continue = false;
        paginator.ComputePageCountCompleted += completed;
        paginator.ComputePageCountAsync(frame);
        Dispatcher.PushFrame(frame);
        paginator.ComputePageCountCompleted -= completed;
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

    /// <summary>Creates a two-column document with a short first page.</summary>
    /// <returns>The document with a forced break.</returns>
    private static FlowDocument ColumnsWithBreak()
    {
        var document = LongDocument();
        document.ColumnWidth = HundredWide;
        document.ColumnGap = 0;
        document.Blocks[1].BreakPageBefore = true;
        return document;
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
