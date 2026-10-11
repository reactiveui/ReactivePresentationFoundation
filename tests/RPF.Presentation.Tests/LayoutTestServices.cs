// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Windows.Media;

namespace RPF.Presentation.Tests;

/// <summary>Settles pending native-style layout while the temporary text backend remains available.</summary>
internal static class LayoutTestServices
{
    /// <summary>Activates inline projection and keeps a deterministic backend until the test completes.</summary>
    /// <param name="target">The text block to measure.</param>
    /// <returns>A scope that flushes layout and restores the previous backend.</returns>
    internal static IDisposable ActivateInlineProjection(TextBlock target)
    {
        var scope = new InlineProjectionScope();
        try
        {
            target.Measure(new(double.PositiveInfinity, double.PositiveInfinity));
            return scope;
        }
        catch
        {
            scope.Dispose();
            throw;
        }
    }

    /// <summary>Flushes queued work and always restores the previous backend, preserving callback failures.</summary>
    /// <param name="previous">The backend saved before the test's temporary installation.</param>
    internal static void RestoreMeasurer(ITextMeasurer? previous)
    {
        try
        {
            new UIElement().UpdateLayout();
        }
        finally
        {
            TextServices.Measurer = previous;
        }
    }

    /// <summary>Keeps test measurement available for queued layout until disposal.</summary>
    private sealed class InlineProjectionScope : IDisposable
    {
        /// <summary>The text backend active before this scope.</summary>
        private readonly ITextMeasurer? _previous = TextServices.Measurer;

        /// <summary>Initializes a new instance of the <see cref="InlineProjectionScope"/> class.</summary>
        public InlineProjectionScope() => TextServices.Measurer = new InlineProjectionMeasurer();

        /// <inheritdoc/>
        public void Dispose() => RestoreMeasurer(_previous);
    }

    /// <summary>Provides deterministic metrics for text and decorations in projection tests.</summary>
    private sealed class InlineProjectionMeasurer : ITextMeasurer, RPF.Media.ITextDecorationMetricsProvider
    {
        /// <inheritdoc/>
        public Size Measure(string text, double fontSize) => new(text.Length * fontSize, fontSize);

        /// <inheritdoc/>
        public RPF.Media.TextDecorationMetrics MeasureDecorationMetrics(double fontSize, Typeface typeface) => new(1, 1, 1, 1);
    }
}
