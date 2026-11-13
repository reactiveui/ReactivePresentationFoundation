// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/Themes/PresentationFramework.Aero/Microsoft/Windows/Themes/ButtonChrome.cs.
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace Microsoft.Windows.Themes;

#nullable disable annotations

/// <summary>Draws the Aero button frame: background, state overlays, border and inner highlight.</summary>
/// <remarks>State changes are drawn immediately, which is what WPF does when client area animation is unavailable.</remarks>
public sealed class ButtonChrome : Decorator
{
    /// <summary>Identifies the background dependency property.</summary>
    public static readonly DependencyProperty BackgroundProperty = Control.BackgroundProperty.AddOwner(
        typeof(ButtonChrome),
        new FrameworkPropertyMetadata(null, FrameworkPropertyMetadataOptions.AffectsRender));

    /// <summary>Identifies the border brush dependency property.</summary>
    public static readonly DependencyProperty BorderBrushProperty = Border.BorderBrushProperty.AddOwner(
        typeof(ButtonChrome),
        new FrameworkPropertyMetadata(null, FrameworkPropertyMetadataOptions.AffectsRender));

    /// <summary>Identifies the render defaulted dependency property.</summary>
    public static readonly DependencyProperty RenderDefaultedProperty = DependencyProperty.Register(
        nameof(RenderDefaulted),
        typeof(bool),
        typeof(ButtonChrome),
        new FrameworkPropertyMetadata(false, FrameworkPropertyMetadataOptions.AffectsRender));

    /// <summary>Identifies the render mouse over dependency property.</summary>
    public static readonly DependencyProperty RenderMouseOverProperty = DependencyProperty.Register(
        nameof(RenderMouseOver),
        typeof(bool),
        typeof(ButtonChrome),
        new FrameworkPropertyMetadata(false, FrameworkPropertyMetadataOptions.AffectsRender));

    /// <summary>Identifies the render pressed dependency property.</summary>
    public static readonly DependencyProperty RenderPressedProperty = DependencyProperty.Register(
        nameof(RenderPressed),
        typeof(bool),
        typeof(ButtonChrome),
        new FrameworkPropertyMetadata(false, FrameworkPropertyMetadataOptions.AffectsRender));

    /// <summary>Identifies the round corners dependency property.</summary>
    public static readonly DependencyProperty RoundCornersProperty = DependencyProperty.Register(
        nameof(RoundCorners),
        typeof(bool),
        typeof(ButtonChrome),
        new FrameworkPropertyMetadata(true, FrameworkPropertyMetadataOptions.AffectsRender));

    /// <summary>The space the frame takes from each dimension of its child.</summary>
    private const double FrameSize = 4;

    /// <summary>The smallest size at which the border is drawn.</summary>
    private const double MinimumBorderSize = 5;

    /// <summary>The thickness of the border and of the inner highlight.</summary>
    private const double LineThickness = 1;

    /// <summary>The offset that centers a one pixel line on a pixel.</summary>
    private const double HalfLine = 0.5;

    /// <summary>The width of the pressed drop shadows and of both border lines together.</summary>
    private const double ShadowSize = 2;

    /// <summary>The corner radius of the border.</summary>
    private const double BorderRadius = 2.75;

    /// <summary>The corner radius of the inner highlight.</summary>
    private const double InnerRadius = 1.75;

    /// <summary>The inset of the inner highlight from the outer edge.</summary>
    private const double InnerInset = 1.5;

    /// <summary>The inner highlight inset taken from both sides of a dimension.</summary>
    private const double InnerInsetBoth = InnerInset + InnerInset;

    /// <summary>The distance of an arc end from the edge when only the right corners are round.</summary>
    private const double ArcInset = 2.5;

    /// <summary>The offset of the middle gradient stops.</summary>
    private const double Middle = 0.5;

