// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Wpf.Skia.Tests;

/// <summary>Exercises raster image brush mapping through retained drawing playback.</summary>
public sealed class ImageBrushRenderingTests
{
    /// <summary>The output width and square output height.</summary>
    private const int OutputSize = 16;

    /// <summary>The absolute tile extent and default output height.</summary>
    private const int TileSize = 8;

    /// <summary>The source width.</summary>
    private const int SourceWidth = 2;

    /// <summary>The interior left sample coordinate.</summary>
    private const int LeftSample = 2;

    /// <summary>The interior right sample coordinate.</summary>
    private const int RightSample = 13;

    /// <summary>The default raster center scanline.</summary>
    private const int CenterSample = 4;

    /// <summary>The first sample in the second tile.</summary>
    private const int SecondTileSample = TileSize + 1;

    /// <summary>The translated sample inside the tile.</summary>
    private const int TranslatedSample = 6;

    /// <summary>The opacity applied by the translucent brush.</summary>
    private const double HalfOpacity = 0.5;

    /// <summary>The minimum channel intensity for a dominant color.</summary>
    private const byte ColorThreshold = 200;

    /// <summary>The fully opaque channel value.</summary>
    private const byte FullChannel = byte.MaxValue;

    /// <summary>The fully transparent channel value.</summary>
    private const byte TransparentChannel = 0;

    /// <summary>The expected alpha at half opacity.</summary>
    private const byte HalfAlpha = 128;

    /// <summary>Default Fill stretches the complete image into the painted bounds.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task DefaultFillMapsBothSourceColors()
    {
        using var bitmap = Render(new(Source()));
        await Assert.That(bitmap.GetPixel(LeftSample, CenterSample).Red).IsGreaterThan(ColorThreshold);
        await Assert.That(bitmap.GetPixel(RightSample, CenterSample).Blue).IsGreaterThan(ColorThreshold);
    }

    /// <summary>Uniform content leaves transparent padding and obeys vertical alignment.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task UniformBottomLeavesTransparentTop()
    {
        var brush = new ImageBrush(Source()) { Stretch = Stretch.Uniform, AlignmentY = AlignmentY.Bottom };
        using var bitmap = Render(brush, OutputSize, OutputSize);
        await Assert.That(bitmap.GetPixel(LeftSample, LeftSample).Alpha).IsEqualTo(TransparentChannel);
        await Assert.That(bitmap.GetPixel(LeftSample, RightSample).Red).IsGreaterThan(ColorThreshold);
    }

    /// <summary>Repeat and mirror differ in every second tile.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task FlipXMirrorsAlternateTiles()
    {
        var brush = new ImageBrush(Source())
        {
            ViewportUnits = BrushMappingMode.Absolute,
            Viewport = new(0, 0, TileSize, TileSize),
            TileMode = TileMode.Tile,
        };
        using var repeated = Render(brush);
        brush.TileMode = TileMode.FlipX;
        using var mirrored = Render(brush);
        await Assert.That(repeated.GetPixel(SecondTileSample, CenterSample).Red).IsGreaterThan(ColorThreshold);
        await Assert.That(mirrored.GetPixel(SecondTileSample, CenterSample).Blue).IsGreaterThan(ColorThreshold);
    }

    /// <summary>Vertical and combined mirrors preserve both source axes in lower tiles.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task FlipYAndFlipXYMirrorLowerTiles()
    {
        var source = new RPF.Presentation.RgbaBitmapSource(
            SourceWidth,
            SourceWidth,
            [
                FullChannel, 0, 0, FullChannel, 0, 0, FullChannel, FullChannel,
                0, FullChannel, 0, FullChannel, FullChannel, FullChannel, 0, FullChannel,
            ]);
        var brush = new ImageBrush(source)
        {
            ViewportUnits = BrushMappingMode.Absolute,
            Viewport = new(0, 0, TileSize, TileSize),
            TileMode = TileMode.FlipY,
        };
        using var vertical = Render(brush, OutputSize, OutputSize);
        brush.TileMode = TileMode.FlipXY;
        using var combined = Render(brush, OutputSize, OutputSize);

        await Assert.That(vertical.GetPixel(1, SecondTileSample)).IsEqualTo(SKColors.Lime);
        await Assert.That(vertical.GetPixel(SecondTileSample, SecondTileSample)).IsEqualTo(SKColors.Lime);
        await Assert.That(combined.GetPixel(1, SecondTileSample)).IsEqualTo(SKColors.Lime);
        await Assert.That(combined.GetPixel(SecondTileSample, SecondTileSample)).IsEqualTo(SKColors.Yellow);
        await Assert.That(combined.GetPixel(OutputSize - SourceWidth, OutputSize - SourceWidth)).IsEqualTo(SKColors.Red);
    }

    /// <summary>A translated, translucent nonrepeating tile leaves the uncovered area clear.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task TranslationAndOpacityApplyToTile()
    {
        var brush = new ImageBrush(Source()) { Opacity = HalfOpacity, Transform = new TranslateTransform(CenterSample, 0) };
        using var bitmap = Render(brush);
        await Assert.That(bitmap.GetPixel(1, CenterSample).Alpha).IsEqualTo(TransparentChannel);
        await Assert.That(bitmap.GetPixel(TranslatedSample, CenterSample).Alpha).IsEqualTo(HalfAlpha);
        await Assert.That(bitmap.GetPixel(TranslatedSample, CenterSample).Red).IsGreaterThan(ColorThreshold);
    }

    /// <summary>Creates an opaque red and blue source.</summary>
    /// <returns>The immutable raster.</returns>
    private static RPF.Presentation.RgbaBitmapSource Source() => new(SourceWidth, 1, [FullChannel, 0, 0, FullChannel, 0, 0, FullChannel, FullChannel]);

    /// <summary>Renders a brush through the production visual renderer.</summary>
    /// <param name="brush">The image brush.</param>
    /// <param name="width">The output width.</param>
    /// <param name="height">The output height.</param>
    /// <returns>The owned output pixels.</returns>
    private static SKBitmap Render(ImageBrush brush, int width = OutputSize, int height = TileSize)
    {
        var visual = new DrawingVisual();
        using (var context = visual.RenderOpen())
        {
            context.DrawRectangle(brush, null, new(0, 0, width, height));
        }

        var bitmap = new SKBitmap(width, height);
        using var canvas = new SKCanvas(bitmap);
        canvas.Clear(SKColors.Transparent);
        new SkiaVisualRenderer().Render(visual, canvas);
        return bitmap;
    }
}
