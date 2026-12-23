// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Documents;
using static RPF.Presentation.Tests.FlowLayoutTestSupport;

namespace RPF.Presentation.Tests;

/// <summary>Verifies the layout of lists: the indent of the items, the markers of every style, the marker offset, the start index, nesting and right to left lists.</summary>
[NotInParallel]
public sealed class FlowListLayoutTests
{
    /// <summary>The indent the tests give lists.</summary>
    private const double Indent = 30;

    /// <summary>The default indent of a list with symbol markers: the measured glyph width and one and a half lines, rounded up to whole lines.</summary>
    private const double SymbolIndent = 42;

    /// <summary>The default indent of a list with numbers of up to three characters.</summary>
    private const double NumberedIndent = 56;

    /// <summary>The start index of the list that counts on.</summary>
    private const int StartIndex = 5;

    /// <summary>The start index of the Latin list that runs from Z to AA.</summary>
    private const int LastLetter = 26;

    /// <summary>The start index of the lower case roman list.</summary>
    private const int ThirdItem = 3;

    /// <summary>The start index of the upper case roman list.</summary>
    private const int EighthItem = 8;

    /// <summary>The explicit marker offset.</summary>
    private const double MarkerOffset = 4;

    /// <summary>The width of the space that a symbol marker takes: the measured font size.</summary>
    private const double SymbolWidth = 10;

    /// <summary>The number of markers that read 1: one for each list.</summary>
    private const int ListCount = 2;

    /// <summary>The padding above the first item.</summary>
    private const double ItemTop = 6;

    /// <summary>The padding of the item whose marker stays where it is.</summary>
    private const double ItemPadding = 10;

    /// <summary>The indent of the first line of the paragraph whose marker stays where it is.</summary>
    private const double FirstLineIndent = 6;

    /// <summary>The number of items in the list that counts to ten.</summary>
    private const int TenItems = 10;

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

    /// <summary>The padding of a list indents its items, and the items stand one below the other.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ItemsAreIndentedByThePaddingOfTheList()
    {
        var editor = Create(Document(Items(TextMarkerStyle.Disc, "ab", "cd")));

        var first = editor.GetCharacterRect(0);
        var second = editor.GetCharacterRect(PairLength);

        await Assert.That(first.X).IsEqualTo(Inset + Indent);
        await Assert.That(first.Y).IsEqualTo(Inset);
        await Assert.That(second.X).IsEqualTo(Inset + Indent);
        await Assert.That(second.Y).IsEqualTo(Inset + LineHeight);
    }

    /// <summary>An automatic padding is the width of the widest marker plus one and a half lines, rounded up to whole lines.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task AutomaticPaddingIsWholeLines()
    {
        var list = Items(TextMarkerStyle.Disc, "ab");
        list.Padding = new(double.NaN);
        var editor = Create(Document(list));

        await Assert.That(editor.GetCharacterRect(0).X).IsEqualTo(Inset + SymbolIndent);
    }

    /// <summary>All four symbol styles measure the actual glyph advance rather than a fraction of em size.</summary>
    /// <param name="style">The marker style.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(TextMarkerStyle.Disc)]
    [Arguments(TextMarkerStyle.Circle)]
    [Arguments(TextMarkerStyle.Square)]
    [Arguments(TextMarkerStyle.Box)]
    public async Task SymbolWidthUsesTheTextBackend(TextMarkerStyle style)
    {
        var list = Items(style, "ab");
        list.Padding = new(double.NaN);
        var editor = Create(Document(list));
        await Assert.That(editor.GetCharacterRect(0).X).IsEqualTo(Inset + SymbolIndent);
    }

    /// <summary>The automatic padding of a numbered list follows the width of its widest number.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task AutomaticPaddingOfANumberedListFollowsTheWidestNumber()
    {
        var texts = new string[TenItems];
        Array.Fill(texts, "a");
        var list = Items(TextMarkerStyle.Decimal, texts);
        list.Padding = new(double.NaN);
        var editor = Create(Document(list));

        await Assert.That(editor.GetCharacterRect(0).X).IsEqualTo(Inset + NumberedIndent);
    }