    /// <summary>The overlay drawn over the background while the pointer is over the button.</summary>
    private static readonly Brush HoverBackgroundOverlay = CreateVerticalGradient(
        (Color.FromRgb(0xEA, 0xF6, 0xFD), 0),
        (Color.FromRgb(0xD9, 0xF0, 0xFC), Middle),
        (Color.FromRgb(0xBE, 0xE6, 0xFD), Middle),
        (Color.FromRgb(0xA7, 0xD9, 0xF5), 1));

    /// <summary>The overlay drawn over the background while the button is pressed.</summary>
    private static readonly Brush PressedBackgroundOverlay = CreateVerticalGradient(
        (Color.FromRgb(0xC2, 0xE4, 0xF6), Middle),
        (Color.FromRgb(0xAB, 0xDA, 0xF3), Middle),
        (Color.FromRgb(0x90, 0xCB, 0xEB), 1));

    /// <summary>The overlay drawn over the background while the button is disabled.</summary>
    private static readonly Brush DisabledBackgroundOverlay = CreateSolid(Color.FromRgb(0xF4, 0xF4, 0xF4));

    /// <summary>The border drawn while the pointer is over the button.</summary>
    private static readonly Pen HoverBorderOverlay = CreatePen(CreateSolid(Color.FromRgb(0x3C, 0x7F, 0xB1)));

    /// <summary>The border drawn while the button is pressed.</summary>
    private static readonly Pen PressedBorderOverlay = CreatePen(CreateSolid(Color.FromRgb(0x2C, 0x62, 0x8B)));

    /// <summary>The border drawn while the button is disabled.</summary>
    private static readonly Pen DisabledBorderOverlay = CreatePen(CreateSolid(Color.FromRgb(0xAD, 0xB2, 0xB5)));

    /// <summary>The inner highlight of a button that is neither pressed nor the default button.</summary>
    private static readonly Pen NormalInnerBorder = CreatePen(CreateVerticalGradient(
        (Color.FromArgb(0xFA, 0xFF, 0xFF, 0xFF), 0),
        (Color.FromArgb(0x85, 0xFF, 0xFF, 0xFF), 1)));

    /// <summary>The inner highlight of the default button.</summary>
    private static readonly Pen DefaultedInnerBorder = CreatePen(CreateSolid(Color.FromArgb(0xF9, 0x00, 0xCC, 0xFF)));

    /// <summary>The shadow drawn along the left edge while the button is pressed.</summary>
    private static readonly Brush PressedLeftDropShadow = CreateShadow(new(1, 0));

    /// <summary>The shadow drawn along the top edge while the button is pressed.</summary>
    private static readonly Brush PressedTopDropShadow = CreateShadow(new(0, 1));

    /// <summary>Stores the border brush the cached pen was created for.</summary>
    private Brush _borderPenSource;

    /// <summary>Stores the pen created for the current border brush.</summary>
    private Pen _borderPen;

    /// <summary>Initializes static members of the <see cref="ButtonChrome"/> class.</summary>
    static ButtonChrome() =>
        IsEnabledProperty.OverrideMetadata(typeof(ButtonChrome), new FrameworkPropertyMetadata(true, FrameworkPropertyMetadataOptions.AffectsRender));

    /// <summary>Gets or sets the brush that fills the button.</summary>
    public Brush Background
    {
        get => (Brush)GetValue(BackgroundProperty);
        set => SetValue(BackgroundProperty, value);
    }

    /// <summary>Gets or sets the brush that draws the border.</summary>
    public Brush BorderBrush
    {
        get => (Brush)GetValue(BorderBrushProperty);
        set => SetValue(BorderBrushProperty, value);
    }

    /// <summary>Gets or sets a value indicating whether the button is drawn as the default button.</summary>
    public bool RenderDefaulted
    {
        get => (bool)GetValue(RenderDefaultedProperty);
        set => SetValue(RenderDefaultedProperty, value);
    }

    /// <summary>Gets or sets a value indicating whether the button is drawn with the pointer over it.</summary>
    public bool RenderMouseOver
    {
        get => (bool)GetValue(RenderMouseOverProperty);
        set => SetValue(RenderMouseOverProperty, value);
    }

