// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Wpf.Skia.Tests;

/// <summary>Verifies visibility prunes pixels and hit testing through the entire subtree.</summary>
public sealed class VisibilityRenderingTests
{
    /// <summary>Hidden descendants do not draw or receive hits until shown again.</summary>
    /// <param name="visibility">The hidden state.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(Visibility.Hidden)]
    [Arguments(Visibility.Collapsed)]
    public async Task InvisibleSubtreeDoesNotRenderOrHit(Visibility visibility)
    {
        const int Extent = 30;
        const int Interior = 10;
        var child = new System.Windows.Controls.Border { Background = Brushes.Red };
        var root = new System.Windows.Controls.Border { Child = child };
        root.Measure(new(Extent, Extent));
        root.Arrange(new(0, 0, Extent, Extent));
        root.Visibility = visibility;
        using var bitmap = new SKBitmap(Extent, Extent);
        using var canvas = new SKCanvas(bitmap);
        canvas.Clear(SKColors.White);
        var renderer = new SkiaVisualRenderer();
        renderer.Render(root, canvas);
        var hiddenPixel = bitmap.GetPixel(Interior, Interior);
        var hiddenHit = VisualHitTester.HitTest(root, new(Interior, Interior));
        root.Visibility = Visibility.Visible;
        renderer.Render(root, canvas);
        await Assert.That(hiddenPixel).IsEqualTo(SKColors.White);
        await Assert.That(hiddenHit).IsNull();
        await Assert.That(bitmap.GetPixel(Interior, Interior)).IsEqualTo(SKColors.Red);
        await Assert.That(VisualHitTester.HitTest(root, new(Interior, Interior))).IsSameReferenceAs(child);
    }
}
