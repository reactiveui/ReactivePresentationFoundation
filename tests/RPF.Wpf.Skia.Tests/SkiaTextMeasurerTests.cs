// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Wpf.Skia.Tests;

/// <summary>SkiaTextMeasurerTests verifies native rendering behavior.</summary>
public sealed class SkiaTextMeasurerTests
{
    /// <summary>Defines TextFontSize.</summary>
    private const int TextFontSize = 16;

    /// <summary>Defines LargeFontSize.</summary>
    private const int LargeFontSize = 24;

    /// <summary>Defines SmallFontSize.</summary>
    private const int SmallFontSize = 12;

    /// <summary>Verifies MeasureLongTextIsWiderThanShortText.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task MeasureLongTextIsWiderThanShortText()
    {
        var measurer = new SkiaTextMeasurer();
        var shortSize = measurer.Measure("A", TextFontSize);
        var longSize = measurer.Measure("AAAA", TextFontSize);
        await Assert.That(longSize.Width).IsGreaterThan(shortSize.Width);
        await Assert.That(shortSize.Height).IsGreaterThan(0);
    }

    /// <summary>Verifies MeasureLargerFontIncreasesHeight.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task MeasureLargerFontIncreasesHeight()
    {
        var measurer = new SkiaTextMeasurer();
        await Assert.That(measurer.Measure("Text", LargeFontSize).Height).IsGreaterThan(measurer.Measure("Text", SmallFontSize).Height);
    }

    /// <summary>Visible glyph ink excludes whitespace for default and requested typefaces.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task MeasureInkDistinguishesGlyphsFromWhitespace()
    {
        var measurer = new SkiaTextMeasurer();
        var defaultGlyph = measurer.MeasureInk("A", TextFontSize);
        var defaultWhitespace = measurer.MeasureInk(" ", TextFontSize);
        var requestedGlyph = measurer.MeasureInk("A", TextFontSize, new("Segoe UI"));
        var requestedWhitespace = measurer.MeasureInk(" ", TextFontSize, new("Segoe UI"));

        await Assert.That(defaultGlyph.IsEmpty).IsFalse();
        await Assert.That(defaultWhitespace.IsEmpty).IsTrue();
        await Assert.That(requestedGlyph.IsEmpty).IsFalse();
        await Assert.That(requestedWhitespace.IsEmpty).IsTrue();
    }
}
