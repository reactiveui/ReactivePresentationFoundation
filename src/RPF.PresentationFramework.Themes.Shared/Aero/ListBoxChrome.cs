// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/Themes/PresentationFramework.Aero/Microsoft/Windows/Themes/ListBoxChrome.cs.
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace Microsoft.Windows.Themes;

#nullable disable annotations

/// <summary>Draws the Aero frame of list boxes and text boxes: background, border and the hover, focus and disabled overlays.</summary>
/// <remarks>State changes are drawn immediately, which is what WPF does when client area animation is unavailable.</remarks>
public sealed class ListBoxChrome : Decorator
{
    /// <summary>Identifies the background dependency property.</summary>
    public static readonly DependencyProperty BackgroundProperty = Control.BackgroundProperty.AddOwner(
        typeof(ListBoxChrome),
        new FrameworkPropertyMetadata(null, FrameworkPropertyMetadataOptions.AffectsRender));

    /// <summary>Identifies the border brush dependency property.</summary>
    public static readonly DependencyProperty BorderBrushProperty = Border.BorderBrushProperty.AddOwner(
        typeof(ListBoxChrome),
        new FrameworkPropertyMetadata(null, FrameworkPropertyMetadataOptions.AffectsRender));

    /// <summary>Identifies the border thickness dependency property.</summary>
    public static readonly DependencyProperty BorderThicknessProperty = Border.BorderThicknessProperty.AddOwner(
        typeof(ListBoxChrome),
        new FrameworkPropertyMetadata(new Thickness(LineThickness), FrameworkPropertyMetadataOptions.AffectsRender));

    /// <summary>Identifies the render mouse over dependency property.</summary>
    public static readonly DependencyProperty RenderMouseOverProperty = DependencyProperty.Register(
        nameof(RenderMouseOver),
        typeof(bool),
        typeof(ListBoxChrome),
        new FrameworkPropertyMetadata(false, FrameworkPropertyMetadataOptions.AffectsRender));

    /// <summary>Identifies the render focused dependency property.</summary>
    public static readonly DependencyProperty RenderFocusedProperty = DependencyProperty.Register(
        nameof(RenderFocused),
        typeof(bool),
        typeof(ListBoxChrome),
        new FrameworkPropertyMetadata(false, FrameworkPropertyMetadataOptions.AffectsRender));

    /// <summary>The thickness of the default border, of the inner line and of the overlay pens.</summary>
    private const double LineThickness = 1;

    /// <summary>The inner line taken from both sides of a dimension.</summary>
    private const double InnerLineBoth = 2;

    /// <summary>The offset that centers a one pixel line on a pixel.</summary>
    private const double HalfLine = 0.5;

    /// <summary>The tolerance used when comparing thicknesses.</summary>
    private const double Tolerance = 1e-9;

    /// <summary>The height over which the hover and focus border gradients run.</summary>
    private const double OverlayGradientHeight = 20;

    /// <summary>The offset at which the dark top edge of an overlay gradient ends.</summary>
    private const double EdgeEnd = 0.05;

    /// <summary>The offset at which the light part of an overlay gradient begins.</summary>
    private const double LightStart = 0.07;

    /// <summary>The overlay drawn over the background while the element is disabled.</summary>
    private static readonly Brush DisabledBackgroundOverlay = CreateSolid(Color.FromRgb(0xF4, 0xF4, 0xF4));

    /// <summary>The border drawn while the element is disabled.</summary>
    private static readonly Pen DisabledBorderOverlay = CreatePen(CreateSolid(Color.FromRgb(0xAD, 0xB2, 0xB5)));

    /// <summary>The border drawn while the pointer is over the element.</summary>
    private static readonly Pen HoverBorderOverlay = CreatePen(CreateOverlayGradient(
        Color.FromRgb(0x57, 0x94, 0xBF),
        Color.FromRgb(0xB7, 0xD5, 0xEA),
        Color.FromRgb(0xC7, 0xE2, 0xF1)));

    /// <summary>The border drawn while the element has keyboard focus.</summary>
    private static readonly Pen FocusedBorderOverlay = CreatePen(CreateOverlayGradient(
        Color.FromRgb(0x3D, 0x7B, 0xAD),
        Color.FromRgb(0xA4, 0xC9, 0xE3),
        Color.FromRgb(0xB7, 0xD9, 0xED)));

    /// <summary>Stores the border brush the cached pen was created for.</summary>
    private Brush _borderPenSource;

    /// <summary>Stores the pen created for the current border brush.</summary>
    private Pen _borderPen;

