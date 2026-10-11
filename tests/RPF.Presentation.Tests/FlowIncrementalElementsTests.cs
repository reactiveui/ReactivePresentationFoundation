// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Documents;
using static RPF.Presentation.Tests.FlowLayoutTestSupport;
using static RPF.Presentation.Tests.FlowPageTestSupport;
using static RPF.Presentation.Tests.FlowRandomDocuments;

namespace RPF.Presentation.Tests;

/// <summary>
/// Verifies that the paginator of a flow document continues from the first changed block also when the document holds figures, block containers or inline containers,
/// and after a change of the page geometry that leaves the width of a column as it is, and that the pages are exactly those of a full pagination.
/// </summary>
[NotInParallel]
public sealed class FlowIncrementalElementsTests
{
    /// <summary>The number of paragraphs of the long document.</summary>
    private const int Paragraphs = 30;

    /// <summary>The number of lines of a paragraph of the long document.</summary>
    private const int ParagraphLines = 2;

    /// <summary>The number of letters that the first lines of the long document use.</summary>
    private const int LettersInUse = 20;

    /// <summary>The index of a paragraph near the end of the long document.</summary>
    private const int NearTheEnd = 27;

    /// <summary>The number of blocks that a paragraph near the end leaves to lay out again: itself and the two after it.</summary>
    private const int BlocksFromTheEdit = 3;

    /// <summary>The number of blocks that an edit near the end lays out when the blocks after it are taken over: the edited block.</summary>
    private const int EditedBlock = 1;

    /// <summary>The number of blocks that a layout always lays out again when nothing changed: the last block.</summary>
    private const int LastBlock = 1;

    /// <summary>The number of random edits of one differential run.</summary>
    private const int Edits = 40;

    /// <summary>The number of columns of the two column documents.</summary>
    private const int TwoColumns = 2;

    /// <summary>The width of a page that holds two columns of one hundred pixels with a gap of ten.</summary>
    private const double TwoColumnPageWidth = 210;

    /// <summary>The width of a page that holds three columns of one hundred pixels with a gap of ten.</summary>
    private const double ThreeColumnPageWidth = 320;

    /// <summary>The width of a column of the two column documents.</summary>
    private const double ColumnWidth = 100;

    /// <summary>The space between two columns.</summary>
    private const double ColumnGap = 10;

    /// <summary>The width of the figures.</summary>
    private const double FigureWidth = 40;

    /// <summary>The height of the figures that move.</summary>
    private const double FigureHeight = 28;

    /// <summary>The width of the elements of the block containers.</summary>
    private const double ElementWidth = 60;

    /// <summary>The height of the elements of the block containers.</summary>
    private const double ElementHeight = 20;

    /// <summary>The height of the pages of the tall page test.</summary>
    private const double TallPage = 70;

    /// <summary>The number of passes of the layout that a pagination of a document with a moving figure makes at most, which each lay out the blocks from the edit.</summary>
    private const int PassAllowance = 4;

    /// <summary>The factor by which an element grows.</summary>
    private const int Taller = 3;

    /// <summary>The denominator of a chance of one in two.</summary>
    private const int Halves = 2;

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

