// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using RPF.Samples.LayoutControlLab;
using G = RPF.Samples.LayoutControlLab.LayoutSceneGeometry;

namespace RPF.Wpf.Skia.Tests;

/// <summary>Connects actual ItemsControl callbacks to raster output and pointer geometry.</summary>
public sealed class ItemsLayoutDispatchRenderingTests
{
    /// <summary>The divisor for independent returned-size centering.</summary>
    private const int CenterDivisor = 2;

    /// <summary>Both canonical modes produce inspectable pixels, hit identities and resized geometry.</summary>
    /// <param name="forward">Whether the scene calls base to lay out its real own item.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task CanonicalItemLayoutPaintsAndResizesTheActualTarget(bool forward)
    {
        var owner = new ItemsLayoutProbe(forward);
        var small = PaintMatches(owner, new(G.SmallWidth, G.SmallHeight));
        owner.Extent = new(G.LargeWidth, G.LargeHeight);
        var resized = PaintMatches(owner, new(G.LargeWidth, G.LargeHeight));
        await Assert.That(small && resized && owner.MeasureCalls > 0 && owner.ArrangeCalls > 0).IsTrue();
    }

    /// <summary>Checks independently selected samples and returned-size alignment with a real renderer.</summary>
    /// <param name="owner">The real item owner.</param>
    /// <param name="extent">The expected requested size.</param>
    /// <returns>Whether geometry, raster samples and hit identity all agree.</returns>
    private static bool PaintMatches(ItemsLayoutProbe owner, Size extent)
    {
        owner.UpdateLayout();
        owner.Measure(new(G.SlotWidth, G.SlotHeight));
        owner.Arrange(new(G.SlotX, G.SlotY, G.SlotWidth, G.SlotHeight));
        using var bitmap = new SKBitmap(G.SurfaceWidth, G.SurfaceHeight);
        using var canvas = new SKCanvas(bitmap);
        canvas.Clear(SKColors.White);
        new SkiaVisualRenderer().Render(owner, canvas);
        var point = owner.ForwardToBase ? new Point(G.TemplateInsideX, G.BackgroundSample) : new Point(G.RedInsideX, G.RedSampleY);
        var color = owner.ForwardToBase ? SKColors.Blue : SKColors.Red;
        var hit = owner.ForwardToBase ? owner.Items[0] : owner;
        var geometry = owner.DesiredSize == extent && owner.RenderSize == (owner.ForwardToBase ? new Size(G.SlotWidth, G.SlotHeight) : extent);
        var expectedBounds = ExpectedBounds(owner, extent);
        return geometry && owner.Bounds == expectedBounds && bitmap.GetPixel((int)point.X, (int)point.Y) == color &&
            bitmap.GetPixel(G.OutsideX, G.RedSampleY) == SKColors.White && ReferenceEquals(VisualHitTester.HitTest(owner, point), hit);
    }

    /// <summary>Computes returned-size centering separately from raster observations.</summary>
    /// <param name="owner">The actual scene mode.</param>
    /// <param name="extent">The expected requested extent.</param>
    /// <returns>The allocated or independently centered bounds.</returns>
    private static Rect ExpectedBounds(ItemsLayoutProbe owner, Size extent) => owner.ForwardToBase
        ? new Rect(G.SlotX, G.SlotY, G.SlotWidth, G.SlotHeight)
        : new Rect(G.SlotX + ((G.SlotWidth - extent.Width) / CenterDivisor), G.SlotY + ((G.SlotHeight - extent.Height) / CenterDivisor), extent.Width, extent.Height);
}
