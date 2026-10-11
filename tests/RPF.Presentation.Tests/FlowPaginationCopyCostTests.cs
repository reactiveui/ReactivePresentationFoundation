// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Globalization;
using System.Reflection;
using System.Windows.Documents;
using static RPF.Presentation.Tests.FlowLayoutTestSupport;
using static RPF.Presentation.Tests.FlowPageTestSupport;
using static RPF.Presentation.Tests.FlowRandomDocuments;

namespace RPF.Presentation.Tests;

/// <summary>
/// Verifies what the repagination after an edit costs for the copy of the document and the hidden editor that holds it: the editor remembers no history of its copy,
/// the editor and the copy of the pagination before are kept and only the blocks from the first changed one are copied again, and what an edit allocates grows little
/// with the number of blocks that it did not change.
/// </summary>
[NotInParallel]
public sealed class FlowPaginationCopyCostTests
{
    /// <summary>The number of paragraphs of the short document.</summary>
    private const int Paragraphs = 30;

    /// <summary>The number of paragraphs of a document that is a quarter of the long one.</summary>
    private const int ShortDocument = 100;

    /// <summary>The number of paragraphs of the long document.</summary>
    private const int LongDocument = 400;

    /// <summary>The number of letters that the first lines of a document use.</summary>
    private const int LettersInUse = 20;

    /// <summary>The number of lines of a paragraph.</summary>
    private const int ParagraphLines = 2;

    /// <summary>The share of the paragraphs that at most are copied again.</summary>
    private const int CopiedShare = 2;

    /// <summary>The number of edits before the measured ones.</summary>
    private const int WarmUps = 3;

    /// <summary>The number of edits that the cost is measured over.</summary>
    private const int Edits = 4;

    /// <summary>The number of paragraphs at the end of a document that an edit near the end leaves between its paragraph and the end.</summary>
    private const int FromTheEnd = 3;

    /// <summary>The number of blocks that an edit near the end copies: the edited block, because the two after it equal their copy.</summary>
    private const int BlocksFromTheEdit = 1;

    /// <summary>How many times more an edit near the end may allocate in a document of 4 times the paragraphs; a copy of the whole document makes it 4.</summary>
    private const double GrowthBudget = 3;

    /// <summary>The number of times that the edits of a test are repeated.</summary>
    private const int Rounds = 3;

    /// <summary>The number of comparisons whose allocations are measured.</summary>
    private const int Comparisons = 100;

    /// <summary>The width of the figure.</summary>
    private const double FigureWidth = 40;

    /// <summary>The height of the figure.</summary>
    private const double FigureHeight = 28;

    /// <summary>The flags that find a member whatever its visibility.</summary>
    private const BindingFlags AnyMember = BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic;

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

    /// <summary>The hidden editor of a pagination does not clone its copy of the document to remember it for undo, which no one can undo in it.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task TheHiddenEditorRemembersNoHistoryOfItsCopy()
    {
        var document = Long(Paragraphs);
        var paginator = Paginate(document, HundredWide, FourLinePage);
        _ = paginator.PageCount;

        SetText(document, Paragraphs - FromTheEnd, Replacement);
        var before = FlowInternals.BlockCloneCount;
        _ = paginator.PageCount;

        await Assert.That(FlowInternals.BlockCloneCount - before).IsLessThan(Paragraphs / CopiedShare);
    }

    /// <summary>An edit near the end repaginates in the editor and the copy of the document of the pagination before, which are not created again.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task AnEditNearTheEndKeepsTheEditorAndTheCopyOfThePaginationBefore()
    {
        var document = Long(Paragraphs);
        var paginator = Paginate(document, HundredWide, FourLinePage);
        _ = paginator.PageCount;
        var editor = FlowInternals.GetKeptEditor(paginator);

        SetText(document, Paragraphs - FromTheEnd, Replacement);
        var hosts = FlowInternals.DocumentHostCount;
        var clones = FlowInternals.DocumentCloneCount;
        _ = paginator.PageCount;

        await Assert.That(FlowInternals.DocumentHostCount - hosts).IsEqualTo(0);
        await Assert.That(FlowInternals.DocumentCloneCount - clones).IsEqualTo(0);
        await Assert.That(FlowInternals.GetKeptEditor(paginator)).IsSameReferenceAs(editor);
    }

    /// <summary>An edit near the end copies only the edited block, and takes the others from the copy of the pagination before.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task AnEditNearTheEndCopiesOnlyTheBlocksFromTheEdit()
    {
        var document = Long(Paragraphs);
        var paginator = Paginate(document, HundredWide, FourLinePage);
        _ = paginator.PageCount;

        SetText(document, Paragraphs - FromTheEnd, Replacement);
        var before = FlowInternals.CopiedBlockCount;
        _ = paginator.PageCount;

        await Assert.That(FlowInternals.CopiedBlockCount - before).IsEqualTo(BlocksFromTheEdit);
    }

