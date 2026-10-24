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

namespace RpfLineHeightProbe;

/// <summary>Exercises line-box API, inherited values and natural-baseline drawing without reflection or fonts.</summary>
internal static class Program
{
    private static void Main(string[] args)
    {
        TextServices.Measurer = new ProbeMeasurer();
        var block = new TextBlock { Text = "A\nB", FontSize = 10, LineHeight = 5, LineStackingStrategy = LineStackingStrategy.BlockLineHeight };
        var glyphs = Draw(block);
        Require(block.DesiredSize.Height == 10, "BlockLineHeight sums configured advances below natural height");
        Require(glyphs.Length == 2 && glyphs[0].Origin.Y == 0 && glyphs[1].Origin.Y == 5, "glyphs overlap with natural baseline unchanged");
        Require(block.BaselineOffset == 13, "last baseline is natural ascent plus preceding advance");

        block.LineStackingStrategy = LineStackingStrategy.MaxHeight;
        glyphs = Draw(block);
        Require(block.DesiredSize.Height == 20 && glyphs[1].Origin.Y == 10, "MaxHeight retains the natural minimum");
        block.LineHeight = 20;
        glyphs = Draw(block);
        Require(block.DesiredSize.Height == 40 && glyphs[1].Origin.Y == 20 && block.BaselineOffset == 28, "larger advance leaves baseline ascent intact");
        block.LineHeight = double.NaN;
        glyphs = Draw(block);
        Require(block.DesiredSize.Height == 20 && glyphs[1].Origin.Y == 10, "automatic line height restores natural metrics");

        block.ClearValue(TextBlock.LineHeightProperty);
        block.ClearValue(TextBlock.LineStackingStrategyProperty);
        var parent = new Border { Child = block };
        Block.SetLineHeight(parent, 15);
        TextBlock.SetLineStackingStrategy(parent, LineStackingStrategy.BlockLineHeight);
        glyphs = Draw(block);
        Require(block.LineHeight == 15 && glyphs[1].Origin.Y == 15 && block.DesiredSize.Height == 30, "attached settings inherit through the element tree");
        Require(ReferenceEquals(Block.LineHeightProperty, TextBlock.LineHeightProperty) && ReferenceEquals(Block.LineHeightProperty, FlowDocument.LineHeightProperty), "owners share the attached dependency property");
        var document = new FlowDocument { LineHeight = 15, LineStackingStrategy = LineStackingStrategy.BlockLineHeight };
        document.Blocks.Add(new Paragraph(new Run("A")));
        Require(((Paragraph)document.Blocks[0]).LineHeight == 15, "document line settings inherit into paragraph blocks");

        block.LineHeight = 1D / 300;
        block.LineHeight = 160_000;
        var rejected = false;
        try
        {
            block.LineHeight = 0;
        }
        catch (ArgumentException)
        {
            rejected = true;
        }

        Require(rejected, "invalid height is rejected before layout");
        Console.WriteLine("line-height-natural-baseline-stacking: PASS");
        if (args.Length > 0 && args[0] == "--xaml")
        {
            var parsed = (TextBlock)System.Windows.Markup.XamlReader.Parse("<TextBlock xmlns=\"http://schemas.microsoft.com/winfx/2006/xaml/presentation\" LineHeight=\"Auto\" LineStackingStrategy=\"BlockLineHeight\" Text=\"A&#10;B\" />");
            Require(double.IsNaN(parsed.LineHeight) && parsed.LineStackingStrategy == LineStackingStrategy.BlockLineHeight, "existing XAML resolves line settings and Auto conversion");
            Console.WriteLine("line-height-public-xaml: PASS");
        }
    }

    private static FormattedTextDrawCommand[] Draw(TextBlock block)
    {
        block.Measure(new(100, 100));
        block.Arrange(new(0, 0, block.DesiredSize.Width, block.DesiredSize.Height));
        using var drawing = new DrawingRecorder();
        block.RenderDrawing(drawing);
        return drawing.Commands.OfType<FormattedTextDrawCommand>().ToArray();
    }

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