    /// <summary>Decimal markers count from the start index and stand left of the first line, a half line before the text.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task DecimalMarkersCountFromTheStartIndex()
    {
        var list = Items(TextMarkerStyle.Decimal, "ab", "cd");
        list.StartIndex = StartIndex;
        var editor = Create(Document(list));

        var texts = DrawnTexts(editor);

        var first = Find(texts, "5.");
        var second = Find(texts, "6.");
        await Assert.That(first.X).IsEqualTo(Indent - HalfLine - PairWidth);
        await Assert.That(first.Y).IsEqualTo(0);
        await Assert.That(second.X).IsEqualTo(Indent - HalfLine - PairWidth);
        await Assert.That(second.Y).IsEqualTo(LineHeight);
    }

    /// <summary>An explicit marker offset replaces the half line.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task MarkerOffsetSetsTheGapToTheText()
    {
        var list = Items(TextMarkerStyle.Decimal, "ab");
        list.MarkerOffset = MarkerOffset;
        var editor = Create(Document(list));

        await Assert.That(Find(DrawnTexts(editor), "1.").X).IsEqualTo(Indent - MarkerOffset - PairWidth);
    }

    /// <summary>Latin and roman markers use letters and numerals in both cases.</summary>
    /// <param name="style">The marker style.</param>
    /// <param name="start">The index of the first item.</param>
    /// <param name="first">The marker of the first item.</param>
    /// <param name="second">The marker of the second item.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(TextMarkerStyle.LowerLatin, 1, "a.", "b.")]
    [Arguments(TextMarkerStyle.UpperLatin, LastLetter, "Z.", "AA.")]
    [Arguments(TextMarkerStyle.LowerRoman, ThirdItem, "iii.", "iv.")]
    [Arguments(TextMarkerStyle.UpperRoman, EighthItem, "VIII.", "IX.")]
    public async Task LetterAndRomanMarkersAreNumbered(TextMarkerStyle style, int start, string first, string second)
    {
        var list = Items(style, "ab", "cd");
        list.StartIndex = start;
        var editor = Create(Document(list));

        var texts = DrawnTexts(editor);

        await Assert.That(Find(texts, first).X).IsEqualTo(Indent - HalfLine - (first.Length * FontSize));
        await Assert.That(Find(texts, second).X).IsEqualTo(Indent - HalfLine - (second.Length * FontSize));
    }

    /// <summary>Symbol markers preserve their shapes when the platform lacks Wingdings.</summary>
    /// <param name="style">The marker style.</param>
    /// <param name="text">The Wingdings character.</param>
    /// <param name="fallback">The equivalent Unicode symbol.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(TextMarkerStyle.Disc, "\x9f", "\u25cf")]
    [Arguments(TextMarkerStyle.Circle, "\xa1", "\u25cb")]
    [Arguments(TextMarkerStyle.Square, "\x71", "\u25a0")]
    [Arguments(TextMarkerStyle.Box, "\xa7", "\u25a1")]
    public async Task SymbolMarkersDrawAvailableGlyph(TextMarkerStyle style, string text, string fallback)
    {
        var editor = Create(Document(Items(style, "ab")));
        var installed = false;
        foreach (var family in System.Windows.Media.Fonts.SystemFontFamilies)
        {
            if (string.Equals(family.Source, "Wingdings", StringComparison.OrdinalIgnoreCase))
            {
                installed = true;
                break;
            }
        }

        var marker = Find(DrawnTexts(editor), installed ? text : fallback);
        await Assert.That(marker.X).IsEqualTo(Indent - HalfLine - SymbolWidth);
    }

    /// <summary>A list without markers draws none.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task NoneStyleDrawsNoMarker()
    {
        var editor = Create(Document(Items(TextMarkerStyle.None, "ab")));

        await Assert.That(DrawnTexts(editor).Count).IsEqualTo(1);
        await Assert.That(DrawnGeometries(editor).Count).IsEqualTo(0);
    }

    /// <summary>A list inside an item is indented again, and its markers count on their own.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task NestedListsIndentAgainAndCountOnTheirOwn()
    {
        var inner = Items(TextMarkerStyle.Decimal, "cd");
        var item = new ListItem(TextParagraph("ab"));
        item.Blocks.Add(inner);
        var outer = new List(item) { MarkerStyle = TextMarkerStyle.Decimal, Margin = default, Padding = new(Indent, 0, 0, 0) };
        var editor = Create(Document(outer));

        var nested = editor.GetCharacterRect(PairLength);
        var texts = DrawnTexts(editor);

        var ones = 0;
        foreach (var text in texts)
        {
            ones += text.Text == "1." ? 1 : 0;
        }

        await Assert.That(nested.X).IsEqualTo(Inset + Indent + Indent);
        await Assert.That(nested.Y).IsEqualTo(Inset + LineHeight);
        await Assert.That(ones).IsEqualTo(ListCount);
    }

