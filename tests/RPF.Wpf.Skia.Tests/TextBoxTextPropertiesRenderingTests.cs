// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Documents;

namespace RPF.Wpf.Skia.Tests;

/// <summary>Checks that a text box measures, wraps, places the caret and draws with the typeface of its text properties, as a text block does.</summary>
[NotInParallel]
public sealed class TextBoxTextPropertiesRenderingTests
{
    /// <summary>The bitmap width.</summary>
    private const int Width = 400;

    /// <summary>The bitmap height.</summary>
    private const int Height = 120;

    /// <summary>The font size of the text.</summary>
    private const double FontSize = 24;

    /// <summary>Two words that wrap between them.</summary>
    private const string TwoWords = "WWWW WWWW";

    /// <summary>Numerals that a tabular numeral alignment widens or narrows.</summary>
    private const string Numerals = "1111 0000";

    /// <summary>The number of lines of the wrapped bold text.</summary>
    private const int WrappedLineCount = 2;

    /// <summary>The first selected character.</summary>
    private const int SelectionStart = 2;

    /// <summary>The number of selected characters.</summary>
    private const int SelectionLength = 5;

    /// <summary>A larger font size.</summary>
    private const double LargeFontSize = 48;

    /// <summary>Halves a sum.</summary>
    private const double Half = 0.5;

    /// <summary>The proportional family.</summary>
    private const string Proportional = "DejaVu Sans";

    /// <summary>The monospaced family.</summary>
    private const string Monospaced = "DejaVu Sans Mono";

    /// <summary>A family whose widths differ from those of the other families.</summary>
    private const string Reference = "DejaVu Serif";

    /// <summary>The text with letters of very different widths.</summary>
    private const string Sample = "Illum WWW iii";

    /// <summary>The number of channel steps that tell ink from the white background.</summary>
    private const int InkThreshold = 200;

    /// <summary>The width tolerance of two measurements of the same text.</summary>
    private const double Tolerance = 0.001;

    /// <summary>The previous process-wide measurement backend.</summary>
    private ITextMeasurer? _previousMeasurer;

    /// <summary>Installs the production measurement backend.</summary>
    [Before(Test)]
    public void BeforeTest()
    {
        _previousMeasurer = TextServices.Measurer;
        TextServices.Measurer = new SkiaTextMeasurer();
    }

    /// <summary>Restores the previous backend.</summary>
    [After(Test)]
    public void AfterTest() => TextServices.Measurer = _previousMeasurer;

    /// <summary>A bold, italic, monospaced or larger text box measures as wide as a text block with the same properties.</summary>
    /// <param name="family">The font family.</param>
    /// <param name="bold">Whether the text is bold.</param>
    /// <param name="italic">Whether the text is italic.</param>
    /// <param name="size">The font size.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(Proportional, true, false, FontSize)]
    [Arguments(Proportional, false, true, FontSize)]
    [Arguments(Monospaced, false, false, FontSize)]
    [Arguments(Proportional, false, false, LargeFontSize)]
    public async Task TextBoxMeasuresLikeATextBlockWithTheSameFont(string family, bool bold, bool italic, double size)
    {
        RequireFamily(family);
        RequireFamily(Reference);
        var box = CreateBox(family, bold, italic, size);
        var block = CreateBlock(family, bold, italic, size);
        box.Measure(new(double.PositiveInfinity, double.PositiveInfinity));
        block.Measure(new(double.PositiveInfinity, double.PositiveInfinity));
        var plain = CreateBox(Reference, false, false, size);
        plain.Measure(new(double.PositiveInfinity, double.PositiveInfinity));
        await Assert.That(box.DesiredSize.Width).IsEqualTo(block.DesiredSize.Width).Within(Tolerance);
        await Assert.That(Math.Abs(box.DesiredSize.Width - plain.DesiredSize.Width)).IsGreaterThan(1);
    }

