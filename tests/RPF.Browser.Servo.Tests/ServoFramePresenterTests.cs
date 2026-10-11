// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Browser.Servo.Tests;

/// <summary>Verifies Servo frame presentation and layout behavior.</summary>
public sealed class ServoFramePresenterTests
{
    /// <summary>The two-pixel fixture width.</summary>
    private const int FixtureWidth = 2;

    /// <summary>The fixture height.</summary>
    private const int FixtureHeight = 1;

    /// <summary>Verifies raw frame colors render in their original channel order.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task FrameRendersRedAndBluePixels()
    {
        var frame = new ServoFrame(FixtureWidth, FixtureHeight, 0, [byte.MaxValue, 0, 0, byte.MaxValue, 0, 0, byte.MaxValue, byte.MaxValue]);
        var pixels = Render(frame, FixtureWidth, FixtureHeight);

        await Assert.That(pixels[0]).IsEqualTo(SKColors.Red);
        await Assert.That(pixels[1]).IsEqualTo(SKColors.Blue);
    }

    /// <summary>Verifies a one-pixel frame fills a larger allocated extent.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task FrameRendersIntoScaledExtent()
    {
        const int scaledWidth = 4;
        const int scaledHeight = 2;
        var frame = new ServoFrame(1, 1, 0, [byte.MaxValue, 0, 0, byte.MaxValue]);
        var pixels = Render(frame, scaledWidth, scaledHeight);

        await Assert.That(pixels[((scaledHeight - 1) * scaledWidth) + scaledWidth - 1]).IsEqualTo(SKColors.Red);
    }

    /// <summary>Verifies clearing the frame releases natural measure size and leaves the canvas unchanged.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task FrameClearResetsMeasureAndDrawing()
    {
        var presenter = new ServoFramePresenter
        {
            Frame = new(FixtureWidth, FixtureHeight, 0, [byte.MaxValue, 0, 0, byte.MaxValue, 0, 0, byte.MaxValue, byte.MaxValue]),
        };
        presenter.Measure(new(double.PositiveInfinity, double.PositiveInfinity));
        await Assert.That(presenter.DesiredSize.Width).IsEqualTo(FixtureWidth);
        await Assert.That(presenter.DesiredSize.Height).IsEqualTo(FixtureHeight);
        presenter.Frame = null;
        presenter.Measure(new(double.PositiveInfinity, double.PositiveInfinity));

        var pixels = Render(presenter, FixtureWidth, FixtureHeight);
        await Assert.That(presenter.DesiredSize.Width).IsEqualTo(0D);
        await Assert.That(presenter.DesiredSize.Height).IsEqualTo(0D);
        await Assert.That(pixels[0]).IsEqualTo(SKColors.White);
        await Assert.That(pixels[1]).IsEqualTo(SKColors.White);
    }

    /// <summary>Verifies changing pixels at the same dimensions preserves valid measure.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task FrameSameDimensionsInvalidateDrawingWithoutInvalidatingMeasure()
    {
        var presenter = new ServoFramePresenter
        {
            Frame = new(FixtureWidth, FixtureHeight, 0, [byte.MaxValue, 0, 0, byte.MaxValue, 0, 0, byte.MaxValue, byte.MaxValue]),
        };
        presenter.Measure(new(double.PositiveInfinity, double.PositiveInfinity));
        presenter.Frame = new(FixtureWidth, FixtureHeight, 1, [0, byte.MaxValue, 0, byte.MaxValue, 0, 0, byte.MaxValue, byte.MaxValue]);

        await Assert.That(presenter.IsMeasureValid).IsTrue();
        var pixels = Render(presenter, FixtureWidth, FixtureHeight);
        await Assert.That(pixels[0]).IsEqualTo(SKColors.Lime);
    }

    /// <summary>Renders a presenter inside a window through the Skia visual renderer.</summary>
    /// <param name="frame">The frame to display.</param>
    /// <param name="width">The allocated width.</param>
    /// <param name="height">The allocated height.</param>
    /// <returns>The rendered pixels in row-major order.</returns>
    private static SKColor[] Render(ServoFrame frame, int width, int height) =>
        Render(new ServoFramePresenter { Frame = frame, Width = width, Height = height }, width, height);

    /// <summary>Renders a presenter inside a window through the Skia visual renderer.</summary>
    /// <param name="presenter">The presenter.</param>
    /// <param name="width">The output width.</param>
    /// <param name="height">The output height.</param>
    /// <returns>The rendered pixels in row-major order.</returns>
    private static SKColor[] Render(ServoFramePresenter presenter, int width, int height)
    {
        var window = new Window { Content = presenter, Width = width, Height = height, Visibility = Visibility.Visible };
        window.Measure(new(width, height));
        window.Arrange(new(0, 0, width, height));
        using var bitmap = new SKBitmap(width, height);
        using var canvas = new SKCanvas(bitmap);
        canvas.Clear(SKColors.White);
        new SkiaVisualRenderer().Render(window, canvas);
        var pixels = new SKColor[width * height];
        for (var y = 0; y < height; y++)
        {
            for (var x = 0; x < width; x++)
            {
                pixels[(y * width) + x] = bitmap.GetPixel(x, y);
            }
        }

        return pixels;
    }
}
