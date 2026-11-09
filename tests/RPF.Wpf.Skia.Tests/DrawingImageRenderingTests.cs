// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Wpf.Skia.Tests;

/// <summary>Verifies supported drawing resource graphs produce live mapped pixels.</summary>
public sealed class DrawingImageRenderingTests
{
    /// <summary>The test surface side.</summary>
    private const int SurfaceSize = 32;

    /// <summary>The drawing content side.</summary>
    private const int ContentSize = 10;

    /// <summary>The content's nonzero horizontal origin.</summary>
    private const int ContentX = 20;

    /// <summary>The content's nonzero vertical origin.</summary>
    private const int ContentY = 30;

    /// <summary>The destination origin.</summary>
    private const int DestinationOrigin = 4;

    /// <summary>The mapped destination side.</summary>
    private const int DestinationSize = 20;

    /// <summary>An interior pixel.</summary>
    private const int Interior = 8;

    /// <summary>The nested group's translation and clipping width.</summary>
    private const int Shift = 5;

    /// <summary>A pixel inside the translated clip.</summary>
    private const int ClippedInterior = 6;

    /// <summary>A pixel outside the translated clip.</summary>
    private const int ClippedExterior = 12;

    /// <summary>The opacity of the composited group.</summary>
    private const double HalfOpacity = 0.5;

    /// <summary>The white contribution under half opacity.</summary>
    private const byte WhiteContribution = 127;

    /// <summary>Allows one quantization step in Skia's offscreen alpha composition.</summary>
    private const int ColorTolerance = 1;

    /// <summary>Verifies source-bounds origins, destination mapping and live brush changes.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task MapsBoundsAndReadsLiveResources()
    {
        GeometryDrawing drawing = new(Brushes.Red, null, new RectangleGeometry(new Rect(ContentX, ContentY, ContentSize, ContentSize)));
        DrawingImage image = new(drawing);
        var visual = Record(image, new(DestinationOrigin, DestinationOrigin, DestinationSize, DestinationSize));
        using var bitmap = new SKBitmap(SurfaceSize, SurfaceSize);
        using var canvas = new SKCanvas(bitmap);
        SkiaVisualRenderer renderer = new();
        canvas.Clear(SKColors.White);
        renderer.Render(visual, canvas);
        await Assert.That(bitmap.GetPixel(Interior, Interior)).IsEqualTo(SKColors.Red);
        await Assert.That(bitmap.GetPixel(0, 0)).IsEqualTo(SKColors.White);
        drawing.Brush = Brushes.Blue;
        canvas.Clear(SKColors.White);
        renderer.Render(visual, canvas);
        await Assert.That(bitmap.GetPixel(Interior, Interior)).IsEqualTo(SKColors.Blue);
    }

    /// <summary>Verifies nested vector images, transforms and clips compose in the correct coordinates.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task NestedImagesRespectGroupTransformAndClip()
    {
        DrawingImage blue = new(new GeometryDrawing(Brushes.Blue, null, new RectangleGeometry(new Rect(0, 0, ContentSize, ContentSize))));
        DrawingGroup nested = new()
        {
            Transform = new TranslateTransform(Shift, 0),
            ClipGeometry = new RectangleGeometry(new Rect(0, 0, Shift, ContentSize)),
        };
        nested.Children.Add(new ImageDrawing(blue, new(0, 0, ContentSize, ContentSize)));
        DrawingGroup root = new();
        root.Children.Add(new GeometryDrawing(Brushes.White, null, new RectangleGeometry(new Rect(0, 0, DestinationSize, DestinationSize))));
        root.Children.Add(nested);
        var visual = Record(new(root), new(0, 0, DestinationSize, DestinationSize));
        using var bitmap = new SKBitmap(SurfaceSize, SurfaceSize);
        using var canvas = new SKCanvas(bitmap);
        canvas.Clear(SKColors.White);
        new SkiaVisualRenderer().Render(visual, canvas);
        await Assert.That(bitmap.GetPixel(ClippedInterior, Shift)).IsEqualTo(SKColors.Blue);
        await Assert.That(bitmap.GetPixel(ClippedExterior, Shift)).IsEqualTo(SKColors.White);
    }

    /// <summary>Verifies raster content is retained and mapped inside a vector image graph.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task NestedRasterImageDrawsItsPixelData()
    {
        var source = new RPF.Presentation.RgbaBitmapSource(1, 1, [0, byte.MaxValue, 0, byte.MaxValue]);
        DrawingImage image = new(new ImageDrawing(source, new(0, 0, ContentSize, ContentSize)));
        var visual = Record(image, new(DestinationOrigin, DestinationOrigin, DestinationSize, DestinationSize));
        using var bitmap = new SKBitmap(SurfaceSize, SurfaceSize);
        using var canvas = new SKCanvas(bitmap);
        canvas.Clear(SKColors.White);
        new SkiaVisualRenderer().Render(visual, canvas);
        await Assert.That(bitmap.GetPixel(Interior, Interior)).IsEqualTo(SKColors.Lime);
        await Assert.That(bitmap.GetPixel(0, 0)).IsEqualTo(SKColors.White);
    }

