// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Presentation.Tests;

/// <summary>Verifies that a text box takes its line height, metrics mode and shaping language from the font, as a text block does.</summary>
[NotInParallel]
public sealed class TextBoxLineHeightTests
{
    /// <summary>The tolerance of two computed sizes.</summary>
    private const double Tolerance = 1e-6;

    /// <summary>The font size of the fixtures.</summary>
    private const double FontSize = 10;

    /// <summary>The height of a line of the fixtures in ideal mode: the height ratio of the measurer times the font size.</summary>
    private const double IdealLine = FontSize * FractionalTextMeasurer.HeightRatio;

    /// <summary>The height of a line of the tall family.</summary>
    private const double TallLine = FontSize * FractionalTextMeasurer.TallHeightRatio;

    /// <summary>The height of a line in display mode at one pixel per unit.</summary>
    private const double DisplayLine = 11;

    /// <summary>The width of the five letters of the display fixture in ideal mode.</summary>
    private const double IdealWidth = 22;

    /// <summary>The width of the five letters of the display fixture in display mode at one pixel per unit.</summary>
    private const double DisplayWidth = 20;

    /// <summary>The viewport of an arranged text box.</summary>
    private const double Viewport = 400;

    /// <summary>The height of a viewport that shows two lines.</summary>
    private const double TwoLinesViewport = TwoLines * IdealLine;

    /// <summary>The number of lines of the text of the scrolling fixture.</summary>
    private const int FiveLines = 5;

    /// <summary>The number of lines the minimum and maximum fixtures ask for.</summary>
    private const int Four = 4;

    /// <summary>The line height relative to the font size that is used when no text backend is registered.</summary>
    private const double FallbackRatio = 1.4;

    /// <summary>The number of lines the maximum line count fixture shows.</summary>
    private const int TwoLines = 2;

    /// <summary>The text of five lines.</summary>
    private const string FiveLineText = "a\nb\nc\nd\ne";

    /// <summary>The five letters of the display fixture.</summary>
    private const string FiveLetters = "ABCDE";

    /// <summary>The Arabic language of Saudi Arabia, which has a shaping tag.</summary>
    private const string ArabicLanguage = "ar-SA";

    /// <summary>The previous text measurement service.</summary>
    private ITextMeasurer? _previousMeasurer;

    /// <summary>Installs a measurer whose line height is not the font size.</summary>
    [Before(Test)]
    public void BeforeTest()
    {
        _previousMeasurer = TextServices.Measurer;
        TextServices.Measurer = new FractionalTextMeasurer();
    }

    /// <summary>Restores the previous text measurement service.</summary>
    [After(Test)]
    public void AfterTest() => TextServices.Measurer = _previousMeasurer;

    /// <summary>The desired height of a text box is its line count times the line spacing of the font, as it is for a text block.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task DesiredHeightFollowsTheLineSpacingOfTheFont()
    {
        var box = Create(FiveLineText);
        var block = new TextBlock { Text = "a\nb\nc\nd\ne", FontSize = FontSize };
        box.Measure(new(Viewport, double.PositiveInfinity));
        block.Measure(new(Viewport, double.PositiveInfinity));
        await Assert.That(box.DesiredSize.Height).IsEqualTo(FiveLines * IdealLine).Within(Tolerance);
        await Assert.That(box.DesiredSize.Height).IsEqualTo(block.DesiredSize.Height).Within(Tolerance);
    }

    /// <summary>A family with a larger line spacing gets taller lines.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ATallerFamilyGivesTallerLines()
    {
        var box = Create(FiveLineText);
        box.FontFamily = new(FractionalTextMeasurer.TallFamily);
        box.Measure(new(Viewport, double.PositiveInfinity));
        await Assert.That(box.DesiredSize.Height).IsEqualTo(FiveLines * TallLine).Within(Tolerance);
    }

    /// <summary>The caret rectangles, the line indexes and the hit testing use the same line height.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task CaretRectanglesAndHitTestingFollowTheLineHeight()
    {
        var box = Create(FiveLineText);
        Layout(box);
        var second = box.GetRectFromCharacterIndex(TwoLines);
        await Assert.That(second.Y).IsEqualTo(IdealLine).Within(Tolerance);
        await Assert.That(second.Height).IsEqualTo(IdealLine).Within(Tolerance);
        await Assert.That(box.GetCharacterIndexFromPoint(new(0, IdealLine + 1), true)).IsEqualTo(TwoLines);
        await Assert.That(box.GetLineIndexFromCharacterIndex(Four)).IsEqualTo(TwoLines);
    }

    /// <summary>The extent, the line scrolling and the page size follow the line height.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ExtentAndLineScrollingFollowTheLineHeight()
    {
        var box = TextBoxScrollTestSupport.Create(FiveLineText, FontSize, TwoLinesViewport);
        box.Measure(new(Viewport, TwoLinesViewport));
        box.Arrange(new(0, 0, Viewport, TwoLinesViewport));
        await Assert.That(box.ExtentHeight).IsEqualTo(FiveLines * IdealLine).Within(Tolerance);
        box.LineDown();
        box.UpdateLayout();
        await Assert.That(box.VerticalOffset).IsEqualTo(IdealLine).Within(Tolerance);
        box.LineUp();
        box.UpdateLayout();
        await Assert.That(box.VerticalOffset).IsEqualTo(0).Within(Tolerance);
    }

