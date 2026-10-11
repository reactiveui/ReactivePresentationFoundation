// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Wpf.Skia.Tests;

/// <summary>Verifies size constraints clip visible ink and pointer targets.</summary>
public sealed class DimensionConstraintRenderingTests
{
    /// <summary>The drawing surface extent.</summary>
    private const int SurfaceExtent = 100;

    /// <summary>A maximum size clips natural ink at the centered layout origin.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task MaximumConstraintsClipNaturalInkAndHits()
    {
        const int MaximumWidth = 10;
        const int MaximumHeight = 15;
        const int VisibleX = 50;
        const int VisibleY = 50;
        const int ClippedX = 60;
        var element = new InkElement { MaxWidth = MaximumWidth, MaxHeight = MaximumHeight };
        element.Measure(new(SurfaceExtent, SurfaceExtent));
        element.Arrange(new(0, 0, SurfaceExtent, SurfaceExtent));
        using var bitmap = new SKBitmap(SurfaceExtent, SurfaceExtent);
        using var canvas = new SKCanvas(bitmap);
        canvas.Clear(SKColors.White);
        new SkiaVisualRenderer().Render(element, canvas);
        await Assert.That(bitmap.GetPixel(VisibleX, VisibleY)).IsEqualTo(SKColors.Red);
        await Assert.That(bitmap.GetPixel(ClippedX, VisibleY)).IsEqualTo(SKColors.White);
        await Assert.That(VisualHitTester.HitTest(element, new(VisibleX, VisibleY))).IsSameReferenceAs(element);
        await Assert.That(VisualHitTester.HitTest(element, new(ClippedX, VisibleY))).IsNull();
    }

    /// <summary>A minimum size may exceed its slot while visible ink remains clipped to it.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task MinimumOverflowClipsToLayoutSlot()
    {
        const int MinimumWidth = 80;
        const int MinimumHeight = 70;
        const int SlotWidth = 30;
        const int SlotHeight = 40;
        const int VisiblePosition = 10;
        const int ClippedX = 35;
        var element = new InkElement { MinWidth = MinimumWidth, MinHeight = MinimumHeight };
        element.Measure(new(SlotWidth, SlotHeight));
        element.Arrange(new(0, 0, SlotWidth, SlotHeight));
        using var bitmap = new SKBitmap(SurfaceExtent, SurfaceExtent);
        using var canvas = new SKCanvas(bitmap);
        canvas.Clear(SKColors.White);
        new SkiaVisualRenderer().Render(element, canvas);
        await Assert.That(bitmap.GetPixel(VisiblePosition, VisiblePosition)).IsEqualTo(SKColors.Red);
        await Assert.That(bitmap.GetPixel(ClippedX, VisiblePosition)).IsEqualTo(SKColors.White);
        await Assert.That(VisualHitTester.HitTest(element, new(ClippedX, VisiblePosition))).IsNull();
    }

    /// <summary>Verifies explicit dimensions larger than the slot clip rendered ink and pointer hits.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ExplicitDimensionsClipInkAndHitsToLayoutSlot()
    {
        const int ExplicitWidth = 80;
        const int ExplicitHeight = 70;
        const int SlotWidth = 30;
        const int SlotHeight = 40;
        const int VisiblePosition = 10;
        const int ClippedX = 35;
        var element = new InkElement { Width = ExplicitWidth, Height = ExplicitHeight };
        element.Measure(new(SlotWidth, SlotHeight));
        element.Arrange(new(0, 0, SlotWidth, SlotHeight));
        using var bitmap = new SKBitmap(SurfaceExtent, SurfaceExtent);
        using var canvas = new SKCanvas(bitmap);
        canvas.Clear(SKColors.White);
        new SkiaVisualRenderer().Render(element, canvas);

        await Assert.That(bitmap.GetPixel(VisiblePosition, VisiblePosition)).IsEqualTo(SKColors.Red);
        await Assert.That(bitmap.GetPixel(ClippedX, VisiblePosition)).IsEqualTo(SKColors.White);
        await Assert.That(VisualHitTester.HitTest(element, new(VisiblePosition, VisiblePosition))).IsSameReferenceAs(element);
        await Assert.That(VisualHitTester.HitTest(element, new(ClippedX, VisiblePosition))).IsNull();
    }

    /// <summary>Verifies automatic natural overflow clips rendered ink and pointer hits to the slot.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task AutomaticNaturalOverflowClipsInkAndHitsToLayoutSlot()
    {
        const int SlotWidth = 10;
        const int SlotHeight = 15;
        const int VisiblePosition = 5;
        const int ClippedX = 15;
        var element = new InkElement();
        element.Measure(new(SlotWidth, SlotHeight));
        element.Arrange(new(0, 0, SlotWidth, SlotHeight));
        using var bitmap = new SKBitmap(SurfaceExtent, SurfaceExtent);
        using var canvas = new SKCanvas(bitmap);
        canvas.Clear(SKColors.White);
        new SkiaVisualRenderer().Render(element, canvas);

        await Assert.That(bitmap.GetPixel(VisiblePosition, VisiblePosition)).IsEqualTo(SKColors.Red);
        await Assert.That(bitmap.GetPixel(ClippedX, VisiblePosition)).IsEqualTo(SKColors.White);
        await Assert.That(VisualHitTester.HitTest(element, new(VisiblePosition, VisiblePosition))).IsSameReferenceAs(element);
        await Assert.That(VisualHitTester.HitTest(element, new(ClippedX, VisiblePosition))).IsNull();
    }

    /// <summary>Produces natural ink independently of the available measurement constraint.</summary>
    private sealed class InkElement : FrameworkElement
    {
        /// <summary>The unconstrained ink width.</summary>
        private const int NaturalWidth = 20;

        /// <summary>The unconstrained ink height.</summary>
        private const int NaturalHeight = 30;

        /// <inheritdoc/>
        protected override Size MeasureCore(Size availableSize) => new(NaturalWidth, NaturalHeight);

        /// <inheritdoc/>
        protected override void OnRender(DrawingContext drawingContext) => drawingContext.DrawRectangle(Brushes.Red, null, new(0, 0, RenderSize.Width, RenderSize.Height));
    }
}
