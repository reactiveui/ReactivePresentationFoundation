// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Documents;
using static RPF.Presentation.Tests.FlowLayoutTestSupport;

namespace RPF.Presentation.Tests;

/// <summary>Verifies the block model of the flow layout: margins that collapse, border and padding, line height, flow direction, section containers and block containers.</summary>
[NotInParallel]
public sealed class FlowBlockLayoutTests
{
    /// <summary>The smaller of two margins that collapse.</summary>
    private const double SmallMargin = 10;

    /// <summary>The larger of two margins that collapse.</summary>
    private const double LargeMargin = 20;

    /// <summary>The margin of a section.</summary>
    private const double SectionMargin = 8;

    /// <summary>The left margin of a paragraph.</summary>
    private const double LeftMargin = 7;

    /// <summary>The top margin of a paragraph.</summary>
    private const double TopMargin = 5;

    /// <summary>The margin all around a paragraph with a box.</summary>
    private const double BoxMargin = 4;

    /// <summary>The border around a paragraph with a box.</summary>
    private const double BoxBorder = 2;

    /// <summary>The padding around a paragraph with a box.</summary>
    private const double BoxPadding = 3;

    /// <summary>The line height of a paragraph with an exact line height.</summary>
    private const double ExactLineHeight = 30;

    /// <summary>The height of the element of a block container.</summary>
    private const double ChildHeight = 30;

    /// <summary>The width of the element of a block container.</summary>
    private const double ChildWidth = 50;

    /// <summary>The left margin of a block container.</summary>
    private const double ContainerMargin = 6;

    /// <summary>The left margin of a paragraph whose lines are hit tested.</summary>
    private const double HitMargin = 40;

    /// <summary>The thickness of the border drawn around a paragraph.</summary>
    private const double Hairline = 1;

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

    /// <summary>The bottom margin of a paragraph and the top margin of the next one collapse to the larger of the two.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task AdjacentMarginsCollapseToTheLarger()
    {
        var document = Document(
            new Paragraph(new Run("ab")) { Margin = new(0, 0, 0, SmallMargin) },
            new Paragraph(new Run("cd")) { Margin = new(0, LargeMargin, 0, 0) });
        var editor = Create(document);

        await Assert.That(editor.GetCharacterRect(0).Y).IsEqualTo(Inset);
        await Assert.That(editor.GetCharacterRect(PairLength).Y).IsEqualTo(Inset + LineHeight + LargeMargin);
    }

    /// <summary>The space above the first block is suppressed as at the top of a page, and the margin below the last block is not part of the height.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task SpaceAtTheTopAndTheBottomOfTheDocumentIsNotUsed()
    {
        var editor = Create(Document(new Paragraph(new Run("ab")) { Margin = new(0, LargeMargin, 0, LargeMargin) }));

        await Assert.That(editor.GetCharacterRect(0).Y).IsEqualTo(Inset);
        await Assert.That(editor.ExtentHeight).IsEqualTo(LineHeight);
    }

    /// <summary>The top margin of a paragraph and its left margin move its text.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task MarginMovesTheTextOfAParagraph()
    {
        var editor = Create(Document(TextParagraph("xy"), new Paragraph(new Run("ab")) { Margin = new(LeftMargin, TopMargin, 0, 0) }));

        var rectangle = editor.GetCharacterRect(PairLength);

        await Assert.That(rectangle.X).IsEqualTo(Inset + LeftMargin);
        await Assert.That(rectangle.Y).IsEqualTo(Inset + LineHeight + TopMargin);
    }

    /// <summary>Border and padding sit between the margin and the text and add to the height of the paragraph.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task BorderAndPaddingInsetTheTextAndGrowTheParagraph()
    {
        var document = Document(
            new Paragraph(new Run("ab")) { Margin = new(BoxMargin), BorderThickness = new(BoxBorder), Padding = new(BoxPadding) },
            TextParagraph("cd"));
        var editor = Create(document);

        var first = editor.GetCharacterRect(0);
        var second = editor.GetCharacterRect(PairLength);

        const double Around = BoxMargin + BoxBorder + BoxPadding;
        await Assert.That(first.X).IsEqualTo(Inset + Around);
        await Assert.That(first.Y).IsEqualTo(Inset + BoxBorder + BoxPadding);
        await Assert.That(second.Y).IsEqualTo(Inset + BoxBorder + BoxPadding + LineHeight + BoxPadding + BoxBorder + BoxMargin);
    }

    /// <summary>Automatic margins of a paragraph are one line above and below, as in WPF, and collapse between paragraphs.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task AutomaticMarginsAreOneLine()
    {
        Thickness auto = new(double.NaN);
        var document = Document(new Paragraph(new Run("ab")) { Margin = auto }, new Paragraph(new Run("cd")) { Margin = auto });
        var editor = Create(document);

        await Assert.That(editor.GetCharacterRect(0).Y).IsEqualTo(Inset);
        await Assert.That(editor.GetCharacterRect(PairLength).Y).IsEqualTo(Inset + LineHeight + LineHeight);
    }

