// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Text;
using System.Windows.Documents;
using System.Windows.Threading;
using static RPF.Presentation.Tests.FlowLayoutTestSupport;
using static RPF.Presentation.Tests.FlowPageTestSupport;
using static RPF.Presentation.Tests.FlowRandomDocuments;

namespace RPF.Presentation.Tests;

/// <summary>Verifies that a flow document paginator reports through <c>PagesChanged</c> the pages that an edit changed, and only those.</summary>
[NotInParallel]
public sealed class FlowPagesChangedTests
{
    /// <summary>The page count that WPF reports for the pages from a page to the end.</summary>
    private const int FollowingPages = int.MaxValue / 2;

    /// <summary>The number of paragraphs of the long document.</summary>
    private const int Paragraphs = 30;

    /// <summary>The number of letters that the first lines of the long document use.</summary>
    private const int LettersInUse = 20;

    /// <summary>The number of lines of a paragraph of the long document.</summary>
    private const int ParagraphLines = 2;

    /// <summary>The index of a paragraph in the middle of the long document.</summary>
    private const int Middle = 10;

    /// <summary>The page of the paragraph in the middle: a page holds two paragraphs.</summary>
    private const int MiddlePage = 5;

    /// <summary>The index of the page of the last paragraph.</summary>
    private const int LastPage = 14;

    /// <summary>The height of the pages of the tall page test.</summary>
    private const double TallPage = 70;

    /// <summary>The number of random edits of one run.</summary>
    private const int Edits = 30;

    /// <summary>The number of seconds after which a wait for the dispatcher gives up.</summary>
    private const int GiveUpSeconds = 20;

    /// <summary>The number of lines of the longer paragraph of the length test.</summary>
    private const int LongerLines = 3;

    /// <summary>The space between two columns.</summary>
    private const double ColumnGap = 10;

    /// <summary>The number of characters that the shorter text of the offset test lacks.</summary>
    private const int OneLess = 1;

    /// <summary>The number of characters of a page description that a failure message shows.</summary>
    private const int ShownCharacters = 700;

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

    /// <summary>A change of the text of a paragraph in the middle that keeps its length reports the one page that holds the paragraph.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task AnEditInTheMiddleReportsOnlyItsPage()
    {
        var document = Long();
        var paginator = Paginate(document, HundredWide, FourLinePage);
        _ = paginator.PageCount;
        var changes = Subscribe(paginator);

        SetText(document, Middle, Lines(ParagraphLines, 'x'));
        _ = paginator.PageCount;

        await Assert.That(changes.Count).IsEqualTo(1);
        await Assert.That(changes[0].Start).IsEqualTo(MiddlePage);
        await Assert.That(changes[0].Count).IsEqualTo(1);
    }

    /// <summary>An edit in the last page reports the last page.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task AnEditInTheLastPageReportsTheLastPage()
    {
        var document = Long();
        var paginator = Paginate(document, HundredWide, FourLinePage);
        _ = paginator.PageCount;
        var changes = Subscribe(paginator);

        SetText(document, Paragraphs - 1, Lines(ParagraphLines, 'x'));
        _ = paginator.PageCount;

        await Assert.That(changes.Count).IsEqualTo(1);
        await Assert.That(changes[0].Start).IsEqualTo(LastPage);
        await Assert.That(changes[0].Count).IsEqualTo(1);
    }

    /// <summary>An edit that adds a line moves the pages after it, so the report reaches to the end and covers pages that did not exist before.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task AnEditThatChangesThePageCountReportsToTheEnd()
    {
        var document = Long();
        var paginator = Paginate(document, HundredWide, FourLinePage);
        _ = paginator.PageCount;
        var changes = Subscribe(paginator);

        SetText(document, Middle, Lines(LongerLines, 'x'));
        _ = paginator.PageCount;

        await Assert.That(changes.Count).IsEqualTo(1);
        await Assert.That(changes[0].Start).IsEqualTo(MiddlePage);
        await Assert.That(changes[0].Count).IsEqualTo(FollowingPages);
    }

    /// <summary>An edit that leaves the lines as they are but shortens the text moves the document positions of the pages after it, so those pages are reported too.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task AnEditThatMovesThePositionsOfLaterPagesReportsThem()
    {
        var document = Long();
        var paginator = Paginate(document, HundredWide, FourLinePage);
        _ = paginator.PageCount;
        var pages = paginator.PageCount;
        var changes = Subscribe(paginator);

        SetText(document, Middle, Lines(ParagraphLines, 'x')[..^OneLess]);
        _ = paginator.PageCount;

        await Assert.That(paginator.PageCount).IsEqualTo(pages);
        await Assert.That(changes.Count).IsEqualTo(1);
        await Assert.That(changes[0].Start).IsEqualTo(MiddlePage);
        await Assert.That(changes[0].Start + changes[0].Count).IsGreaterThanOrEqualTo(pages);
    }