    /// <summary>Gets or sets a value indicating whether the button is drawn pressed.</summary>
    public bool RenderPressed
    {
        get => (bool)GetValue(RenderPressedProperty);
        set => SetValue(RenderPressedProperty, value);
    }

    /// <summary>Gets or sets a value indicating whether the left corners are round as well as the right ones.</summary>
    public bool RoundCorners
    {
        get => (bool)GetValue(RoundCornersProperty);
        set => SetValue(RoundCornersProperty, value);
    }

    /// <inheritdoc/>
    protected override Size MeasureOverride(Size constraint)
    {
        if (Child is not { } child)
        {
            return new(Math.Min(FrameSize, constraint.Width), Math.Min(FrameSize, constraint.Height));
        }

        // The frame is only subtracted from a dimension that has room for it.
        var widthFrame = constraint.Width < FrameSize ? 0 : FrameSize;
        var heightFrame = constraint.Height < FrameSize ? 0 : FrameSize;
        child.Measure(new(widthFrame > 0 ? constraint.Width - FrameSize : 0, heightFrame > 0 ? constraint.Height - FrameSize : 0));
        var desired = child.DesiredSize;
        return new(desired.Width + widthFrame, desired.Height + heightFrame);
    }

    /// <inheritdoc/>
    protected override Size ArrangeOverride(Size arrangeSize)
    {
        var width = Math.Max(0, arrangeSize.Width - FrameSize);
        var height = Math.Max(0, arrangeSize.Height - FrameSize);
        Child?.Arrange(new((arrangeSize.Width - width) * HalfLine, (arrangeSize.Height - height) * HalfLine, width, height));
        return arrangeSize;
    }

    /// <inheritdoc/>
    protected override void OnRender(DrawingContext drawingContext)
    {
        ArgumentNullException.ThrowIfNull(drawingContext);
        var bounds = new Rect(0, 0, ActualWidth, ActualHeight);
        DrawBackground(drawingContext, bounds);
        DrawDropShadows(drawingContext, bounds);
        DrawBorder(drawingContext, bounds);
        DrawInnerBorder(drawingContext, bounds);
    }

    /// <summary>Creates a frozen solid brush.</summary>
    /// <param name="color">The color.</param>
    /// <returns>The frozen brush.</returns>
    private static SolidColorBrush CreateSolid(Color color)
    {
        var brush = new SolidColorBrush(color);
        brush.Freeze();
        return brush;
    }

    /// <summary>Creates a frozen top-to-bottom gradient.</summary>
    /// <param name="stops">The colors and offsets of the gradient stops.</param>
    /// <returns>The frozen brush.</returns>
    private static LinearGradientBrush CreateVerticalGradient(params ReadOnlySpan<(Color Color, double Offset)> stops)
    {
        var brush = new LinearGradientBrush { StartPoint = new(0, 0), EndPoint = new(0, 1) };
        foreach (var (color, offset) in stops)
        {
            brush.GradientStops.Add(new(color, offset));
        }

        brush.Freeze();
        return brush;
    }

    /// <summary>Creates the frozen gradient of a pressed drop shadow, which fades out toward the given end.</summary>
    /// <param name="end">The relative end point of the gradient.</param>
    /// <returns>The frozen brush.</returns>
    private static LinearGradientBrush CreateShadow(Point end)
    {
        const byte ShadowAlpha = 0x80;
        const byte ShadowChannel = 0x33;
        var brush = new LinearGradientBrush { StartPoint = new(0, 0), EndPoint = end };
        brush.GradientStops.Add(new(Color.FromArgb(ShadowAlpha, ShadowChannel, ShadowChannel, ShadowChannel), 0));
        brush.GradientStops.Add(new(Color.FromArgb(0, ShadowChannel, ShadowChannel, ShadowChannel), 1));
        brush.Freeze();
        return brush;
    }