    /// <summary>Initializes static members of the <see cref="ListBoxChrome"/> class.</summary>
    static ListBoxChrome() =>
        IsEnabledProperty.OverrideMetadata(typeof(ListBoxChrome), new FrameworkPropertyMetadata(true, FrameworkPropertyMetadataOptions.AffectsRender));

    /// <summary>Gets or sets the brush that fills the element.</summary>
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

    /// <summary>Gets or sets the thickness of the border.</summary>
    public Thickness BorderThickness
    {
        get => (Thickness)GetValue(BorderThicknessProperty);
        set => SetValue(BorderThicknessProperty, value);
    }

    /// <summary>Gets or sets a value indicating whether the element is drawn with the pointer over it.</summary>
    public bool RenderMouseOver
    {
        get => (bool)GetValue(RenderMouseOverProperty);
        set => SetValue(RenderMouseOverProperty, value);
    }

    /// <summary>Gets or sets a value indicating whether the element is drawn with keyboard focus.</summary>
    public bool RenderFocused
    {
        get => (bool)GetValue(RenderFocusedProperty);
        set => SetValue(RenderFocusedProperty, value);
    }

    /// <inheritdoc/>
    protected override Size MeasureOverride(Size constraint)
    {
        var (frameWidth, frameHeight) = FrameSize(BorderThickness);
        if (Child is not { } child)
        {
            return new(Math.Min(frameWidth, constraint.Width), Math.Min(frameHeight, constraint.Height));
        }

        // The frame is only subtracted from a dimension that has room for it.
        var fitsWidth = constraint.Width >= frameWidth;
        var fitsHeight = constraint.Height >= frameHeight;
        child.Measure(new(fitsWidth ? constraint.Width - frameWidth : 0, fitsHeight ? constraint.Height - frameHeight : 0));
        var desired = child.DesiredSize;
        return new(desired.Width + (fitsWidth ? frameWidth : 0), desired.Height + (fitsHeight ? frameHeight : 0));
    }

    /// <inheritdoc/>
    protected override Size ArrangeOverride(Size arrangeSize)
    {
        var border = BorderThickness;
        var (frameWidth, frameHeight) = FrameSize(border);
        var hasFrame = frameWidth > 0 || frameHeight > 0;
        var slot = arrangeSize.Width > frameWidth && arrangeSize.Height > frameHeight
            ? new Rect(border.Left + (hasFrame ? LineThickness : 0), border.Top + (hasFrame ? LineThickness : 0), arrangeSize.Width - frameWidth, arrangeSize.Height - frameHeight)
            : default;
        Child?.Arrange(slot);
        return arrangeSize;
    }

    /// <inheritdoc/>
    protected override void OnRender(DrawingContext drawingContext)
    {
        ArgumentNullException.ThrowIfNull(drawingContext);
        var bounds = new Rect(0, 0, ActualWidth, ActualHeight);
        var border = BorderThickness;
        var borderWidth = border.Left + border.Right;
        var borderHeight = border.Top + border.Bottom;
        var hasBorder = borderWidth > 0 || borderHeight > 0;
        DrawBackground(drawingContext, bounds, border, hasBorder ? LineThickness : 0);
        if (!hasBorder || bounds.Width < borderWidth || bounds.Height < borderHeight)
        {
            return;
        }

        if (!IsUniformLine(border))
        {
            if (BorderBrush is { } fill)
            {
                drawingContext.DrawGeometry(fill, null, CreateBorderGeometry(border, bounds));
            }

            return;
        }

        var rect = new Rect(bounds.Left + HalfLine, bounds.Top + HalfLine, bounds.Width - LineThickness, bounds.Height - LineThickness);
        DrawOutline(drawingContext, GetBorderPen(), rect);
        DrawOutline(drawingContext, GetBorderOverlay(), rect);
    }

    /// <summary>Gets the space the border and its inner line take from each dimension.</summary>
    /// <param name="border">The border thickness.</param>
    /// <returns>The horizontal and vertical frame sizes.</returns>
    private static (double Width, double Height) FrameSize(Thickness border)
    {
        var width = border.Left + border.Right;
        var height = border.Top + border.Bottom;
        return width > 0 || height > 0 ? (width + InnerLineBoth, height + InnerLineBoth) : (width, height);
    }

    /// <summary>Determines whether every side of a border is one pixel thick.</summary>
    /// <param name="border">The border thickness.</param>
    /// <returns><see langword="true"/> when the border is a uniform one pixel line; otherwise, <see langword="false"/>.</returns>
    private static bool IsUniformLine(Thickness border) =>
        IsLine(border.Left) && IsLine(border.Right) && IsLine(border.Top) && IsLine(border.Bottom);

