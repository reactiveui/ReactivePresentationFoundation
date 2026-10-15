// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Wpf.Skia.Tests;

/// <summary>Verifies composited opacity across overlapping descendants.</summary>
public sealed class OpacityRenderingTests
{
    /// <summary>The opacity of each tested group.</summary>
    private const double HalfOpacity = 0.5;

    /// <summary>The minimum white contribution allowing Skia's byte rounding.</summary>
    private const byte HalfWhiteMinimum = 126;

    /// <summary>The maximum white contribution allowing Skia's byte rounding.</summary>
    private const byte HalfWhiteMaximum = 128;

    /// <summary>The minimum white contribution after two rounded layers.</summary>
    private const byte ThreeQuarterWhiteMinimum = 190;

    /// <summary>The maximum white contribution after two rounded layers.</summary>
    private const byte ThreeQuarterWhiteMaximum = 192;

    /// <summary>A group's opacity is applied after its children are drawn.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task GroupOpacityCompositesOverlappingChildrenOnce()
    {
        const int SurfaceSize = 20;
        const int Interior = 10;
        var root = new System.Windows.Controls.Grid { Opacity = HalfOpacity, Background = Brushes.Red };
        _ = root.Children.Add(new System.Windows.Controls.Border { Background = new SolidColorBrush(Color.FromRgb(0, 0, byte.MaxValue)) });
        root.Measure(new(SurfaceSize, SurfaceSize));
        root.Arrange(new(0, 0, SurfaceSize, SurfaceSize));
        using var bitmap = new SKBitmap(SurfaceSize, SurfaceSize);
        using var canvas = new SKCanvas(bitmap);
        canvas.Clear(SKColors.White);
        var saveCount = canvas.SaveCount;
        new SkiaVisualRenderer().Render(root, canvas);
        var pixel = bitmap.GetPixel(Interior, Interior);
        await Assert.That(pixel.Red).IsGreaterThanOrEqualTo(HalfWhiteMinimum);
        await Assert.That(pixel.Red).IsLessThanOrEqualTo(HalfWhiteMaximum);
        await Assert.That(pixel.Green).IsEqualTo(pixel.Red);
        await Assert.That(pixel.Blue).IsEqualTo(byte.MaxValue);
        await Assert.That(canvas.SaveCount).IsEqualTo(saveCount);
    }

    /// <summary>Nested groups multiply their opacity.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task NestedOpacityMultipliesAndZeroOpacityHidesDrawing()
    {
        const int SurfaceSize = 20;
        const int Interior = 10;
        var child = new System.Windows.Controls.Border { Opacity = HalfOpacity, Background = new SolidColorBrush(Color.FromRgb(0, 0, byte.MaxValue)) };
        var root = new System.Windows.Controls.Border { Opacity = HalfOpacity, Child = child };
        root.Measure(new(SurfaceSize, SurfaceSize));
        root.Arrange(new(0, 0, SurfaceSize, SurfaceSize));
        using var bitmap = new SKBitmap(SurfaceSize, SurfaceSize);
        using var canvas = new SKCanvas(bitmap);
        canvas.Clear(SKColors.White);
        var renderer = new SkiaVisualRenderer();
        renderer.Render(root, canvas);
        var partial = bitmap.GetPixel(Interior, Interior);
        child.Opacity = 0;
        canvas.Clear(SKColors.White);
        renderer.Render(root, canvas);
        await Assert.That(partial.Red).IsGreaterThanOrEqualTo(ThreeQuarterWhiteMinimum);
        await Assert.That(partial.Red).IsLessThanOrEqualTo(ThreeQuarterWhiteMaximum);
        await Assert.That(partial.Green).IsEqualTo(partial.Red);
        await Assert.That(partial.Blue).IsEqualTo(byte.MaxValue);
        await Assert.That(bitmap.GetPixel(Interior, Interior)).IsEqualTo(SKColors.White);
    }
}