    /// <summary>
    /// After random edits the incremental paginator yields the pages of a full pagination for documents with figures, block containers and inline containers.
    /// Seeds 7 and 9 reach floaters that the pagination before cut; they differed from a full pagination when a pagination started from those cuts.
    /// </summary>
    /// <param name="seed">The seed of the random numbers.</param>
    /// <param name="columns">The number of columns of the pages.</param>
    /// <param name="kinds">The kinds of elements of the document.</param>
    /// <param name="expectReuse">Whether some edit is expected to take blocks from the pagination before.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(1, 1, FlowElementKinds.Figures, true)]
    [Arguments(2, 1, FlowElementKinds.Figures, true)]
    [Arguments(3, 1, FlowElementKinds.Figures, true)]
    [Arguments(4, TwoColumns, FlowElementKinds.Figures, true)]
    [Arguments(5, TwoColumns, FlowElementKinds.Figures, true)]
    [Arguments(6, TwoColumns, FlowElementKinds.Figures, true)]
    [Arguments(7, 1, FlowElementKinds.BlockContainers, true)]
    [Arguments(8, 1, FlowElementKinds.BlockContainers, true)]
    [Arguments(9, TwoColumns, FlowElementKinds.BlockContainers, true)]
    [Arguments(10, TwoColumns, FlowElementKinds.BlockContainers, true)]
    [Arguments(11, 1, FlowElementKinds.InlineContainers, true)]
    [Arguments(12, TwoColumns, FlowElementKinds.InlineContainers, true)]
    [Arguments(13, 1, FlowElementKinds.Figures | FlowElementKinds.BlockContainers, true)]
    [Arguments(14, TwoColumns, FlowElementKinds.Figures | FlowElementKinds.BlockContainers, true)]
    [Arguments(15, 1, FlowElementKinds.All, true)]
    [Arguments(16, TwoColumns, FlowElementKinds.All, true)]
    public async Task RandomEditsWithElementsYieldTheSamePagesAsAFullPagination(int seed, int columns, FlowElementKinds kinds, bool expectReuse)
    {
        var random = new EditRandom(seed);
        var wide = columns > 1;
        var document = FlowRandomElements.Create(random, kinds, wide);
        var width = wide ? TwoColumnPageWidth : HundredWide;
        if (wide)
        {
            document.ColumnWidth = ColumnWidth;
            document.ColumnGap = ColumnGap;
        }

        var paginator = Paginate(document, width, FourLinePage);
        await Assert.That(FlowRandomElements.Describe(paginator)).IsEqualTo(FlowRandomElements.Describe(Fresh(document, width, FourLinePage)));

        var reusedEdits = 0;
        for (var step = 0; step < Edits; step++)
        {
            var kind = FlowRandomElements.Edit(document, random, StartBlocks + step, kinds, wide);
            var incremental = FlowRandomElements.Describe(paginator);
            if (FlowInternals.GetReusedBlocks(paginator) > 0)
            {
                reusedEdits++;
            }

            await Assert.That(incremental).IsEqualTo(FlowRandomElements.Describe(Fresh(document, width, FourLinePage))).Because($"seed {seed}, step {step}, edit {kind}");
        }

        if (expectReuse)
        {
            await Assert.That(reusedEdits).IsGreaterThan(0);
        }
    }

    /// <summary>A document with a figure that stays at its anchor line continues from the first changed block, lays out the edited block and takes the blocks after it.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task AnEditAfterAFigureLaysOutOnlyTheBlocksFromTheEdit()
    {
        var document = Long();
        document.Blocks.InsertBefore(BlockAt(document, 1), FigureParagraph(false));
        var paginator = Paginate(document, HundredWide, FourLinePage);
        _ = paginator.PageCount;

        SetText(document, NearTheEnd + 1, Replacement);
        var before = FlowInternals.LaidOutBlockCount;
        _ = paginator.PageCount;
        var laidOut = FlowInternals.LaidOutBlockCount - before;

        await Assert.That(FlowInternals.GetReusedBlocks(paginator)).IsEqualTo(NearTheEnd + 1);
        await Assert.That(laidOut).IsEqualTo(EditedBlock);
        await Assert.That(FlowRandomElements.Describe(paginator)).IsEqualTo(FlowRandomElements.Describe(Fresh(document, HundredWide, FourLinePage)));
    }

    /// <summary>A document with a figure that moves lays out only the blocks from the edit in each of the passes that find the place of the figure.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task AnEditAfterAMovingFigureLaysOutOnlyTheBlocksFromTheEditInEachPass()
    {
        var document = Long();
        document.Blocks.InsertBefore(BlockAt(document, 1), FigureParagraph(true));
        var paginator = Paginate(document, HundredWide, FourLinePage);
        _ = paginator.PageCount;
        var blocks = FlowInternals.LaidOutBlockCount;
        var build = Fresh(document, HundredWide, FourLinePage);
        _ = build.PageCount;
        var fullPagination = FlowInternals.LaidOutBlockCount - blocks;

        SetText(document, NearTheEnd + 1, Replacement);
        var before = FlowInternals.LaidOutBlockCount;
        _ = paginator.PageCount;
        var laidOut = FlowInternals.LaidOutBlockCount - before;

        await Assert.That(fullPagination).IsGreaterThan(Paragraphs);
        await Assert.That(FlowInternals.GetReusedBlocks(paginator)).IsGreaterThan(0);
        await Assert.That(laidOut).IsLessThanOrEqualTo(BlocksFromTheEdit * PassAllowance);
        await Assert.That(FlowRandomElements.Describe(paginator)).IsEqualTo(FlowRandomElements.Describe(Fresh(document, HundredWide, FourLinePage)));
    }

