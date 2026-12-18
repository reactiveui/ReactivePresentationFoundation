// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Globalization;
using System.Text;
using System.Windows.Documents;
using static RPF.Presentation.Tests.FlowLayoutTestSupport;
using static RPF.Presentation.Tests.FlowPageTestSupport;
using static RPF.Presentation.Tests.FlowRandomDocuments;

namespace RPF.Presentation.Tests;

/// <summary>Verifies that the paginator of a flow document repaginates from the first changed block and yields exactly the pages of a full pagination.</summary>
[NotInParallel]
public sealed class FlowIncrementalPaginationTests
{
    /// <summary>The number of paragraphs of the long document.</summary>
    private const int Paragraphs = 30;

    /// <summary>The number of letters that the first lines of the long document use.</summary>
    private const int LettersInUse = 20;

    /// <summary>The number of lines of a paragraph of the long document.</summary>
    private const int ParagraphLines = 2;

    /// <summary>The number of columns of the two column documents.</summary>
    private const int TwoColumns = 2;

    /// <summary>The index of a paragraph near the end of the long document.</summary>
    private const int NearTheEnd = 27;

    /// <summary>The number of blocks that a paragraph near the end leaves to lay out again: itself, because the two after it are taken over.</summary>
    private const int BlocksFromTheEdit = 1;

    /// <summary>The index of a paragraph in the middle of the long document.</summary>
    private const int Middle = 10;

    /// <summary>The number of edits that follow the first pagination in the test of the editors that stay alive.</summary>
    private const int EditsAfterTheFirst = 3;

    /// <summary>The number of random edits of one differential run.</summary>
    private const int Edits = 40;

    /// <summary>The width of a page that holds two columns of one hundred pixels with a gap of ten.</summary>
    private const double TwoColumnPageWidth = 210;

    /// <summary>The width of a column of the two column documents.</summary>
    private const double ColumnWidth = 100;

    /// <summary>The space between two columns.</summary>
    private const double ColumnGap = 10;

    /// <summary>The width of the figure of the figure test.</summary>
    private const double FigureWidth = 40;

    /// <summary>The height of the pages of the tall page test.</summary>
    private const double TallPage = 70;

    /// <summary>The text that an edit puts in the first run of a paragraph.</summary>
    private const string Replacement = "zzzzzzzzzzzzzzzzzzzz";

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

    /// <summary>An edit near the end lays out only the edited block, takes the blocks after it and the columns before it, and yields the pages of a full pagination.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task AnEditNearTheEndLaysOutOnlyTheBlocksFromTheEdit()
    {
        var document = Long();
        var paginator = Paginate(document, HundredWide, FourLinePage);
        _ = paginator.PageCount;

        SetText(document, NearTheEnd, Replacement);
        var before = FlowInternals.LaidOutBlockCount;
        _ = paginator.PageCount;
        var laidOut = FlowInternals.LaidOutBlockCount - before;

        await Assert.That(FlowInternals.GetReusedBlocks(paginator)).IsEqualTo(NearTheEnd);
        await Assert.That(laidOut).IsEqualTo(BlocksFromTheEdit);
        await Assert.That(FlowInternals.GetReusedBands(paginator)).IsGreaterThan(0);
        await Assert.That(FlowInternals.GetFirstChangedPage(paginator)).IsGreaterThan(0);
        await Assert.That(Snapshot(paginator)).IsEqualTo(Snapshot(Fresh(document, HundredWide, FourLinePage)));
    }

    /// <summary>An edit in the first block reuses nothing and still yields the pages of a full pagination.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task AnEditAtTheStartReusesNothing()
    {
        var document = Long();
        var paginator = Paginate(document, HundredWide, FourLinePage);
        _ = paginator.PageCount;

        SetText(document, 0, Replacement);
        _ = paginator.PageCount;

        await Assert.That(FlowInternals.GetReusedBlocks(paginator)).IsEqualTo(0);
        await Assert.That(FlowInternals.GetReusedBands(paginator)).IsEqualTo(0);
        await Assert.That(FlowInternals.GetFirstChangedPage(paginator)).IsEqualTo(0);
        await Assert.That(Snapshot(paginator)).IsEqualTo(Snapshot(Fresh(document, HundredWide, FourLinePage)));
    }

    /// <summary>The last block is always laid out again, so an edit in it reuses all the blocks before it.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task AnEditInTheLastBlockReusesTheOthers()
    {
        var document = Long();
        var paginator = Paginate(document, HundredWide, FourLinePage);
        _ = paginator.PageCount;

        SetText(document, Paragraphs - 1, Replacement);
        _ = paginator.PageCount;

        await Assert.That(FlowInternals.GetReusedBlocks(paginator)).IsEqualTo(Paragraphs - 1);
        await Assert.That(Snapshot(paginator)).IsEqualTo(Snapshot(Fresh(document, HundredWide, FourLinePage)));
    }

