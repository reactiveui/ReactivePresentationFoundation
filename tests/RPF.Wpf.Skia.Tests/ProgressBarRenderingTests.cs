// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows;

namespace RPF.Wpf.Skia.Tests;

/// <summary>Verifies retained range-control pixels at their effective values.</summary>
public sealed class ProgressBarRenderingTests
{
    /// <summary>A custom template controls range-control measurement and pixels.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task TemplatesReplaceDefaultTrackDrawing()
    {
        const int Extent = 30;
        const int Pixel = 5;
        var template = new System.Windows.Controls.ControlTemplate
        {
            Factory = static _ => new System.Windows.Controls.Border { Width = Extent, Height = Extent, Background = System.Windows.Media.Brushes.White },
        };
        var progress = new System.Windows.Controls.ProgressBar { Template = template };
        progress.Measure(new(Extent, Extent));
        progress.Arrange(new(0, 0, Extent, Extent));
        var size = progress.DesiredSize;
        using var bitmap = new SKBitmap(Extent, Extent);
        using var canvas = new SKCanvas(bitmap);
        var renderer = new SkiaVisualRenderer();
        renderer.Render(progress, canvas);
        var progressPixel = bitmap.GetPixel(Pixel, Pixel);
        var slider = new System.Windows.Controls.Slider { Template = template };
        slider.Measure(new(Extent, Extent));
        slider.Arrange(new(0, 0, Extent, Extent));
        renderer.Render(slider, canvas);
        var sliderPixel = bitmap.GetPixel(Pixel, Pixel);
        await Assert.That(size.Width).IsEqualTo(Extent);
        await Assert.That(size.Height).IsEqualTo(Extent);
        await Assert.That(progressPixel).IsEqualTo(SKColors.White);
        await Assert.That(sliderPixel).IsEqualTo(SKColors.White);
    }

    /// <summary>Fills only the completed horizontal portion.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task HorizontalProgressFillsCompletedFraction()
    {
        const int Width = 100;
        const int Height = 20;
        const int Value = 50;
        const int FilledPixel = 25;
        const int EmptyPixel = 75;
        const int Center = 10;
        var progress = new System.Windows.Controls.ProgressBar { Value = Value, Foreground = System.Windows.Media.Brushes.Black, Background = System.Windows.Media.Brushes.White };
        Layout(progress, Width, Height);
        using var bitmap = new SKBitmap(Width, Height);
        using var canvas = new SKCanvas(bitmap);
        new SkiaVisualRenderer().Render(progress, canvas);
        await Assert.That(bitmap.GetPixel(FilledPixel, Center)).IsEqualTo(SKColors.Black);
        await Assert.That(bitmap.GetPixel(EmptyPixel, Center)).IsEqualTo(SKColors.White);
        await Assert.That(progress.Maximum).IsEqualTo(Width);
    }

    /// <summary>Fills vertical progress from the bottom and renders a slider thumb.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task VerticalProgressAndSliderUseEffectiveValue()
    {
        const int Extent = 100;
        const int CrossExtent = 20;
        const int ProgressValue = 25;
        const int CrossCenter = 10;
        const int FilledPixel = 90;
        const int SliderValue = 5;
        const int ThumbPixel = 50;
        const int ThumbRow = 3;
        var progress = new System.Windows.Controls.ProgressBar { Value = ProgressValue, Orientation = System.Windows.Controls.Orientation.Vertical };
        Layout(progress, CrossExtent, Extent);
        using var bitmap = new SKBitmap(Extent, Extent);
        using var canvas = new SKCanvas(bitmap);
        canvas.Clear(SKColors.White);
        var renderer = new SkiaVisualRenderer();
        renderer.Render(progress, canvas);
        var bottom = bitmap.GetPixel(CrossCenter, FilledPixel);
        var top = bitmap.GetPixel(CrossCenter, CrossExtent);
        canvas.Clear(SKColors.White);
        var slider = new System.Windows.Controls.Slider { Value = SliderValue };
        Layout(slider, Extent, CrossExtent);
        renderer.Render(slider, canvas);
        var thumb = bitmap.GetPixel(ThumbPixel, ThumbRow);
        var outside = bitmap.GetPixel(CrossExtent, ThumbRow);
        await Assert.That(bottom).IsEqualTo(SKColor.Parse("#06B025"));
        await Assert.That(top).IsEqualTo(SKColor.Parse("#E6E6E6"));
        await Assert.That(thumb).IsEqualTo(SKColor.Parse("#F0F0F0"));
        await Assert.That(outside).IsEqualTo(SKColors.White);
    }

    /// <summary>Puts a control in a panel, which gives it the style of the theme, and lays it out.</summary>
    /// <param name="element">The control.</param>
    /// <param name="width">The width.</param>
    /// <param name="height">The height.</param>
    private static void Layout(FrameworkElement element, double width, double height)
    {
        var host = new System.Windows.Controls.StackPanel();
        _ = host.Children.Add(element);
        element.Measure(new(width, height));
        element.Arrange(new(0, 0, width, height));
        element.UpdateLayout();
    }
}