    /// <summary>A document with a block container continues from the first changed block, also when the container is among the blocks that keep their layout.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task AnEditAfterABlockContainerLaysOutOnlyTheBlocksFromTheEdit()
    {
        var document = Long();
        document.Blocks.InsertBefore(BlockAt(document, 1), new BlockUIContainer(new SizedChild(new(ElementWidth, ElementHeight))) { Margin = default });
        var paginator = Paginate(document, HundredWide, FourLinePage);
        _ = paginator.PageCount;

        SetText(document, NearTheEnd + 1, Replacement);
        var before = FlowInternals.LaidOutBlockCount;
        _ = paginator.PageCount;
        var laidOut = FlowInternals.LaidOutBlockCount - before;

        await Assert.That(FlowInternals.GetReusedBlocks(paginator)).IsEqualTo(NearTheEnd + 1);
        await Assert.That(laidOut).IsEqualTo(EditedBlock);
        await Assert.That(FlowRandomElements.Describe(paginator)).IsEqualTo(FlowRandomElements.Describe(Fresh(document, HundredWide, FourLinePage)));
    }

    /// <summary>An element that changed its size without a change of the document is measured again, so the pages are those of a full pagination.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task AContainerThatChangedItsSizeIsLaidOutAgain()
    {
        var document = Long();
        var element = new SizedChild(new(ElementWidth, ElementHeight));
        document.Blocks.InsertBefore(BlockAt(document, 1), new BlockUIContainer(element) { Margin = default });
        var paginator = Paginate(document, HundredWide, FourLinePage);
        _ = paginator.PageCount;

        element.Resize(new(ElementWidth, ElementHeight * Taller));
        SetText(document, NearTheEnd + 1, Replacement);

        await Assert.That(FlowRandomElements.Describe(paginator)).IsEqualTo(FlowRandomElements.Describe(Fresh(document, HundredWide, FourLinePage)));
    }

    /// <summary>A change of the height of the pages leaves the layout of the document as it is and cuts it into pages again.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ANewPageHeightCutsTheLayoutAgainWithoutLayingItOutAgain()
    {
        var document = Long();
        var paginator = Paginate(document, HundredWide, FourLinePage);
        _ = paginator.PageCount;
        var hosts = FlowInternals.DocumentHostCount;
        var blocks = FlowInternals.LaidOutBlockCount;
        var layouts = FlowInternals.LayoutBuildCount;

        paginator.PageSize = new(HundredWide, TallPage);
        _ = paginator.PageCount;

        await Assert.That(FlowInternals.DocumentHostCount - hosts).IsEqualTo(0);
        await Assert.That(FlowInternals.LaidOutBlockCount - blocks).IsEqualTo(0);
        await Assert.That(FlowInternals.LayoutBuildCount - layouts).IsEqualTo(0);
        await Assert.That(FlowInternals.GetReusedBlocks(paginator)).IsEqualTo(Paragraphs);
        await Assert.That(FlowRandomElements.Describe(paginator)).IsEqualTo(FlowRandomElements.Describe(Fresh(document, HundredWide, TallPage)));
    }

    /// <summary>A change of the number of columns of the pages, which leaves the width of a column as it is, cuts the layout into pages again.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ANewNumberOfColumnsCutsTheLayoutAgainWithoutLayingItOutAgain()
    {
        var document = Long();
        document.ColumnWidth = ColumnWidth;
        document.ColumnGap = ColumnGap;
        document.IsColumnWidthFlexible = false;
        var paginator = Paginate(document, TwoColumnPageWidth, FourLinePage);
        _ = paginator.PageCount;
        var blocks = FlowInternals.LaidOutBlockCount;

        paginator.PageSize = new(ThreeColumnPageWidth, FourLinePage);
        _ = paginator.PageCount;

        await Assert.That(FlowInternals.LaidOutBlockCount - blocks).IsEqualTo(0);
        await Assert.That(FlowRandomElements.Describe(paginator)).IsEqualTo(FlowRandomElements.Describe(Fresh(document, ThreeColumnPageWidth, FourLinePage)));
    }

