// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Controls;

namespace RPF.Wpf.Skia.Tests;

/// <summary>Checks copied geometry values in rendered borders with supported uniform radii.</summary>
public sealed class MutableGeometryRenderingTests
{
    /// <summary>Local component updates affect pixels after reassignment and explicit layout.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ReassignedPaddingAndUniformRadiusChangePixels()
    {
        const int Extent = 40;
        const int ChildExtent = 8;
        const int InitialPadding = 4;
        const int UpdatedPadding = 12;
        const int Radius = 10;
        const int OldChildPixel = 5;
        const int NewChildPixel = 13;
        var border = new Border
        {
            Background = Brushes.Blue,
            Padding = new(InitialPadding),
            Child = new Border { Width = ChildExtent, Height = ChildExtent, Background = Brushes.Red, HorizontalAlignment = HorizontalAlignment.Left, VerticalAlignment = VerticalAlignment.Top },
        };
        border.Measure(new(Extent, Extent));
        border.Arrange(new(0, 0, Extent, Extent));
        using var bitmap = new SKBitmap(Extent, Extent);
        using var canvas = new SKCanvas(bitmap);
        var renderer = new SkiaVisualRenderer();
        canvas.Clear(SKColors.White);
        renderer.Render(border, canvas);
        await Assert.That(bitmap.GetPixel(0, 0)).IsEqualTo(SKColors.Blue);
        await Assert.That(bitmap.GetPixel(OldChildPixel, OldChildPixel)).IsEqualTo(SKColors.Red);
        var padding = border.Padding;
        padding.Left = UpdatedPadding;
        padding.Top = UpdatedPadding;
        border.Padding = padding;
        var radius = border.CornerRadius;
        radius.TopLeft = Radius;
        radius.TopRight = Radius;
        radius.BottomRight = Radius;
        radius.BottomLeft = Radius;
        border.CornerRadius = radius;
        border.InvalidateMeasure();
        border.InvalidateArrange();
        border.Measure(new(Extent, Extent));
        border.Arrange(new(0, 0, Extent, Extent));
        canvas.Clear(SKColors.White);
        renderer.Render(border, canvas);
        await Assert.That(bitmap.GetPixel(0, 0)).IsEqualTo(SKColors.White);
        await Assert.That(bitmap.GetPixel(OldChildPixel, OldChildPixel)).IsEqualTo(SKColors.Blue);
        await Assert.That(bitmap.GetPixel(NewChildPixel, NewChildPixel)).IsEqualTo(SKColors.Red);
    }
}
