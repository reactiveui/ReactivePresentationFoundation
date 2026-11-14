// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/Themes/PresentationFramework.Royale/Microsoft/Windows/Themes/ButtonChrome.cs.
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Shapes;

namespace Microsoft.Windows.Themes;

#nullable disable annotations

/// <summary>
/// Draws the Royale look of a button around its child: a rounded fill with soft shades along its edges, a colored ring for the
/// default button and for the button under the pointer, and a rounded border.
/// </summary>
public sealed class ButtonChrome : Decorator
{
    /// <summary>Identifies the <see cref="Fill"/> dependency property.</summary>
    public static readonly DependencyProperty FillProperty = Shape.FillProperty.AddOwner(
        typeof(ButtonChrome),
        new FrameworkPropertyMetadata(null, FrameworkPropertyMetadataOptions.AffectsRender));

    /// <summary>Identifies the <see cref="BorderBrush"/> dependency property.</summary>
    public static readonly DependencyProperty BorderBrushProperty = Border.BorderBrushProperty.AddOwner(
        typeof(ButtonChrome),
        new FrameworkPropertyMetadata(null, FrameworkPropertyMetadataOptions.AffectsRender));

    /// <summary>Identifies the <see cref="RenderDefaulted"/> dependency property.</summary>
    public static readonly DependencyProperty RenderDefaultedProperty = DependencyProperty.Register(
        nameof(RenderDefaulted),
        typeof(bool),
        typeof(ButtonChrome),
        new FrameworkPropertyMetadata(false, FrameworkPropertyMetadataOptions.AffectsRender));

    /// <summary>Identifies the <see cref="RenderMouseOver"/> dependency property.</summary>
    public static readonly DependencyProperty RenderMouseOverProperty = DependencyProperty.Register(
        nameof(RenderMouseOver),
        typeof(bool),
        typeof(ButtonChrome),
        new FrameworkPropertyMetadata(false, FrameworkPropertyMetadataOptions.AffectsRender));

    /// <summary>Identifies the <see cref="RenderPressed"/> dependency property.</summary>
    public static readonly DependencyProperty RenderPressedProperty = DependencyProperty.Register(
        nameof(RenderPressed),
        typeof(bool),
        typeof(ButtonChrome),
        new FrameworkPropertyMetadata(false, FrameworkPropertyMetadataOptions.AffectsRender));

    /// <summary>The space the chrome takes from each dimension of its child: four units on each side.</summary>
    private const double FrameSize = 8;

    /// <summary>Half, which centers the child and the gradients and places a line of one unit on its pixel.</summary>
    private const double Half = 0.5;

    /// <summary>The corner radius of the fill and of the shades.</summary>
    private const double FillRadius = 3;

    /// <summary>The corner radius of the ring and of the border.</summary>
    private const double BorderRadius = 2;

    /// <summary>The smallest size in which more than the fill is drawn; also twice the inset of the shades.</summary>
    private const double MinimumSize = 0.6;

    /// <summary>The inset of the shades from the edge.</summary>
    private const double ShadeInset = 0.3;

    /// <summary>The depth of a shade.</summary>
    private const double ShadeDepth = 6;

    /// <summary>The inset of the middle of the ring from the edge.</summary>
    private const double RingInset = 4.0 / 3.0;

    /// <summary>The thickness of the ring.</summary>
    private const double RingThickness = 2.6666666667;

    /// <summary>The offset at which a pressed shade has faded out.</summary>
    private const double PressedFade = 0.6;

    /// <summary>The border of a disabled button.</summary>
    private static readonly Pen DisabledBorderPen = CreatePen(Solid(Color.FromArgb(0xFF, 0xC6, 0xC5, 0xC9)), 1);

    /// <summary>The ring of the default button.</summary>
    private static readonly Pen DefaultedRing = CreatePen(
        Gradient(
            new(Half, 0),
            new(Half, 1),
            (Color.FromArgb(0xFF, 0xCE, 0xE7, 0xFF), 0),
            (Color.FromArgb(0xFF, 0xBC, 0xD4, 0xF6), 0.3),
            (Color.FromArgb(0xFF, 0x89, 0xAD, 0xE4), 0.97),
            (Color.FromArgb(0xFF, 0x69, 0x82, 0xEE), 1)),
        RingThickness);