    /// <summary>A bold text box wraps where a regular one of the same width does not.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task BoldTextWrapsEarlierThanRegularText()
    {
        RequireFamily(Proportional);
        var regular = CreateBox(Proportional, false, false, FontSize);
        var bold = CreateBox(Proportional, true, false, FontSize);
        regular.Text = TwoWords;
        bold.Text = TwoWords;
        var regularWidth = TextServices.MeasureFormatted(regular.Text, FontSize, new(new(Proportional), FontStyles.Normal, FontWeights.Normal, FontStretches.Normal)).Width;
        var boldWidth = TextServices.MeasureFormatted(bold.Text, FontSize, new(new(Proportional), FontStyles.Normal, FontWeights.Bold, FontStretches.Normal)).Width;
        await Assert.That(boldWidth).IsGreaterThan(regularWidth + 1);
        var constraint = (regularWidth + boldWidth) * Half;
        foreach (var box in new[] { regular, bold })
        {
            box.TextWrapping = TextWrapping.Wrap;
            box.Measure(new(constraint, Height));
            box.Arrange(new(0, 0, constraint, Height));
        }

        await Assert.That(regular.LineCount).IsEqualTo(1);
        await Assert.That(bold.LineCount).IsEqualTo(WrappedLineCount);
        await Assert.That(bold.GetLineText(0)).IsEqualTo("WWWW ");
    }

    /// <summary>The caret rectangle and the hit test of a monospaced text box follow the advances of the monospaced face.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task CaretAndHitTestingFollowTheTypeface()
    {
        const int Column = 4;
        RequireFamily(Proportional);
        RequireFamily(Monospaced);
        var box = CreateBox(Monospaced, true, false, FontSize);
        Layout(box);
        var typeface = new Typeface(new(Monospaced), FontStyles.Normal, FontWeights.Bold, FontStretches.Normal);
        var advance = TextServices.MeasureFormatted(Sample[..Column], FontSize, typeface).Width;
        var defaultAdvance = TextServices.MeasureFormatted(Sample[..Column], FontSize, new(new(Proportional), FontStyles.Normal, FontWeights.Bold, FontStretches.Normal)).Width;
        await Assert.That(Math.Abs(advance - defaultAdvance)).IsGreaterThan(1);
        await Assert.That(box.GetRectFromCharacterIndex(Column).X).IsEqualTo(advance).Within(Tolerance);
        await Assert.That(box.GetCharacterIndexFromPoint(new(advance + 1, 1), true)).IsEqualTo(Column);
        await Assert.That(box.GetCharacterIndexFromPoint(new(advance - 1, 1), true)).IsEqualTo(Column - 1);
    }

    /// <summary>The pixels of a text box and of a text block with the same font and text have the same horizontal ink extent.</summary>
    /// <param name="family">The font family.</param>
    /// <param name="bold">Whether the text is bold.</param>
    /// <param name="italic">Whether the text is italic.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(Proportional, true, false)]
    [Arguments(Proportional, false, true)]
    [Arguments(Monospaced, false, false)]
    public async Task RenderedInkMatchesATextBlock(string family, bool bold, bool italic)
    {
        var box = CreateBox(family, bold, italic, FontSize);
        var block = CreateBlock(family, bold, italic, FontSize);
        Layout(box);
        block.Measure(new(Width, Height));
        block.Arrange(new(0, 0, Width, Height));
        using var boxPixels = Render(box);
        using var blockPixels = Render(block);
        var boxInk = InkColumns(boxPixels);
        var blockInk = InkColumns(blockPixels);
        await Assert.That(boxInk.Right).IsGreaterThan(boxInk.Left);
        await Assert.That(boxInk.Left).IsEqualTo(blockInk.Left);
        await Assert.That(boxInk.Right).IsEqualTo(blockInk.Right);
    }

