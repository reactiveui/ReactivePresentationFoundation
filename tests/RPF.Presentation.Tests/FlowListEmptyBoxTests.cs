// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Documents;
using static RPF.Presentation.Tests.FlowLayoutTestSupport;
using static RPF.Presentation.Tests.FlowPageTestSupport;

namespace RPF.Presentation.Tests;

/// <summary>Verifies the layout of lists and items that hold no content, and the markers that the pages of a paginated list draw.</summary>
[NotInParallel]
public sealed class FlowListEmptyBoxTests
{
    /// <summary>The indent the tests give lists.</summary>
    private const double Indent = 30;

    /// <summary>The width of the pages of the tests: room for ten characters.</summary>
    private const double PageWidth = 100;

    /// <summary>The number of items of the paginated list.</summary>
    private const int ItemCount = 6;

    /// <summary>The number of items on the second page of the paginated list.</summary>
    private const int ItemsOnSecondPage = 2;

    /// <summary>The number of texts drawn for the two paragraphs around an empty list.</summary>
    private const int TwoLinesDrawn = 2;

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

    /// <summary>A list without items takes no room and draws nothing, so the blocks around it follow each other.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ListWithoutItemsTakesNoRoom()
    {
        var empty = new List { MarkerStyle = TextMarkerStyle.Decimal, Margin = default, Padding = new(Indent, 0, 0, 0) };
        var editor = Create(Document(TextParagraph("ab"), empty, TextParagraph("cd")));

        await Assert.That(editor.GetCharacterRect(PairLength).Y).IsEqualTo(Inset + LineHeight);
        await Assert.That(DrawnTexts(editor).Count).IsEqualTo(TwoLinesDrawn);
        await Assert.That(DrawnGeometries(editor).Count).IsEqualTo(0);
    }

    /// <summary>An item without blocks takes no room, but it still takes its number.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ItemWithoutBlocksStillCounts()
    {
        var list = new List { MarkerStyle = TextMarkerStyle.Decimal, Margin = default, Padding = new(Indent, 0, 0, 0) };
        list.ListItems.Add(new(TextParagraph("ab")));
        list.ListItems.Add(new());
        list.ListItems.Add(new(TextParagraph("cd")));
        var editor = Create(Document(list));

        var texts = DrawnTexts(editor);

        await Assert.That(texts.Exists(static text => text.Text == "2.")).IsFalse();
        await Assert.That(Find(texts, "3.").Y).IsEqualTo(LineHeight);
        await Assert.That(editor.GetCharacterRect(PairLength).Y).IsEqualTo(Inset + LineHeight);
        await Assert.That(editor.GetCharacterRect(PairLength).X).IsEqualTo(Inset + Indent);
    }

    /// <summary>An item that holds an empty list nests that list without a marker of its own, and the next item goes on counting.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ItemThatHoldsAnEmptyListNestsNoMarker()
    {
        var item = new ListItem(TextParagraph("ab"));
        item.Blocks.Add(new List { MarkerStyle = TextMarkerStyle.Decimal, Margin = default, Padding = new(Indent, 0, 0, 0) });
        var list = new List(item) { MarkerStyle = TextMarkerStyle.Decimal, Margin = default, Padding = new(Indent, 0, 0, 0) };
        list.ListItems.Add(new(TextParagraph("cd")));
        var editor = Create(Document(list));

        var texts = DrawnTexts(editor);

        await Assert.That(Find(texts, "2.").Y).IsEqualTo(LineHeight);
        await Assert.That(editor.GetCharacterRect(PairLength).Y).IsEqualTo(Inset + LineHeight);
    }

    /// <summary>A list that holds only empty items takes no room and keeps the text below it where it was.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ListOfEmptyItemsTakesNoRoom()
    {
        var list = new List { MarkerStyle = TextMarkerStyle.Decimal, Margin = default, Padding = new(Indent, 0, 0, 0) };
        list.ListItems.Add(new());
        list.ListItems.Add(new());
        var editor = Create(Document(TextParagraph("ab"), list, TextParagraph("cd")));

        await Assert.That(editor.GetCharacterRect(PairLength).Y).IsEqualTo(Inset + LineHeight);
    }

    /// <summary>The page that starts in the middle of a list draws the markers of its items with the numbers they have in the list, and not those of the first page.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task PagesDrawTheMarkersOfTheirItems()
    {
        var list = new List { MarkerStyle = TextMarkerStyle.Decimal, Margin = default, Padding = new(Indent, 0, 0, 0) };
        for (var index = 0; index < ItemCount; index++)
        {
            list.ListItems.Add(new(TextParagraph($"i{index}")));
        }

        var paginator = Paginate(Document(list), PageWidth, FourLinePage);
        using var first = paginator.GetPage(0);
        using var second = paginator.GetPage(1);
        var onFirst = MarkersDrawn(first);
        var onSecond = MarkersDrawn(second);

        await Assert.That(onFirst).IsEqualTo("1.2.3.4.");
        await Assert.That(onSecond.Length).IsEqualTo(ItemsOnSecondPage * "5.".Length);
        await Assert.That(onSecond).IsEqualTo("5.6.");
    }

    /// <summary>Collects the marker texts that the column editors of a page draw inside the band of their column.</summary>
    /// <param name="page">The page.</param>
    /// <returns>The markers in order, without separators.</returns>
    private static string MarkersDrawn(DocumentPage page)
    {
        var builder = new System.Text.StringBuilder();
        foreach (var column in ColumnsOf(page))
        {
            var host = HostOf(column);
            var top = -Canvas.GetTop(host);
            var bottom = top + column.Height;
            foreach (var text in ColumnTexts(host))
            {
                var isMarker = text.Text.Length > 0 && text.Text[^1] == '.' && char.IsDigit(text.Text[0]);
                if (isMarker && text.Y >= top - Tolerance && text.Y < bottom - Tolerance)
                {
                    _ = builder.Append(text.Text);
                }
            }
        }

        return builder.ToString();
    }

    /// <summary>Records the text that the editor of a column of a page draws, in the coordinates of the document.</summary>
    /// <param name="host">The editor of the column, whose template is a single border around the view of the document.</param>
    /// <returns>The texts with their origins.</returns>
    private static List<DrawnText> ColumnTexts(RichTextBox host)
    {
        _ = host.ApplyTemplate();
        var border = (Border)host.Template!.FindName(RichTextBoxTestViews.ContentHostName, host)!;
        using var drawing = new DrawingRecorder();
        (border.Child ?? border).RenderDrawing(drawing);
        var result = new List<DrawnText>();
        foreach (var command in drawing.Commands)
        {
            if (command is FormattedTextDrawCommand text)
            {
                result.Add(new(text.Text.Text, text.Origin.X, text.Origin.Y));
            }
        }

        return result;
    }
}
