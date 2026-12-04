// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Documents;
using static RPF.Presentation.Tests.FlowLayoutTestSupport;
using static RPF.Presentation.Tests.FlowPageTestSupport;

namespace RPF.Presentation.Tests;

/// <summary>Verifies that the paginator lays a document out once for all its pages and columns, and that a column draws only the band of the layout that it shows.</summary>
[NotInParallel]
public sealed class FlowSharedLayoutTests
{
    /// <summary>The number of paragraphs of the long document.</summary>
    private const int Paragraphs = 40;

    /// <summary>The number of lines of a paragraph of the long document.</summary>
    private const int ParagraphLines = 2;

    /// <summary>The width of a page that holds two columns of one hundred pixels with a gap of ten.</summary>
    private const double TwoColumnPageWidth = 300;

    /// <summary>The width of a column of the two column document.</summary>
    private const double ColumnWidth = 100;

    /// <summary>The space between two columns.</summary>
    private const double ColumnGap = 10;

    /// <summary>The number of pages the long document has at least.</summary>
    private const int SeveralPages = 3;

    /// <summary>The number of lines a column of the page holds.</summary>
    private const int LinesPerColumn = 4;

    /// <summary>The number of lines that may be drawn besides the lines of the band: the two lines above it and the two lines below it.</summary>
    private const int SlackLines = 4;

    /// <summary>The number of columns of the two column document.</summary>
    private const int TwoColumns = 2;

    /// <summary>The width and height of the user interface element in the text.</summary>
    private const double ElementSize = 10;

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

    /// <summary>Counting the pages and building every one of them lays the document out once, not once for each column of each page.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task AllPagesOfADocumentShareOneLayout()
    {
        var paginator = Paginate(LongDocument(), HundredWide, FourLinePage);
        var before = FlowInternals.LayoutBuildCount;

        var count = paginator.PageCount;
        BuildAll(paginator, count);

        await Assert.That(count).IsGreaterThanOrEqualTo(SeveralPages);
        await Assert.That(FlowInternals.LayoutBuildCount - before).IsEqualTo(1);
    }

    /// <summary>The columns of a page with several columns share the layout as well.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task TheColumnsOfAPageShareOneLayout()
    {
        var document = LongDocument();
        document.ColumnWidth = ColumnWidth;
        document.ColumnGap = ColumnGap;
        var paginator = Paginate(document, TwoColumnPageWidth, FourLinePage);
        var before = FlowInternals.LayoutBuildCount;

        var count = paginator.PageCount;
        using var first = paginator.GetPage(0);
        BuildAll(paginator, count);

        await Assert.That(ColumnsOf(first).Count).IsEqualTo(TwoColumns);
        await Assert.That(FlowInternals.LayoutBuildCount - before).IsEqualTo(1);
    }

    /// <summary>A change of the document is laid out once again for all the pages, and an unchanged document is not laid out again.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task RepaginatingLaysTheDocumentOutOnceMore()
    {
        var document = LongDocument();
        var paginator = Paginate(document, HundredWide, FourLinePage);
        BuildAll(paginator, paginator.PageCount);
        var before = FlowInternals.LayoutBuildCount;

        BuildAll(paginator, paginator.PageCount);
        var unchanged = FlowInternals.LayoutBuildCount - before;
        ((Run)ParagraphAt(document, Paragraphs / TwoColumns).Inlines.FirstInline!).Text = Lines(ParagraphLines, 'z');
        BuildAll(paginator, paginator.PageCount);

        await Assert.That(unchanged).IsEqualTo(0);
        await Assert.That(FlowInternals.LayoutBuildCount - before).IsEqualTo(1);
    }

    /// <summary>A column draws the text of its band of the layout and not the text of the rest of the document.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task AColumnDrawsOnlyItsBand()
    {
        var paginator = Paginate(LongDocument(), HundredWide, FourLinePage);
        using var page = paginator.GetPage(paginator.PageCount / TwoColumns);
        var column = ColumnsOf(page)[0];
        var host = HostOf(column);
        var top = -Canvas.GetTop(host);
        var bottom = top + column.Height;

        var drawn = DrawnOrigins(host);

        await Assert.That(drawn.Count).IsGreaterThan(0);
        await Assert.That(drawn.Count).IsLessThanOrEqualTo(LinesPerColumn + SlackLines);
        foreach (var y in drawn)
        {
            await Assert.That(y).IsGreaterThanOrEqualTo(top - TwoLines);
            await Assert.That(y).IsLessThanOrEqualTo(bottom + LineHeight);
        }
    }

