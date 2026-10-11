// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Documents;
using static RPF.Presentation.Tests.FlowLayoutTestSupport;
using static RPF.Presentation.Tests.FlowPageTestSupport;
using static RPF.Presentation.Tests.FlowRandomDocuments;

namespace RPF.Presentation.Tests;

/// <summary>
/// Verifies what a repagination after an edit does again for the blocks that it does not lay out again: the description of the layout for the planner is made only
/// for the blocks that were laid out again, the text of the document is not built, and the glyphs of the blocks that are taken over are not copied, so that what an
/// edit allocates grows little with the number of blocks after it.
/// </summary>
[NotInParallel]
public sealed class FlowPaginationReuseCostTests
{
    /// <summary>The number of paragraphs of the long document.</summary>
    private const int Paragraphs = 30;

    /// <summary>The number of paragraphs of a document that is a quarter of the long one.</summary>
    private const int ShortDocument = 100;

    /// <summary>The number of paragraphs of the long document of the allocation test.</summary>
    private const int LongDocument = 400;

    /// <summary>The number of letters that the first lines of a document use.</summary>
    private const int LettersInUse = 20;

    /// <summary>The number of lines of a paragraph.</summary>
    private const int ParagraphLines = 2;

    /// <summary>The index of a paragraph in the middle of the long document.</summary>
    private const int Middle = 10;

    /// <summary>The index of the paragraph near the start that the allocation test edits.</summary>
    private const int NearTheStart = 2;

    /// <summary>The number of edits before the measured ones.</summary>
    private const int WarmUps = 3;

    /// <summary>The number of edits that the cost is measured over.</summary>
    private const int Edits = 4;

    /// <summary>
    /// The bytes that an edit near the start may allocate for each block after it: the segments of the text of the copy, which every layout builds for the whole copy, are about
    /// 250 bytes for a paragraph of the test, and the copy of the lists of glyphs and chunks with the description of every unit added more than 800.
    /// </summary>
    private const int BytesPerBlockAfterTheEdit = 640;

    /// <summary>The height of the pages of the tall page test.</summary>
    private const double TallPage = 70;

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

    /// <summary>An edit that keeps the height of its block describes only the lines of that block to the planner; the units of the other blocks are those of the pagination before.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task AnEditThatKeepsTheHeightDescribesOnlyTheEditedBlock()
    {
        var document = Long(Paragraphs);
        var paginator = Paginate(document, HundredWide, FourLinePage);
        _ = paginator.PageCount;

        SetText(document, Middle, Lines(ParagraphLines, 'y'));
        var units = FlowInternals.DescribedUnitCount;
        _ = paginator.PageCount;

        await Assert.That(FlowInternals.DescribedUnitCount - units).IsEqualTo(ParagraphLines);
        await Assert.That(FlowRandomElements.Describe(paginator)).IsEqualTo(FlowRandomElements.Describe(Fresh(document, HundredWide, FourLinePage)));
    }

    /// <summary>An edit in the first block still takes the description of the blocks after it.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task AnEditInTheFirstBlockDescribesOnlyThatBlock()
    {
        var document = Long(Paragraphs);
        var paginator = Paginate(document, HundredWide, FourLinePage);
        _ = paginator.PageCount;

        SetText(document, 0, Lines(ParagraphLines, 'y'));
        var units = FlowInternals.DescribedUnitCount;
        _ = paginator.PageCount;

        await Assert.That(FlowInternals.DescribedUnitCount - units).IsEqualTo(ParagraphLines);
        await Assert.That(FlowRandomElements.Describe(paginator)).IsEqualTo(FlowRandomElements.Describe(Fresh(document, HundredWide, FourLinePage)));
    }

    /// <summary>A new page height of a document that did not change cuts the description of the layout again and describes no unit.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ANewPageHeightDescribesNoUnit()
    {
        var document = Long(Paragraphs);
        var paginator = Paginate(document, HundredWide, FourLinePage);
        _ = paginator.PageCount;

        paginator.PageSize = new(HundredWide, TallPage);
        var units = FlowInternals.DescribedUnitCount;
        _ = paginator.PageCount;

        await Assert.That(FlowInternals.DescribedUnitCount - units).IsEqualTo(0);
        await Assert.That(FlowRandomElements.Describe(paginator)).IsEqualTo(FlowRandomElements.Describe(Fresh(document, HundredWide, TallPage)));

        paginator.PageSize = new(HundredWide, FourLinePage);
        await Assert.That(FlowRandomElements.Describe(paginator)).IsEqualTo(FlowRandomElements.Describe(Fresh(document, HundredWide, FourLinePage)));
    }

    /// <summary>A repagination after an edit does not build the text of the document: whether the document has text is found from its first blocks.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task AnEditRepaginatesWithoutBuildingTheTextOfTheDocument()
    {
        var document = Long(Paragraphs);
        var paginator = Paginate(document, HundredWide, FourLinePage);
        _ = paginator.PageCount;

        SetText(document, Middle, Lines(ParagraphLines, 'y'));
        var built = FlowInternals.PlainTextBuildCount;
        _ = paginator.PageCount;

        await Assert.That(FlowInternals.PlainTextBuildCount - built).IsEqualTo(0);
        await Assert.That(FlowRandomElements.Describe(paginator)).IsEqualTo(FlowRandomElements.Describe(Fresh(document, HundredWide, FourLinePage)));
    }