    /// <summary>A right to left list indents from the right and puts the marker right of the text.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task RightToLeftListIndentsFromTheRight()
    {
        var list = Items(TextMarkerStyle.Decimal, "ab");
        list.FlowDirection = FlowDirection.RightToLeft;
        var editor = Create(Document(list));

        var text = editor.GetCharacterRect(0);
        var marker = Find(DrawnTexts(editor), "1.");

        const double LineRight = ContentWidth - Indent;
        await Assert.That(text.X).IsEqualTo(Inset + LineRight - PairWidth);
        await Assert.That(marker.X).IsEqualTo(LineRight + HalfLine);
    }

    /// <summary>The marker of an item follows the first line of the first paragraph, not the top of the item.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task MarkerStandsOnTheFirstLineOfTheItem()
    {
        var list = Items(TextMarkerStyle.Decimal, "ab");
        list.ListItems.FirstListItem!.Padding = new(0, ItemTop, 0, 0);
        var editor = Create(Document(list));

        await Assert.That(Find(DrawnTexts(editor), "1.").Y).IsEqualTo(ItemTop);
    }

    /// <summary>A larger first-line run moves the marker baseline with the line.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task MarkerBaselineFollowsLargerFirstLineRun()
    {
        var list = Items(TextMarkerStyle.Decimal, "ab");
        var paragraph = (Paragraph)list.ListItems.FirstListItem!.Blocks.FirstBlock!;
        paragraph.Inlines.Add(new Run("large") { FontSize = FontSize + FontSize });
        var editor = Create(Document(list));
        await Assert.That(Find(DrawnTexts(editor), "1.").Y).IsEqualTo(FontSize);
    }

    /// <summary>The marker stands at the edge of the item, whatever the padding of the item and the indent of the first line of its paragraph.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task MarkerStaysAtTheEdgeOfTheItemWhateverItsPaddingAndTextIndent()
    {
        var list = Items(TextMarkerStyle.Decimal, "ab");
        var item = list.ListItems.FirstListItem!;
        item.Padding = new(ItemPadding, 0, 0, 0);
        ((Paragraph)item.Blocks.FirstBlock!).TextIndent = FirstLineIndent;
        var editor = Create(Document(list));

        await Assert.That(Find(DrawnTexts(editor), "1.").X).IsEqualTo(Indent - HalfLine - PairWidth);
    }

    /// <summary>The marker of a right to left list stands at the right edge of the item, whatever the padding of the item and the indent of its paragraph.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task MarkerOfARightToLeftItemStaysAtTheRightEdgeOfTheItem()
    {
        var list = Items(TextMarkerStyle.Decimal, "ab");
        list.FlowDirection = FlowDirection.RightToLeft;
        var item = list.ListItems.FirstListItem!;
        item.Padding = new(0, 0, ItemPadding, 0);
        ((Paragraph)item.Blocks.FirstBlock!).TextIndent = FirstLineIndent;
        var editor = Create(Document(list));

        const double LineRight = ContentWidth - Indent;
        await Assert.That(Find(DrawnTexts(editor), "1.").X).IsEqualTo(LineRight + HalfLine);
    }

    /// <summary>WPF aligns the number with the bottom border of the first embedded block.</summary>
    /// <param name="height">The child height.</param>
    /// <param name="padding">The padding on each side.</param>
    /// <param name="border">The border on each side.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(4, 0, 0)]
    [Arguments(60, 0, 0)]
    [Arguments(20, 5, 1)]
    public async Task MarkerUsesEmbeddedBlockBottom(int height, int padding, int border)
    {
        var list = Items(TextMarkerStyle.Decimal, "ab", "cd");
        var item = list.ListItems.FirstListItem!;
        item.Blocks.Clear();
        item.Blocks.Add(new BlockUIContainer(new SizedChild(new(PairWidth, height)))
        {
            Margin = default,
            Padding = new(padding),
            BorderThickness = new(border),
        });

        var editor = Create(Document(list));
        var texts = DrawnTexts(editor);
        var marker = Find(texts, "1.");
        const int VerticalSides = 2;
        var bottom = height + (VerticalSides * (padding + border));
        await Assert.That(marker.X).IsEqualTo(Indent - HalfLine - PairWidth);
        await Assert.That(marker.Y + FontSize).IsEqualTo((double)bottom);
        await Assert.That(Find(texts, "2.").Y).IsEqualTo((double)bottom);
    }

