// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Wpf.Skia;

/// <summary>Provides skia text measurer behavior.</summary>
public sealed class SkiaTextMeasurer : ITextShaper, ITextInkMeasurer, RPF.Media.ITextBaselineProvider, RPF.Media.ITextDecorationMetricsProvider, RPF.Media.ITextRunShaper, RPF.Media.ITextGlyphProvider
{
    /// <inheritdoc/>
    /// <param name = "text">The text value.</param>
    /// <param name = "fontSize">The fontSize value.</param>
    /// <param name = "typeface">The typeface value.</param>
    public Size Measure(string text, double fontSize, Typeface typeface)
    {
        ArgumentNullException.ThrowIfNull(text);
        ArgumentNullException.ThrowIfNull(typeface);
        ValidateFontSize(fontSize);
        using var layout = SkiaTextLayout.Create(text, fontSize, typeface);
        return new(layout.Width, layout.Height);
    }

    /// <summary>Performs the measure operation.</summary>
    /// <param name = "text">The text value.</param>
    /// <param name = "fontSize">The fontSize value.</param>
    /// <returns>The operation result.</returns>
    public Size Measure(string text, double fontSize)
    {
        ArgumentNullException.ThrowIfNull(text);
        ValidateFontSize(fontSize);
        using var font = SkiaFontProvider.CreateDefaultFont((float)fontSize);
        if (SkiaFontProvider.Covers(font, text))
        {
            return new(font.MeasureText(text), font.Spacing);
        }

        using var layout = SkiaTextLayout.Create(text, fontSize, SkiaFontProvider.DefaultTypeface);
        return new(layout.Width, layout.Height);
    }

    /// <inheritdoc/>
    public Size Measure(string text, double fontSize, Typeface typeface, RPF.Media.TextShapingOptions options)
    {
        ArgumentNullException.ThrowIfNull(text);
        ArgumentNullException.ThrowIfNull(typeface);
        ValidateFontSize(fontSize);
        using var layout = SkiaTextLayout.Create(text, fontSize, typeface, options);
        return new(layout.Width, layout.Height);
    }

    /// <inheritdoc/>
    public Rect MeasureInk(string text, double fontSize)
    {
        ArgumentNullException.ThrowIfNull(text);
        ValidateFontSize(fontSize);
        using var layout = SkiaTextLayout.Create(text, fontSize, SkiaFontProvider.DefaultTypeface);
        return layout.GetInkBounds(fontSize);
    }

    /// <inheritdoc/>
    public Rect MeasureInk(string text, double fontSize, Typeface typeface)
    {
        ArgumentNullException.ThrowIfNull(text);
        ArgumentNullException.ThrowIfNull(typeface);
        ValidateFontSize(fontSize);
        using var layout = SkiaTextLayout.Create(text, fontSize, typeface);
        return layout.GetInkBounds(fontSize);
    }

    /// <inheritdoc/>
    /// <param name = "text">The text value.</param>
    /// <param name = "fontSize">The fontSize value.</param>
    /// <param name = "typeface">The typeface value.</param>
    public IReadOnlyList<TextCluster> Shape(string text, double fontSize, Typeface typeface)
    {
        ArgumentNullException.ThrowIfNull(text);
        ArgumentNullException.ThrowIfNull(typeface);
        ValidateFontSize(fontSize);
        using var layout = SkiaTextLayout.Create(text, fontSize, typeface);
        return layout.GetClusters(text);
    }

    /// <inheritdoc/>
    public IReadOnlyList<TextCluster> Shape(string text, double fontSize, Typeface typeface, RPF.Media.TextShapingOptions options)
    {
        ArgumentNullException.ThrowIfNull(text);
        ArgumentNullException.ThrowIfNull(typeface);
        ValidateFontSize(fontSize);
        using var layout = SkiaTextLayout.Create(text, fontSize, typeface, options);
        return layout.GetClusters(text);
    }

    /// <inheritdoc/>
    public RPF.Media.ShapedText? ShapeGlyphs(string text, double fontSize, Typeface? typeface, RPF.Media.TextShapingOptions options)
    {
        ArgumentNullException.ThrowIfNull(text);
        ValidateFontSize(fontSize);
        using var layout = SkiaTextLayout.Create(text, fontSize, typeface ?? SkiaFontProvider.DefaultTypeface, options);
        return new(GetGlyphBaseline(layout, text, fontSize, typeface, options), layout.GetShapedRuns(text));
    }