    /// <summary>An edit that changes nothing that a page shows raises no event.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task AnEditThatChangesNothingVisibleRaisesNoEvent()
    {
        var document = Long();
        var paginator = Paginate(document, HundredWide, FourLinePage);
        _ = paginator.PageCount;
        var before = Describe(paginator);
        var changes = Subscribe(paginator);

        ParagraphAt(document, Middle).KeepWithNext = true;
        _ = paginator.PageCount;

        await Assert.That(Describe(paginator)).IsEquivalentTo(before);
        await Assert.That(changes.Count).IsEqualTo(0);
    }

    /// <summary>A change of the page size reports every page once.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ANewPageSizeReportsEveryPageOnce()
    {
        var document = Long();
        var paginator = Paginate(document, HundredWide, FourLinePage);
        _ = paginator.PageCount;
        var changes = Subscribe(paginator);

        paginator.PageSize = new(HundredWide, TallPage);
        _ = paginator.PageCount;

        await Assert.That(changes.Count).IsEqualTo(1);
        await Assert.That(changes[0].Start).IsEqualTo(0);
        await Assert.That(changes[0].Count).IsEqualTo(FollowingPages);
    }

    /// <summary>The first pagination of a document raises no event.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task TheFirstPaginationRaisesNoEvent()
    {
        var paginator = Paginate(Long(), HundredWide, FourLinePage);
        var changes = Subscribe(paginator);

        _ = paginator.PageCount;

        await Assert.That(changes.Count).IsEqualTo(0);
    }

    /// <summary>A paginator that has a subscriber repaginates in the background after an edit and raises the event without a request for the pages.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ASubscribedPaginatorRepaginatesInTheBackground()
    {
        var document = Long();
        var paginator = Paginate(document, HundredWide, FourLinePage);
        _ = paginator.PageCount;
        var frame = new DispatcherFrame();
        var changes = new List<PagesChangedEventArgs>();
        paginator.PagesChanged += (_, e) =>
        {
            changes.Add(e);
            frame.Continue = false;
        };
        var timer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(GiveUpSeconds) };
        timer.Tick += (_, _) => frame.Continue = false;
        timer.Start();

        SetText(document, Middle, Lines(ParagraphLines, 'x'));
        await Assert.That(changes.Count).IsEqualTo(0);
        Dispatcher.PushFrame(frame);
        timer.Stop();

