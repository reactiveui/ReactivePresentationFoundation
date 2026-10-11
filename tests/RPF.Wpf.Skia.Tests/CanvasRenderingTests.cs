// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Wpf.Skia.Tests;

/// <summary>Verifies Canvas ink outside its layout slot matches native WPF.</summary>
public sealed class CanvasRenderingTests
{
    /// <summary>Verifies visible overflow receives pointer input outside its parent.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task OverflowChildReceivesPointerInput()
    {
        const double ParentExtent = 30;
        const double ChildExtent = 20;
        const double ChildOffset = 40;
        const double PointerX = 45;
        const double PointerY = 10;
        var parent = new Controls.Canvas { Width = ParentExtent, Height = ParentExtent };
        var child = new Controls.Border { Width = ChildExtent, Height = ChildExtent, Background = Brushes.Red };
        Controls.Canvas.SetLeft(child, ChildOffset);
        _ = parent.Children.Add(child);
        parent.Measure(new(ParentExtent, ParentExtent));
        parent.Arrange(new(0, 0, ParentExtent, ParentExtent));

        await Assert.That(VisualHitTester.HitTest(parent, new(PointerX, PointerY))).IsSameReferenceAs(child);
    }

    /// <summary>Verifies explicit Canvas dimensions preserve background ink beyond the slot.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ExplicitDimensionsPreserveInkBeyondLayoutSlot()
    {
        const int CanvasWidth = 90;
        const int CanvasHeight = 20;
        const int SlotWidth = 30;
        const int SurfaceExtent = 100;
        const int OutsideSlotX = 50;
        const int SampleY = 10;
        var directCanvas = new Controls.Canvas { Width = CanvasWidth, Height = CanvasHeight, Background = Brushes.Red };
        directCanvas.Measure(new(SlotWidth, CanvasHeight));
        directCanvas.Arrange(new(0, 0, SlotWidth, CanvasHeight));
        using var bitmap = new SKBitmap(SurfaceExtent, SurfaceExtent);
        using var canvas = new SKCanvas(bitmap);
        canvas.Clear(SKColors.White);
        new SkiaVisualRenderer().Render(directCanvas, canvas);

        await Assert.That(bitmap.GetPixel(OutsideSlotX, SampleY)).IsEqualTo(SKColors.Red);
    }
}
