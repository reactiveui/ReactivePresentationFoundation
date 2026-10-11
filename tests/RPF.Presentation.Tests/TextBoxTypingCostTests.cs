// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Diagnostics;
using System.Text;

namespace RPF.Presentation.Tests;

/// <summary>Verifies that typing in a large text box measures and lays out only the paragraph that is edited.</summary>
[NotInParallel]
public sealed class TextBoxTypingCostTests
{
    /// <summary>The number of paragraphs of the large text.</summary>
    private const int ParagraphCount = 125;

    /// <summary>The number of characters of each paragraph.</summary>
    private const int ParagraphLength = 79;

    /// <summary>The number of typed characters.</summary>
    private const int Keystrokes = 100;

    /// <summary>The width of the text box.</summary>
    private const double Viewport = 400;

    /// <summary>The font size of the fixture.</summary>
    private const double FontSize = 10;

    /// <summary>The number of paragraph lengths a keystroke may have measured: the edited paragraph, wrapped line by line.</summary>
    private const int MeasuredParagraphsPerKeystroke = 40;

    /// <summary>The number of bytes per kibibyte.</summary>
    private const double BytesPerKibibyte = 1024;

    /// <summary>The number of lines of the text whose drawing is counted.</summary>
    private const int LineCount = 10_000;

    /// <summary>The line the drawing test scrolls to.</summary>
    private const int ScrolledLine = 5000;

    /// <summary>The number of lines of the viewport, plus the lines that may be partly visible at its edges.</summary>
    private const int VisibleLines = (int)(Viewport / FontSize) + 2;

    /// <summary>The text every paragraph of the large text ends with.</summary>
    private static readonly string Filler = new('x', ParagraphLength);

    /// <summary>The previous text measurement service.</summary>
    private ITextMeasurer? _previousMeasurer;

    /// <summary>The measurer the test installed.</summary>
    private CountingMeasurer _measurer = new();

    /// <summary>Registers the counting measurer.</summary>
    [Before(Test)]
    public void BeforeTest()
    {
        _previousMeasurer = TextServices.Measurer;
        _measurer = new();
        TextServices.Measurer = _measurer;
    }

    /// <summary>Restores the previous measurer.</summary>
    [After(Test)]
    public void AfterTest() => TextServices.Measurer = _previousMeasurer;

    /// <summary>A keystroke in a text of ten thousand characters measures about one paragraph, not the whole text.</summary>
    /// <param name="wrapping">The wrapping of the text box.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(TextWrapping.NoWrap)]
    [Arguments(TextWrapping.Wrap)]
    public async Task KeystrokesMeasureOnlyTheEditedParagraph(TextWrapping wrapping)
    {
        var builder = new StringBuilder();
        for (var paragraph = 0; paragraph < ParagraphCount; paragraph++)
        {
            _ = builder.Append(paragraph.ToString(System.Globalization.CultureInfo.InvariantCulture)).Append(' ').Append(Filler).Append('\n');
        }

        var box = new TextBox { Text = builder.ToString(), FontSize = FontSize, TextWrapping = wrapping, AcceptsReturn = true };
        Layout(box);
        box.CaretIndex = builder.Length >> 1;
        TypeAndLayout(box);
        _measurer.Reset();
        var bytes = GC.GetAllocatedBytesForCurrentThread();
        var start = Stopwatch.GetTimestamp();
        for (var key = 0; key < Keystrokes; key++)
        {
            TypeAndLayout(box);
        }

        var elapsed = Stopwatch.GetElapsedTime(start);
        bytes = GC.GetAllocatedBytesForCurrentThread() - bytes;
        var perKey = _measurer.Characters / Keystrokes;
        var kibibytes = (double)bytes / Keystrokes / BytesPerKibibyte;
        await TestContext.Current!.OutputWriter.WriteLineAsync(
            $"TextBox typing {wrapping}: {elapsed.TotalMilliseconds / Keystrokes:F3} ms, {kibibytes:F1} KiB, {perKey} measured characters per keystroke");
        await Assert.That(perKey).IsLessThan(MeasuredParagraphsPerKeystroke * ParagraphLength);
        await Assert.That(box.Text.Length).IsGreaterThan(ParagraphCount * ParagraphLength);
    }

    /// <summary>A text box of ten thousand lines records only the lines of its viewport, and scrolling records the next ones.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task DrawingRecordsOnlyTheLinesInTheViewport()
    {
        var builder = new StringBuilder();
        for (var line = 0; line < LineCount; line++)
        {
            _ = builder.Append("line ").Append(line.ToString(System.Globalization.CultureInfo.InvariantCulture)).Append('\n');
        }

        var box = TextBoxScrollTestSupport.Create(builder.ToString(), FontSize, Viewport);
        Layout(box);
        var top = DrawnLines(TextBoxScrollTestSupport.ViewOf(box));
        box.ScrollToVerticalOffset(ScrolledLine * FontSize);
        box.UpdateLayout();
        var scrolled = DrawnLines(TextBoxScrollTestSupport.ViewOf(box));
        await Assert.That(top.Count).IsGreaterThan(0);
        await Assert.That(top.Count).IsLessThanOrEqualTo(VisibleLines);
        await Assert.That(top[0]).IsEqualTo("line 0");
        await Assert.That(scrolled.Count).IsLessThanOrEqualTo(VisibleLines);
        await Assert.That(scrolled[0]).IsEqualTo("line 5000");
    }

    /// <summary>Records the drawing of a text box and lists the text of its text commands.</summary>
    /// <param name="box">The text box.</param>
    /// <returns>The texts in drawing order.</returns>
    private static List<string> DrawnLines(UIElement box)
    {
        using var drawing = new DrawingRecorder();
        box.RenderDrawing(drawing);
        var lines = new List<string>();
        foreach (var command in drawing.Commands)
        {
            if (command is FormattedTextDrawCommand text)
            {
                lines.Add(text.Text.Text);
            }
        }

        return lines;
    }

    /// <summary>Types one character at the caret and lays out and draws the text box again.</summary>
    /// <param name="box">The text box.</param>
    private static void TypeAndLayout(TextBox box)
    {
        box.RaiseEvent(new System.Windows.Input.TextCompositionEventArgs("x") { RoutedEvent = UIElement.TextInputEvent });
        box.InvalidateMeasure();
        Layout(box);
        using var drawing = new DrawingRecorder();
        box.RenderDrawing(drawing);
    }

    /// <summary>Measures and arranges a text box.</summary>
    /// <param name="box">The text box.</param>
    private static void Layout(TextBox box)
    {
        box.Measure(new(Viewport, Viewport));
        box.Arrange(new(0, 0, Viewport, Viewport));
    }

    /// <summary>Counts the characters that are measured.</summary>
    private sealed class CountingMeasurer : ITextMeasurer
    {
        /// <summary>Gets the number of measured characters.</summary>
        internal long Characters { get; private set; }

        /// <inheritdoc/>
        public Size Measure(string text, double fontSize)
        {
            Characters += text.Length;
            return new(text.Length * fontSize, fontSize);
        }

        /// <summary>Starts counting again.</summary>
        internal void Reset() => Characters = 0;
    }
}