    /// <summary>A property change in a block in the middle bounds the reuse at that block.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task APropertyChangeBoundsTheReuseAtItsBlock()
    {
        var document = Long();
        var paginator = Paginate(document, HundredWide, FourLinePage);
        _ = paginator.PageCount;

        BlockAt(document, Middle).Margin = new(0, FontSize, 0, FontSize);
        _ = paginator.PageCount;

        await Assert.That(FlowInternals.GetReusedBlocks(paginator)).IsEqualTo(Middle);
        await Assert.That(Snapshot(paginator)).IsEqualTo(Snapshot(Fresh(document, HundredWide, FourLinePage)));
    }

    /// <summary>A change of the page height cuts the layout of every block again, and the pages are the same as those of a fresh paginator.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ANewPageHeightKeepsTheLayoutOfEveryBlock()
    {
        var document = Long();
        var paginator = Paginate(document, HundredWide, FourLinePage);
        _ = paginator.PageCount;

        paginator.PageSize = new(HundredWide, TallPage);
        _ = paginator.PageCount;

        await Assert.That(FlowInternals.GetReusedBlocks(paginator)).IsEqualTo(document.Blocks.Count);
        await Assert.That(Snapshot(paginator)).IsEqualTo(Snapshot(Fresh(document, HundredWide, TallPage)));
    }

    /// <summary>A document with a figure continues from the blocks before the edit, and the pages are the same as those of a fresh paginator.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ADocumentWithAFigureContinuesFromTheEdit()
    {
        var document = Long();
        var figure = new Figure { Width = new(FigureWidth), HorizontalAnchor = FigureHorizontalAnchor.ColumnLeft };
        figure.Blocks.Add(TextParagraph("fig"));
        var anchor = new Paragraph { Margin = default };
        anchor.Inlines.Add(figure);
        anchor.Inlines.Add(new Run(Lines(ParagraphLines, 'q')));
        document.Blocks.InsertBefore(BlockAt(document, 1), anchor);
        var paginator = Paginate(document, HundredWide, FourLinePage);
        _ = paginator.PageCount;

        SetText(document, NearTheEnd, Replacement);
        _ = paginator.PageCount;

        await Assert.That(FlowInternals.GetReusedBlocks(paginator)).IsGreaterThan(0);
        await Assert.That(Snapshot(paginator)).IsEqualTo(Snapshot(Fresh(document, HundredWide, FourLinePage)));
    }

    /// <summary>The editor that a pagination keeps holds no comparison with the copy of the document before it, which would keep every earlier editor alive through the later ones.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task TheKeptEditorHoldsNoEarlierCopyOfTheDocument()
    {
        var document = Long();
        var paginator = Paginate(document, HundredWide, FourLinePage);
        _ = paginator.PageCount;

        for (var edit = 0; edit < EditsAfterTheFirst; edit++)
        {
            SetText(document, NearTheEnd, Replacement + edit.ToString(CultureInfo.InvariantCulture));
            _ = paginator.PageCount;
            await Assert.That(FlowInternals.GetKeptEditor(paginator)).IsNotNull();
            await Assert.That(FlowInternals.HoldsBlockMatch(FlowInternals.GetKeptEditor(paginator)!)).IsFalse();
        }
    }

    /// <summary>An edit in the middle lays out and copies only the edited block: the blocks after it keep their layout at their new place.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task AnEditInTheMiddleLaysOutOnlyTheEditedBlock()
    {
        var document = Long();
        var paginator = Paginate(document, HundredWide, FourLinePage);
        _ = paginator.PageCount;

        SetText(document, Middle, Replacement);
        var blocks = FlowInternals.LaidOutBlockCount;
        var copied = FlowInternals.CopiedBlockCount;
        _ = paginator.PageCount;

        await Assert.That(FlowInternals.LaidOutBlockCount - blocks).IsEqualTo(1);
        await Assert.That(FlowInternals.CopiedBlockCount - copied).IsEqualTo(1);
        await Assert.That(Snapshot(paginator)).IsEqualTo(Snapshot(Fresh(document, HundredWide, FourLinePage)));
    }