    /// <summary>The top margin of the first paragraph of a section collapses with the margin of the section.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task SectionMarginCollapsesWithItsFirstParagraph()
    {
        var section = new Section { Margin = new(0, SectionMargin, 0, 0) };
        section.Blocks.Add(new Paragraph(new Run("ab")) { Margin = new(0, LargeMargin, 0, 0) });
        var editor = Create(Document(TextParagraph("xy"), section));

        await Assert.That(editor.GetCharacterRect(PairLength).Y).IsEqualTo(Inset + LineHeight + LargeMargin);
    }

    /// <summary>A section with a border does not collapse the margins of its content with its own.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task SectionBorderKeepsMarginsApart()
    {
        var section = new Section { Margin = new(0, SectionMargin, 0, 0), BorderThickness = new(Hairline) };
        section.Blocks.Add(new Paragraph(new Run("ab")) { Margin = new(0, LargeMargin, 0, 0) });
        var editor = Create(Document(TextParagraph("xy"), section));

        await Assert.That(editor.GetCharacterRect(PairLength).Y).IsEqualTo(Inset + LineHeight + SectionMargin + Hairline + LargeMargin);
    }

    /// <summary>An exact line height spaces the lines of a paragraph.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ExactLineHeightSetsTheHeightOfEveryLine()
    {
        var document = Document(
            new Paragraph(new Run("ab")) { Margin = default, LineHeight = ExactLineHeight, LineStackingStrategy = LineStackingStrategy.BlockLineHeight },
            TextParagraph("cd"));
        var editor = Create(document);

        await Assert.That(editor.GetCharacterRect(PairLength).Y).IsEqualTo(Inset + ExactLineHeight);
    }

    /// <summary>A right to left paragraph starts its text at the right edge of its box.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task RightToLeftParagraphStartsAtTheRightEdge()
    {
        var paragraph = TextParagraph("ab");
        paragraph.FlowDirection = FlowDirection.RightToLeft;
        var editor = Create(Document(paragraph));

        var rectangle = editor.GetCharacterRect(0);

        await Assert.That(rectangle.X).IsEqualTo(Inset + ContentWidth - PairWidth);
    }

    /// <summary>The height of a block container holds back the text after it.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task BlockUIContainerTakesItsHeightInTheFlow()
    {
        var document = Document(TextParagraph("ab"), new BlockUIContainer(new SizedChild(new(ChildWidth, ChildHeight))), TextParagraph("cd"));
        var editor = Create(document);

        await Assert.That(editor.GetCharacterRect(PairLength + 1).Y).IsEqualTo(Inset + LineHeight + ChildHeight);
    }

    /// <summary>The element of a block container is measured at the width of the block less its margin.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task BlockUIContainerChildIsMeasuredAtTheBlockWidth()
    {
        var child = new SizedChild(new(ChildWidth, ChildHeight));
        var editor = Create(Document(new BlockUIContainer(child) { Margin = new(ContainerMargin, 0, 0, 0) }));

        await Assert.That(child.LastAvailable.Width).IsEqualTo(ContentWidth - ContainerMargin);
        await Assert.That(child.DesiredSize.Height).IsEqualTo(ChildHeight);
        await Assert.That(editor.ExtentHeight).IsGreaterThan(0);
    }

    /// <summary>The background and the border of a paragraph are drawn as a box around all its lines.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ParagraphBackgroundAndBorderAreDrawnAsBoxes()
    {
        var paragraph = new Paragraph(new Run("ab"))
        {
            Margin = new(LeftMargin, 0, 0, 0),
            Padding = new(BoxBorder),
            BorderThickness = new(Hairline),
            BorderBrush = Brushes.Red,
            Background = Brushes.Yellow,
        };
        var editor = Create(Document(paragraph));

        var rectangles = DrawnRectangles(editor);

        const double Width = ContentWidth - LeftMargin;
        const double Height = LineHeight + BoxBorder + BoxBorder + Hairline + Hairline;
        await Assert.That(HasRectangle(rectangles, Brushes.Yellow, Inset + LeftMargin, Inset, Width, Height)).IsTrue();
        await Assert.That(HasRectangle(rectangles, Brushes.Red, Inset + LeftMargin, Inset, Width, Hairline)).IsTrue();
        await Assert.That(HasRectangle(rectangles, Brushes.Red, Inset + LeftMargin, Inset + Hairline, Hairline, Height - Hairline - Hairline)).IsTrue();
    }

    /// <summary>Clicking right of the text of a paragraph with a left margin finds the end of its line.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task HitTestingUsesTheMovedLines()
    {
        var editor = Create(Document(new Paragraph(new Run("ab")) { Margin = new(HitMargin, 0, 0, 0) }));

        var offset = editor.HitTestPosition(new(Inset + HitMargin + FontSize + 1, Inset + HalfLine));

        await Assert.That(offset).IsEqualTo(1);
    }
}
