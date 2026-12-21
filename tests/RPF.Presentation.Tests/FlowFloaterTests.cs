// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Documents;
using static RPF.Presentation.Tests.FlowLayoutTestSupport;
using static RPF.Presentation.Tests.FlowPageTestSupport;

namespace RPF.Presentation.Tests;

/// <summary>Verifies floaters: width and alignment, text flowing beside them, clearing floaters, and that their content is part of the text of the document.</summary>
[NotInParallel]
public sealed class FlowFloaterTests
{
    /// <summary>The width of the floaters of most tests.</summary>
    private const double FloaterWidth = 60;

    /// <summary>The offset of the first character after a floater that holds one paragraph of two characters.</summary>
    private const int AfterPair = PairLength;

    /// <summary>The number of characters of the text that wraps around the floater.</summary>
    private const int LongText = 60;

    /// <summary>The number of characters that fit beside a floater of sixty pixels in a column of 198 pixels.</summary>
    private const int BesideCount = 13;

    /// <summary>The width of the strip beside the floater that is centered: half of what the floater leaves.</summary>
    private const double CenterLeft = (ContentWidth - FloaterWidth) / 2;

    /// <summary>The characters that fit in the left strip beside a centered floater.</summary>
    private const int CenterCharacters = (int)(CenterLeft / FontSize);

    /// <summary>The editor offset occupied by a character followed by a line break.</summary>
    private const int CharacterAndBreak = 3;

    /// <summary>The height of a floater that holds three lines.</summary>
    private const double ThreeLineHeight = LineHeight * 3;

    /// <summary>The offset of the first character of the paragraph after a paragraph with a floater of three lines and two characters.</summary>
    private const int AfterThreeLineFloater = 16;

    /// <summary>The page height of the pagination test: four lines.</summary>
    private const double PageHeight = FourLinePage;

    /// <summary>The width of the floater of the pagination test.</summary>
    private const double NarrowFloater = 40;

    /// <summary>The width of a text of four characters.</summary>
    private const double FourCharacters = PairWidth + PairWidth;

    /// <summary>The number of different digits.</summary>
    private const int DigitCount = 10;

    /// <summary>The number of pages of the pagination test.</summary>
    private const int TwoPages = 2;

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

    /// <summary>The content of a floater is laid out at the top of its paragraph, in the floater.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task FloaterContentIsLaidOutInTheFloater()
    {
        var editor = Create(Document(Anchored(MakeFloater(FloaterWidth, "ab"), "x")));

        var first = editor.GetCharacterRect(0);

        await Assert.That(first.X).IsEqualTo(Inset);
        await Assert.That(first.Y).IsEqualTo(Inset);
    }

    /// <summary>The floater content is part of the text of the document, in document order.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task FloaterContentIsPartOfTheDocumentText()
    {
        var document = Document(Anchored(MakeFloater(FloaterWidth, "ab"), "xy"));
        var text = new TextRange(document.ContentStart, document.ContentEnd).Text;

        await Assert.That(text).StartsWith("ab");
        await Assert.That(text).Contains("xy");
        await Assert.That(text.IndexOf("xy", StringComparison.Ordinal)).IsEqualTo(AfterPair);
    }

    /// <summary>Text wraps to the right of a left floater and returns to the left edge below it.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task TextFlowsBesideALeftFloater()
    {
        var editor = Create(Document(Anchored(MakeFloater(FloaterWidth, "ab"), Digits(LongText))));

        var beside = editor.GetCharacterRect(AfterPair);
        var lastBeside = editor.GetCharacterRect(AfterPair + BesideCount - 1);
        var below = editor.GetCharacterRect(AfterPair + BesideCount);

        await Assert.That(beside.X).IsEqualTo(Inset + FloaterWidth);
        await Assert.That(beside.Y).IsEqualTo(Inset);
        await Assert.That(lastBeside.Y).IsEqualTo(Inset);
        await Assert.That(below.X).IsEqualTo(Inset);
        await Assert.That(below.Y).IsEqualTo(Inset + LineHeight);
    }

