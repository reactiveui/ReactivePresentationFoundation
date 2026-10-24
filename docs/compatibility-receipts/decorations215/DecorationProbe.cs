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

        Console.WriteLine("inline-list-decoration-metrics: PASS");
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
