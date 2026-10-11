// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Wpf.Skia.Tests;

/// <summary>Verifies editable text layout and retained rendering with Skia.</summary>
[NotInParallel]
public sealed class TextBoxRenderingTests
{
    /// <summary>Measures and renders multiline text with an active selection.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task MultilineSelectionUsesMeasuredGlyphs()
    {
        const int Width = 160;
        const int Height = 80;
        const int FontSize = 20;
        const int Interior = 5;

        // Inside the first line and below the baseline of its text, where only the selection fill is drawn.
        const int BelowBaseline = 26;
        var previous = TextServices.Measurer;
        var text = new System.Windows.Controls.TextBox { Text = "Reactive\r\nWPF", FontSize = FontSize };
        try
        {
            TextServices.Measurer = new SkiaTextMeasurer();
            text.Measure(new(Width, Height));
            text.Arrange(new(0, 0, Width, Height));
            text.Select(0, text.Text.Length);
            _ = text.Focus();
            using var bitmap = new SKBitmap(Width, Height);
            using var canvas = new SKCanvas(bitmap);
            new SkiaVisualRenderer().Render(text, canvas);
            var pixel = bitmap.GetPixel(Interior, BelowBaseline);
            await Assert.That(text.DesiredSize.Width).IsGreaterThan(0);
            await Assert.That(text.DesiredSize.Height).IsGreaterThan(FontSize);
            await Assert.That(pixel.Blue).IsGreaterThan(pixel.Red);
            text.DispatchPointerPressed(new(Width - 1, Interior));
            await Assert.That(text.CaretIndex).IsEqualTo("Reactive".Length);
            await Assert.That(text.SelectionLength).IsEqualTo(0);
            text.DispatchPointerPressed(new(0, Height - 1));
            await Assert.That(text.CaretIndex).IsEqualTo("Reactive\r\n".Length);
        }
        finally
        {
            try
            {
                _ = System.Windows.Input.Keyboard.Focus(null);
                text.UpdateLayout();
            }
            finally
            {
                TextServices.Measurer = previous;
            }
        }
    }
}
