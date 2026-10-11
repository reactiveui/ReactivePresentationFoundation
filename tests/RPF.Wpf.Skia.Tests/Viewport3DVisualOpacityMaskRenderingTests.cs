// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Media.Media3D;

namespace RPF.Wpf.Skia.Tests;

/// <summary>Verifies viewport masks in the desktop compositor.</summary>
public sealed class Viewport3DVisualOpacityMaskRenderingTests
{
    /// <summary>The width and height of the canvas.</summary>
    private const int Extent = 40;

    /// <summary>The integer scale applied before parent positioning.</summary>
    private const int Scale = 4;

    /// <summary>The parent-relative horizontal viewport offset.</summary>
    private const int OffsetX = 3;

    /// <summary>The parent-relative vertical viewport offset.</summary>
    private const int OffsetY = 2;

    /// <summary>The row well within the projected viewport.</summary>
    private const int SampleRow = 8;

    /// <summary>The horizontal position of the viewport beside the mask test's sibling.</summary>
    private const int MaskViewportOffset = ViewportRasterFixture.Dimension;

    /// <summary>The size of the sibling rectangle used to observe mask bounds.</summary>
    private const int MaskSiblingWidth = ViewportRasterFixture.Dimension / 2;

    /// <summary>The row sampled inside both the viewport and sibling.</summary>
    private const int MaskSampleY = ViewportRasterFixture.Dimension / 2;

    /// <summary>The viewport sample column.</summary>
    private const int MaskViewportSampleX = MaskViewportOffset + MaskSampleY;

    /// <summary>The hard transition in the relative gradient mask.</summary>
    private const double MaskMidpoint = 0.5;

    /// <summary>Combines viewport opacity and mask alpha in local coordinates, leaving other draws intact.</summary>
    /// <param name="modelOffset">The horizontal model translation.</param>
    /// <param name="clipWidth">The width of the local clip in viewport coordinates.</param>
    /// <param name="leftSample">The sample in the opaque half of the transformed mask.</param>
    /// <param name="rightSample">The sample in the transparent half of the transformed mask.</param>
    /// <param name="clippedSample">The sample outside the local or viewport clip.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(0.35, 6.5, 22, 27, 30)]
    [Arguments(0.6, 8D, 27, 31, 36)]
    public async Task ViewportMaskMultipliesAlphaAfterLocalTransformAndClip(
        double modelOffset,
        double clipWidth,
        int leftSample,
        int rightSample,
        int clippedSample)
    {
        const float Half = 0.5F;
        const byte QuarterAlpha = 64;
        const int TransparentHalfStop = 2;
        var provider = new ViewportTestProvider();
        var renderer = new SkiaVisualRenderer { ViewportFrameProvider = provider };
        var viewport = ViewportRasterFixture.Visual();
        ((ModelVisual3D)viewport.Children[0]).Transform = new TranslateTransform3D(modelOffset, 0, 0);
        viewport.Transform = new ScaleTransform(Scale, Scale);
        viewport.Offset = new(OffsetX, OffsetY);
        viewport.Clip = new RectangleGeometry(new(0, 0, clipWidth, ViewportRasterFixture.Dimension));
        viewport.Opacity = Half;
        var mask = new LinearGradientBrush
        {
            StartPoint = new(0, 0),
            EndPoint = new(1, 0),
            Opacity = Half,
            GradientStops =
            [
                new(Colors.Red, 0),
                new(Colors.Red, Half),
                new(Colors.Transparent, Half),
                new(Colors.Transparent, 1),
            ],
        };
        viewport.OpacityMask = mask;
        var sibling = CreateTile(Brushes.Blue, new(0, 0, 1, 1));
        var root = new ContainerVisual();
        _ = root.Children.Add(sibling);
        _ = root.Children.Add(viewport);
        using var bitmap = new SKBitmap(Extent, Extent);
        using var canvas = new SKCanvas(bitmap);

        canvas.Clear(SKColors.Transparent);
        renderer.Render(root, canvas);
        var left = bitmap.GetPixel(leftSample, SampleRow);
        var right = bitmap.GetPixel(rightSample, SampleRow);
        var siblingPixel = bitmap.GetPixel(0, 0);
        mask.GradientStops[^1].Color = Colors.White;
        mask.GradientStops[TransparentHalfStop].Color = Colors.White;
        canvas.Clear(SKColors.Transparent);
        renderer.Render(root, canvas);
        var editedRight = bitmap.GetPixel(rightSample, SampleRow);
        var clippedRight = bitmap.GetPixel(clippedSample, SampleRow);

        await Assert.That(left).IsEqualTo(SKColors.White.WithAlpha(QuarterAlpha));
        await Assert.That(right.Alpha).IsEqualTo((byte)0);
        await Assert.That(editedRight).IsEqualTo(left);
        await Assert.That(clippedRight.Alpha).IsEqualTo((byte)0);
        await Assert.That(siblingPixel).IsEqualTo(SKColors.Blue);
        await Assert.That(provider.Retired).IsEqualTo(0);
    }