    /// <summary>The ring of the button under the pointer.</summary>
    private static readonly Pen HoverRing = CreatePen(
        Gradient(
            new(Half, 0),
            new(Half, 1),
            (Color.FromArgb(0xFF, 0xFF, 0xF0, 0xCF), 0),
            (Color.FromArgb(0xFF, 0xFC, 0xD2, 0x79), 0.03),
            (Color.FromArgb(0xFF, 0xF8, 0xB7, 0x3B), 0.75),
            (Color.FromArgb(0xFF, 0xE5, 0x97, 0x00), 1)),
        RingThickness);

    /// <summary>The shade along the lower edge.</summary>
    private static readonly Brush BottomShade = Gradient(new(Half, 0), new(Half, 1), (Color.FromArgb(0x00, 0xFF, 0xFF, 0xFF), Half), (Color.FromArgb(0x35, 0x59, 0x2F, 0x00), 1));

    /// <summary>The highlight along the lower edge of a pressed button.</summary>
    private static readonly Brush PressedBottomShade =
        Gradient(new(Half, 0), new(Half, 1), (Color.FromArgb(0x00, 0xFF, 0xFF, 0xFF), PressedFade), (Color.FromArgb(0xFF, 0xFF, 0xFF, 0xFF), 1));

    /// <summary>The highlight along the right edge.</summary>
    private static readonly Brush RightShade = Gradient(new(0, Half), new(1, Half), (Color.FromArgb(0x00, 0xFF, 0xFF, 0xFF), Half), (Color.FromArgb(0xFF, 0xFF, 0xFF, 0xFF), 1));

    /// <summary>The shadow along the upper edge of a pressed button.</summary>
    private static readonly Brush PressedTopShade =
        Gradient(new(Half, 1), new(Half, 0), (Color.FromArgb(0xFF, 0x97, 0x8B, 0x72), 1), (Color.FromArgb(0x00, 0xFF, 0xFF, 0xFF), PressedFade));

    /// <summary>The highlight along the left edge.</summary>
    private static readonly Brush LeftShade = Gradient(new(1, Half), new(0, Half), (Color.FromArgb(0xFF, 0xFF, 0xFF, 0xFF), 1), (Color.FromArgb(0x00, 0xFF, 0xFF, 0xFF), Half));

    /// <summary>The shadow along the left edge of a pressed button.</summary>
    private static readonly Brush PressedLeftShade =
        Gradient(new(1, Half), new(0, Half), (Color.FromArgb(0xFF, 0xAA, 0x9D, 0x87), 1), (Color.FromArgb(0x00, 0xFF, 0xFF, 0xFF), PressedFade));

    /// <summary>The fill of a pressed button.</summary>
    private static readonly Brush PressedFill = Gradient(
        new(Half, 1),
        new(Half, 0),
        (Color.FromArgb(0xFF, 0xFF, 0xFF, 0xFF), 0),
        (Color.FromArgb(0xFF, 0xE3, 0xEB, 0xF3), Half),
        (Color.FromArgb(0xFF, 0xD0, 0xDC, 0xEB), Half),
        (Color.FromArgb(0xFF, 0xA6, 0xB8, 0xCF), 1));

    /// <summary>Stores the border brush the cached pen was created for.</summary>
    private Brush _borderPenSource;

    /// <summary>Stores the pen created for the current border brush.</summary>
    private Pen _borderPen;

    /// <summary>Initializes static members of the <see cref="ButtonChrome"/> class: a change of the enabled state draws the chrome again.</summary>
    static ButtonChrome() =>
        IsEnabledProperty.OverrideMetadata(typeof(ButtonChrome), new FrameworkPropertyMetadata(true, FrameworkPropertyMetadataOptions.AffectsRender));

    /// <summary>Gets or sets the fill of a button that is enabled and not pressed.</summary>
    public Brush Fill
    {
        get => (Brush)GetValue(FillProperty);
        set => SetValue(FillProperty, value);
    }

