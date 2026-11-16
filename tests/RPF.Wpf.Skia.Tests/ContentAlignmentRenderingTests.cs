// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Controls;

namespace RPF.Wpf.Skia.Tests;

/// <summary>Verifies content alignment moves rendered pixels and hit targets together.</summary>
public sealed class ContentAlignmentRenderingTests
{
    /// <summary>Alignment changes retire the former content location in the next frame.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task UserControlAlignmentMovesRasterAndHitTarget()
    {
        const int Extent = 100;
        const int ChildExtent = 20;
        const int Near = 10;
        const int Far = 90;
        var child = new Border { Width = ChildExtent, Height = ChildExtent, Background = Brushes.Red };
        var user = new UserControl
        {
            Content = child,
            HorizontalContentAlignment = HorizontalAlignment.Left,
            VerticalContentAlignment = VerticalAlignment.Top,
        };
        user.Measure(new(Extent, Extent));
        user.Arrange(new(0, 0, Extent, Extent));
        using var bitmap = new SKBitmap(Extent, Extent);
        using var canvas = new SKCanvas(bitmap);
        var renderer = new SkiaVisualRenderer();
        canvas.Clear(SKColors.White);
        renderer.Render(user, canvas);
        await Assert.That(bitmap.GetPixel(Near, Near)).IsEqualTo(SKColors.Red);
        user.HorizontalContentAlignment = HorizontalAlignment.Right;
        user.VerticalContentAlignment = VerticalAlignment.Bottom;

        // As in WPF, the content presenter of the theme template takes the alignments and is arranged again in the next layout.
        user.UpdateLayout();
        canvas.Clear(SKColors.White);
        renderer.Render(user, canvas);
        await Assert.That(bitmap.GetPixel(Near, Near)).IsEqualTo(SKColors.White);
        await Assert.That(bitmap.GetPixel(Far, Far)).IsEqualTo(SKColors.Red);
        await Assert.That(VisualHitTester.HitTest(user, new(Far, Far))).IsSameReferenceAs(child);
        await Assert.That(VisualHitTester.HitTest(user, new(Near, Near))).IsSameReferenceAs(VisualTreeHelper.GetChild(user, 0));
    }
}