    /// <summary>Verifies that a relative mask never prepares a viewport with no visible opacity.</summary>
    /// <param name="opacity">The non-rendering opacity value.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(0D)]
    [Arguments(double.NaN)]
    public async Task RelativeMaskDoesNotPrepareAnInvisibleViewport(double opacity)
    {
        var viewport = ViewportRasterFixture.Visual();
        ((OrthographicCamera)viewport.Camera!).Width = 0;
        viewport.Opacity = opacity;
        viewport.OpacityMask = new LinearGradientBrush(Colors.White, Colors.Transparent, 0);
        var root = new ContainerVisual { OpacityMask = viewport.OpacityMask };
        _ = root.Children.Add(viewport);

        var pixel = RenderMaskedEmptyScene(root);

        await Assert.That(pixel).IsEqualTo(SKColors.Blue);
    }

    /// <summary>Verifies that an ancestor mask does not prepare a viewport below a hidden layout branch.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task RelativeMaskDoesNotPrepareViewportUnderHiddenBranch()
    {
        var branch = ViewportRasterFixture.Ancestor();
        ((OrthographicCamera)((Controls.Viewport3D)branch.Child!).Camera!).Width = 0;
        branch.Visibility = Visibility.Hidden;
        var root = new ContainerVisual
        {
            OpacityMask = new LinearGradientBrush(Colors.White, Colors.Transparent, 0),
        };
        _ = root.Children.Add(branch);

        var pixel = RenderMaskedEmptyScene(root);

        await Assert.That(pixel).IsEqualTo(SKColors.Blue);
    }

    /// <summary>Invisible viewport geometry still determines an ancestor's relative mask bounds.</summary>
    /// <param name="opacity">The opacity that prevents the viewport from rendering.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(0D)]
    [Arguments(double.NaN)]
    public async Task AncestorRelativeMaskIncludesInvisibleViewportBounds(double opacity)
    {
        var viewport = ViewportRasterFixture.Visual();
        viewport.Offset = new(MaskViewportOffset, 0);
        var root = CreateBoundsMaskRoot(viewport);
        using var bitmap = new SKBitmap(Extent, Extent);
        using var canvas = new SKCanvas(bitmap);
        var renderer = new SkiaVisualRenderer { ViewportFrameProvider = new ViewportTestProvider() };
        var visible = RenderMaskSample(root, canvas, bitmap, renderer);
        viewport.Opacity = opacity;
        var invisible = RenderMaskSample(root, canvas, bitmap, renderer);
        var invisibleViewport = bitmap.GetPixel(MaskViewportSampleX, MaskSampleY);
        root.Children.Remove(viewport);
        var removed = RenderMaskSample(root, canvas, bitmap, renderer);

        await Assert.That(visible).IsEqualTo(SKColors.White);
        await Assert.That(invisible).IsEqualTo(visible);
        await Assert.That(invisibleViewport.Alpha).IsEqualTo((byte)0);
        await Assert.That(removed.Alpha).IsEqualTo((byte)0);
    }

    /// <summary>A deeply nested visible model contributes to its ancestor's relative mask bounds.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task AncestorRelativeMaskIncludesDeeplyNestedModelBounds()
    {
        const int GroupDepth = 140;
        var viewport = ViewportRasterFixture.Visual();
        var visual = (ModelVisual3D)viewport.Children[0];
        var model = visual.Content!;
        for (var index = 0; index < GroupDepth; index++)
        {
            var group = new Model3DGroup();
            group.Children.Add(model);
            model = group;
        }

        visual.Content = model;
        viewport.Offset = new(MaskViewportOffset, 0);
        var root = CreateBoundsMaskRoot(viewport);
        using var bitmap = new SKBitmap(Extent, Extent);
        using var canvas = new SKCanvas(bitmap);
        var renderer = new SkiaVisualRenderer { ViewportFrameProvider = new ViewportTestProvider() };
        var included = RenderMaskSample(root, canvas, bitmap, renderer);
        root.Children.Remove(viewport);
        var removed = RenderMaskSample(root, canvas, bitmap, renderer);

        await Assert.That(included).IsEqualTo(SKColors.White);
        await Assert.That(removed.Alpha).IsEqualTo((byte)0);
    }

