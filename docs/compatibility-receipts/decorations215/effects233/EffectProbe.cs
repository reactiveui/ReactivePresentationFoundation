// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Media;
using RPF.Media;
using RPF.Presentation;

namespace RpfTextEffectProbe;

/// <summary>Exercises production text-effect positioning, scope and drawing without reflection or native fonts.</summary>
internal static class Program
{
    private static void Main()
    {
        TextServices.Measurer = new ProbeMeasurer();
        var effect = new TextEffect(new TranslateTransform(7, 3), Brushes.Blue, new RectangleGeometry(new Rect(0, 0, 100, 100)), 1, 1);
        var overlap = new TextEffect(new ScaleTransform(2, 1), Brushes.Green, null, 1, 1);
        var block = new TextBlock
        {
            Text = "AB",
            FontSize = 10,
            Foreground = Brushes.Red,
            Background = Brushes.Yellow,
            TextEffects = [effect, overlap],
        };
        var drawing = Draw(block);
        Require(block.DesiredSize.Width == 20, "effects do not transform layout width");
        Require(drawing.Commands.Count == 9, "background, glyph partition and balanced scopes");
        Require(drawing.Commands[0] is RectangleDrawCommand, "background precedes effect scopes");
        Require(IsText(drawing.Commands[1], "A", Brushes.Red, 0), "unaffected prefix");
        Require(drawing.Commands[2] is TransformDrawCommand, "first effect transform");
        Require(drawing.Commands[3] is ClipDrawCommand, "first effect clip follows transform");
        Require(drawing.Commands[4] is TransformDrawCommand, "second effect transform follows first effect clip");
        Require(IsText(drawing.Commands[5], "B", Brushes.Green, 10), "last foreground and untransformed glyph origin");
        Require(drawing.Commands[6] is PopDrawCommand && drawing.Commands[7] is PopDrawCommand && drawing.Commands[8] is PopDrawCommand, "balanced effect scopes");

        // Materializing an implicit Run changes simple CP0 text into a CP1 leaf with its own noninherited effects.
        var run = (Run)block.Inlines[0];
        drawing = Draw(block);
        Require(drawing.Commands.Count == 2 && IsText(drawing.Commands[1], "AB", Brushes.Red, 0), "host effects do not inherit to implicit run");
        run.TextEffects = [new TextEffect(null, Brushes.Blue, null, 2, 1)];
        drawing = Draw(block);
        Require(drawing.Commands.Count == 3, "run effect partition");
        Require(IsText(drawing.Commands[1], "A", Brushes.Red, 0) && IsText(drawing.Commands[2], "B", Brushes.Blue, 10), "absolute symbol CP includes run opening edge");
        run.TextEffects.Clear();
        drawing = Draw(block);
        Require(drawing.Commands.Count == 2 && IsText(drawing.Commands[1], "AB", Brushes.Red, 0), "live collection edit retires glyph override");
        Console.WriteLine("text-effects-symbol-scopes: PASS");
    }

    private static DrawingRecorder Draw(TextBlock block)
    {
        block.Measure(new(100, 100));
        block.Arrange(new(0, 0, block.DesiredSize.Width, block.DesiredSize.Height));
        var recorder = new DrawingRecorder();
        block.RenderDrawing(recorder);
        return recorder;
    }

    private static bool IsText(DrawCommand command, string text, SolidColorBrush brush, double x) =>
        command is FormattedTextDrawCommand glyphs && glyphs.Text.Text == text && glyphs.Origin.X == x &&
        glyphs.Text.Foreground is SolidColorBrush foreground && foreground.Color == brush.Color;

    private static void Require(bool condition, string operation)
    {
        if (!condition)
        {
            throw new InvalidOperationException(operation);
        }
    }

    private sealed class ProbeMeasurer : IFormattedTextMeasurer, ITextBaselineProvider
    {
        public Size Measure(string text, double fontSize) => new(text.Length * fontSize, fontSize);

        public Size Measure(string text, double fontSize, Typeface typeface) => Measure(text, fontSize);

        public double MeasureBaseline(string text, double fontSize, Typeface typeface) => fontSize * 0.8;
    }
}