    /// <summary>An edit in the middle that keeps the height of its block takes the blocks after it as they are.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task AnEditThatKeepsTheHeightTakesTheBlocksAfterItAsTheyAre()
    {
        var document = Long();
        var paginator = Paginate(document, HundredWide, FourLinePage);
        _ = paginator.PageCount;

        SetText(document, Middle, Lines(ParagraphLines, 'y'));
        var blocks = FlowInternals.LaidOutBlockCount;
        _ = paginator.PageCount;

        await Assert.That(FlowInternals.LaidOutBlockCount - blocks).IsEqualTo(1);
        await Assert.That(Snapshot(paginator)).IsEqualTo(Snapshot(Fresh(document, HundredWide, FourLinePage)));
    }

    /// <summary>A block inserted in the middle is the only block that is laid out and copied.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ABlockInsertedInTheMiddleIsTheOnlyBlockLaidOut()
    {
        var document = Long();
        var paginator = Paginate(document, HundredWide, FourLinePage);
        _ = paginator.PageCount;

        document.Blocks.InsertBefore(BlockAt(document, Middle), LinesParagraph(ParagraphLines + 1, 'q'));
        var blocks = FlowInternals.LaidOutBlockCount;
        var copied = FlowInternals.CopiedBlockCount;
        _ = paginator.PageCount;

        await Assert.That(FlowInternals.LaidOutBlockCount - blocks).IsEqualTo(1);
        await Assert.That(FlowInternals.CopiedBlockCount - copied).IsEqualTo(1);
        await Assert.That(Snapshot(paginator)).IsEqualTo(Snapshot(Fresh(document, HundredWide, FourLinePage)));
    }

    /// <summary>A block removed from the middle leaves no block to lay out or copy.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ABlockRemovedFromTheMiddleLaysOutNoBlock()
    {
        var document = Long();
        var paginator = Paginate(document, HundredWide, FourLinePage);
        _ = paginator.PageCount;

        _ = document.Blocks.Remove(BlockAt(document, Middle));
        var blocks = FlowInternals.LaidOutBlockCount;
        var copied = FlowInternals.CopiedBlockCount;
        _ = paginator.PageCount;

        await Assert.That(FlowInternals.LaidOutBlockCount - blocks).IsEqualTo(0);
        await Assert.That(FlowInternals.CopiedBlockCount - copied).IsEqualTo(0);
        await Assert.That(Snapshot(paginator)).IsEqualTo(Snapshot(Fresh(document, HundredWide, FourLinePage)));
    }

    /// <summary>
    /// After random edits of documents with block containers, inline containers and figures the incremental paginator takes the blocks before and after the edit,
    /// and yields the pages of a full pagination.
    /// </summary>
    /// <param name="seed">The seed of the random numbers.</param>
    /// <param name="columns">The number of columns of the pages.</param>
    /// <param name="kinds">The kinds of elements of the document.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(31, 1, FlowElementKinds.None)]
    [Arguments(32, TwoColumns, FlowElementKinds.None)]
    [Arguments(33, 1, FlowElementKinds.InlineContainers)]
    [Arguments(34, TwoColumns, FlowElementKinds.InlineContainers)]
    [Arguments(35, 1, FlowElementKinds.BlockContainers | FlowElementKinds.InlineContainers)]
    [Arguments(36, TwoColumns, FlowElementKinds.BlockContainers)]
    [Arguments(37, 1, FlowElementKinds.Figures)]
    [Arguments(38, TwoColumns, FlowElementKinds.All)]
    public async Task RandomEditsTakeTheBlocksAroundTheEditAndYieldTheSamePagesAsAFullPagination(int seed, int columns, FlowElementKinds kinds)
    {
        var random = new EditRandom(seed);
        var wide = columns > 1;
        var document = kinds == FlowElementKinds.None ? Create(random) : FlowRandomElements.Create(random, kinds, wide);
        var width = wide ? TwoColumnPageWidth : HundredWide;
        if (wide)
        {
            document.ColumnWidth = ColumnWidth;
            document.ColumnGap = ColumnGap;
        }

        var paginator = Paginate(document, width, FourLinePage);
        await Assert.That(FlowRandomElements.Describe(paginator)).IsEqualTo(FlowRandomElements.Describe(Fresh(document, width, FourLinePage)));

        var reusedEdits = 0;
        var tailEdits = 0;
        for (var step = 0; step < Edits; step++)
        {
            var kind = kinds == FlowElementKinds.None ? Edit(document, random, StartBlocks + step) : FlowRandomElements.Edit(document, random, StartBlocks + step, kinds, wide);
            var blocks = FlowInternals.LaidOutBlockCount;
            _ = paginator.PageCount;
            var laidOut = FlowInternals.LaidOutBlockCount - blocks;
            var reused = FlowInternals.GetReusedBlocks(paginator);
            reusedEdits += reused > 0 ? 1 : 0;
            tailEdits += laidOut < document.Blocks.Count - reused ? 1 : 0;

            await Assert.That(FlowRandomElements.Describe(paginator)).IsEqualTo(FlowRandomElements.Describe(Fresh(document, width, FourLinePage))).Because($"seed {seed}, step {step}, edit {kind}");
        }

        await Assert.That(reusedEdits).IsGreaterThan(0);

        // A document with figures takes the blocks after the edit in its first pass only; the passes with the places of the figures lay them out again.
        if ((kinds & FlowElementKinds.Figures) == 0)
        {
            await Assert.That(tailEdits).IsGreaterThan(0);
        }
    }