    /// <summary>Creates a frozen one pixel pen.</summary>
    /// <param name="brush">The brush of the pen.</param>
    /// <returns>The frozen pen, or the unfrozen pen when the brush cannot be frozen.</returns>
    private static Pen CreatePen(Brush brush)
    {
        var pen = new Pen(brush, LineThickness);
        if (pen.CanFreeze)
        {
            pen.Freeze();
        }

        return pen;
    }

    /// <summary>Creates the border outline whose left corners are square and whose right corners are round.</summary>
    /// <param name="bounds">The bounds of the button.</param>
    /// <returns>The outline.</returns>
    private static PathGeometry CreateSquareLeftOutline(Rect bounds)
    {
        var figure = new PathFigure { StartPoint = new(HalfLine, HalfLine), IsClosed = true };
        var arc = new Size(ShadowSize, ShadowSize);
        figure.Segments.Add(new LineSegment(new(HalfLine, bounds.Bottom - HalfLine), true));
        figure.Segments.Add(new LineSegment(new(bounds.Right - ArcInset, bounds.Bottom - HalfLine), true));
        figure.Segments.Add(new ArcSegment(new(bounds.Right - HalfLine, bounds.Bottom - ArcInset), arc, 0, false, SweepDirection.Counterclockwise, true));
        figure.Segments.Add(new LineSegment(new(bounds.Right - HalfLine, bounds.Top + ArcInset), true));
        figure.Segments.Add(new ArcSegment(new(bounds.Right - ArcInset, bounds.Top + HalfLine), arc, 0, false, SweepDirection.Counterclockwise, true));
        var geometry = new PathGeometry();
        geometry.Figures.Add(figure);
        return geometry;
    }

    /// <summary>Draws a rounded outline with a pen, when there is one.</summary>
    /// <param name="drawingContext">The drawing context.</param>
    /// <param name="pen">The pen, or null to draw nothing.</param>
    /// <param name="rect">The outline rectangle.</param>
    private static void DrawRoundOutline(DrawingContext drawingContext, Pen pen, Rect rect)
    {
        if (pen is null)
        {
            return;
        }

        drawingContext.DrawRoundedRectangle(null, pen, rect, BorderRadius, BorderRadius);
    }

    /// <summary>Draws an outline geometry with a pen, when there is one.</summary>
    /// <param name="drawingContext">The drawing context.</param>
    /// <param name="pen">The pen, or null to draw nothing.</param>
    /// <param name="outline">The outline.</param>
    private static void DrawOutline(DrawingContext drawingContext, Pen pen, Geometry outline)
    {
        if (pen is null)
        {
            return;
        }

        drawingContext.DrawGeometry(null, pen, outline);
    }

    /// <summary>Gets the background overlay of the current state.</summary>
    /// <returns>The overlay, or null in the normal state.</returns>
    private Brush GetBackgroundOverlay()
    {
        if (!IsEnabled)
        {
            return DisabledBackgroundOverlay;
        }

        if (RenderPressed)
        {
            return PressedBackgroundOverlay;
        }

        return RenderMouseOver ? HoverBackgroundOverlay : null;
    }

    /// <summary>Gets the border overlay of the current state.</summary>
    /// <returns>The overlay pen, or null when the state has none.</returns>
    private Pen GetBorderOverlay()
    {
        if (!IsEnabled)
        {
            return RoundCorners ? DisabledBorderOverlay : null;
        }

        if (RenderPressed)
        {
            return PressedBorderOverlay;
        }

        return RenderMouseOver ? HoverBorderOverlay : null;
    }

    /// <summary>Gets the inner highlight of the current state.</summary>
    /// <param name="enabled">Whether the button is enabled.</param>
    /// <returns>The highlight pen, or null while the button is pressed.</returns>
    private Pen GetInnerBorder(bool enabled)
    {
        if (!enabled)
        {
            return NormalInnerBorder;
        }

        if (RenderPressed)
        {
            return null;
        }

        return RenderDefaulted ? DefaultedInnerBorder : NormalInnerBorder;
    }

