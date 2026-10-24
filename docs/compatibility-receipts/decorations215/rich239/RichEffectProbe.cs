// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Media;
using RPF.Media;
using RPF.Presentation;

namespace RpfRichEffectProbe;

/// <summary>Exercises rich-text symbol ranges and line-local effects without native fonts or reflection.</summary>
internal static class Program
{
    private static void Main()
    {
        TextServices.Measurer = new ProbeMeasurer();
        var effect = new TextEffect(new ScaleTransform(2, 1), Brushes.Blue, new RectangleGeometry(new Rect(0, 0, 100, 100)), 3, 1);
        var run = new Run("AB") { TextEffects = [effect] };
        var editor = new RichTextBox(new FlowDocument(new Paragraph(run)))
        {
            FontSize = 10,
            Foreground = Brushes.Red,
            HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled,
            VerticalScrollBarVisibility = ScrollBarVisibility.Hidden,
        };
        Require(editor.Document.ContentStart.GetOffsetToPosition(run.ContentStart) == 2, "paragraph and run symbols precede text");
        var drawing = Draw(editor);
        var glyphs = drawing.Commands.OfType<FormattedTextDrawCommand>().ToArray();
        Require(glyphs.Length == 2 && glyphs[0].Text.Text == "A" && glyphs[1].Text.Text == "B", "global CP partitions text");
        Require(ColorOf(glyphs[0]) == Colors.Red && ColorOf(glyphs[1]) == Colors.Blue, "leaf foreground scope");
        Require(glyphs[0].Origin == new Point(4, 4) && glyphs[1].Origin == new Point(10, 0), "effect glyph uses line-local coordinates");
        var commands = drawing.Commands.ToArray();
        var glyphIndex = Array.IndexOf(commands, glyphs[1]);
        Require(commands[glyphIndex - 3] is TransformDrawCommand { Transform: TranslateTransform line } && line.X == 4 && line.Y == 4, "outer line offset precedes effects");
        Require(commands[glyphIndex - 2] is TransformDrawCommand { Transform: ScaleTransform }, "effect transform precedes clip");
        Require(commands[glyphIndex - 1] is ClipDrawCommand, "effect clip follows transform");
        Require(commands[glyphIndex + 1] is PopDrawCommand && commands[glyphIndex + 2] is PopDrawCommand && commands[glyphIndex + 3] is PopDrawCommand, "balanced line and effect scopes");
        Require(editor.GetCharacterRect(1).X == 14, "effects leave caret layout untransformed");

        effect.Foreground = Brushes.Green;
        drawing = Draw(editor);
        Require(ColorOf(drawing.Commands.OfType<FormattedTextDrawCommand>().Last()) == Colors.Green, "live effect resources invalidate snapshots");
        run.TextEffects.Clear();
        drawing = Draw(editor);
        glyphs = drawing.Commands.OfType<FormattedTextDrawCommand>().ToArray();
        Require(glyphs.Length == 1 && glyphs[0].Text.Text == "AB" && ColorOf(glyphs[0]) == Colors.Red, "clearing effects restores ordinary shaping");

        run.Text = "A\r\nB";
        run.TextEffects = [new TextEffect(null, Brushes.Blue, null, 4, 1)];
        drawing = Draw(editor);
        glyphs = drawing.Commands.OfType<FormattedTextDrawCommand>().ToArray();
        Require(glyphs.Length == 2 && glyphs[1].Text.Text == "B" && ColorOf(glyphs[1]) == Colors.Red, "newline-only effects exclude surrounding glyphs");
        Require(editor.GetCharacterRect(3).Y == editor.GetCharacterRect(0).Bottom, "bisected CRLF remains one line break");

        var historyRun = new Run("AB") { TextEffects = [new TextEffect(null, Brushes.Blue, null, 2, 1)] };
        editor.Document = new FlowDocument(new Paragraph(historyRun));
        editor.Selection.Select(historyRun.ContentStart, historyRun.ContentEnd);
        editor.RaiseEvent(new System.Windows.Input.TextCompositionEventArgs("Z") { RoutedEvent = UIElement.TextInputEvent });
        Require(editor.Undo(), "text edit has an undo snapshot");
        var restoredRun = (Run)((Paragraph)editor.Document.Blocks[0]).Inlines[0];
        Require(restoredRun.Text == "AB" && restoredRun.TextEffects.Count == 1, "undo retains leaf-local effects");
        Require(!ReferenceEquals(restoredRun.TextEffects, historyRun.TextEffects), "undo resources have independent ownership");
        glyphs = Draw(editor).Commands.OfType<FormattedTextDrawCommand>().ToArray();
        Require(glyphs.Length == 2 && ColorOf(glyphs[0]) == Colors.Blue, "restored effect renders from its original CP");
        Console.WriteLine("rich-text-effects-symbol-line-scopes: PASS");
    }

    private static DrawingRecorder Draw(RichTextBox editor)
    {
        editor.Measure(new(120, 120));
        editor.Arrange(new(0, 0, 120, 120));
        var drawing = new DrawingRecorder();
        editor.RenderDrawing(drawing);
        return drawing;
    }

    private static Color ColorOf(FormattedTextDrawCommand glyph) => ((SolidColorBrush)glyph.Text.Foreground).Color;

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