    /// <summary>After many random edits the incremental paginator yields the pages that a full pagination of the edited document yields.</summary>
    /// <param name="seed">The seed of the random numbers.</param>
    /// <param name="columns">The number of columns of the pages.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(1, 1)]
    [Arguments(2, 1)]
    [Arguments(3, 1)]
    [Arguments(4, 1)]
    [Arguments(5, 1)]
    [Arguments(6, 1)]
    [Arguments(7, TwoColumns)]
    [Arguments(8, TwoColumns)]
    [Arguments(9, TwoColumns)]
    [Arguments(10, TwoColumns)]
    [Arguments(106, TwoColumns)]
    [Arguments(116, TwoColumns)]
    public async Task RandomEditsYieldTheSamePagesAsAFullPagination(int seed, int columns)
    {
        var random = new EditRandom(seed);
        var document = Create(random);
        var width = columns == 1 ? HundredWide : TwoColumnPageWidth;
        if (columns > 1)
        {
            document.ColumnWidth = ColumnWidth;
            document.ColumnGap = ColumnGap;
        }

        var paginator = Paginate(document, width, FourLinePage);
        await Assert.That(Snapshot(paginator)).IsEqualTo(Snapshot(Fresh(document, width, FourLinePage)));

        var reusedEdits = 0;
        for (var step = 0; step < Edits; step++)
        {
            var kind = Edit(document, random, StartBlocks + step);
            var incremental = Snapshot(paginator);
            if (FlowInternals.GetReusedBlocks(paginator) > 0)
            {
                reusedEdits++;
            }

            await Assert.That(incremental).IsEqualTo(Snapshot(Fresh(document, width, FourLinePage))).Because($"seed {seed}, step {step}, edit {kind}");
        }

        await Assert.That(reusedEdits).IsGreaterThan(0);
    }

    /// <summary>Gets the paginator of a document that is paginated from scratch.</summary>
    /// <param name="document">The document.</param>
    /// <param name="width">The page width.</param>
    /// <param name="height">The page height.</param>
    /// <returns>The paginator.</returns>
    private static DocumentPaginator Fresh(FlowDocument document, double width, double height)
    {
        var paginator = FlowInternals.CreateFreshPaginator(document);
        paginator.PageSize = new(width, height);
        return paginator;
    }

    /// <summary>Describes the pages of a paginator: the count, the columns of the layout and, for each page, the geometry and text of its columns.</summary>
    /// <param name="paginator">The paginator.</param>
    /// <returns>The description.</returns>
    private static string Snapshot(DocumentPaginator paginator)
    {
        var count = paginator.PageCount;
        var builder = new StringBuilder();
        _ = builder.Append(count).Append('\n').Append(FlowInternals.DescribeColumns(paginator));
        for (var number = 0; number < count; number++)
        {
            using var page = paginator.GetPage(number);
            _ = builder.Append("page ").Append(number).Append(' ').Append(Number(page.Size.Width)).Append('x').Append(Number(page.Size.Height)).Append('\n');
            foreach (var column in ColumnsOf(page))
            {
                _ = builder.Append(Number(Canvas.GetLeft(column))).Append(' ')
                    .Append(Number(Canvas.GetTop(column))).Append(' ')
                    .Append(Number(column.Width)).Append(' ')
                    .Append(Number(column.Height)).Append(' ')
                    .Append(Number(Canvas.GetTop(HostOf(column)))).Append(' ')
                    .Append(ColumnText(column)).Append('\n');
            }
        }

        return builder.ToString();
    }

    /// <summary>Formats a coordinate so that two equal coordinates have the same text.</summary>
    /// <param name="value">The coordinate.</param>
    /// <returns>The text.</returns>
    private static string Number(double value) => value.ToString("R", CultureInfo.InvariantCulture);

    /// <summary>Creates a document of paragraphs of two lines each.</summary>
    /// <returns>The document.</returns>
    private static FlowDocument Long()
    {
        var document = Document();
        for (var index = 0; index < Paragraphs; index++)
        {
            document.Blocks.Add(LinesParagraph(ParagraphLines, (char)('a' + (index % LettersInUse))));
        }

        return document;
    }
}