    /// <summary>Verifies overlapping children receive group opacity once and restore canvas state.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task GroupOpacityCompositesChildrenOnce()
    {
        DrawingGroup group = new() { Opacity = HalfOpacity };
        group.Children.Add(new GeometryDrawing(Brushes.Red, null, new RectangleGeometry(new Rect(0, 0, ContentSize, ContentSize))));
        group.Children.Add(new GeometryDrawing(Brushes.Red, null, new RectangleGeometry(new Rect(Shift, 0, ContentSize, ContentSize))));
        var visual = Record(new(group), new(0, 0, ContentSize + Shift, ContentSize));
        using var bitmap = new SKBitmap(SurfaceSize, SurfaceSize);
        using var canvas = new SKCanvas(bitmap);
        canvas.Clear(SKColors.White);
        var saved = canvas.SaveCount;
        new SkiaVisualRenderer().Render(visual, canvas);
        var outsideOverlap = bitmap.GetPixel(1, Shift);
        await Assert.That(outsideOverlap.Red).IsEqualTo(byte.MaxValue);
        await Assert.That(Math.Abs(outsideOverlap.Green - WhiteContribution) <= ColorTolerance).IsTrue();
        await Assert.That(outsideOverlap.Blue).IsEqualTo(outsideOverlap.Green);
        await Assert.That(outsideOverlap.Alpha).IsEqualTo(byte.MaxValue);
        await Assert.That(bitmap.GetPixel(Interior, Shift)).IsEqualTo(outsideOverlap);
        await Assert.That(canvas.SaveCount).IsEqualTo(saved);
    }

    /// <summary>Verifies unsupported composition and cycles fail before recursive bounds evaluation.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task RejectsUnsupportedCompositionAndResourceCycles()
    {
        DrawingGroup group = new() { GuidelineSet = new([0], null) };
        var unsupported = Record(new(group), new(0, 0, ContentSize, ContentSize));
        using var bitmap = new SKBitmap(SurfaceSize, SurfaceSize);
        using var canvas = new SKCanvas(bitmap);
        var saved = canvas.SaveCount;
        SkiaVisualRenderer renderer = new();
        await Assert.That(() => renderer.Render(unsupported, canvas)).Throws<NotSupportedException>();
        await Assert.That(canvas.SaveCount).IsEqualTo(saved);
        DrawingGroup recursive = new();
        recursive.Children.Add(recursive);
        var cycle = Record(new(recursive), new(0, 0, ContentSize, ContentSize));
        await Assert.That(() => renderer.Render(cycle, canvas)).Throws<InvalidOperationException>();
        await Assert.That(canvas.SaveCount).IsEqualTo(saved);
    }

    /// <summary>Checks deep acyclic images are observed iteratively and rejected only during playback.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task DeepImageRetentionDefersDepthFailureToPlayback()
    {
        const int retainedDepth = 16_384;
        DrawingGroup firstOwner = new();
        DrawingGroup secondOwner = new();
        DrawingGroup[] chain = new DrawingGroup[retainedDepth];
        for (var depth = 0; depth < chain.Length; depth++)
        {
            DrawingGroup node = new();
            firstOwner.Children.Add(node);
            secondOwner.Children.Add(node);
            chain[depth] = node;
        }

        // Shared ownership leaves the nodes without a unique inheritance context.
        // This isolates observer traversal from recursive inheritance-context propagation.
        Drawing drawing = new GeometryDrawing(Brushes.Red, null, new RectangleGeometry(new(0, 0, ContentSize, ContentSize)));
        for (var depth = chain.Length - 1; depth >= 0; depth--)
        {
            var parent = chain[depth];
            parent.Children.Add(drawing);
            drawing = parent;
        }

        var visual = Record(new(drawing), new(0, 0, ContentSize, ContentSize));
        using var bitmap = new SKBitmap(SurfaceSize, SurfaceSize);
        using var canvas = new SKCanvas(bitmap);
        canvas.Clear(SKColors.White);
        var saved = canvas.SaveCount;
        var exception = await Assert.That(() => new SkiaVisualRenderer().Render(visual, canvas)).ThrowsExactly<NotSupportedException>();
        await Assert.That(exception!.Message).IsEqualTo("Drawing resource graphs cannot exceed 128 nested drawings.");
        await Assert.That(canvas.SaveCount).IsEqualTo(saved);
        await Assert.That(Array.TrueForAll(bitmap.Pixels, static pixel => pixel == SKColors.White)).IsTrue();
        GC.KeepAlive(firstOwner);
        GC.KeepAlive(secondOwner);
    }

    /// <summary>Records an image without requiring layout to evaluate drawing bounds.</summary>
    /// <param name="image">The image resource.</param>
    /// <param name="destination">The target rectangle.</param>
    /// <returns>The retained visual.</returns>
    private static DrawingVisual Record(DrawingImage image, Rect destination)
    {
        DrawingVisual visual = new();
        using var context = visual.RenderOpen();
        context.DrawImage(image, destination);
        return visual;
    }
}