    /// <inheritdoc/>
    public Geometry? BuildOutline(string text, double fontSize, Typeface? typeface, RPF.Media.TextShapingOptions options)
    {
        ArgumentNullException.ThrowIfNull(text);
        ValidateFontSize(fontSize);
        using var layout = SkiaTextLayout.Create(text, fontSize, typeface ?? SkiaFontProvider.DefaultTypeface, options);
        return layout.BuildOutline(fontSize, GetGlyphBaseline(layout, text, fontSize, typeface, options));
    }

    /// <inheritdoc/>
    double RPF.Media.ITextBaselineProvider.MeasureBaseline(string text, double fontSize, Typeface typeface)
    {
        ArgumentNullException.ThrowIfNull(text);
        ArgumentNullException.ThrowIfNull(typeface);
        ValidateFontSize(fontSize);
        using var layout = SkiaTextLayout.Create(text, fontSize, typeface);
        return layout.Ascent;
    }

    /// <inheritdoc/>
    /// <remarks>
    /// Native positions are used unchanged as nominal pen offsets, matching the DirectWrite/WPF numeric path.
    /// Skia's header describes stroke edges, but its DirectWrite, FreeType and CoreText implementations do not
    /// consistently apply half-thickness adjustments. Matched-font WPF positional parity on Linux and macOS
    /// has not been established; no universal half-thickness correction is inferred from that terminology.
    /// </remarks>
    public RPF.Media.TextDecorationMetrics MeasureDecorationMetrics(double fontSize, Typeface typeface)
    {
        ArgumentNullException.ThrowIfNull(typeface);
        ValidateFontSize(fontSize);
        using var font = SkiaFontProvider.ResolveFont(typeface).CreateFont((float)fontSize);
        return ReadDecorationMetrics(font.Metrics);
    }

    /// <summary>Preserves the resolved font's native nominal offsets for portable decoration pen placement.</summary>
    /// <param name="metrics">The metrics of the resolved native font.</param>
    /// <returns>The available native decoration metrics.</returns>
    internal static RPF.Media.TextDecorationMetrics ReadDecorationMetrics(SKFontMetrics metrics)
    {
        var underlinePosition = RequireDecorationMetric(metrics.UnderlinePosition, nameof(metrics.UnderlinePosition));
        var underlineThickness = RequireDecorationMetric(metrics.UnderlineThickness, nameof(metrics.UnderlineThickness));
        var strikePosition = RequireDecorationMetric(metrics.StrikeoutPosition, nameof(metrics.StrikeoutPosition));
        var strikeThickness = RequireDecorationMetric(metrics.StrikeoutThickness, nameof(metrics.StrikeoutThickness));
        return new(underlinePosition, underlineThickness, strikePosition, strikeThickness);
    }

    /// <summary>Rejects a metric that the resolved font does not supply.</summary>
    /// <param name="value">The optional native value.</param>
    /// <param name="name">The native metric name.</param>
    /// <returns>The supplied metric.</returns>
    private static float RequireDecorationMetric(float? value, string name) => value
        ?? throw new InvalidOperationException($"The resolved Skia font does not supply the {name} decoration metric.");

    /// <summary>Gets the distance from the top of text to its baseline where the renderer draws it.</summary>
    /// <param name="layout">The layout of the text.</param>
    /// <param name="text">The text.</param>
    /// <param name="fontSize">The font size.</param>
    /// <param name="typeface">The requested face, or null for plain text drawn without a face.</param>
    /// <param name="options">The direction and features.</param>
    /// <returns>The ascent of the layout; for plain text the cap height of the plain font, where the renderer puts the baseline of a direct or right-to-left run.</returns>
    private static double GetGlyphBaseline(SkiaTextLayout layout, string text, double fontSize, Typeface? typeface, in RPF.Media.TextShapingOptions options)
    {
        if (typeface is not null)
        {
            return layout.Ascent;
        }

        using var font = SkiaFontProvider.CreateDefaultFont((float)fontSize);
        return options.IsRightToLeft == true || SkiaFontProvider.Covers(font, text) ? font.Metrics.CapHeight : layout.Ascent;
    }

    /// <summary>Validates a font size representable by Skia.</summary>
    /// <param name="fontSize">The requested font size.</param>
    private static void ValidateFontSize(double fontSize)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(fontSize);
        if (double.IsFinite(fontSize) && fontSize <= float.MaxValue)
        {
            return;
        }

        throw new ArgumentOutOfRangeException(nameof(fontSize));
    }
}
