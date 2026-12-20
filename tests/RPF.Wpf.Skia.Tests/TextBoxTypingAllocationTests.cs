// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Text;
using System.Windows.Input;

namespace RPF.Wpf.Skia.Tests;

/// <summary>
/// Guards the allocation of a keystroke in a text box, laid out and drawn after the key, and checks that the lines the text box keeps
/// formatted are drawn as a new text box draws them after edits, brush and font changes.
/// </summary>
[NotInParallel]
public sealed class TextBoxTypingAllocationTests
{
    /// <summary>The number of lines of the text.</summary>
    private const int Lines = 100;

    /// <summary>The width of the text box.</summary>
    private const int BoxWidth = 400;

    /// <summary>The height of the text box.</summary>
    private const int BoxHeight = 300;

    /// <summary>The number of typed and erased characters that warm the paths up.</summary>
    private const int WarmUp = 20;

    /// <summary>The number of typed and erased characters of one measured round.</summary>
    private const int Keystrokes = 20;

    /// <summary>The number of keys of one typed and erased character.</summary>
    private const int KeysPerRound = 2;

    /// <summary>The divisor of the length of the text that places the caret in its middle.</summary>
    private const int Middle = 2;

    /// <summary>The number of interleaved measured rounds, of which the smallest counts.</summary>
    private const int Rounds = 5;

    /// <summary>
    /// The largest allocation of one keystroke, laid out and drawn, in bytes. Drawing every visible line through new formatted text each frame
    /// allocated about 2.3 MB per keystroke; drawing the unchanged lines from their kept text leaves about 40 KB, for the formatted text of the
    /// edited line, the new text of the box and the copy of its recorded drawing.
    /// </summary>
    private const double BytesPerKeystrokeBound = 64_000;

    /// <summary>The typed character.</summary>
    private const string Typed = "x";

    /// <summary>The size of the larger font.</summary>
    private const double LargerFont = 18;

    /// <summary>A warmed keystroke draws the unchanged lines from the formatted text kept for them.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task AWarmedKeystrokeDrawsTheUnchangedLinesFromTheirKeptText()
    {
        var previous = TextServices.Measurer;
        TextServices.Measurer = new SkiaTextMeasurer();
        try
        {
            var box = CreateBox(CreateText(Lines));
            var renderer = new SkiaVisualRenderer();
            using var bitmap = new SKBitmap(BoxWidth, BoxHeight);
            using var canvas = new SKCanvas(bitmap);
            LayOutAndRender(box, renderer, canvas);
            box.CaretIndex = box.Text.Length / Middle;
            for (var index = 0; index < WarmUp; index++)
            {
                TypeAndErase(box, renderer, canvas);
            }

            var smallest = double.MaxValue;
            for (var round = 0; round < Rounds; round++)
            {
                var before = GC.GetAllocatedBytesForCurrentThread();
                for (var index = 0; index < Keystrokes; index++)
                {
                    TypeAndErase(box, renderer, canvas);
                }

                smallest = Math.Min(smallest, (GC.GetAllocatedBytesForCurrentThread() - before) / ((double)KeysPerRound * Keystrokes));
            }

            await TestContext.Current!.OutputWriter.WriteLineAsync($"Keystroke in a {Lines}-line text box: {smallest:F0} bytes");
            await Assert.That(smallest).IsLessThanOrEqualTo(BytesPerKeystrokeBound);
        }
        finally
        {
            TextServices.Measurer = previous;
        }
    }

