// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Wpf.Skia.Tests;

/// <summary>Verifies that windows paint their background beneath their content.</summary>
public sealed class WindowBackgroundRenderingTests
{
    /// <summary>Defines the width and height of the rendered window.</summary>
    private const int WindowExtent = 20;

    /// <summary>Defines the width and height of the child surface.</summary>
    private const int ChildExtent = 8;

    /// <summary>Defines an interior child pixel coordinate.</summary>
    private const int ChildInteriorCoordinate = 3;

    /// <summary>Defines an uncovered window pixel coordinate.</summary>
    private const int GutterCoordinate = 15;

    /// <summary>Verifies that the window fills uncovered space while preserving its child surface.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task BackgroundFillsUncoveredGutterBehindChild()
    {
        var window = new Window
        {
            Visibility = Visibility.Visible,
            Width = WindowExtent,
            Height = WindowExtent,
            Background = Brushes.Red,
            Content = new Controls.Border
            {
                Width = ChildExtent,
                Height = ChildExtent,
                HorizontalAlignment = HorizontalAlignment.Left,
                VerticalAlignment = VerticalAlignment.Top,
                Background = Brushes.Blue
            }
        };
        window.Measure(new(WindowExtent, WindowExtent));
        window.Arrange(new(0, 0, WindowExtent, WindowExtent));

        using var bitmap = new SKBitmap(WindowExtent, WindowExtent);
        using var canvas = new SKCanvas(bitmap);
        canvas.Clear(SKColors.White);
        new SkiaVisualRenderer().Render(window, canvas);

        await Assert.That(bitmap.GetPixel(ChildInteriorCoordinate, ChildInteriorCoordinate)).IsEqualTo(SKColors.Blue);
        await Assert.That(bitmap.GetPixel(GutterCoordinate, GutterCoordinate)).IsEqualTo(SKColors.Red);
    }

    /// <summary>Verifies that a window with no background leaves uncovered canvas pixels unchanged.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task UnsetBackgroundLeavesUncoveredCanvasVisible()
    {
        var window = new Window
        {
            Visibility = Visibility.Visible,
            Width = WindowExtent,
            Height = WindowExtent,
            Content = new Controls.Border
            {
                Width = ChildExtent,
                Height = ChildExtent,
                HorizontalAlignment = HorizontalAlignment.Left,
                VerticalAlignment = VerticalAlignment.Top,
                Background = Brushes.Blue
            }
        };
        window.Measure(new(WindowExtent, WindowExtent));
        window.Arrange(new(0, 0, WindowExtent, WindowExtent));

        using var bitmap = new SKBitmap(WindowExtent, WindowExtent);
        using var canvas = new SKCanvas(bitmap);
        canvas.Clear(SKColors.White);
        new SkiaVisualRenderer().Render(window, canvas);

        await Assert.That(bitmap.GetPixel(ChildInteriorCoordinate, ChildInteriorCoordinate)).IsEqualTo(SKColors.Blue);
        await Assert.That(bitmap.GetPixel(GutterCoordinate, GutterCoordinate)).IsEqualTo(SKColors.White);
    }
}
