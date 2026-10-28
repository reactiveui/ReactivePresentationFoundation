// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using RPF.Samples.LayoutControlLab;
using G = RPF.Samples.LayoutControlLab.LayoutSceneGeometry;

namespace RPF.Wpf.Skia.Tests;

/// <summary>Connects actual headered callbacks to returned-size, raster and pointer observations.</summary>
public sealed class HeaderedContentLayoutDispatchRenderingTests
{
    /// <summary>The divisor for independently computed centered bounds.</summary>
    private const int CenterDivisor = 2;

    /// <summary>Replacement/base modes preserve real header/content ownership and output across resizing.</summary>
    /// <param name="forward">Whether callbacks request default header and content layout.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task CanonicalHeaderLayoutPaintsAndResizesTheActualTarget(bool forward)
    {
        var owner = new HeaderedContentLayoutProbe(forward);
        var small = PaintMatches(owner, new(G.SmallWidth, G.SmallHeight));
        owner.Extent = new(G.LargeWidth, G.LargeHeight);
        var resized = PaintMatches(owner, new(G.LargeWidth, G.LargeHeight));
        await Assert.That(small && resized && owner.MeasureCalls > 0 && owner.ArrangeCalls > 0).IsTrue();
    }

    /// <summary>Samples independent header/content colors, actual hit identity and returned-size geometry.</summary>
    /// <param name="owner">The real header scene.</param>
    /// <param name="extent">The independently expected content extent.</param>
    /// <returns>Whether actual raster, geometry and pointer observations match.</returns>
    private static bool PaintMatches(HeaderedContentLayoutProbe owner, Size extent)
    {
        owner.UpdateLayout();
        owner.Measure(new(G.SlotWidth, G.SlotHeight));
        owner.Arrange(new(G.SlotX, G.SlotY, G.SlotWidth, G.SlotHeight));
        using var bitmap = new SKBitmap(G.SurfaceWidth, G.SurfaceHeight);
        using var canvas = new SKCanvas(bitmap);
        canvas.Clear(SKColors.White);
        new SkiaVisualRenderer().Render(owner, canvas);
        var point = owner.ForwardToBase
            ? new Point(G.TemplateInsideX, G.BackgroundSample + HeaderedContentLayoutProbe.HeaderHeight)
            : new Point(G.RedInsideX, G.RedSampleY);
        var hit = owner.ForwardToBase ? owner.Content : owner;
        var expected = ExpectedBounds(owner, extent);
        var inside = bitmap.GetPixel((int)point.X, (int)point.Y);
        return HeaderMatches(owner, bitmap) && GeometryMatches(owner, extent, expected) &&
            inside == (owner.ForwardToBase ? SKColors.Blue : SKColors.Red) &&
            bitmap.GetPixel(G.OutsideX, G.RedSampleY) == SKColors.White && ReferenceEquals(VisualHitTester.HitTest(owner, point), hit);
    }

    /// <summary>Checks the same three geometry predicates separately from pixel sampling.</summary>
    /// <param name="owner">The real scene.</param>
    /// <param name="extent">The expected content extent.</param>
    /// <param name="expected">The independently computed bounds.</param>
    /// <returns>Whether desired size, bounds and rendered extent agree.</returns>
    private static bool GeometryMatches(HeaderedContentLayoutProbe owner, Size extent, Rect expected) =>
        owner.DesiredSize == extent && owner.Bounds == expected && owner.RenderSize == (owner.ForwardToBase ? new Size(G.SlotWidth, G.SlotHeight) : extent);

    /// <summary>Checks header output independently of the item sample.</summary>
    /// <param name="owner">The selected real scene.</param>
    /// <param name="bitmap">The actual raster.</param>
    /// <returns>Whether header pixels and pointer ownership agree with base forwarding.</returns>
    private static bool HeaderMatches(HeaderedContentLayoutProbe owner, SKBitmap bitmap)
    {
        var pixel = bitmap.GetPixel(G.TemplateInsideX, G.BackgroundSample);
        var hit = VisualHitTester.HitTest(owner, new(G.TemplateInsideX, G.BackgroundSample));
        return owner.ForwardToBase
            ? pixel == SKColors.Green && ReferenceEquals(hit, owner.Header)
            : pixel == SKColors.White && !ReferenceEquals(hit, owner.Header);
    }

    /// <summary>Computes returned-size alignment independently from raster output.</summary>
    /// <param name="owner">The scene mode.</param>
    /// <param name="extent">The expected content extent.</param>
    /// <returns>The allocated or centered bounds.</returns>
    private static Rect ExpectedBounds(HeaderedContentLayoutProbe owner, Size extent) => owner.ForwardToBase
        ? new Rect(G.SlotX, G.SlotY, G.SlotWidth, G.SlotHeight)
        : new Rect(G.SlotX + ((G.SlotWidth - extent.Width) / CenterDivisor), G.SlotY + ((G.SlotHeight - extent.Height) / CenterDivisor), extent.Width, extent.Height);
}