    /// <summary>Draws the background and the overlay of the current state.</summary>
    /// <param name="drawingContext">The drawing context.</param>
    /// <param name="bounds">The bounds of the button.</param>
    private void DrawBackground(DrawingContext drawingContext, Rect bounds)
    {
        if ((!IsEnabled && !RoundCorners) || bounds.Width <= FrameSize || bounds.Height <= FrameSize)
        {
            return;
        }

        var area = new Rect(bounds.Left + LineThickness, bounds.Top + LineThickness, bounds.Width - ShadowSize, bounds.Height - ShadowSize);
        if (Background is { } fill)
        {
            drawingContext.DrawRectangle(fill, null, area);
        }

        var overlay = GetBackgroundOverlay();
        if (overlay is null)
        {
            return;
        }

        drawingContext.DrawRectangle(overlay, null, area);
    }

    /// <summary>Draws the shadows along the left and top edges of a pressed button.</summary>
    /// <param name="drawingContext">The drawing context.</param>
    /// <param name="bounds">The bounds of the button.</param>
    private void DrawDropShadows(DrawingContext drawingContext, Rect bounds)
    {
        if (!IsEnabled || !RenderPressed || bounds.Width <= FrameSize || bounds.Height <= FrameSize)
        {
            return;
        }

        drawingContext.DrawRectangle(PressedLeftDropShadow, null, new(LineThickness, LineThickness, ShadowSize, bounds.Bottom - ShadowSize));
        drawingContext.DrawRectangle(PressedTopDropShadow, null, new(LineThickness, LineThickness, bounds.Right - ShadowSize, ShadowSize));
    }

    /// <summary>Draws the border and the border overlay of the current state.</summary>
    /// <param name="drawingContext">The drawing context.</param>
    /// <param name="bounds">The bounds of the button.</param>
    private void DrawBorder(DrawingContext drawingContext, Rect bounds)
    {
        if (bounds.Width < MinimumBorderSize || bounds.Height < MinimumBorderSize)
        {
            return;
        }

        var pen = IsEnabled ? GetBorderPen() : null;
        var overlay = GetBorderOverlay();
        if (pen is null && overlay is null)
        {
            return;
        }

        if (RoundCorners)
        {
            var rect = new Rect(bounds.Left + HalfLine, bounds.Top + HalfLine, bounds.Width - LineThickness, bounds.Height - LineThickness);
            DrawRoundOutline(drawingContext, pen, rect);
            DrawRoundOutline(drawingContext, overlay, rect);
            return;
        }

        var outline = CreateSquareLeftOutline(bounds);
        DrawOutline(drawingContext, pen, outline);
        DrawOutline(drawingContext, overlay, outline);
    }

    /// <summary>Draws the highlight just inside the border.</summary>
    /// <param name="drawingContext">The drawing context.</param>
    /// <param name="bounds">The bounds of the button.</param>
    private void DrawInnerBorder(DrawingContext drawingContext, Rect bounds)
    {
        var enabled = IsEnabled;
        if ((!enabled && !RoundCorners) || bounds.Width < FrameSize || bounds.Height < FrameSize)
        {
            return;
        }

        var pen = GetInnerBorder(enabled);
        if (pen is null)
        {
            return;
        }

        drawingContext.DrawRoundedRectangle(null, pen, new(bounds.Left + InnerInset, bounds.Top + InnerInset, bounds.Width - InnerInsetBoth, bounds.Height - InnerInsetBoth), InnerRadius, InnerRadius);
    }

    /// <summary>Gets the pen for the current border brush, reusing the pen while the brush is unchanged.</summary>
    /// <returns>The pen, or null when there is no border brush.</returns>
    private Pen GetBorderPen()
    {
        var border = BorderBrush;
        if (ReferenceEquals(border, _borderPenSource))
        {
            return _borderPen;
        }

        _borderPenSource = border;
        if (border is null)
        {
            return _borderPen = null;
        }

        if (!border.IsFrozen && border.CanFreeze)
        {
            border = border.Clone();
            border.Freeze();
        }

        return _borderPen = CreatePen(border);
    }
}
