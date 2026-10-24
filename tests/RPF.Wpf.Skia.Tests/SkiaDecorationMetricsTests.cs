// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Wpf.Skia.Tests;

/// <summary>Checks resolved Skia decoration metrics against the actual native font.</summary>
[NotInParallel]
public sealed class SkiaDecorationMetricsTests
{
    /// <summary>The requested native font size.</summary>
    private const double FontSize = 24;

    /// <summary>The repeated portable sans-serif request.</summary>
    private const string SansFamilyName = "Portable Sans";

    /// <summary>Preserves the resolved font's nominal offsets for portable pen placement.</summary>
    /// <param name="family">The requested font family.</param>
    /// <param name="boldItalic">Whether to request the bold italic variant.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(SansFamilyName, false)]
    [Arguments("Portable Serif", false)]
    [Arguments("Portable Mono", true)]
    public async Task DecorationMetricsMatchResolvedNativeFont(string family, bool boldItalic)
    {
        var request = new Typeface(new(family), boldItalic ? FontStyles.Italic : FontStyles.Normal, boldItalic ? FontWeights.Bold : FontWeights.Normal, FontStretches.Normal);
        using var font = new SKFont(SkiaFontProvider.Resolve(request), (float)FontSize);
        var native = font.Metrics;
        var measurer = new SkiaTextMeasurer();
        var actual = measurer.MeasureDecorationMetrics(FontSize, request);

        await Assert.That(native.UnderlinePosition.HasValue).IsTrue();
        await Assert.That(native.UnderlineThickness.HasValue).IsTrue();
        await Assert.That(native.StrikeoutPosition.HasValue).IsTrue();
        await Assert.That(native.StrikeoutThickness.HasValue).IsTrue();
        await Assert.That(actual.UnderlinePosition).IsEqualTo((double)native.UnderlinePosition!.Value);
        await Assert.That(actual.UnderlineThickness).IsEqualTo((double)native.UnderlineThickness!.Value);
        await Assert.That(actual.StrikethroughPosition).IsEqualTo((double)native.StrikeoutPosition!.Value);
        await Assert.That(actual.StrikethroughThickness).IsEqualTo((double)native.StrikeoutThickness!.Value);
    }

    /// <summary>Missing font metadata fails explicitly instead of inventing an em-relative stroke.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task MissingNativeMetricsFailClearly()
    {
        var exception = await Assert.That(static () => SkiaTextMeasurer.ReadDecorationMetrics(default)).ThrowsExactly<InvalidOperationException>();
        await Assert.That(exception?.Message).Contains(nameof(SKFontMetrics.UnderlinePosition));
    }

    /// <summary>Decoration lookup leaves ordinary layout, shaping and shared native typeface ownership intact.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task DecorationLookupPreservesTextMeasurementAndSharedFace()
    {
        const string text = "Resolved metrics";
        var request = new Typeface(SansFamilyName);
        var measurer = new SkiaTextMeasurer();
        var face = SkiaFontProvider.Resolve(request);
        var size = measurer.Measure(text, FontSize, request);
        var ink = measurer.MeasureInk(text, FontSize, request);
        var baseline = ((RPF.Media.ITextBaselineProvider)measurer).MeasureBaseline(text, FontSize, request);
        var clusters = measurer.Shape(text, FontSize, request);
        _ = measurer.MeasureDecorationMetrics(FontSize, request);

        await Assert.That(measurer.Measure(text, FontSize, request)).IsEqualTo(size);
        await Assert.That(measurer.MeasureInk(text, FontSize, request)).IsEqualTo(ink);
        await Assert.That(((RPF.Media.ITextBaselineProvider)measurer).MeasureBaseline(text, FontSize, request)).IsEqualTo(baseline);
        var after = measurer.Shape(text, FontSize, request);
        await Assert.That(after.Count).IsEqualTo(clusters.Count);
        for (var index = 0; index < clusters.Count; index++)
        {
            await Assert.That(after[index]).IsEqualTo(clusters[index]);
        }

        await Assert.That(SkiaFontProvider.Resolve(request)).IsSameReferenceAs(face);
        using var font = new SKFont(face, (float)FontSize);
        await Assert.That(font.MeasureText(text)).IsGreaterThan(0);
    }

    /// <summary>Rejects values that cannot represent a positive native font size.</summary>
    /// <param name="fontSize">The invalid size.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(0)]
    [Arguments(-1)]
    [Arguments(double.NaN)]
    [Arguments(double.PositiveInfinity)]
    [Arguments(double.MaxValue)]
    public async Task RejectsInvalidFontSize(double fontSize)
    {
        var measurer = new SkiaTextMeasurer();
        await Assert.That(() => measurer.MeasureDecorationMetrics(fontSize, new(SansFamilyName))).ThrowsExactly<ArgumentOutOfRangeException>();
    }
}