    /// <summary>A document without text has no columns, and a document whose only text is in its last block has them, as a full pagination finds.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ADocumentWhoseTextIsInItsLastBlockIsPaginated()
    {
        var document = new FlowDocument();
        document.Blocks.Add(new Section());
        document.Blocks.Add(new Section());
        var paginator = Paginate(document, HundredWide, FourLinePage);
        await Assert.That(FlowInternals.DescribeColumns(paginator)).IsEqualTo(string.Empty);

        ((Section)BlockAt(document, 1)).Blocks.Add(LinesParagraph(ParagraphLines));
        _ = paginator.PageCount;
        await Assert.That(FlowInternals.DescribeColumns(paginator)).IsNotEqualTo(string.Empty);
        await Assert.That(FlowRandomElements.Describe(paginator)).IsEqualTo(FlowRandomElements.Describe(Fresh(document, HundredWide, FourLinePage)));
    }

    /// <summary>
    /// An empty section that forces a page break hands the break on to the first line after it: the pages stay those of a full pagination when the section is added
    /// before blocks that are taken over, when a block after it is edited, and when it is removed again.
    /// </summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task AnEmptySectionThatBreaksBeforeTheBlocksAfterItKeepsItsBreak()
    {
        var document = Long(Paragraphs);
        var paginator = Paginate(document, HundredWide, FourLinePage);
        _ = paginator.PageCount;

        var section = new Section { BreakPageBefore = true };
        document.Blocks.InsertBefore(BlockAt(document, Middle), section);
        await Assert.That(FlowRandomElements.Describe(paginator)).IsEqualTo(FlowRandomElements.Describe(Fresh(document, HundredWide, FourLinePage)));

        SetText(document, Middle + ParagraphLines, Lines(ParagraphLines, 'y'));
        await Assert.That(FlowRandomElements.Describe(paginator)).IsEqualTo(FlowRandomElements.Describe(Fresh(document, HundredWide, FourLinePage)));

        SetText(document, NearTheStart, Lines(ParagraphLines, 'z'));
        await Assert.That(FlowRandomElements.Describe(paginator)).IsEqualTo(FlowRandomElements.Describe(Fresh(document, HundredWide, FourLinePage)));

        _ = document.Blocks.Remove(section);
        await Assert.That(FlowRandomElements.Describe(paginator)).IsEqualTo(FlowRandomElements.Describe(Fresh(document, HundredWide, FourLinePage)));
    }

    /// <summary>
    /// What an edit near the start allocates grows little with the number of blocks after it: the blocks after the edit are taken over without copying their glyphs
    /// and their description is not made again, so a document with three hundred more paragraphs costs little more for each of them.
    /// </summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task WhatAnEditNearTheStartAllocatesGrowsLittleWithTheBlocksAfterIt()
    {
        var shortCost = MeasureEditNearTheStart(ShortDocument);
        var longCost = MeasureEditNearTheStart(LongDocument);
        var perBlock = (longCost - shortCost) / (LongDocument - ShortDocument);

        await Assert.That(perBlock).IsLessThan(BytesPerBlockAfterTheEdit).Because($"short {shortCost} bytes, long {longCost} bytes per edit");
    }

    /// <summary>Measures what the repagination after an edit near the start of a document allocates, on average over a few edits that keep the height of the paragraph.</summary>
    /// <param name="paragraphs">The number of paragraphs of the document.</param>
    /// <returns>The bytes that the current thread allocated for one repagination.</returns>
    private static long MeasureEditNearTheStart(int paragraphs)
    {
        var document = Long(paragraphs);
        var paginator = Paginate(document, HundredWide, FourLinePage);
        _ = paginator.PageCount;
        for (var edit = 0; edit < WarmUps; edit++)
        {
            SetText(document, NearTheStart, Lines(ParagraphLines, (char)('k' + edit)));
            _ = paginator.PageCount;
        }

        long total = 0;
        for (var edit = 0; edit < Edits; edit++)
        {
            SetText(document, NearTheStart, Lines(ParagraphLines, (char)('n' + edit)));
            var before = GC.GetAllocatedBytesForCurrentThread();
            _ = paginator.PageCount;
            total += GC.GetAllocatedBytesForCurrentThread() - before;
        }

        return total / Edits;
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
    /// <param name="paragraphs">The number of paragraphs.</param>
    /// <returns>The document.</returns>
    private static FlowDocument Long(int paragraphs)
    {
        var document = Document();
        for (var index = 0; index < paragraphs; index++)
        {
            document.Blocks.Add(LinesParagraph(ParagraphLines, (char)('a' + (index % LettersInUse))));
        }

        return document;
    }
}