    /// <summary>Selected text is drawn with the typeface of the text box too.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task SelectedTextKeepsTheTypeface()
    {
        var box = CreateBox(Monospaced, true, false, FontSize);
        var reference = CreateBlock(Monospaced, true, false, FontSize);
        Layout(box);
        reference.Measure(new(Width, Height));
        reference.Arrange(new(0, 0, Width, Height));
        box.Select(SelectionStart, SelectionLength);
        box.SelectionTextBrush = Brushes.Black;
        box.SelectionBrush = Brushes.White;
        using var selected = Render(box);
        using var expected = Render(reference);
        var selectedInk = InkColumns(selected);
        var expectedInk = InkColumns(expected);
        await Assert.That(selectedInk.Left).IsEqualTo(expectedInk.Left);
        await Assert.That(selectedInk.Right).IsEqualTo(expectedInk.Right);
    }

    /// <summary>An underline on the text box is drawn below the text, where a text block draws it.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task TextDecorationsAreDrawn()
    {
        var decorated = CreateBox(Proportional, false, false, FontSize);
        using var font = new ControlledRenderingFont();
        decorated.TextDecorations = TextDecorations.Underline;
        var plain = CreateBox(Proportional, false, false, FontSize);
        var reference = CreateBlock(Proportional, false, false, FontSize);
        reference.TextDecorations = TextDecorations.Underline;
        decorated.FontFamily = font.Family;
        plain.FontFamily = font.Family;
        reference.FontFamily = font.Family;
        decorated.Text = "AAAA AAAA";
        plain.Text = decorated.Text;
        reference.Text = decorated.Text;
        Layout(decorated);
        Layout(plain);
        reference.Measure(new(Width, Height));
        reference.Arrange(new(0, 0, Width, Height));
        using var decoratedPixels = Render(decorated);
        using var plainPixels = Render(plain);
        using var referencePixels = Render(reference);
        var withLine = InkRows(decoratedPixels);
        await Assert.That(withLine.Bottom).IsGreaterThan(InkRows(plainPixels).Bottom);
        await Assert.That(withLine.Bottom).IsEqualTo(InkRows(referencePixels).Bottom);
    }

    /// <summary>Digits of a text box follow the number substitution of the element and the language of the text.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task NumberSubstitutionAndLanguageChangeTheDigits()
    {
        var box = CreateBox(Proportional, false, false, FontSize);
        box.Text = "123";
        box.Language = System.Windows.Markup.XmlLanguage.GetLanguage("fa-IR");
        NumberSubstitution.SetCultureSource(box, NumberCultureSource.Text);
        NumberSubstitution.SetSubstitution(box, NumberSubstitutionMethod.Traditional);
        box.Measure(new(double.PositiveInfinity, double.PositiveInfinity));
        var typeface = new Typeface(new(Proportional), FontStyles.Normal, FontWeights.Normal, FontStretches.Normal);
        var persian = TextServices.MeasureFormatted("۱۲۳", FontSize, typeface).Width;
        var european = TextServices.MeasureFormatted("123", FontSize, typeface).Width;
        await Assert.That(Math.Abs(persian - european)).IsGreaterThan(1);
        await Assert.That(box.DesiredSize.Width).IsEqualTo(persian).Within(Tolerance);
        NumberSubstitution.SetSubstitution(box, NumberSubstitutionMethod.European);
        box.Measure(new(double.PositiveInfinity, double.PositiveInfinity));
        await Assert.That(box.DesiredSize.Width).IsEqualTo(european).Within(Tolerance);
    }

    /// <summary>The typography of the text box reaches the shaper, as for a text block.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task TypographyChangesTheMeasuredWidth()
    {
        const string Family = "Inter";
        var box = CreateBox(Family, false, false, FontSize);
        var block = CreateBlock(Family, false, false, FontSize);
        box.Text = Numerals;
        block.Text = Numerals;
        Typography.SetNumeralAlignment(box, FontNumeralAlignment.Tabular);
        Typography.SetNumeralAlignment(block, FontNumeralAlignment.Tabular);
        box.Measure(new(double.PositiveInfinity, double.PositiveInfinity));
        block.Measure(new(double.PositiveInfinity, double.PositiveInfinity));
        await Assert.That(box.DesiredSize.Width).IsEqualTo(block.DesiredSize.Width).Within(Tolerance);
    }