    /// <summary>An edit near the end of a document with a figure that moves repaginates every pass in the editor and the copy of the pagination before, and copies only the edited block.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task AnEditNearTheEndOfADocumentWithAFigureKeepsTheEditorAndTheCopy()
    {
        var document = Long(Paragraphs);
        document.Blocks.InsertBefore(BlockAt(document, 1), MovingFigureParagraph());
        var paginator = Paginate(document, HundredWide, FourLinePage);
        _ = paginator.PageCount;
        var editor = FlowInternals.GetKeptEditor(paginator);

        SetText(document, Paragraphs - FromTheEnd + 1, Replacement);
        var hosts = FlowInternals.DocumentHostCount;
        var copied = FlowInternals.CopiedBlockCount;
        _ = paginator.PageCount;

        await Assert.That(editor).IsNotNull();
        await Assert.That(FlowInternals.DocumentHostCount - hosts).IsEqualTo(0);
        await Assert.That(FlowInternals.CopiedBlockCount - copied).IsEqualTo(1);
        await Assert.That(FlowInternals.GetKeptEditor(paginator)).IsSameReferenceAs(editor);
        await Assert.That(FlowRandomElements.Describe(paginator)).IsEqualTo(FlowRandomElements.Describe(Fresh(document)));
    }

    /// <summary>Comparing a block with its copy, which a repagination does for every block that it keeps, allocates nothing.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ComparingABlockWithItsCopyAllocatesNothing()
    {
        var paragraph = new Paragraph(new Run("abc") { FontWeight = FontWeights.Bold }) { Margin = new(1), TextAlignment = TextAlignment.Right };
        paragraph.Inlines.Add(new Span(new Run("def")) { FontStyle = FontStyles.Italic });
        _ = Document(paragraph);
        var copy = CloneTopLevelBlock(paragraph);
        var match = MatchBlockFunction();
        var same = match(paragraph, copy);
        for (var comparison = 0; comparison < WarmUps; comparison++)
        {
            same &= match(paragraph, copy);
        }

        var before = GC.GetAllocatedBytesForCurrentThread();
        for (var comparison = 0; comparison < Comparisons; comparison++)
        {
            same &= match(paragraph, copy);
        }

        var allocated = GC.GetAllocatedBytesForCurrentThread() - before;

        await Assert.That(same).IsTrue();
        await Assert.That(allocated).IsEqualTo(0);
    }

    /// <summary>Several edits before the pages are asked for give the pages of a full pagination, whatever the kept copy of the pagination before held.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task SeveralEditsBeforeThePagesAreAskedForGiveThePagesOfAFullPagination()
    {
        var document = Long(Paragraphs);
        var paginator = Paginate(document, HundredWide, FourLinePage);
        _ = paginator.PageCount;

        for (var round = 0; round < Rounds; round++)
        {
            SetText(document, Paragraphs - FromTheEnd, Replacement + round.ToString(CultureInfo.InvariantCulture));
            SetText(document, Paragraphs / CopiedShare, Replacement + (round * CopiedShare).ToString(CultureInfo.InvariantCulture));
            _ = paginator.PageCount;
            var twin = Paginate(Copy(document), HundredWide, FourLinePage);
            _ = twin.PageCount;

            await Assert.That(FlowInternals.DescribeColumns(paginator)).IsEqualTo(FlowInternals.DescribeColumns(twin)).Because($"round {round}");
        }
    }

    /// <summary>Blocks that an edit adds and removes at the end give the pages of a full pagination, with the copy of the pagination before kept as far as it stays.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task BlocksThatAreAddedAndRemovedGiveThePagesOfAFullPagination()
    {
        var document = Long(Paragraphs);
        var paginator = Paginate(document, HundredWide, FourLinePage);
        _ = paginator.PageCount;

        for (var round = 0; round < Rounds; round++)
        {
            document.Blocks.Add(LinesParagraph(ParagraphLines, (char)('a' + round)));
            _ = paginator.PageCount;
            await Assert.That(FlowInternals.DescribeColumns(paginator)).IsEqualTo(FullColumns(document)).Because($"added, round {round}");

            _ = document.Blocks.Remove(document.Blocks.LastBlock!);
            _ = document.Blocks.Remove(document.Blocks.LastBlock!);
            _ = paginator.PageCount;
            await Assert.That(FlowInternals.DescribeColumns(paginator)).IsEqualTo(FullColumns(document)).Because($"removed, round {round}");
        }
    }

