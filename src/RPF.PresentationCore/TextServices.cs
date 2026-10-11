// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Media;

/// <summary>Supplies registered font measurement for portable text layout.</summary>
public static class TextServices
{
    /// <summary>Gets or sets the measurer.</summary>
    public static ITextMeasurer? Measurer { get; set; }

    /// <summary>Performs the measure operation.</summary>
    /// <param name = "text">The text value.</param>
    /// <param name = "fontSize">The fontSize value.</param>
    /// <returns>The operation result.</returns>
    public static Size Measure(string text, double fontSize) => (Measurer ?? throw new InvalidOperationException("Register a text measurer before measuring text.")).Measure(text, fontSize);

    /// <summary>Measures text using its requested font face.</summary>
    /// <param name = "text">The text.</param>
    /// <param name = "fontSize">The font size.</param>
    /// <param name = "typeface">The font face.</param>
    /// <returns>The measured size.</returns>
    public static Size MeasureFormatted(string text, double fontSize, Typeface typeface)
    {
        ArgumentNullException.ThrowIfNull(typeface);
        return Measurer is IFormattedTextMeasurer formatted ? formatted.Measure(text, fontSize, typeface) : Measure(text, fontSize);
    }

    /// <summary>Shapes text for layout and hit testing.</summary>
    /// <param name = "text">The complete text run.</param>
    /// <param name = "fontSize">The font size.</param>
    /// <param name = "typeface">The font face.</param>
    /// <returns>The positioned UTF-16 clusters.</returns>
    public static IReadOnlyList<TextCluster> ShapeFormatted(string text, double fontSize, Typeface typeface)
    {
        if (Measurer is ITextShaper shaper)
        {
            return shaper.Shape(text, fontSize, typeface);
        }

        var clusters = new List<TextCluster>();
        var enumerator = Globalization.StringInfo.GetTextElementEnumerator(text);
        var x = 0.0;
        while (enumerator.MoveNext())
        {
            var element = enumerator.GetTextElement();
            var width = MeasureFormatted(element, fontSize, typeface).Width;
            clusters.Add(new(enumerator.ElementIndex, element.Length, x, width, false));
            x += width;
        }

        return clusters;
    }

    /// <summary>Reads baseline metrics without requiring older measurement backends to expose them.</summary>
    /// <param name="text">The text to measure.</param>
    /// <param name="fontSize">The requested font size.</param>
    /// <param name="typeface">The requested font face.</param>
    /// <returns>The backend baseline, or the measured bottom edge for a legacy backend.</returns>
    internal static double MeasureBaseline(string text, double fontSize, Typeface typeface)
    {
        var baseline = Measurer is ITextBaselineProvider metrics
            ? metrics.MeasureBaseline(text, fontSize, typeface)
            : MeasureFormatted(text, fontSize, typeface).Height;
        return double.IsFinite(baseline) && baseline >= 0
            ? baseline
            : throw new InvalidOperationException("The text backend returned an invalid baseline.");
    }

    /// <summary>Reads actual font decoration metrics from the registered backend.</summary>
    /// <param name="fontSize">The requested font size in device-independent units.</param>
    /// <param name="typeface">The requested font face.</param>
    /// <returns>Finite font positions and nonnegative stroke thicknesses.</returns>
    internal static TextDecorationMetrics MeasureDecorationMetrics(double fontSize, Typeface typeface)
    {
        ArgumentNullException.ThrowIfNull(typeface);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(fontSize);
        if (!double.IsFinite(fontSize))
        {
            throw new ArgumentOutOfRangeException(nameof(fontSize));
        }

        if (Measurer is not ITextDecorationMetricsProvider provider)
        {
            throw new InvalidOperationException("Register a text measurer implementing ITextDecorationMetricsProvider before rendering text decorations.");
        }

        var metrics = provider.MeasureDecorationMetrics(fontSize, typeface);
        return double.IsFinite(metrics.UnderlinePosition)
            && double.IsFinite(metrics.StrikethroughPosition)
            && double.IsFinite(metrics.UnderlineThickness) && metrics.UnderlineThickness >= 0
            && double.IsFinite(metrics.StrikethroughThickness) && metrics.StrikethroughThickness >= 0
            ? metrics
            : throw new InvalidOperationException("The text backend returned invalid decoration metrics; positions must be finite and thicknesses finite and nonnegative.");
    }
}
