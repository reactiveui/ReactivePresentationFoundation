// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace RPF.Wpf.Skia.Tests;

/// <summary>Verifies opacity validation and the alpha passed to native rendering.</summary>
public sealed class BrushTests
{
    /// <summary>The bitmap size containing the filled rectangle.</summary>
    private const int SurfaceSize = 8;

    /// <summary>The source alpha before opacity is applied.</summary>
    private const byte SourceAlpha = 128;

    /// <summary>The expected alpha after applying one-half opacity.</summary>
    private const byte ExpectedAlpha = 64;

    /// <summary>The opacity used by the rendering check.</summary>
    private const double HalfOpacity = 0.5;

    /// <summary>Checks that source alpha and brush opacity are multiplied.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task RenderCombinesOpacityWithSourceAlpha()
    {
        var brush = new SolidColorBrush(Color.FromArgb(SourceAlpha, byte.MaxValue, 0, 0)) { Opacity = HalfOpacity };
        var visual = new DrawingVisual();
        using (var context = visual.RenderOpen())
        {
            context.DrawRectangle(brush, null, new(0, 0, SurfaceSize, SurfaceSize));
        }

        using var bitmap = new SKBitmap(SurfaceSize, SurfaceSize);
        using var canvas = new SKCanvas(bitmap);
        canvas.Clear(SKColors.Transparent);
        new SkiaVisualRenderer().Render(visual, canvas);

        await Assert.That(bitmap.GetPixel(1, 1).Alpha).IsEqualTo(ExpectedAlpha);
    }

    /// <summary>Rejects values outside the finite opacity range without changing the brush.</summary>
    /// <param name="invalidOpacity">The rejected opacity.</param>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    [Arguments(double.NaN)]
    [Arguments(double.PositiveInfinity)]
    [Arguments(double.NegativeInfinity)]
    [Arguments(-1)]
    [Arguments(SurfaceSize)]
    public async Task OpacityRejectsInvalidValues(double invalidOpacity)
    {
        var brush = new SolidColorBrush(Colors.Red) { Opacity = HalfOpacity };
        await Assert.That(() => brush.Opacity = invalidOpacity).Throws<ArgumentOutOfRangeException>();
        await Assert.That(brush.Opacity).IsEqualTo(HalfOpacity);
    }
}