    /// <summary>Skips the test when a family is not installed.</summary>
    /// <param name="family">The family.</param>
    private static void RequireFamily(string family)
    {
        using var face = SKTypeface.FromFamilyName(family);
        if (face is not null && string.Equals(face.FamilyName, family, StringComparison.Ordinal))
        {
            return;
        }

        Skip.Test($"The font family '{family}' is not installed.");
    }

    /// <summary>Creates a text box with zero padding and border.</summary>
    /// <param name="family">The font family.</param>
    /// <param name="bold">Whether the text is bold.</param>
    /// <param name="italic">Whether the text is italic.</param>
    /// <param name="size">The font size.</param>
    /// <returns>The text box.</returns>
    private static Controls.TextBox CreateBox(string family, bool bold, bool italic, double size) => new()
    {
        Text = Sample,
        FontFamily = new(family),
        FontWeight = bold ? FontWeights.Bold : FontWeights.Normal,
        FontStyle = italic ? FontStyles.Italic : FontStyles.Normal,
        FontSize = size,
        Padding = default,
        BorderThickness = default,
        Foreground = Brushes.Black,
    };

    /// <summary>Creates a text block that shows the same text with the same font.</summary>
    /// <param name="family">The font family.</param>
    /// <param name="bold">Whether the text is bold.</param>
    /// <param name="italic">Whether the text is italic.</param>
    /// <param name="size">The font size.</param>
    /// <returns>The text block.</returns>
    private static Controls.TextBlock CreateBlock(string family, bool bold, bool italic, double size) => new()
    {
        Text = Sample,
        FontFamily = new(family),
        FontWeight = bold ? FontWeights.Bold : FontWeights.Normal,
        FontStyle = italic ? FontStyles.Italic : FontStyles.Normal,
        FontSize = size,
        Foreground = Brushes.Black,
    };

    /// <summary>Measures and arranges a text box in the bitmap area.</summary>
    /// <param name="box">The text box.</param>
    private static void Layout(Controls.TextBox box)
    {
        box.Measure(new(Width, Height));
        box.Arrange(new(0, 0, Width, Height));
    }

    /// <summary>Renders an element onto white.</summary>
    /// <param name="element">The arranged element.</param>
    /// <returns>The bitmap.</returns>
    private static SKBitmap Render(UIElement element)
    {
        var bitmap = new SKBitmap(Width, Height);
        using var canvas = new SKCanvas(bitmap);
        canvas.Clear(SKColors.White);
        new SkiaVisualRenderer().Render(element, canvas);
        return bitmap;
    }

    /// <summary>Gets the first and last column that holds ink.</summary>
    /// <param name="bitmap">The bitmap.</param>
    /// <returns>The columns.</returns>
    private static (int Left, int Right) InkColumns(SKBitmap bitmap)
    {
        var left = int.MaxValue;
        var right = -1;
        for (var y = 0; y < bitmap.Height; y++)
        {
            for (var x = 0; x < bitmap.Width; x++)
            {
                if (!IsInk(bitmap.GetPixel(x, y)))
                {
                    continue;
                }

                left = Math.Min(left, x);
                right = Math.Max(right, x);
            }
        }

        return (left, right);
    }

    /// <summary>Gets the first and last row that holds ink.</summary>
    /// <param name="bitmap">The bitmap.</param>
    /// <returns>The rows.</returns>
    private static (int Top, int Bottom) InkRows(SKBitmap bitmap)
    {
        var top = int.MaxValue;
        var bottom = -1;
        for (var y = 0; y < bitmap.Height; y++)
        {
            for (var x = 0; x < bitmap.Width; x++)
            {
                if (!IsInk(bitmap.GetPixel(x, y)))
                {
                    continue;
                }

                top = Math.Min(top, y);
                bottom = Math.Max(bottom, y);
            }
        }

        return (top, bottom);
    }

    /// <summary>Tells whether a pixel is dark enough to be ink.</summary>
    /// <param name="pixel">The pixel.</param>
    /// <returns>True when it is ink.</returns>
    private static bool IsInk(SKColor pixel) => pixel.Red + pixel.Green + pixel.Blue < InkThreshold;
}