    /// <summary>Gets or sets the brush of the border of an enabled button.</summary>
    public Brush BorderBrush
    {
        get => (Brush)GetValue(BorderBrushProperty);
        set => SetValue(BorderBrushProperty, value);
    }

    /// <summary>Gets or sets a value indicating whether the chrome is drawn as the default button.</summary>
    public bool RenderDefaulted
    {
        get => (bool)GetValue(RenderDefaultedProperty);
        set => SetValue(RenderDefaultedProperty, value);
    }

    /// <summary>Gets or sets a value indicating whether the chrome is drawn as if the pointer were over it.</summary>
    public bool RenderMouseOver
    {
        get => (bool)GetValue(RenderMouseOverProperty);
        set => SetValue(RenderMouseOverProperty, value);
    }

    /// <summary>Gets or sets a value indicating whether the chrome is drawn pressed.</summary>
    public bool RenderPressed
    {
        get => (bool)GetValue(RenderPressedProperty);
        set => SetValue(RenderPressedProperty, value);
    }

    /// <summary>Measures the child inside the chrome.</summary>
    /// <param name="constraint">The available size.</param>
    /// <returns>The size of the child plus the chrome; the chrome is left out of a dimension it does not fit.</returns>
    protected override Size MeasureOverride(Size constraint)
    {
        if (Child is not { } child)
        {
            return new(Math.Min(FrameSize, constraint.Width), Math.Min(FrameSize, constraint.Height));
        }

        var widthFrame = constraint.Width < FrameSize ? 0 : FrameSize;
        var heightFrame = constraint.Height < FrameSize ? 0 : FrameSize;
        child.Measure(new(widthFrame > 0 ? constraint.Width - FrameSize : 0, heightFrame > 0 ? constraint.Height - FrameSize : 0));
        var desired = child.DesiredSize;
        return new(desired.Width + widthFrame, desired.Height + heightFrame);
    }

    /// <summary>Centers the child inside the chrome.</summary>
    /// <param name="arrangeSize">The size the parent gives the chrome.</param>
    /// <returns>The same size.</returns>
    protected override Size ArrangeOverride(Size arrangeSize)
    {
        var width = Math.Max(0, arrangeSize.Width - FrameSize);
        var height = Math.Max(0, arrangeSize.Height - FrameSize);
        Child?.Arrange(new((arrangeSize.Width - width) * Half, (arrangeSize.Height - height) * Half, width, height));
        return arrangeSize;
    }

    /// <summary>Draws the button.</summary>
    /// <param name="drawingContext">The drawing context.</param>
    protected override void OnRender(DrawingContext drawingContext)
    {
        ArgumentNullException.ThrowIfNull(drawingContext);
        var bounds = new Rect(0, 0, ActualWidth, ActualHeight);
        var enabled = IsEnabled;
        var pressed = RenderPressed;
        if (GetBackground(enabled, pressed) is { } background)
        {
            drawingContext.DrawRoundedRectangle(background, null, bounds, FillRadius, FillRadius);
        }

        if (bounds.Width < MinimumSize || bounds.Height < MinimumSize)
        {
            return;
        }

        if (enabled)
        {
            DrawShades(drawingContext, bounds, pressed);
            DrawRing(drawingContext, bounds, pressed);
        }

        DrawBorder(drawingContext, bounds, enabled);
    }

    /// <summary>Creates a frozen solid brush.</summary>
    /// <param name="color">The color.</param>
    /// <returns>The frozen brush.</returns>
    private static SolidColorBrush Solid(Color color)
    {
        var brush = new SolidColorBrush(color);
        brush.Freeze();
        return brush;
    }

    /// <summary>Creates a frozen pen.</summary>
    /// <param name="brush">The brush.</param>
    /// <param name="thickness">The thickness.</param>
    /// <returns>The frozen pen.</returns>
    private static Pen CreatePen(Brush brush, double thickness)
    {
        var pen = new Pen(brush, thickness);
        if (pen.CanFreeze)
        {
            pen.Freeze();
        }

        return pen;
    }

