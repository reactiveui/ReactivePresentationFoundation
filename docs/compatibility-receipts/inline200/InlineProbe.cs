// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Media;

namespace RpfInlineProbe;

/// <summary>Runs the same inline and retained-container path under JIT and Native AOT.</summary>
internal static class Program
{
    /// <summary>Exercises production objects without a native font or window dependency.</summary>
    private static void Main()
    {
        TextServices.Measurer = new ProbeMeasurer();
        var block = new TextBlock { FontSize = 10 };
        block.Inlines.Add(new Run("a") { FontSize = 20, Foreground = Brushes.Red });
        var child = new Border { Width = 12, Height = 14, Background = Brushes.Blue };
        block.Inlines.Add(child);
        block.Measure(new(200, 200));
        block.Arrange(new(0, 0, block.DesiredSize.Width, block.DesiredSize.Height));
        Require(block.DesiredSize == new Size(32, 20), "styled text and child extent");
        Require(block.BaselineOffset == 16, "last-line baseline");
        Require(child.Parent is InlineUIContainer, "logical inline ownership");
        var island = VisualTreeHelper.GetParent(child) as ContainerVisual;
        Require(island is not null && island.Offset == new Vector(20, 2), "positioned visual island");
        Require(block.IsAncestorOf(child), "actual physical ancestry");

        var layer = new ContainerVisual
        {
            Offset = new(3, 4),
            Transform = new ScaleTransform(2, 2),
            Clip = new RectangleGeometry(new(0, 0, 32, 20)),
        };
        _ = layer.Children.Add(block);
        var root = new ContainerVisual();
        _ = root.Children.Add(null!);
        _ = root.Children.Add(layer);
        Require(root.DescendantBounds == new Rect(3, 4, 64, 40), "transformed subtree bounds");
        Require(ReferenceEquals(root.HitTest(new(5, 6))?.VisualHit, block), "clipped transformed hit traversal");

        block.Inlines.Clear();
        Require(!block.IsAncestorOf(child), "retired inline visual ancestry");
        Console.WriteLine("inline-font-ui-baseline-container: PASS");
    }

    /// <summary>Fails the process if an observed production result differs from the expected state.</summary>
    private static void Require(bool condition, string operation)
    {
        if (!condition)
        {
            throw new InvalidOperationException(operation);
        }
    }

    /// <summary>Provides explicit font and baseline metrics to both compilation modes.</summary>
    private sealed class ProbeMeasurer : IFormattedTextMeasurer, RPF.Media.ITextBaselineProvider
    {
        /// <inheritdoc/>
        public Size Measure(string text, double fontSize) => new(text.Length * fontSize, fontSize);

        /// <inheritdoc/>
        public Size Measure(string text, double fontSize, Typeface typeface) => Measure(text, fontSize);

        /// <inheritdoc/>
        public double MeasureBaseline(string text, double fontSize, Typeface typeface) => fontSize * 0.8;
    }
}