    /// <summary>Determines whether a side is one pixel thick.</summary>
    /// <param name="side">The thickness of the side.</param>
    /// <returns><see langword="true"/> when the side is one pixel thick; otherwise, <see langword="false"/>.</returns>
    private static bool IsLine(double side) => Math.Abs(side - LineThickness) < Tolerance;

    /// <summary>Creates the ring between the outer bounds and the bounds inset by the border thickness.</summary>
    /// <param name="thickness">The border thickness.</param>
    /// <param name="bounds">The outer bounds.</param>
    /// <returns>The border geometry.</returns>
    private static PathGeometry CreateBorderGeometry(Thickness thickness, Rect bounds)
    {
        var geometry = new PathGeometry();
        geometry.Figures.Add(CreateRectangleFigure(bounds.Left, bounds.Top, bounds.Right, bounds.Bottom));
        geometry.Figures.Add(CreateRectangleFigure(bounds.Left + thickness.Left, bounds.Top + thickness.Top, bounds.Right - thickness.Right, bounds.Bottom - thickness.Bottom));
        return geometry;
    }

    /// <summary>Creates a closed, unstroked rectangular figure.</summary>
    /// <param name="left">The left edge.</param>
    /// <param name="top">The top edge.</param>
    /// <param name="right">The right edge.</param>
    /// <param name="bottom">The bottom edge.</param>
    /// <returns>The figure.</returns>
    private static PathFigure CreateRectangleFigure(double left, double top, double right, double bottom)
    {
        var figure = new PathFigure { StartPoint = new(left, top), IsClosed = true };
        figure.Segments.Add(new LineSegment(new(left, bottom), false));
        figure.Segments.Add(new LineSegment(new(right, bottom), false));
        figure.Segments.Add(new LineSegment(new(right, top), false));
        return figure;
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

    /// <summary>Creates the frozen gradient of a hover or focus border: a dark top edge over a light body.</summary>
    /// <param name="edge">The color of the top edge.</param>
    /// <param name="light">The color just below the top edge.</param>
    /// <param name="bottom">The color at the bottom.</param>
    /// <returns>The frozen brush.</returns>
    private static LinearGradientBrush CreateOverlayGradient(Color edge, Color light, Color bottom)
    {
        var brush = new LinearGradientBrush { StartPoint = new(0, 0), EndPoint = new(0, OverlayGradientHeight), MappingMode = BrushMappingMode.Absolute };
        brush.GradientStops.Add(new(edge, EdgeEnd));
        brush.GradientStops.Add(new(light, LightStart));
        brush.GradientStops.Add(new(bottom, 1));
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

    /// <summary>Draws a slightly rounded outline with a pen, when there is one.</summary>
    /// <param name="drawingContext">The drawing context.</param>
    /// <param name="pen">The pen, or null to draw nothing.</param>
    /// <param name="rect">The outline rectangle.</param>
    private static void DrawOutline(DrawingContext drawingContext, Pen pen, Rect rect)
    {
        if (pen is null)
        {
            return;
        }

        drawingContext.DrawRoundedRectangle(null, pen, rect, LineThickness, LineThickness);
    }

    /// <summary>Draws the background inside the border and, while disabled, the disabled overlay inside the inner line.</summary>
    /// <param name="drawingContext">The drawing context.</param>
    /// <param name="bounds">The bounds of the element.</param>
    /// <param name="border">The border thickness.</param>
    /// <param name="innerLine">The thickness of the inner line, which is zero when there is no border.</param>
    private void DrawBackground(DrawingContext drawingContext, Rect bounds, Thickness border, double innerLine)
    {
        var width = bounds.Width - border.Left - border.Right;
        var height = bounds.Height - border.Top - border.Bottom;
        if (width <= 0 || height <= 0)
        {
            return;
        }

        if (Background is { } fill)
        {
            drawingContext.DrawRectangle(fill, null, new(bounds.Left + border.Left, bounds.Top + border.Top, width, height));
        }

        var innerBoth = innerLine + innerLine;
        if (IsEnabled || width <= innerBoth || height <= innerBoth)
        {
            return;
        }

        var inner = new Rect(bounds.Left + border.Left + innerLine, bounds.Top + border.Top + innerLine, width - innerBoth, height - innerBoth);
        drawingContext.DrawRoundedRectangle(DisabledBackgroundOverlay, null, inner, LineThickness, LineThickness);
    }

    /// <summary>Gets the border overlay of the current state.</summary>
    /// <returns>The overlay pen, or null in the normal state.</returns>
    private Pen GetBorderOverlay()
    {
        if (!IsEnabled)
        {
            return DisabledBorderOverlay;
        }

        if (RenderFocused)
        {
            return FocusedBorderOverlay;
        }

        return RenderMouseOver ? HoverBorderOverlay : null;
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
