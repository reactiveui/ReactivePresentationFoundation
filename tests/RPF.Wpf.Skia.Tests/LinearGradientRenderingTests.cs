// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Wpf.Skia.Tests;

/// <summary>Checks linear-gradient raster compatibility on ordinary controls and retained drawings.</summary>
public sealed class LinearGradientRenderingTests
{
    /// <summary>The common surface width.</summary>
    private const int SurfaceWidth = 64;

    /// <summary>The common surface height.</summary>
    private const int SurfaceHeight = 16;

    /// <summary>The center scanline.</summary>
    private const int CenterY = SurfaceHeight / 2;

    /// <summary>The center column.</summary>
    private const int CenterX = SurfaceWidth / 2;

    /// <summary>The inset used to avoid antialiased edges.</summary>
    private const int EdgeInset = 2;

    /// <summary>The first spread sample column.</summary>
    private const int SpreadFirstX = 2;

    /// <summary>The same repeat-phase column in the next tile.</summary>
    private const int RepeatSecondX = 10;

    /// <summary>The reflected matching-phase column.</summary>
    private const int ReflectMirrorX = 13;

    /// <summary>The horizontal gradient extent used by spread checks.</summary>
    private const double GradientExtent = 8;

    /// <summary>The opacity used by the live mutation check.</summary>
    private const double HalfOpacity = 0.5;

    /// <summary>The expected alpha after applying half opacity.</summary>
    private const byte HalfAlpha = 128;

    /// <summary>The minimum channel distance that distinguishes interpolation spaces.</summary>
    private const int InterpolationSeparation = 30;

    /// <summary>The minimum channel separation proving unbounded scRGB values were retained.</summary>
    private const int UnboundedInterpolationSeparation = 100;

    /// <summary>The permitted encoded-channel difference between equivalent render paths.</summary>
    private const int PixelTolerance = 3;

    /// <summary>The maximum red/blue difference at a WPF-interpolated midpoint.</summary>
    private const int MidpointChannelTolerance = 8;

    /// <summary>The live-mutated first-stop offset.</summary>
    private const double MutatedOffset = 0.25;

    /// <summary>The number of retained invalidations caused by the mutation sequence.</summary>
    private const int ExpectedInvalidations = 3;

    /// <summary>Checks one relative brush maps independently to an ordinary control and retained rectangle.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task RelativeBrushMatchesControlAndDrawingVisual()
    {
        var brush = Horizontal(Colors.Red, Colors.Blue);
        var border = new System.Windows.Controls.Border
        {
            Width = SurfaceWidth,
            Height = SurfaceHeight,
            Background = brush,
        };
        border.Measure(new(SurfaceWidth, SurfaceHeight));
        border.Arrange(new(0, 0, SurfaceWidth, SurfaceHeight));
        var visual = Rectangle(brush, new(0, 0, SurfaceWidth, SurfaceHeight));

        using var control = Render(border);
        using var retained = Render(visual);
        var leftControl = control.GetPixel(1, CenterY);
        var rightControl = control.GetPixel(SurfaceWidth - EdgeInset, CenterY);
        var leftRetained = retained.GetPixel(1, CenterY);
        var rightRetained = retained.GetPixel(SurfaceWidth - EdgeInset, CenterY);

        await Assert.That(leftControl.Red).IsGreaterThan(leftControl.Blue);
        await Assert.That(rightControl.Blue).IsGreaterThan(rightControl.Red);
        await Assert.That(ChannelDistance(leftControl, leftRetained)).IsLessThanOrEqualTo(PixelTolerance);
        await Assert.That(ChannelDistance(rightControl, rightRetained)).IsLessThanOrEqualTo(PixelTolerance);
    }

    /// <summary>Checks absolute repeat and reflect modes extend a short gradient axis.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task AbsoluteSpreadModesRepeatAndReflect()
    {
        var brush = Horizontal(Colors.Red, Colors.Blue);
        brush.MappingMode = BrushMappingMode.Absolute;
        brush.EndPoint = new(GradientExtent, 0);
        brush.SpreadMethod = GradientSpreadMethod.Repeat;
        var visual = Rectangle(brush, new(0, 0, SurfaceWidth, SurfaceHeight));

        using var repeated = Render(visual);
        var repeatFirst = repeated.GetPixel(SpreadFirstX, CenterY);
        var repeatSecond = repeated.GetPixel(RepeatSecondX, CenterY);
        brush.SpreadMethod = GradientSpreadMethod.Reflect;
        using var reflected = Render(visual);
        var reflectFirst = reflected.GetPixel(SpreadFirstX, CenterY);
        var reflectMirror = reflected.GetPixel(ReflectMirrorX, CenterY);

        await Assert.That(ChannelDistance(repeatFirst, repeatSecond)).IsLessThanOrEqualTo(PixelTolerance);
        await Assert.That(ChannelDistance(reflectFirst, reflectMirror)).IsLessThanOrEqualTo(PixelTolerance);
    }

    /// <summary>Checks sRGB and scRGB modes produce materially different midpoint luminance.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task InterpolationModeChangesMidpointLuminance()
    {
        var brush = Horizontal(Colors.Black, Colors.White);
        var visual = Rectangle(brush, new(0, 0, SurfaceWidth, SurfaceHeight));
        using var srgb = Render(visual);
        var srgbMidpoint = srgb.GetPixel(CenterX, CenterY);
        brush.ColorInterpolationMode = ColorInterpolationMode.ScRgbLinearInterpolation;
        using var linear = Render(visual);
        var linearMidpoint = linear.GetPixel(CenterX, CenterY);

        await Assert.That(linearMidpoint.Red - srgbMidpoint.Red).IsGreaterThan(InterpolationSeparation);
        await Assert.That(linearMidpoint.Green).IsEqualTo(linearMidpoint.Red);
        await Assert.That(linearMidpoint.Blue).IsEqualTo(linearMidpoint.Red);
    }