    /// <summary>The minimum and maximum line counts size the text box with the line height of the font.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task MinAndMaxLinesUseTheLineHeight()
    {
        var shortBox = Create("a");
        shortBox.MinLines = Four;
        shortBox.Measure(new(Viewport, double.PositiveInfinity));
        var longBox = Create(FiveLineText);
        longBox.MaxLines = TwoLines;
        longBox.Measure(new(Viewport, double.PositiveInfinity));
        await Assert.That(shortBox.DesiredSize.Height).IsEqualTo(Four * IdealLine).Within(Tolerance);
        await Assert.That(longBox.DesiredSize.Height).IsEqualTo(TwoLines * IdealLine).Within(Tolerance);
    }

    /// <summary>Without a text backend the line height is a multiple of the font size and an empty text box still measures.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task WithoutABackendTheLineHeightFallsBackToARatio()
    {
        TextServices.Measurer = null;
        var box = new TextBox { FontSize = FontSize, Padding = default, BorderThickness = default };
        box.Measure(new(Viewport, Viewport));
        await Assert.That(box.DesiredSize.Height).IsEqualTo(FontSize * FallbackRatio).Within(Tolerance);
    }

    /// <summary>The text formatting mode of the text box rounds the advances and the line height to whole pixels.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task DisplayModeRoundsAdvancesAndLineHeight()
    {
        var box = Create(FiveLetters);
        box.Measure(new(double.PositiveInfinity, double.PositiveInfinity));
        await Assert.That(box.DesiredSize.Width).IsEqualTo(IdealWidth).Within(Tolerance);
        await Assert.That(box.DesiredSize.Height).IsEqualTo(IdealLine).Within(Tolerance);
        TextOptions.SetTextFormattingMode(box, TextFormattingMode.Display);
        await Assert.That(box.IsMeasureValid).IsFalse();
        box.Measure(new(double.PositiveInfinity, double.PositiveInfinity));
        await Assert.That(box.DesiredSize.Width).IsEqualTo(DisplayWidth).Within(Tolerance);
        await Assert.That(box.DesiredSize.Height).IsEqualTo(DisplayLine).Within(Tolerance);
    }

    /// <summary>The mode is inherited from a parent and a change of it measures the text box again.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task DisplayModeIsInheritedFromTheParent()
    {
        var box = Create(FiveLetters);
        var parent = new StackPanel();
        _ = parent.Children.Add(box);
        parent.Measure(new(double.PositiveInfinity, double.PositiveInfinity));
        await Assert.That(box.DesiredSize.Width).IsEqualTo(IdealWidth).Within(Tolerance);
        TextOptions.SetTextFormattingMode(parent, TextFormattingMode.Display);
        parent.Measure(new(double.PositiveInfinity, double.PositiveInfinity));
        await Assert.That(box.DesiredSize.Width).IsEqualTo(DisplayWidth).Within(Tolerance);
    }

    /// <summary>The language of the text box reaches the shaper of the measured and of the drawn text.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task LanguageReachesTheShaper()
    {
        var shaper = new FractionalTextShaper();
        TextServices.Measurer = shaper;
        var box = Create(FiveLetters);
        box.Language = System.Windows.Markup.XmlLanguage.GetLanguage(ArabicLanguage);
        Layout(box);
        await Assert.That(shaper.LastLanguage).IsEqualTo("ar-sa");
        using var drawing = new DrawingRecorder();
        box.RenderDrawing(drawing);
        FormattedTextDrawCommand? drawn = null;
        foreach (var command in drawing.Commands)
        {
            if (command is FormattedTextDrawCommand text)
            {
                drawn = text;
            }
        }

        await Assert.That(drawn!.Shaping.Language).IsEqualTo("ar-sa");
    }

    /// <summary>The default language leaves the shaping to the backend.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task DefaultLanguageSelectsNoShapingLanguage()
    {
        var shaper = new FractionalTextShaper();
        TextServices.Measurer = shaper;
        var box = Create(FiveLetters);
        Layout(box);
        await Assert.That(shaper.LanguageRequests).IsEqualTo(0);
    }

    /// <summary>Creates a text box without padding and border.</summary>
    /// <param name="text">The text.</param>
    /// <returns>The text box.</returns>
    private static TextBox Create(string text) => new()
    {
        Text = text,
        FontSize = FontSize,
        AcceptsReturn = true,
        Padding = default,
        BorderThickness = default,
        Template = null,
    };

    /// <summary>Measures and arranges a text box in the standard viewport.</summary>
    /// <param name="box">The text box.</param>
    private static void Layout(TextBox box)
    {
        box.Measure(new(Viewport, Viewport));
        box.Arrange(new(0, 0, Viewport, Viewport));
    }
}