    /// <summary>Nested visual transforms compose in the projected bounds used by an ancestor mask.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task AncestorRelativeMaskComposesNestedVisualTransforms()
    {
        const double ModelOffset = -2.8;
        const double VisualOffset = 0.6;
        var viewport = ViewportRasterFixture.Visual();
        var child = (ModelVisual3D)viewport.Children[0];
        ((GeometryModel3D)child.Content!).Transform = new TranslateTransform3D(ModelOffset, 0, 0);
        child.Transform = new TranslateTransform3D(VisualOffset, 0, 0);
        _ = viewport.Children.Remove(child);
        var parent = new ModelVisual3D { Transform = new TranslateTransform3D(VisualOffset, 0, 0) };
        parent.Children.Add(child);
        viewport.Children.Add(parent);
        viewport.Offset = new(MaskViewportOffset, 0);
        var root = CreateBoundsMaskRoot(viewport);
        using var bitmap = new SKBitmap(Extent, Extent);
        using var canvas = new SKCanvas(bitmap);
        var renderer = new SkiaVisualRenderer { ViewportFrameProvider = new ViewportTestProvider() };
        var composed = RenderMaskSample(root, canvas, bitmap, renderer);
        parent.Transform = Transform3D.Identity;
        var withoutParent = RenderMaskSample(root, canvas, bitmap, renderer);
        parent.Transform = new TranslateTransform3D(VisualOffset, 0, 0);
        child.Transform = Transform3D.Identity;
        var withoutChild = RenderMaskSample(root, canvas, bitmap, renderer);

        await Assert.That(composed).IsEqualTo(SKColors.White);
        await Assert.That(withoutParent.Alpha).IsEqualTo((byte)0);
        await Assert.That(withoutChild.Alpha).IsEqualTo((byte)0);
    }

    /// <summary>A hidden or transparent layout branch retains its projected geometry in ancestor mask bounds.</summary>
    /// <param name="hidden">Whether to hide the branch instead of setting its opacity to zero.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(true)]
    [Arguments(false)]
    public async Task AncestorRelativeMaskIncludesInvisibleLayoutBranchBounds(bool hidden)
    {
        var branch = ViewportRasterFixture.Ancestor();
        branch.Arrange(new(MaskViewportOffset, 0, ViewportRasterFixture.Dimension, ViewportRasterFixture.Dimension));
        var root = CreateBoundsMaskRoot(branch);
        using var bitmap = new SKBitmap(Extent, Extent);
        using var canvas = new SKCanvas(bitmap);
        var renderer = new SkiaVisualRenderer { ViewportFrameProvider = new ViewportTestProvider() };
        var visible = RenderMaskSample(root, canvas, bitmap, renderer);
        if (hidden)
        {
            branch.Visibility = Visibility.Hidden;
        }
        else
        {
            branch.Opacity = 0;
        }

        var invisible = RenderMaskSample(root, canvas, bitmap, renderer);
        var invisibleViewport = bitmap.GetPixel(MaskViewportSampleX, MaskSampleY);
        root.Children.Remove(branch);
        var removed = RenderMaskSample(root, canvas, bitmap, renderer);

        await Assert.That(visible).IsEqualTo(SKColors.White);
        await Assert.That(invisible).IsEqualTo(visible);
        await Assert.That(invisibleViewport.Alpha).IsEqualTo((byte)0);
        await Assert.That(removed.Alpha).IsEqualTo((byte)0);
    }

    /// <summary>Verifies that a relative gradient mask can compose an empty scene.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task RelativeMaskPreservesBackgroundWhenViewportIsEmpty()
    {
        var viewport = new Viewport3DVisual
        {
            OpacityMask = new LinearGradientBrush(Colors.White, Colors.Transparent, 0),
        };

        var pixel = RenderMaskedEmptyScene(viewport);

        await Assert.That(pixel).IsEqualTo(SKColors.Blue);
    }