    /// <summary>Embedded inline children set the marker and following item baseline.</summary>
    /// <param name="height">The child height.</param>
    /// <param name="mixed">Whether actual text supplies a descent.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(4, false)]
    [Arguments(20, false)]
    [Arguments(60, false)]
    [Arguments(4, true)]
    [Arguments(20, true)]
    [Arguments(60, true)]
    public async Task MarkerUsesInlineObjectBaseline(int height, bool mixed)
    {
        var list = Items(TextMarkerStyle.Decimal, "ab", "cd");
        var paragraph = (Paragraph)list.ListItems.FirstListItem!.Blocks.FirstBlock!;
        paragraph.Inlines.Clear();
        paragraph.Inlines.Add(new InlineUIContainer(new SizedChild(new(PairWidth, height))));
        if (mixed)
        {
            paragraph.Inlines.Add(new Run("A"));
        }

        var texts = DrawnTexts(Create(Document(list)));
        var baseline = mixed ? Math.Max(height, FontSize) : height;
        await Assert.That(Find(texts, "1.").Y + FontSize).IsEqualTo(baseline);
        await Assert.That(Find(texts, "2.").Y).IsEqualTo(baseline);
        if (mixed)
        {
            await Assert.That(Find(texts, "A").Y + FontSize).IsEqualTo(baseline);
        }
    }

    /// <summary>Checks the marker and following line for constrained inline objects.</summary>
    /// <param name="height">The requested line height.</param>
    /// <param name="exact">Whether the height is fixed.</param>
    /// <param name="mixed">Whether the child shares the line with text.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(8, true, true)]
    [Arguments(8, true, false)]
    [Arguments(8, false, true)]
    [Arguments(8, false, false)]
    [Arguments(24, true, true)]
    [Arguments(24, true, false)]
    [Arguments(24, false, true)]
    [Arguments(24, false, false)]
    [Arguments(48, true, true)]
    [Arguments(48, true, false)]
    [Arguments(48, false, true)]
    [Arguments(48, false, false)]
    public async Task InlineObjectRespectsLineStacking(int height, bool exact, bool mixed)
    {
        const int ChildHeight = 30;
        var list = Items(TextMarkerStyle.Decimal, "ab", "cd");
        list.LineHeight = height;
        list.LineStackingStrategy = exact ? LineStackingStrategy.BlockLineHeight : LineStackingStrategy.MaxHeight;
        var paragraph = (Paragraph)list.ListItems.FirstListItem!.Blocks.FirstBlock!;
        paragraph.Inlines.Clear();
        paragraph.Inlines.Add(new InlineUIContainer(new SizedChild(new(PairWidth, ChildHeight))));
        if (mixed)
        {
            paragraph.Inlines.Add(new Run("A"));
        }

        var texts = DrawnTexts(Create(Document(list)));
        var baseline = exact ? height : ChildHeight;
        var advance = exact ? height : Math.Max(ChildHeight, height);
        await Assert.That(Find(texts, "1.").Y + FontSize).IsEqualTo(baseline);
        await Assert.That(Find(texts, "2.").Y + FontSize).IsEqualTo(advance + (exact ? height : FontSize));
        if (mixed)
        {
            await Assert.That(Find(texts, "A").Y + FontSize).IsEqualTo(baseline);
        }
    }

    /// <summary>Creates a list of items that hold one paragraph each.</summary>
    /// <param name="style">The marker style.</param>
    /// <param name="texts">The texts of the items.</param>
    /// <returns>The list.</returns>
    private static List Items(TextMarkerStyle style, params string[] texts)
    {
        var list = new List { MarkerStyle = style, Margin = default, Padding = new(Indent, 0, 0, 0) };
        foreach (var text in texts)
        {
            list.ListItems.Add(new(TextParagraph(text)));
        }

        return list;
    }
}