    /// <summary>A change of the page padding that leaves the width of a column as it is cuts the layout into pages again and lays out only the last block, which a layout never takes over.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ANewPagePaddingCutsTheLayoutAgainWithoutLayingItOutAgain()
    {
        var document = Long();
        document.ColumnWidth = ColumnWidth;
        document.IsColumnWidthFlexible = false;
        var paginator = Paginate(document, HundredWide, FourLinePage);
        _ = paginator.PageCount;
        var blocks = FlowInternals.LaidOutBlockCount;

        document.PagePadding = new(0, FontSize, 0, FontSize);
        _ = paginator.PageCount;

        await Assert.That(FlowInternals.LaidOutBlockCount - blocks).IsEqualTo(LastBlock);
        await Assert.That(FlowRandomElements.Describe(paginator)).IsEqualTo(FlowRandomElements.Describe(Fresh(document, HundredWide, FourLinePage)));
    }

    /// <summary>A change of the page width changes the width of a column and so lays everything out again.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ANewPageWidthLaysEverythingOutAgain()
    {
        var document = Long();
        var paginator = Paginate(document, HundredWide, FourLinePage);
        _ = paginator.PageCount;

        paginator.PageSize = new(TwoColumnPageWidth, FourLinePage);
        _ = paginator.PageCount;

        await Assert.That(FlowInternals.GetReusedBlocks(paginator)).IsEqualTo(0);
        await Assert.That(FlowRandomElements.Describe(paginator)).IsEqualTo(FlowRandomElements.Describe(Fresh(document, TwoColumnPageWidth, FourLinePage)));
    }

    /// <summary>After random edits and random changes of the page size the pages are those of a full pagination.</summary>
    /// <param name="seed">The seed of the random numbers.</param>
    /// <param name="kinds">The kinds of elements of the document.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(21, FlowElementKinds.None)]
    [Arguments(22, FlowElementKinds.None)]
    [Arguments(23, FlowElementKinds.BlockContainers)]
    [Arguments(24, FlowElementKinds.Figures)]
    [Arguments(25, FlowElementKinds.Figures | FlowElementKinds.BlockContainers)]
    public async Task RandomEditsAndPageSizesYieldTheSamePagesAsAFullPagination(int seed, FlowElementKinds kinds)
    {
        var random = new EditRandom(seed);
        var document = kinds == FlowElementKinds.None ? FlowRandomDocuments.Create(random) : FlowRandomElements.Create(random, kinds, true);
        document.ColumnWidth = ColumnWidth;
        document.ColumnGap = ColumnGap;
        document.IsColumnWidthFlexible = false;
        (double Width, double Height)[] sizes =
        [
            (TwoColumnPageWidth, FourLinePage),
            (ThreeColumnPageWidth, FourLinePage),
            (TwoColumnPageWidth, TallPage),
            (HundredWide, FourLinePage),
            (ThreeColumnPageWidth, TallPage),
        ];
        var paginator = Paginate(document, sizes[0].Width, sizes[0].Height);
        var size = sizes[0];
        await Assert.That(FlowRandomElements.Describe(paginator)).IsEqualTo(FlowRandomElements.Describe(Fresh(document, size.Width, size.Height)));
        for (var step = 0; step < Edits; step++)
        {
            if (random.Chance(Halves))
            {
                size = sizes[random.Next(sizes.Length)];
                paginator.PageSize = new(size.Width, size.Height);
            }

            if (random.Chance(Halves))
            {
                _ = FlowRandomElements.Edit(document, random, StartBlocks + step, kinds == FlowElementKinds.None ? FlowElementKinds.BlockContainers : kinds, true);
            }

            await Assert.That(FlowRandomElements.Describe(paginator)).IsEqualTo(FlowRandomElements.Describe(Fresh(document, size.Width, size.Height))).Because($"seed {seed}, step {step}");
        }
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

    /// <summary>Creates a paragraph that holds a figure and two lines of text.</summary>
    /// <param name="moves">Whether the figure sits at the bottom of the content area, which is not where its anchor is.</param>
    /// <returns>The paragraph.</returns>
    private static Paragraph FigureParagraph(bool moves)
    {
        var figure = new Figure { Width = new(FigureWidth), HorizontalAnchor = FigureHorizontalAnchor.ColumnLeft, Margin = default, Padding = default };
        if (moves)
        {
            figure.Height = new(FigureHeight);
            figure.VerticalAnchor = FigureVerticalAnchor.ContentBottom;
        }

        figure.Blocks.Add(TextParagraph("fig"));
        var anchor = new Paragraph { Margin = default };
        anchor.Inlines.Add(figure);
        anchor.Inlines.Add(new Run(Lines(ParagraphLines, 'q')));
        return anchor;
    }
}