    /// <summary>The columns show the document of the editor that laid it out, so that positions, text and hit tests of all columns agree.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task TheColumnsShowTheSameDocument()
    {
        var document = LongDocument();
        var paginator = Paginate(document, HundredWide, FourLinePage);
        using var first = paginator.GetPage(0);
        using var second = paginator.GetPage(1);
        var firstHost = HostOf(ColumnsOf(first)[0]);
        var secondHost = HostOf(ColumnsOf(second)[0]);

        await Assert.That(ReferenceEquals(firstHost.Document, secondHost.Document)).IsTrue();
        await Assert.That(TextLengthOf(secondHost.Document)).IsEqualTo(TextLengthOf(document));
    }

    /// <summary>A document with a user interface element inside its text keeps one editor for each column, because the element can sit in one editor only.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task EmbeddedElementsKeepTheEditorOfEachColumn()
    {
        var document = LongDocument();
        ParagraphAt(document, 0).Inlines.Add(new InlineUIContainer(new Border { Width = ElementSize, Height = ElementSize }));
        var paginator = Paginate(document, HundredWide, FourLinePage);
        var before = FlowInternals.LayoutBuildCount;

        var columns = 0;
        var count = paginator.PageCount;
        for (var number = 0; number < count; number++)
        {
            using var page = paginator.GetPage(number);
            columns += ColumnsOf(page).Count;
        }

        await Assert.That(FlowInternals.LayoutBuildCount - before).IsGreaterThanOrEqualTo(1 + columns);
    }

    /// <summary>A block that holds a user interface element is a stand-in on the pages, so it does not need an editor of its own either.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task BlockContainersShareTheLayoutToo()
    {
        var document = LongDocument();
        document.Blocks.Add(new BlockUIContainer(new Border { Width = ElementSize, Height = ElementSize }));
        var paginator = Paginate(document, HundredWide, FourLinePage);
        var before = FlowInternals.LayoutBuildCount;

        BuildAll(paginator, paginator.PageCount);

        await Assert.That(FlowInternals.LayoutBuildCount - before).IsEqualTo(1);
    }

    /// <summary>Gets the vertical origins of the texts that the view of an editor draws.</summary>
    /// <param name="host">The editor of a column.</param>
    /// <returns>The origins.</returns>
    private static List<double> DrawnOrigins(RichTextBox host)
    {
        _ = host.ApplyTemplate();
        var view = ((Decorator)host.Template!.FindName(RichTextBoxTestViews.ContentHostName, host)!).Child;
        using var drawing = new DrawingRecorder();
        view.RenderDrawing(drawing);
        var origins = new List<double>();
        foreach (var command in drawing.Commands)
        {
            if (command is FormattedTextDrawCommand text)
            {
                origins.Add(text.Origin.Y);
            }
        }

        return origins;
    }

    /// <summary>Gets the number of characters in the text of a document.</summary>
    /// <param name="document">The document.</param>
    /// <returns>The number of characters.</returns>
    private static int TextLengthOf(FlowDocument document) => new TextRange(document.ContentStart, document.ContentEnd).Text.Length;

    /// <summary>Builds and disposes every page of a paginator.</summary>
    /// <param name="paginator">The paginator.</param>
    /// <param name="count">The number of pages.</param>
    private static void BuildAll(DocumentPaginator paginator, int count)
    {
        for (var number = 0; number < count; number++)
        {
            paginator.GetPage(number).Dispose();
        }
    }

    /// <summary>Creates a document of paragraphs with two lines of a hundred pixels, which needs several pages of four lines.</summary>
    /// <returns>The document.</returns>
    private static FlowDocument LongDocument()
    {
        var document = Document();
        for (var index = 0; index < Paragraphs; index++)
        {
            document.Blocks.Add(LinesParagraph(ParagraphLines, (char)('a' + (index % CharactersPerHundred))));
        }

        return document;
    }
}
