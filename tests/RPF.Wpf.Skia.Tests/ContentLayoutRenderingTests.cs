// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using RPF.Samples.LayoutControlLab;
using G = RPF.Samples.LayoutControlLab.LayoutSceneGeometry;

namespace RPF.Wpf.Skia.Tests;

/// <summary>Connects inherited content-control callbacks to actual raster and hit geometry.</summary>
public sealed class ContentLayoutRenderingTests
{
    /// <summary>Returned content sizes from either inherited route determine real painted and hittable bounds.</summary>
    /// <param name="userControl">Whether the scene derives from UserControl.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task NoBaseContentOverridesProduceActualPixelsAndPointerBounds(bool userControl)
    {
        IContentLayoutProbe scene = userControl ? new UserLayoutProbe() : new ContentLayoutProbe();
        var target = scene.Element;
        target.Measure(new(G.SlotWidth, G.SlotHeight));
        target.Arrange(new(G.SlotX, G.SlotY, G.SlotWidth, G.SlotHeight));
        using var bitmap = new SKBitmap(G.SurfaceWidth, G.SurfaceHeight);
        using var canvas = new SKCanvas(bitmap);
        canvas.Clear(SKColors.White);
        new SkiaVisualRenderer().Render(target, canvas);
        var geometry = target.DesiredSize == new Size(G.SmallWidth, G.SmallHeight) && target.RenderSize == new Size(G.SmallWidth, G.SmallHeight) &&
            target.Bounds == new Rect(G.SmallX, G.SmallY, G.SmallWidth, G.SmallHeight);
        var pixels = bitmap.GetPixel(G.RedInsideX, G.RedSampleY) == SKColors.Red &&
            bitmap.GetPixel(G.ExpandedX, G.RedSampleY) == SKColors.White && bitmap.GetPixel(G.BackgroundSample, G.BackgroundSample) == SKColors.White;
        var hits = ReferenceEquals(VisualHitTester.HitTest(target, new(G.RedInsideX, G.RedSampleY)), target) &&
            VisualHitTester.HitTest(target, new(G.ExpandedX, G.RedSampleY)) is null;
        await Assert.That((scene.MeasureCalls, scene.ArrangeCalls)).IsEqualTo((1, 1));
        await Assert.That(geometry && pixels && hits).IsTrue();
    }
}
