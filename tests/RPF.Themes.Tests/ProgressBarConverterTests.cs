// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
extern alias aero;
extern alias luna;

using System.Globalization;
using ProgressBarBrushConverter = luna::Microsoft.Windows.Themes.ProgressBarBrushConverter;
using ProgressBarHighlightConverter = aero::Microsoft.Windows.Themes.ProgressBarHighlightConverter;

namespace RPF.Themes.Tests;

/// <summary>Tests the converters that build progress bar indicator brushes.</summary>
public sealed class ProgressBarConverterTests
{
    /// <summary>The indicator width used by the tests.</summary>
    private const double Width = 30;

    /// <summary>The indicator height used by the tests.</summary>
    private const double Height = 10;

    /// <summary>A track wider than the indicator.</summary>
    private const double WideTrack = 100;

    /// <summary>The right edge of the last whole block that fits a 30 pixel indicator.</summary>
    private const double BlocksRight = 22;

    /// <summary>The indicator width used for the indeterminate state.</summary>
    private const double IndeterminateWidth = 80;

    /// <summary>The width of the moving run of an 80 pixel indeterminate indicator.</summary>
    private const double RunWidth = 24;

    /// <summary>Verifies the highlight brush covers twice the indicator width and is animated.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task HighlightBrushSweepsTwiceTheWidth()
    {
        var converter = new ProgressBarHighlightConverter();
        var brush = (DrawingBrush?)converter.Convert([Brushes.White, Width, Height], typeof(Brush), null, CultureInfo.InvariantCulture);

        await Assert.That(brush).IsNotNull();
        await Assert.That(brush!.Viewport).IsEqualTo(new(-Width, 0, Width + Width, Height));
        await Assert.That(brush.Viewbox).IsEqualTo(brush.Viewport);
        await Assert.That(brush.ViewportUnits).IsEqualTo(BrushMappingMode.Absolute);
        await Assert.That(brush.Stretch).IsEqualTo(Stretch.None);
        await Assert.That(brush.Drawing!.Bounds).IsEqualTo(new(-Width, 0, Width, Height));
        await Assert.That(brush.Transform).IsTypeOf<TranslateTransform>();
        await Assert.That(brush.Transform is { HasAnimatedProperties: true }).IsTrue();
        await Assert.That(converter.ConvertBack(brush, [], null, CultureInfo.InvariantCulture)).IsNull();
    }

    /// <summary>Verifies both converters reject values that do not describe a visible indicator.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task InvalidValuesProduceNoBrush()
    {
        var highlight = new ProgressBarHighlightConverter();
        var blocks = new ProgressBarBrushConverter();

        await Assert.That(highlight.Convert(null, typeof(Brush), null, CultureInfo.InvariantCulture)).IsNull();
        await Assert.That(highlight.Convert([Brushes.White, Width], typeof(Brush), null, CultureInfo.InvariantCulture)).IsNull();
        await Assert.That(highlight.Convert([Brushes.White, 0D, Height], typeof(Brush), null, CultureInfo.InvariantCulture)).IsNull();
        await Assert.That(highlight.Convert([Brushes.White, Width, double.NaN], typeof(Brush), null, CultureInfo.InvariantCulture)).IsNull();
        await Assert.That(highlight.Convert(["brush", Width, Height], typeof(Brush), null, CultureInfo.InvariantCulture)).IsNull();
        await Assert.That(blocks.Convert([Brushes.White, false, Width, Height], typeof(Brush), null, CultureInfo.InvariantCulture)).IsNull();
        await Assert.That(blocks.Convert([Brushes.White, false, double.PositiveInfinity, Height, WideTrack], typeof(Brush), null, CultureInfo.InvariantCulture)).IsNull();
        await Assert.That(blocks.Convert([Brushes.White, "no", Width, Height, WideTrack], typeof(Brush), null, CultureInfo.InvariantCulture)).IsNull();
        await Assert.That(blocks.ConvertBack(Brushes.White, [], null, CultureInfo.InvariantCulture)).IsNull();
    }

    /// <summary>Verifies whole blocks are drawn, and the remainder is filled only when the indicator spans the track.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task DeterminateBrushDrawsBlocks()
    {
        var converter = new ProgressBarBrushConverter();
        var partial = (DrawingBrush?)converter.Convert([Brushes.Green, false, Width, Height, WideTrack], typeof(Brush), null, CultureInfo.InvariantCulture);
        var full = (DrawingBrush?)converter.Convert([Brushes.Green, false, Width, Height, Width], typeof(Brush), null, CultureInfo.InvariantCulture);

        await Assert.That(partial!.Viewport).IsEqualTo(new(0, 0, Width, Height));
        await Assert.That(partial.Drawing!.Bounds).IsEqualTo(new(0, 0, BlocksRight, Height));
        await Assert.That(partial.Transform is { HasAnimatedProperties: true }).IsFalse();
        await Assert.That(full!.Drawing!.Bounds).IsEqualTo(new(0, 0, Width, Height));
    }

    /// <summary>Verifies the indeterminate brush draws a moving run that starts off-screen and is animated.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task IndeterminateBrushAnimatesARunOfBlocks()
    {
        var converter = new ProgressBarBrushConverter();
        var brush = (DrawingBrush?)converter.Convert([Brushes.Green, true, IndeterminateWidth, Height, WideTrack], typeof(Brush), null, CultureInfo.InvariantCulture);

        await Assert.That(brush!.Viewport).IsEqualTo(new(-IndeterminateWidth, 0, RunWidth + IndeterminateWidth, Height));
        await Assert.That(brush.Viewbox).IsEqualTo(brush.Viewport);
        await Assert.That(brush.Drawing!.Bounds).IsEqualTo(new(-IndeterminateWidth, 0, IndeterminateWidth + BlocksRight, Height));
        await Assert.That(brush.Transform is { HasAnimatedProperties: true }).IsTrue();
    }
}