    /// <summary>A line edited, a foreground replaced or recolored and a font size changed are drawn as a new text box draws them.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task KeptLinesAreDrawnAsANewTextBoxDrawsThem()
    {
        var previous = TextServices.Measurer;
        TextServices.Measurer = new SkiaTextMeasurer();
        try
        {
            var foreground = new SolidColorBrush(Colors.Black);
            var box = CreateBox("first line\nsecond line\nthird line");
            box.Foreground = foreground;
            var renderer = new SkiaVisualRenderer();
            using var bitmap = new SKBitmap(BoxWidth, BoxHeight);
            using var canvas = new SKCanvas(bitmap);
            LayOutAndRender(box, renderer, canvas);
            box.CaretIndex = "first".Length;
            Type(box, Typed);
            LayOutAndRender(box, renderer, canvas);
            await AssertDrawnAsNew(bitmap, box, foreground);

            foreground.Color = Colors.Blue;
            LayOutAndRender(box, renderer, canvas);
            await AssertDrawnAsNew(bitmap, box, new SolidColorBrush(Colors.Blue));

            var red = new SolidColorBrush(Colors.Red);
            box.Foreground = red;
            LayOutAndRender(box, renderer, canvas);
            await AssertDrawnAsNew(bitmap, box, red);

            box.FontSize = LargerFont;
            LayOutAndRender(box, renderer, canvas);
            await AssertDrawnAsNew(bitmap, box, red);
        }
        finally
        {
            TextServices.Measurer = previous;
        }
    }

    /// <summary>Checks that a text box is drawn as a new text box with its text, foreground and font size, drawn by a new renderer.</summary>
    /// <param name="drawn">The drawing of the text box.</param>
    /// <param name="box">The text box.</param>
    /// <param name="foreground">The foreground of the new text box.</param>
    /// <returns>The asynchronous assertions.</returns>
    private static async Task AssertDrawnAsNew(SKBitmap drawn, Controls.TextBox box, Brush foreground)
    {
        var fresh = CreateBox(box.Text);
        fresh.Foreground = foreground;
        fresh.FontSize = box.FontSize;
        fresh.CaretIndex = box.CaretIndex;
        using var expected = new SKBitmap(BoxWidth, BoxHeight);
        using (var canvas = new SKCanvas(expected))
        {
            LayOutAndRender(fresh, new(), canvas);
        }

        var differing = 0;
        for (var y = 0; y < BoxHeight; y++)
        {
            for (var x = 0; x < BoxWidth; x++)
            {
                differing += drawn.GetPixel(x, y) == expected.GetPixel(x, y) ? 0 : 1;
            }
        }

        await Assert.That(differing).IsEqualTo(0);
    }

    /// <summary>Creates the text of a text box.</summary>
    /// <param name="lines">The number of lines.</param>
    /// <returns>The text.</returns>
    private static string CreateText(int lines)
    {
        var builder = new StringBuilder();
        for (var line = 0; line < lines; line++)
        {
            _ = builder.Append("Pump operating normally on line ").Append(line).Append('\n');
        }

        return builder.ToString();
    }

    /// <summary>Creates a multiline text box.</summary>
    /// <param name="text">The text.</param>
    /// <returns>The text box.</returns>
    private static Controls.TextBox CreateBox(string text) => new() { Text = text, AcceptsReturn = true, Width = BoxWidth, Height = BoxHeight };

    /// <summary>Types text at the caret.</summary>
    /// <param name="box">The text box.</param>
    /// <param name="text">The text.</param>
    private static void Type(Controls.TextBox box, string text) => box.RaiseEvent(new TextCompositionEventArgs(text) { RoutedEvent = UIElement.TextInputEvent });

    /// <summary>Types a character and erases it, laying out and drawing after each key.</summary>
    /// <param name="box">The text box.</param>
    /// <param name="renderer">The renderer.</param>
    /// <param name="canvas">The canvas.</param>
    private static void TypeAndErase(Controls.TextBox box, SkiaVisualRenderer renderer, SKCanvas canvas)
    {
        Type(box, Typed);
        LayOutAndRender(box, renderer, canvas);
        box.RaiseEvent(new KeyEventArgs(Key.Back) { RoutedEvent = UIElement.KeyDownEvent });
        LayOutAndRender(box, renderer, canvas);
    }

    /// <summary>Lays out and draws a text box on a cleared canvas.</summary>
    /// <param name="box">The text box.</param>
    /// <param name="renderer">The renderer.</param>
    /// <param name="canvas">The canvas.</param>
    private static void LayOutAndRender(Controls.TextBox box, SkiaVisualRenderer renderer, SKCanvas canvas)
    {
        box.Measure(new(BoxWidth, BoxHeight));
        box.Arrange(new(0, 0, BoxWidth, BoxHeight));
        box.UpdateLayout();
        canvas.Clear(SKColors.White);
        renderer.Render(box, canvas);
    }
}