    /// <summary>Verifies the composited visual and cached root content have different mask scopes.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task VisualBrushUsesViewportRootMaskWhileBitmapCacheBrushUsesRootContent()
    {
        const int Sample = 4;
        var viewport = ViewportRasterFixture.Visual();
        var parent = new ContainerVisual();
        _ = parent.Children.Add(viewport);
        var rectangle = new Rect(0, 0, ViewportRasterFixture.Dimension, ViewportRasterFixture.Dimension);
        var visualTile = CreateTile(new VisualBrush(viewport) { AutoLayoutContent = false }, rectangle);
        var cacheRootTile = CreateTile(new BitmapCacheBrush(viewport) { AutoLayoutContent = false }, rectangle);
        var cacheChildTile = CreateTile(new BitmapCacheBrush(parent) { AutoLayoutContent = false }, rectangle);
        var renderer = new SkiaVisualRenderer { ViewportFrameProvider = new ViewportTestProvider() };
        using var bitmap = new SKBitmap(Extent, Extent);
        using var canvas = new SKCanvas(bitmap);
        var visualBefore = RenderAlpha(visualTile);
        var cacheRootBefore = RenderAlpha(cacheRootTile);
        var cacheChildBefore = RenderAlpha(cacheChildTile);
        viewport.OpacityMask = Brushes.Transparent;
        var visualAfter = RenderAlpha(visualTile);
        var cacheRootAfter = RenderAlpha(cacheRootTile);
        var cacheChildAfter = RenderAlpha(cacheChildTile);

        await Assert.That(visualBefore).IsEqualTo(byte.MaxValue);
        await Assert.That(cacheRootBefore).IsEqualTo(byte.MaxValue);
        await Assert.That(cacheChildBefore).IsEqualTo(byte.MaxValue);
        await Assert.That(visualAfter).IsEqualTo((byte)0);
        await Assert.That(cacheRootAfter).IsEqualTo(cacheRootBefore);
        await Assert.That(cacheChildAfter).IsEqualTo((byte)0);

        byte RenderAlpha(Visual root)
        {
            canvas.Clear(SKColors.Transparent);
            renderer.Render(root, canvas);
            return bitmap.GetPixel(Sample, Sample).Alpha;
        }
    }

    /// <summary>Creates a retained rectangle painted by a brush.</summary>
    /// <param name="brush">The fill brush.</param>
    /// <param name="bounds">The destination rectangle.</param>
    /// <returns>The visual containing the rectangle.</returns>
    private static DrawingVisual CreateTile(Brush brush, Rect bounds)
    {
        var visual = new DrawingVisual();
        using var drawing = visual.RenderOpen();
        drawing.DrawRectangle(brush, null, bounds);
        return visual;
    }

    /// <summary>Creates a mask whose midpoint distinguishes the sibling alone from the combined bounds.</summary>
    /// <param name="descendant">The viewport or layout branch included in the bounds.</param>
    /// <returns>The masked root.</returns>
    private static ContainerVisual CreateBoundsMaskRoot(Visual descendant)
    {
        var root = new ContainerVisual
        {
            OpacityMask = new LinearGradientBrush
            {
                StartPoint = new(0, 0),
                EndPoint = new(1, 0),
                GradientStops =
                [
                    new(Colors.White, 0),
                    new(Colors.White, MaskMidpoint),
                    new(Colors.Transparent, MaskMidpoint),
                    new(Colors.Transparent, 1),
                ],
            },
        };
        _ = root.Children.Add(CreateTile(Brushes.White, new(0, 0, MaskSiblingWidth, ViewportRasterFixture.Dimension)));
        _ = root.Children.Add(descendant);
        return root;
    }

    /// <summary>Renders and samples the visible sibling under the relative mask.</summary>
    /// <param name="root">The masked visual root.</param>
    /// <param name="canvas">The target canvas.</param>
    /// <param name="bitmap">The target bitmap.</param>
    /// <param name="renderer">The renderer.</param>
    /// <returns>The sibling pixel.</returns>
    private static SKColor RenderMaskSample(Visual root, SKCanvas canvas, SKBitmap bitmap, SkiaVisualRenderer renderer)
    {
        canvas.Clear(SKColors.Transparent);
        renderer.Render(root, canvas);
        return bitmap.GetPixel(MaskSiblingWidth - 1, MaskSampleY);
    }

    /// <summary>Checks whether an unpainted scene changes its existing canvas.</summary>
    /// <param name="root">The root of the masked scene.</param>
    /// <returns>The pixel at the center of the viewport.</returns>
    private static SKColor RenderMaskedEmptyScene(Visual root)
    {
        const int Sample = 4;
        using var bitmap = new SKBitmap(Extent, Extent);
        using var canvas = new SKCanvas(bitmap);
        canvas.Clear(SKColors.Blue);
        new SkiaVisualRenderer().Render(root, canvas);
        return bitmap.GetPixel(Sample, Sample);
    }
}
