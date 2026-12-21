// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Controls;
using System.Windows.Media;
using RPF.Media;

namespace RPF.Platform.Tests;

/// <summary>
/// Keeps the layout work a test leaves behind from being done by the next test of the thread. The layout queue belongs to the dispatcher of the
/// thread, so a window that a test changed and never laid out again is measured by the next window any test shows on that thread, and that
/// measurement needs a text measurer the next test may not have registered.
/// </summary>
public static class LayoutIsolation
{
    /// <summary>Finishes the layout work the test left in the queue of the thread, measuring text with deterministic metrics.</summary>
    [AfterEvery(Test)]
    public static void FinishLeftoverLayout()
    {
        var previous = TextServices.Measurer;
        try
        {
            TextServices.Measurer = new LeftoverMeasurer();
            new Border().UpdateLayout();
        }
        catch (InvalidOperationException)
        {
            // The leftover work belongs to a tree that cannot be laid out any more; the next test must not meet it either way.
        }
        finally
        {
            TextServices.Measurer = previous;
        }
    }

    /// <summary>Provides uniform glyph measurements for leftover layout work.</summary>
    internal sealed class LeftoverMeasurer : ITextShaper, ITextBaselineProvider, ITextDecorationMetricsProvider
    {
        /// <summary>The ratio of the underline position to the font size.</summary>
        private const double UnderlineRatio = 0.1;

        /// <summary>The ratio of the stroke thickness to the font size.</summary>
        private const double ThicknessRatio = 0.05;

        /// <summary>The ratio of the strike position to the font size.</summary>
        private const double StrikeRatio = -0.3;

        /// <inheritdoc/>
        public Size Measure(string text, double fontSize) => new(text.Length * fontSize, fontSize);

        /// <inheritdoc/>
        public Size Measure(string text, double fontSize, Typeface typeface) => Measure(text, fontSize);

        /// <inheritdoc/>
        public double MeasureBaseline(string text, double fontSize, Typeface typeface) => fontSize;

        /// <inheritdoc/>
        public TextDecorationMetrics MeasureDecorationMetrics(double fontSize, Typeface typeface) =>
            new(fontSize * UnderlineRatio, fontSize * ThicknessRatio, fontSize * StrikeRatio, fontSize * ThicknessRatio);

        /// <inheritdoc/>
        public IReadOnlyList<TextCluster> Shape(string text, double fontSize, Typeface typeface)
        {
            List<TextCluster> result = [];
            for (var index = 0; index < text.Length; index++)
            {
                result.Add(new(index, 1, index * fontSize, fontSize, false));
            }

            return result;
        }
    }
}