    /// <summary>Checks retained nested stop edits repaint current color, offset, mapping, and opacity.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task RetainedGradientReplaysNestedMutations()
    {
        var brush = Horizontal(Colors.Red, Colors.Blue);
        var visual = Rectangle(brush, new(0, 0, SurfaceWidth, SurfaceHeight));
        var invalidations = 0;
        visual.Invalidated += (_, _) => invalidations++;
        using var before = Render(visual);

        brush.GradientStops[0].Color = Colors.Lime;
        brush.GradientStops[0].Offset = MutatedOffset;
        brush.Opacity = HalfOpacity;
        using var after = Render(visual);
        var beforeLeft = before.GetPixel(1, CenterY);
        var afterLeft = after.GetPixel(1, CenterY);

        await Assert.That(invalidations).IsEqualTo(ExpectedInvalidations);
        await Assert.That(beforeLeft.Red).IsGreaterThan(beforeLeft.Green);
        await Assert.That(afterLeft.Green).IsGreaterThan(afterLeft.Red);
        await Assert.That(afterLeft.Alpha).IsEqualTo(HalfAlpha);
    }

    /// <summary>Checks stops beyond the unit interval still determine WPF axis-boundary colors.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task OutOfRangeStopsInterpolateAtAxisBoundary()
    {
        var brush = new LinearGradientBrush(
            new GradientStopCollection([new(Colors.Red, -1), new(Colors.Blue, 1)]),
            new(0, 0),
            new(1, 0));
        var visual = Rectangle(brush, new(0, 0, SurfaceWidth, SurfaceHeight));

        using var rendered = Render(visual);
        var axisStart = rendered.GetPixel(0, CenterY);
        var axisEnd = rendered.GetPixel(SurfaceWidth - 1, CenterY);

        await Assert.That(Math.Abs(axisStart.Red - axisStart.Blue)).IsLessThanOrEqualTo(MidpointChannelTolerance);
        await Assert.That(axisEnd.Blue).IsGreaterThan(axisEnd.Red);
    }

    /// <summary>Checks scRGB interpolation retains unbounded source channels instead of reconstructing bytes.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ScRgbInterpolationUsesOriginalLinearChannels()
    {
        var brush = new LinearGradientBrush(
            Color.FromScRgb(1, -1, 0, 0),
            Color.FromScRgb(1, 1, 1, 1),
            new(0, 0),
            new(1, 0))
        {
            ColorInterpolationMode = ColorInterpolationMode.ScRgbLinearInterpolation,
        };
        var visual = Rectangle(brush, new(0, 0, SurfaceWidth, SurfaceHeight));

        using var rendered = Render(visual);
        var midpoint = rendered.GetPixel(CenterX, CenterY);

        await Assert.That(midpoint.Green - midpoint.Red).IsGreaterThan(UnboundedInterpolationSeparation);
        await Assert.That(midpoint.Blue).IsEqualTo(midpoint.Green);
    }

    /// <summary>Checks a WPF-null gradient stop collection renders as transparent rather than throwing.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task NullGradientStopsRenderTransparent()
    {
        var brush = Horizontal(Colors.Red, Colors.Blue);
        brush.GradientStops = null!;
        var visual = Rectangle(brush, new(0, 0, SurfaceWidth, SurfaceHeight));

        using var rendered = Render(visual);

        await Assert.That(rendered.GetPixel(CenterX, CenterY).Alpha).IsEqualTo((byte)0);
    }

    /// <summary>Creates a horizontal relative linear gradient.</summary>
    /// <param name="start">The start color.</param>
    /// <param name="end">The end color.</param>
    /// <returns>The gradient brush.</returns>
    private static LinearGradientBrush Horizontal(Color start, Color end) => new(start, end, new(0, 0), new(1, 0));

    /// <summary>Creates one retained rectangle.</summary>
    /// <param name="brush">The retained brush.</param>
    /// <param name="rectangle">The drawing bounds.</param>
    /// <returns>The drawing visual.</returns>
    private static DrawingVisual Rectangle(Brush brush, Rect rectangle)
    {
        var visual = new DrawingVisual();
        using var drawing = visual.RenderOpen();
        drawing.DrawRectangle(brush, null, rectangle);
        return visual;
    }

    /// <summary>Renders a visual into a deterministic transparent bitmap.</summary>
    /// <param name="visual">The visual to render.</param>
    /// <returns>The rendered bitmap.</returns>
    private static SKBitmap Render(Visual visual)
    {
        var bitmap = new SKBitmap(SurfaceWidth, SurfaceHeight);
        using var canvas = new SKCanvas(bitmap);
        canvas.Clear(SKColors.Transparent);
        new SkiaVisualRenderer().Render(visual, canvas);
        return bitmap;
    }

    /// <summary>Returns the largest encoded-channel difference between two pixels.</summary>
    /// <param name="left">The first pixel.</param>
    /// <param name="right">The second pixel.</param>
    /// <returns>The maximum channel distance.</returns>
    private static int ChannelDistance(SKColor left, SKColor right) => Math.Max(
        Math.Max(Math.Abs(left.Red - right.Red), Math.Abs(left.Green - right.Green)),
        Math.Max(Math.Abs(left.Blue - right.Blue), Math.Abs(left.Alpha - right.Alpha)));
}
