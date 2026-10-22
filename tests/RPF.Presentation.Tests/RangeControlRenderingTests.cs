// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace RPF.Presentation.Tests;

/// <summary>Verifies default range-control chrome and explicit brush behavior.</summary>
public sealed class RangeControlRenderingTests
{
    /// <summary>The arranged track extent.</summary>
    private const double Extent = 100;

    /// <summary>The arranged cross-axis extent.</summary>
    private const double CrossExtent = 20;

    /// <summary>The count of track and indicator drawing commands.</summary>
    private const int ChromeCommandCount = 2;

    /// <summary>The combined track border inset.</summary>
    private const double BorderInset = 2;

    /// <summary>The completed fraction in the progress geometry check.</summary>
    private const double CompletedFraction = 0.5;

    /// <summary>The default track color.</summary>
    private const string TrackColor = "#E6E6E6";

    /// <summary>The default progress indicator color.</summary>
    private const string IndicatorColor = "#06B025";

    /// <summary>Default progress draws a green indicator within neutral chrome.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ProgressBarDrawsGreenIndicatorAndNeutralTrack()
    {
        var progress = new ProgressBar { Value = Extent * CompletedFraction };
        progress.Arrange(new(0, 0, Extent, CrossExtent));
        using var drawing = new DrawingRecorder();
        progress.RenderDrawing(drawing);
        await Assert.That(drawing.Commands.Count).IsEqualTo(ChromeCommandCount);
        var track = await RequireType<RectangleDrawCommand>(drawing.Commands[0]);
        var indicator = await RequireType<RectangleDrawCommand>(drawing.Commands[1]);
        var trackBrush = await RequireType<SolidColorBrush>(track.Brush);
        var indicatorBrush = await RequireType<SolidColorBrush>(indicator.Brush);
        var borderBrush = await RequireType<SolidColorBrush>(track.Pen?.Brush);
        await Assert.That(trackBrush.Color).IsEqualTo(Color.Parse(TrackColor));
        await Assert.That(indicatorBrush.Color).IsEqualTo(Color.Parse(IndicatorColor));
        await Assert.That(borderBrush.Color).IsEqualTo(Color.Parse("#BCBCBC"));
        await Assert.That(indicator.Rect).IsEqualTo(new(1, 1, (Extent - BorderInset) * CompletedFraction, CrossExtent - BorderInset));
    }

    /// <summary>Explicit progress brushes remain authoritative and clearing restores defaults.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ProgressBarHonorsExplicitBrushesAndClearing()
    {
        var foreground = Brushes.Red;
        var background = Brushes.White;
        var progress = new ProgressBar { Foreground = foreground, Background = background };
        using var drawing = new DrawingRecorder();
        progress.RenderDrawing(drawing);
        var track = await RequireType<RectangleDrawCommand>(drawing.Commands[0]);
        var indicator = await RequireType<RectangleDrawCommand>(drawing.Commands[1]);
        await Assert.That(track.Brush).IsSameReferenceAs(background);
        await Assert.That(indicator.Brush).IsSameReferenceAs(foreground);
        progress.ClearValue(Control.ForegroundProperty);
        progress.ClearValue(Control.BackgroundProperty);
        var defaultForeground = await RequireType<SolidColorBrush>(progress.Foreground);
        var defaultBackground = await RequireType<SolidColorBrush>(progress.Background);
        await Assert.That(defaultForeground.Color).IsEqualTo(Color.Parse(IndicatorColor));
        await Assert.That(defaultBackground.Color).IsEqualTo(Color.Parse(TrackColor));
    }

    /// <summary>The progress theme default takes precedence over ancestor text foreground.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ProgressBarDefaultRemainsGreenUnderAncestorForeground()
    {
        var progress = new ProgressBar();
        var parent = new ContentControl { Foreground = Brushes.Red, Content = progress };
        parent.Measure(new(Extent, CrossExtent));
        var foreground = await RequireType<SolidColorBrush>(progress.Foreground);
        await Assert.That(foreground.Color).IsEqualTo(Color.Parse(IndicatorColor));
        progress.Foreground = Brushes.White;
        var explicitForeground = await RequireType<SolidColorBrush>(progress.Foreground);
        await Assert.That(explicitForeground.Color).IsEqualTo(Colors.White);
    }

    /// <summary>Slider chrome uses neutral brushes independently of its text foreground.</summary>
    /// <param name="customForeground">Whether an explicit text foreground is supplied.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task SliderDrawsNeutralChrome(bool customForeground)
    {
        var slider = new Slider();
        if (customForeground)
        {
            slider.Foreground = Brushes.Red;
        }

        slider.Arrange(new(0, 0, Extent, CrossExtent));
        using var drawing = new DrawingRecorder();
        slider.RenderDrawing(drawing);
        await Assert.That(drawing.Commands.Count).IsEqualTo(ChromeCommandCount);
        var track = await RequireType<RectangleDrawCommand>(drawing.Commands[0]);
        var thumb = await RequireType<RectangleDrawCommand>(drawing.Commands[1]);
        var trackBrush = await RequireType<SolidColorBrush>(track.Brush);
        var thumbBrush = await RequireType<SolidColorBrush>(thumb.Brush);
        var trackBorder = await RequireType<SolidColorBrush>(track.Pen?.Brush);
        var thumbBorder = await RequireType<SolidColorBrush>(thumb.Pen?.Brush);
        await Assert.That(trackBrush.Color).IsEqualTo(Color.Parse(TrackColor));
        await Assert.That(thumbBrush.Color).IsEqualTo(Color.Parse("#C0C0C0"));
        await Assert.That(trackBorder.Color).IsEqualTo(Color.Parse("#808080"));
        await Assert.That(thumbBorder.Color).IsEqualTo(Color.Parse("#808080"));
    }

    /// <summary>An explicit slider background fills the track, including null transparency.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task SliderHonorsExplicitBackground()
    {
        var background = Brushes.Red;
        var slider = new Slider { Background = background };
        using var drawing = new DrawingRecorder();
        slider.RenderDrawing(drawing);
        var track = await RequireType<RectangleDrawCommand>(drawing.Commands[0]);
        await Assert.That(track.Brush).IsSameReferenceAs(background);
        slider.Background = null;
        using var transparentDrawing = new DrawingRecorder();
        slider.RenderDrawing(transparentDrawing);
        var transparentTrack = await RequireType<RectangleDrawCommand>(transparentDrawing.Commands[0]);
        await Assert.That(transparentTrack.Brush).IsNull();
    }

    /// <summary>A supplied template suppresses the default range-control chrome.</summary>
    /// <param name="isSlider">Whether the control is a slider.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task TemplateSuppressesDefaultChrome(bool isSlider)
    {
        Control control = isSlider ? new Slider() : new ProgressBar();
        control.Template = new ControlTemplate { Factory = static _ => new Border() };
        using var drawing = new DrawingRecorder();
        control.RenderDrawing(drawing);
        await Assert.That(drawing.Commands.Count).IsEqualTo(0);
    }

    /// <summary>Asserts a drawing value's type and returns its non-null instance.</summary>
    /// <typeparam name="T">The expected value type.</typeparam>
    /// <param name="value">The drawing value.</param>
    /// <returns>The verified instance.</returns>
    private static async Task<T> RequireType<T>(object? value)
        where T : class => await Assert.That(value).IsTypeOf<T>() ?? throw new InvalidOperationException("The drawing value must be non-null.");
}
