// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
using System;
using System.Collections;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Media;
using RPF.Media;

namespace RpfDecorationProbe;

/// <summary>Exercises production collection wrapping, decoration layout and drawing without native fonts.</summary>
internal static class Program
{
    private static void Main()
    {
        TextServices.Measurer = new ProbeMeasurer();
        var isolated = new Run();
        isolated.TextDecorations!.Add(new TextDecoration());
        Require(new Run().TextDecorations!.Count == 0, "independent mutable inline defaults");
        var block = new TextBlock { FontSize = 10, TextDecorations = [new TextDecoration()] };
        IList inlines = block.Inlines;
        Require(inlines.Add("AV") == 0, "implicit text index");
        var child = new Border { Width = 4, Height = 6 };
        Require(inlines.Add(child) == 1, "implicit UI index");
        Require(child.Parent is InlineUIContainer, "single logical inline owner");
        block.Measure(new(100, 100));
        block.Arrange(new(0, 0, block.DesiredSize.Width, block.DesiredSize.Height));
        Require(block.BaselineOffset == 8, "computed baseline");
        var recorder = new RPF.Presentation.DrawingRecorder();
        block.RenderDrawing(recorder);
        var strokes = 0;
        foreach (var command in recorder.Commands)
        {
            if (command is RectangleDrawCommand rectangle)
            {
                Require(rectangle.Rect.Y == 9 && rectangle.Rect.Height == 2, "font-based underline rectangle");
                strokes++;
            }
        }

        Require(strokes == 2, "decorated text and embedded object spans");
        var rejected = new TextBlock();
        try
        {
            _ = ((IList)rejected.Inlines).Add(child);
            throw new InvalidOperationException("Foreign child ownership was accepted.");
        }
        catch (InvalidOperationException)
        {
            Require(rejected.Inlines.Count == 1 && ((InlineUIContainer)rejected.Inlines[0]).Child is null, "canonical partial wrapper insertion");
        }

        CheckBaselineAlignment();
        Console.WriteLine("inline-list-decoration-metrics: PASS");
    }

    private static void CheckBaselineAlignment()
    {
        // Integral ideal-unit metrics make these TextStore-derived positions exact.
        var child = new Run("B");
        var scope = new Span(child) { BaselineAlignment = BaselineAlignment.Superscript };
        var block = new TextBlock { FontSize = 12 };
        block.Inlines.Add(new Run("A") { FontSize = 24 });
        block.Inlines.Add(scope);
        CheckAlignedGlyphs(block, 27.2, 3.2, 0);
        child.SetCurrentValue(Inline.BaselineAlignmentProperty, BaselineAlignment.Baseline);
        Require(!block.IsMeasureValid, "equal-default current alignment invalidation");
        CheckAlignedGlyphs(block, 24, 0, 9.6);
        child.ClearValue(Inline.BaselineAlignmentProperty);
        Require(!block.IsMeasureValid, "cleared alignment source invalidation");
        CheckAlignedGlyphs(block, 27.2, 3.2, 0);
        var top = new TextBlock(new Run("T") { BaselineAlignment = BaselineAlignment.Top }) { FontSize = 12 };
        top.Measure(new(100, 100));
        Require(top.BaselineOffset == 0 && top.DesiredSize.Height == 12, "first measured zero baseline publication");
    }

    private static void CheckAlignedGlyphs(TextBlock block, double height, double anchorY, double childY)
    {
        block.Measure(new(100, 100));
        block.Arrange(new(0, 0, block.DesiredSize.Width, block.DesiredSize.Height));
        Require(Math.Abs(block.DesiredSize.Height - height) < 0.000001, "aligned line height");
        var recorder = new RPF.Presentation.DrawingRecorder();
        block.RenderDrawing(recorder);
        Require(recorder.Commands.Count == 2, "aligned glyph scopes");
        Require(recorder.Commands[0] is FormattedTextDrawCommand anchor && Math.Abs(anchor.Origin.Y - anchorY) < 0.000001, "reference glyph origin");
        Require(recorder.Commands[1] is FormattedTextDrawCommand child && Math.Abs(child.Origin.Y - childY) < 0.000001, "aligned glyph origin");
    }

    private static void Require(bool condition, string operation)
    {
        if (!condition)
        {
            throw new InvalidOperationException(operation);
        }
    }

    private sealed class ProbeMeasurer : IFormattedTextMeasurer, ITextBaselineProvider, ITextDecorationMetricsProvider
    {
        public Size Measure(string text, double fontSize) => new(text.Length * fontSize, fontSize);

        public Size Measure(string text, double fontSize, Typeface typeface) => Measure(text, fontSize);

        public double MeasureBaseline(string text, double fontSize, Typeface typeface) => fontSize * 0.8;

        public TextDecorationMetrics MeasureDecorationMetrics(double fontSize, Typeface typeface) => new(2, 2, -3, 1);
    }
}
