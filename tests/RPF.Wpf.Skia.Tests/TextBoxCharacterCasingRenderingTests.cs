// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Wpf.Skia.Tests;

/// <summary>Checks committed input casing reaches the glyphs painted by the real Skia renderer.</summary>
[NotInParallel]
public sealed class TextBoxCharacterCasingRenderingTests
{
    /// <summary>The raster width.</summary>
    private const int Width = 140;

    /// <summary>The raster height.</summary>
    private const int Height = 40;

    /// <summary>The editor font size.</summary>
    private const double FontSize = 20;

    /// <summary>The independently expected upper-case glyph string.</summary>
    private const string UpperText = "ABG";

    /// <summary>Compares typed text painting to independently assigned expected text for every casing mode.</summary>
    /// <param name="casing">The input mode.</param>
    /// <param name="expected">The expected glyph string.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(Controls.CharacterCasing.Normal, "Abg")]
    [Arguments(Controls.CharacterCasing.Lower, "abg")]
    [Arguments(Controls.CharacterCasing.Upper, UpperText)]
    public async Task CasedInputPaintsExpectedGlyphs(Controls.CharacterCasing casing, string expected)
    {
        var previous = TextServices.Measurer;
        bool matches;
        bool differs;
        try
        {
            TextServices.Measurer = new SkiaTextMeasurer();
            var editor = new Controls.TextBox { FontSize = FontSize, CharacterCasing = casing };
            editor.RaiseEvent(new System.Windows.Input.TextCompositionEventArgs("Abg") { RoutedEvent = UIElement.TextInputEvent });
            using var actual = Render(editor);
            using var reference = Render(new() { FontSize = FontSize, Text = expected });
            using var otherCase = Render(new() { FontSize = FontSize, Text = expected == UpperText ? "abg" : UpperText });
            matches = actual.Bytes.AsSpan().SequenceEqual(reference.Bytes);
            differs = !actual.Bytes.AsSpan().SequenceEqual(otherCase.Bytes);
        }
        finally
        {
            TextServices.Measurer = previous;
        }

        await Assert.That(matches).IsTrue();
        await Assert.That(differs).IsTrue();
    }

    /// <summary>Paints the actual editable control into a Skia raster.</summary>
    /// <param name="editor">The control to paint.</param>
    /// <returns>The owned raster.</returns>
    private static SKBitmap Render(Controls.TextBox editor)
    {
        editor.Measure(new(Width, Height));
        editor.Arrange(new(0, 0, Width, Height));
        var bitmap = new SKBitmap(Width, Height);
        using var canvas = new SKCanvas(bitmap);
        canvas.Clear(SKColors.White);
        new SkiaVisualRenderer().Render(editor, canvas);
        return bitmap;
    }
}