    /// <summary>A right floater sits at the right edge and the text flows to its left.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task TextFlowsBesideARightFloater()
    {
        var floater = MakeFloater(FloaterWidth, "ab");
        floater.HorizontalAlignment = HorizontalAlignment.Right;
        var editor = Create(Document(Anchored(floater, Digits(LongText))));

        var content = editor.GetCharacterRect(0);
        var beside = editor.GetCharacterRect(AfterPair);
        var below = editor.GetCharacterRect(AfterPair + BesideCount);

        await Assert.That(content.X).IsEqualTo(Inset + ContentWidth - FloaterWidth);
        await Assert.That(beside.X).IsEqualTo(Inset);
        await Assert.That(beside.Y).IsEqualTo(Inset);
        await Assert.That(below.Y).IsEqualTo(Inset + LineHeight);
    }

    /// <summary>A centered floater is in the middle of the column and text flows on both sides of it.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task CenteredFloaterIsInTheMiddle()
    {
        var floater = MakeFloater(FloaterWidth, "ab");
        floater.HorizontalAlignment = HorizontalAlignment.Center;
        var editor = Create(Document(Anchored(floater, Digits(LongText))));

        var content = editor.GetCharacterRect(0);
        var beside = editor.GetCharacterRect(AfterPair);

        await Assert.That(content.X).IsEqualTo(Inset + CenterLeft);
        await Assert.That(beside.X).IsEqualTo(Inset);
        var right = editor.GetCharacterRect(AfterPair + CenterCharacters);
        await Assert.That(right.X).IsEqualTo(Inset + CenterLeft + FloaterWidth);
        await Assert.That(right.Y).IsEqualTo(beside.Y);
        await Assert.That(beside.Y).IsEqualTo(Inset);
    }

    /// <summary>A centered floater leaves no wrapping strip when either strip is too narrow.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task CenteredFloaterWithoutRoomMovesTextBelow()
    {
        var floater = MakeFloater(ContentWidth - PairWidth, "ab");
        floater.HorizontalAlignment = HorizontalAlignment.Center;
        var editor = Create(Document(Anchored(floater, "xy")));
        var text = editor.GetCharacterRect(AfterPair);
        await Assert.That(text.X).IsEqualTo(Inset);
        await Assert.That(text.Y).IsEqualTo(Inset + LineHeight);
    }

    /// <summary>A hard line break skips the remaining strip of the current row.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task CenteredFloaterHardBreakStartsNextRow()
    {
        var floater = MakeFloater(FloaterWidth, "ab");
        floater.HorizontalAlignment = HorizontalAlignment.Center;
        var paragraph = Anchored(floater, "x");
        paragraph.Inlines.Add(new LineBreak());
        paragraph.Inlines.Add(new Run("y"));
        var editor = Create(Document(paragraph));
        var first = editor.GetCharacterRect(AfterPair);
        var second = editor.GetCharacterRect(AfterPair + CharacterAndBreak);
        await Assert.That(first.X).IsEqualTo(Inset);
        await Assert.That(second.X).IsEqualTo(Inset);
        await Assert.That(second.Y).IsEqualTo(Inset + LineHeight);
    }

    /// <summary>A stretched floater takes the whole width and the text starts below it.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task StretchedFloaterTakesTheWholeWidth()
    {
        var floater = MakeFloater(double.NaN, "ab");
        floater.HorizontalAlignment = HorizontalAlignment.Stretch;
        var editor = Create(Document(Anchored(floater, Digits(LongText))));

        var below = editor.GetCharacterRect(AfterPair);

        await Assert.That(below.X).IsEqualTo(Inset);
        await Assert.That(below.Y).IsEqualTo(Inset + LineHeight);
    }

    /// <summary>A floater without a width is as wide as its content.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task FloaterWithoutAWidthShrinksToItsContent()
    {
        var editor = Create(Document(Anchored(MakeFloater(double.NaN, "abcd"), Digits(LongText))));

        var beside = editor.GetCharacterRect("abcd".Length + "\r\n".Length);

        await Assert.That(beside.X).IsEqualTo(Inset + FourCharacters);
        await Assert.That(beside.Y).IsEqualTo(Inset);
    }