    /// <summary>What an edit near the end allocates does not grow with the number of blocks before it: a document four times as long costs less than two and a quarter times as much.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task WhatAnEditNearTheEndAllocatesGrowsLittleWithTheBlocksBeforeIt()
    {
        var shortCost = MeasureEditNearTheEnd(ShortDocument);
        var longCost = MeasureEditNearTheEnd(LongDocument);

        await Assert.That(longCost).IsLessThan((long)(shortCost * GrowthBudget)).Because($"short {shortCost} bytes, long {longCost} bytes per edit");
    }

    /// <summary>Measures what the repagination after an edit near the end of a document allocates, on average over a few edits.</summary>
    /// <param name="paragraphs">The number of paragraphs of the document.</param>
    /// <returns>The bytes that the current thread allocated for one edit and repagination.</returns>
    private static long MeasureEditNearTheEnd(int paragraphs)
    {
        var document = Long(paragraphs);
        var paginator = Paginate(document, HundredWide, FourLinePage);
        _ = paginator.PageCount;
        for (var edit = 0; edit < WarmUps; edit++)
        {
            SetText(document, paragraphs - FromTheEnd, Replacement + edit.ToString(CultureInfo.InvariantCulture));
            _ = paginator.PageCount;
        }

        long total = 0;
        for (var edit = 0; edit < Edits; edit++)
        {
            SetText(document, paragraphs - FromTheEnd, Replacement + (WarmUps + edit).ToString(CultureInfo.InvariantCulture));
            var before = GC.GetAllocatedBytesForCurrentThread();
            _ = paginator.PageCount;
            total += GC.GetAllocatedBytesForCurrentThread() - before;
        }

        return total / Edits;
    }

    /// <summary>Gets the paginator of a document that is paginated from scratch.</summary>
    /// <param name="document">The document.</param>
    /// <returns>The paginator.</returns>
    private static DocumentPaginator Fresh(FlowDocument document)
    {
        var paginator = FlowInternals.CreateFreshPaginator(document);
        paginator.PageSize = new(HundredWide, FourLinePage);
        return paginator;
    }

    /// <summary>Copies a top level block the way the paginator copies it.</summary>
    /// <param name="block">The block.</param>
    /// <returns>The copy.</returns>
    private static Block CloneTopLevelBlock(Block block)
    {
        var standIn = typeof(FlowDocument).Assembly.GetType("System.Windows.Documents.FlowDocumentPaginator")!.GetProperty("InlineStandIn", AnyMember)!.GetValue(null);
        var clone = typeof(FlowDocument).GetMethod(nameof(CloneTopLevelBlock), AnyMember, [typeof(Block), typeof(Func<InlineUIContainer, InlineUIContainer>)])!;
        return (Block)clone.Invoke(null, [block, standIn])!;
    }

    /// <summary>Gets the comparison of a block with its copy that the paginator makes, as a delegate that a call does not allocate for.</summary>
    /// <returns>The comparison.</returns>
    private static Func<Block, Block, bool> MatchBlockFunction() =>
        typeof(FlowDocument).Assembly.GetType("System.Windows.Documents.FlowCloneMatcher")!.GetMethod("MatchBlock", AnyMember, [typeof(Block), typeof(Block)])!
            .CreateDelegate<Func<Block, Block, bool>>();

    /// <summary>Creates a paragraph that holds a figure at the bottom of the content area, which is not where its anchor is, and two lines of text.</summary>
    /// <returns>The paragraph.</returns>
    private static Paragraph MovingFigureParagraph()
    {
        var figure = new Figure
        {
            Width = new(FigureWidth),
            Height = new(FigureHeight),
            HorizontalAnchor = FigureHorizontalAnchor.ColumnLeft,
            VerticalAnchor = FigureVerticalAnchor.ContentBottom,
            Margin = default,
            Padding = default,
        };
        figure.Blocks.Add(TextParagraph("fig"));
        var anchor = new Paragraph { Margin = default };
        anchor.Inlines.Add(figure);
        anchor.Inlines.Add(new Run(Lines(ParagraphLines, 'q')));
        return anchor;
    }

    /// <summary>Describes the columns that a full pagination of a copy of a document cuts.</summary>
    /// <param name="document">The document.</param>
    /// <returns>The description.</returns>
    private static string FullColumns(FlowDocument document)
    {
        var twin = Paginate(Copy(document), HundredWide, FourLinePage);
        _ = twin.PageCount;
        return FlowInternals.DescribeColumns(twin);
    }

    /// <summary>Creates a document with the paragraphs of another one, whose pages a full pagination computes.</summary>
    /// <param name="document">The document.</param>
    /// <returns>The copy.</returns>
    private static FlowDocument Copy(FlowDocument document)
    {
        var copy = Document();
        for (var index = 0; index < document.Blocks.Count; index++)
        {
            copy.Blocks.Add(TextParagraph(((Run)((Paragraph)document.Blocks[index]).Inlines.FirstInline!).Text));
        }

        return copy;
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
