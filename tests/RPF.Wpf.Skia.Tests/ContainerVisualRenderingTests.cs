// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Wpf.Skia.Tests;

/// <summary>Checks retained container state against actual subtree pixels.</summary>
public sealed class ContainerVisualRenderingTests
{
    /// <summary>The bitmap extent.</summary>
    private const int BitmapExtent = 40;

    /// <summary>The visual's parent-relative horizontal position.</summary>
    private const double OffsetX = 10;

    /// <summary>The visual's parent-relative vertical position.</summary>
    private const double OffsetY = 4;

    /// <summary>The local clip extent before scaling.</summary>
    private const double ClipExtent = 4;

    /// <summary>The composed opacity expected after the container and mask.</summary>
    private const byte ExpectedAlpha = 64;

    /// <summary>The scale applied to the container's local content.</summary>
    private const int ScaleFactor = 2;

    /// <summary>The distance between sample pixels and clip edges.</summary>
    private const int SampleInset = 2;

    /// <summary>The individual layer and mask opacity.</summary>
    private const double HalfOpacity = 0.5;

    /// <summary>Applies the transform and geometry clip before compositing opacity and the mask.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ContainerStateAppliesToItsCompleteSubtree()
    {
        var drawing = new DrawingVisual();
        using (var context = drawing.RenderOpen())
        {
            context.DrawRectangle(Brushes.Red, null, new(0, 0, ClipExtent * ScaleFactor, ClipExtent * ScaleFactor));
        }

        var visual = new ContainerVisual
        {
            Offset = new(OffsetX, OffsetY),
            Transform = new ScaleTransform(ScaleFactor, ScaleFactor),
            Clip = new RectangleGeometry(new(0, 0, ClipExtent, ClipExtent)),
            Opacity = HalfOpacity,
            OpacityMask = new SolidColorBrush(Colors.Black) { Opacity = HalfOpacity },
        };
        _ = visual.Children.Add(drawing);
        using var bitmap = new SKBitmap(BitmapExtent, BitmapExtent);
        using var canvas = new SKCanvas(bitmap);
        canvas.Clear(SKColors.Transparent);
        new SkiaVisualRenderer().Render(visual, canvas);

        var inside = bitmap.GetPixel((int)OffsetX + SampleInset, (int)OffsetY + SampleInset);
        await Assert.That(inside.Red).IsEqualTo(byte.MaxValue);
        await Assert.That(Math.Abs(inside.Alpha - ExpectedAlpha)).IsLessThanOrEqualTo(1);
        await Assert.That(bitmap.GetPixel((int)(OffsetX + (ClipExtent * ScaleFactor)) + SampleInset, (int)OffsetY + SampleInset).Alpha).IsEqualTo((byte)0);
        await Assert.That(bitmap.GetPixel(0, 0).Alpha).IsEqualTo((byte)0);
    }
}