    /// <summary>Creates a frozen gradient.</summary>
    /// <param name="start">The relative start point.</param>
    /// <param name="end">The relative end point.</param>
    /// <param name="stops">The colors and offsets of the gradient stops, in the order WPF adds them.</param>
    /// <returns>The frozen brush.</returns>
    private static LinearGradientBrush Gradient(Point start, Point end, params ReadOnlySpan<(Color Color, double Offset)> stops)
    {
        var brush = new LinearGradientBrush { StartPoint = start, EndPoint = end };
        foreach (var (color, offset) in stops)
        {
            brush.GradientStops.Add(new(color, offset));
        }

        brush.Freeze();
        return brush;
    }

    /// <summary>Draws the shades along the edges: the highlights and the shadow of a button at rest, or the shadows of a pressed one.</summary>
    /// <param name="dc">The drawing context.</param>
    /// <param name="bounds">The bounds of the chrome.</param>
    /// <param name="pressed">Whether the button is pressed.</param>
    private static void DrawShades(DrawingContext dc, Rect bounds, bool pressed)
    {
        var (left, top) = (bounds.Left + ShadeInset, bounds.Top + ShadeInset);
        var (width, height) = (bounds.Width - MinimumSize, bounds.Height - MinimumSize);
        var (right, bottom) = (left + width, top + height);
        if (pressed)
        {
            dc.DrawRoundedRectangle(PressedTopShade, null, new(left, top, width, ShadeDepth), FillRadius, FillRadius);
        }

        dc.DrawRoundedRectangle(pressed ? PressedBottomShade : BottomShade, null, new(left, bottom - ShadeDepth, width, ShadeDepth), FillRadius, FillRadius);
        dc.DrawRoundedRectangle(pressed ? PressedLeftShade : LeftShade, null, new(left, top, ShadeDepth, height), FillRadius, FillRadius);
        if (pressed)
        {
            return;
        }

        dc.DrawRoundedRectangle(RightShade, null, new(right - ShadeDepth, top, ShadeDepth, height), FillRadius, FillRadius);
    }

    /// <summary>Gets the fill for the state of the button.</summary>
    /// <param name="enabled">Whether the button is enabled.</param>
    /// <param name="pressed">Whether the button is pressed.</param>
    /// <returns>White for a disabled button, the pressed fill, else <see cref="Fill"/>; may be null.</returns>
    private Brush GetBackground(bool enabled, bool pressed)
    {
        if (!enabled)
        {
            return Brushes.White;
        }

        return pressed ? PressedFill : Fill;
    }

    /// <summary>Draws the ring of the button under the pointer or of the default button; a pressed button has none.</summary>
    /// <param name="dc">The drawing context.</param>
    /// <param name="bounds">The bounds of the chrome.</param>
    /// <param name="pressed">Whether the button is pressed.</param>
    private void DrawRing(DrawingContext dc, Rect bounds, bool pressed)
    {
        if (pressed || bounds.Width < RingInset + RingInset || bounds.Height < RingInset + RingInset)
        {
            return;
        }

        var hovered = RenderMouseOver;
        if (!hovered && !RenderDefaulted)
        {
            return;
        }

        var ring = new Rect(bounds.Left + RingInset, bounds.Top + RingInset, bounds.Width - RingInset - RingInset, bounds.Height - RingInset - RingInset);
        dc.DrawRoundedRectangle(null, hovered ? HoverRing : DefaultedRing, ring, BorderRadius, BorderRadius);
    }

    /// <summary>Draws the border.</summary>
    /// <param name="dc">The drawing context.</param>
    /// <param name="bounds">The bounds of the chrome.</param>
    /// <param name="enabled">Whether the button is enabled.</param>
    private void DrawBorder(DrawingContext dc, Rect bounds, bool enabled)
    {
        if ((enabled ? GetBorderPen() : DisabledBorderPen) is not { } pen || bounds.Width < 1 || bounds.Height < 1)
        {
            return;
        }

        dc.DrawRoundedRectangle(null, pen, new(bounds.Left + Half, bounds.Top + Half, bounds.Width - 1, bounds.Height - 1), BorderRadius, BorderRadius);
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

        return _borderPen = CreatePen(border, 1);
    }
}