    /// <summary>The paragraphs after the paragraph of a floater flow around it while it extends below them.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task FollowingParagraphsFlowAroundATallFloater()
    {
        var editor = Create(Document(Anchored(MakeFloater(FloaterWidth, "f1", "f2", "f3"), "xy"), TextParagraph("zz")));

        var next = editor.GetCharacterRect(AfterThreeLineFloater);

        await Assert.That(next.X).IsEqualTo(Inset + FloaterWidth);
        await Assert.That(next.Y).IsEqualTo(Inset + LineHeight);
    }

    /// <summary>A paragraph that clears the floaters on the side of the floater starts below it.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ClearFloatersMovesTheParagraphBelowTheFloater()
    {
        var cleared = TextParagraph("zz");
        cleared.ClearFloaters = WrapDirection.Left;
        var editor = Create(Document(Anchored(MakeFloater(FloaterWidth, "f1", "f2", "f3"), "xy"), cleared));

        var next = editor.GetCharacterRect(AfterThreeLineFloater);

        await Assert.That(next.X).IsEqualTo(Inset);
        await Assert.That(next.Y).IsEqualTo(Inset + ThreeLineHeight);
    }

    /// <summary>Clearing the other side does not move a paragraph below a left floater.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ClearingTheOtherSideLeavesTheParagraphBesideTheFloater()
    {
        var cleared = TextParagraph("zz");
        cleared.ClearFloaters = WrapDirection.Right;
        var editor = Create(Document(Anchored(MakeFloater(FloaterWidth, "f1", "f2", "f3"), "xy"), cleared));

        var next = editor.GetCharacterRect(AfterThreeLineFloater);

        await Assert.That(next.X).IsEqualTo(Inset + FloaterWidth);
        await Assert.That(next.Y).IsEqualTo(Inset + LineHeight);
    }

    /// <summary>A page break falls inside a floater that does not fit: its first line stays beside its anchor and the rest continues on the next page.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task PageBreakFallsInsideAFloaterAtALineBoundary()
    {
        var document = Document(
            TextParagraph("p0"),
            TextParagraph("p1"),
            TextParagraph("p2"),
            Anchored(MakeFloater(NarrowFloater, "f1", "f2", "f3"), "xy"),
            TextParagraph("zz"));
        var paginator = Paginate(document, HundredWide, PageHeight);

        await Assert.That(paginator.PageCount).IsEqualTo(TwoPages);
        await Assert.That(PageText(paginator, 0)).IsEqualTo("p0p1p2f1xy");
        await Assert.That(PageText(paginator, 1)).IsEqualTo("f2f3zz");
    }

    /// <summary>Creates a floater that holds one paragraph for each text.</summary>
    /// <param name="width">The width of the floater.</param>
    /// <param name="texts">The texts of the paragraphs.</param>
    /// <returns>The floater.</returns>
    private static Floater MakeFloater(double width, params string[] texts)
    {
        var floater = new Floater { Width = width, HorizontalAlignment = HorizontalAlignment.Left };
        foreach (var text in texts)
        {
            floater.Blocks.Add(TextParagraph(text));
        }

        return floater;
    }

    /// <summary>Creates a paragraph that starts with a floater and goes on with a text.</summary>
    /// <param name="floater">The floater.</param>
    /// <param name="text">The text that follows the anchor.</param>
    /// <returns>The paragraph.</returns>
    private static Paragraph Anchored(Floater floater, string text)
    {
        var paragraph = new Paragraph { Margin = default };
        paragraph.Inlines.Add(floater);
        paragraph.Inlines.Add(new Run(text));
        return paragraph;
    }

    /// <summary>Creates a text of digits without spaces.</summary>
    /// <param name="count">The number of characters.</param>
    /// <returns>The text.</returns>
    private static string Digits(int count)
    {
        var builder = new System.Text.StringBuilder();
        for (var index = 0; index < count; index++)
        {
            _ = builder.Append((char)('0' + (index % DigitCount)));
        }

        return builder.ToString();
    }
}
