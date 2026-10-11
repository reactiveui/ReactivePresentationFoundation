// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using RPF.Samples.LayoutControlLab;
using G = RPF.Samples.LayoutControlLab.LayoutSceneGeometry;

namespace RPF.Wpf.Skia.Tests;

/// <summary>Connects canonical Control layout overrides to actual rendering and pointer geometry.</summary>
public sealed class ControlLayoutRenderingTests
{
    /// <summary>Checks returned control dimensions determine painted and hittable geometry.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task CanonicalOverridesDeterminePixelsAndHitBounds()
    {
        var target = new LayoutProbeControl();
        using var bitmap = Render(target);
        await Assert.That(target.MeasureCalls).IsEqualTo(1);
        await Assert.That(target.ArrangeCalls).IsEqualTo(1);
        await Assert.That(target.DesiredSize).IsEqualTo(new(G.SmallWidth, G.SmallHeight));
        await Assert.That(target.RenderSize).IsEqualTo(new(G.SmallWidth, G.SmallHeight));
        await Assert.That(target.Bounds).IsEqualTo(new(G.SmallX, G.SmallY, G.SmallWidth, G.SmallHeight));
        await Assert.That(bitmap.GetPixel(G.RedInsideX, G.RedSampleY)).IsEqualTo(SKColors.Red);
        await Assert.That(bitmap.GetPixel(G.BackgroundSample, G.BackgroundSample)).IsEqualTo(SKColors.White);
        await Assert.That(bitmap.GetPixel(G.ExpandedX, G.RedSampleY)).IsEqualTo(SKColors.White);
        await Assert.That(VisualHitTester.HitTest(target, new(G.RedInsideX, G.RedSampleY))).IsSameReferenceAs(target);
        await Assert.That(VisualHitTester.HitTest(target, new(G.ExpandedX, G.RedSampleY))).IsNull();
    }

    /// <summary>Checks a real size invalidation changes both rasterized and pointer geometry.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ResizingRepaintsAndMovesHitBounds()
    {
        var target = new LayoutProbeControl();
        using var before = Render(target);
        target.Extent = new(G.LargeWidth, G.LargeHeight);
        using var after = Render(target);
        await Assert.That(target.MeasureCalls).IsEqualTo(G.ResizedCalls);
        await Assert.That(target.ArrangeCalls).IsEqualTo(G.ResizedCalls);
        await Assert.That(target.DesiredSize).IsEqualTo(new(G.LargeWidth, G.LargeHeight));
        await Assert.That(target.Bounds).IsEqualTo(new(G.LargeX, G.LargeY, G.LargeWidth, G.LargeHeight));
        await Assert.That(before.GetPixel(G.ExpandedX, G.RedSampleY)).IsEqualTo(SKColors.White);
        await Assert.That(after.GetPixel(G.ExpandedX, G.RedSampleY)).IsEqualTo(SKColors.Red);
        await Assert.That(VisualHitTester.HitTest(target, new(G.ExpandedX, G.RedSampleY))).IsSameReferenceAs(target);
        await Assert.That(VisualHitTester.HitTest(target, new(G.OutsideX, G.RedSampleY))).IsNull();
    }

    /// <summary>Checks base forwarding preserves the automatic template, retained child and layout cache.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task CanonicalBaseForwardingPaintsTheRetainedTemplate()
    {
        var target = new TemplateProbeControl();
        using var first = Render(target);
        using var cached = Render(target);
        await Assert.That(target.MeasureCalls).IsEqualTo(G.ResizedCalls);
        await Assert.That(target.ArrangeCalls).IsEqualTo(1);
        await Assert.That(target.FactoryCalls).IsEqualTo(1);
        await Assert.That(target.ApplicationCalls).IsEqualTo(1);
        await Assert.That(VisualTreeHelper.GetParent(target.Child)).IsSameReferenceAs(target);
        await Assert.That(target.Child.RenderSize).IsEqualTo(new(G.SmallWidth, G.SmallHeight));
        await Assert.That(first.GetPixel(G.TemplateInsideX, G.BackgroundSample)).IsEqualTo(SKColors.Blue);
        await Assert.That(cached.GetPixel(G.TemplateInsideX, G.BackgroundSample)).IsEqualTo(SKColors.Blue);
        await Assert.That(cached.GetPixel(G.RedInsideX, G.BackgroundSample)).IsEqualTo(SKColors.White);
        await Assert.That(VisualHitTester.HitTest(target, new(G.TemplateInsideX, G.BackgroundSample))).IsSameReferenceAs(target.Child);
    }

    /// <summary>Performs real layout and paints onto a white, fixed-size raster surface.</summary>
    /// <param name="target">The actual control scene.</param>
    /// <returns>The caller-owned raster output.</returns>
    private static SKBitmap Render(Controls.Control target)
    {
        target.Measure(new(G.SlotWidth, G.SlotHeight));
        target.Arrange(new(G.SlotX, G.SlotY, G.SlotWidth, G.SlotHeight));
        var bitmap = new SKBitmap(G.SurfaceWidth, G.SurfaceHeight);
        using var canvas = new SKCanvas(bitmap);
        canvas.Clear(SKColors.White);
        new SkiaVisualRenderer().Render(target, canvas);
        return bitmap;
    }
}