        await Assert.That(changes.Count).IsEqualTo(1);
        await Assert.That(changes[0].Start).IsEqualTo(MiddlePage);
        await Assert.That(changes[0].Count).IsEqualTo(1);
    }

    /// <summary>After random edits the reported pages cover every page that differs from the page before, and the first reported page is the first that differs.</summary>
    /// <param name="seed">The seed of the random numbers.</param>
    /// <param name="columns">The number of columns of the pages.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(1, 1)]
    [Arguments(2, 1)]
    [Arguments(3, 1)]
    [Arguments(4, 1)]
    [Arguments(5, 2)]
    [Arguments(6, 2)]
    public async Task RandomEditsReportEveryChangedPage(int seed, int columns)
    {
        var random = new EditRandom(seed);
        var document = Create(random);
        var width = columns == 1 ? HundredWide : (HundredWide * columns) + ColumnGap;
        if (columns > 1)
        {
            document.ColumnWidth = HundredWide;
            document.ColumnGap = ColumnGap;
        }

        var paginator = Paginate(document, width, FourLinePage);
        var changes = Subscribe(paginator);
        var before = Describe(paginator);
        for (var step = 0; step < Edits; step++)
        {
            changes.Clear();
            var kind = Edit(document, random, StartBlocks + step);
            var after = Describe(paginator);
            var expectedStart = FirstDifference(before, after);
            if (expectedStart < 0)
            {
                before = after;
                continue;
            }

            var reason = $"seed {seed}, step {step}, edit {kind}, first different page {expectedStart}, pages {before.Length} to {after.Length}, reported {Format(changes)}, "
                + $"reused bands {FlowInternals.GetReusedBands(paginator)}, first changed {FlowInternals.GetFirstChangedPage(paginator)}\n"
                + $"BEFORE {Trim(before, expectedStart)}\nAFTER {Trim(after, expectedStart)}";

            await Assert.That(changes.Count).IsGreaterThan(0).Because(reason);
            await Assert.That(FirstReported(changes)).IsLessThanOrEqualTo(expectedStart).Because(reason);
            for (var page = expectedStart; page < Math.Max(before.Length, after.Length); page++)
            {
                if (page >= before.Length || page >= after.Length || before[page] != after[page])
                {
                    await Assert.That(IsReported(changes, page)).IsTrue().Because($"{reason}, page {page}");
                }
            }

            before = after;
        }
    }

    /// <summary>Subscribes to the event of a paginator.</summary>
    /// <param name="paginator">The paginator.</param>
    /// <returns>The list that receives the event data.</returns>
    private static List<PagesChangedEventArgs> Subscribe(DocumentPaginator paginator)
    {
        var changes = new List<PagesChangedEventArgs>();
        paginator.PagesChanged += (_, e) => changes.Add(e);
        return changes;
    }

    /// <summary>Gets the first page that any of the events reports.</summary>
    /// <param name="changes">The events.</param>
    /// <returns>The zero based page number.</returns>
    private static int FirstReported(List<PagesChangedEventArgs> changes)
    {
        var first = int.MaxValue;
        foreach (var change in changes)
        {
            first = Math.Min(first, change.Start);
        }

        return first;
    }

    /// <summary>Checks whether one of the events reports a page.</summary>
    /// <param name="changes">The events.</param>
    /// <param name="page">The zero based page number.</param>
    /// <returns>Whether the page is reported.</returns>
    private static bool IsReported(List<PagesChangedEventArgs> changes, int page)
    {
        foreach (var change in changes)
        {
            if (page >= change.Start && (change.Count == FollowingPages || page < change.Start + change.Count))
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>Finds the first page that differs in two descriptions of the pages of a document.</summary>
    /// <param name="before">The pages before.</param>
    /// <param name="after">The pages after.</param>
    /// <returns>The zero based page number, or -1 when the pages are the same.</returns>
    private static int FirstDifference(string[] before, string[] after)
    {
        var common = Math.Min(before.Length, after.Length);
        for (var page = 0; page < common; page++)
        {
            if (before[page] != after[page])
            {
                return page;
            }
        }

        return before.Length == after.Length ? -1 : common;
    }

    /// <summary>Describes each page of a paginator: its size and, for each column, its geometry and text.</summary>
    /// <param name="paginator">The paginator.</param>
    /// <returns>One description for each page.</returns>
    private static string[] Describe(DocumentPaginator paginator)
    {
        var count = paginator.PageCount;
        var pages = new string[count];
        for (var number = 0; number < count; number++)
        {
            using var page = paginator.GetPage(number);
            var builder = new StringBuilder();
            _ = builder.Append(page.Size.Width).Append('x').Append(page.Size.Height).Append('\n');
            foreach (var column in ColumnsOf(page))
            {
                _ = builder.Append(Canvas.GetLeft(column)).Append(' ')
                    .Append(Canvas.GetTop(column)).Append(' ')
                    .Append(column.Width).Append(' ')
                    .Append(column.Height).Append(' ')
                    .Append(Placed(column)).Append('\n');
            }

            pages[number] = builder.ToString();
        }

        return pages;
    }

    /// <summary>Gets the start of a page description.</summary>
    /// <param name="pages">The descriptions.</param>
    /// <param name="page">The page.</param>
    /// <returns>The start of the description.</returns>
    private static string Trim(string[] pages, int page) => page < pages.Length ? pages[page][..Math.Min(pages[page].Length, ShownCharacters)] : "none";

    /// <summary>Writes the reported ranges.</summary>
    /// <param name="changes">The events.</param>
    /// <returns>The start and count of each event.</returns>
    private static string Format(List<PagesChangedEventArgs> changes)
    {
        var builder = new StringBuilder();
        foreach (var change in changes)
        {
            _ = builder.Append(change.Start).Append('+').Append(change.Count).Append(' ');
        }

        return builder.ToString();
    }

    /// <summary>Describes the characters a column shows with their places relative to the top of its band, which do not change when the band only moves in the document.</summary>
    /// <param name="column">The column view.</param>
    /// <returns>The characters and their places.</returns>
    private static string Placed(Canvas column)
    {
        var host = HostOf(column);
        var top = -Canvas.GetTop(host);
        var bottom = top + column.Height;
        var builder = new StringBuilder();
        _ = host.ApplyTemplate();
        var view = ((Decorator)host.Template!.FindName(RichTextBoxTestViews.ContentHostName, host)!).Child;
        using var drawing = new DrawingRecorder();
        view.RenderDrawing(drawing);
        foreach (var command in drawing.Commands)
        {
            if (command is FormattedTextDrawCommand text && text.Origin.Y >= top - Tolerance && text.Origin.Y < bottom - Tolerance)
            {
                _ = builder.Append(text.Text.Text).Append('@').Append(Math.Round(text.Origin.X, 1)).Append(',').Append(Math.Round(text.Origin.Y - top, 1)).Append(';');
            }
        }

        return builder.ToString();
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
}
