// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/Themes/PresentationFramework.Luna/Microsoft/Windows/Themes/ButtonChrome.cs.
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Shapes;

namespace Microsoft.Windows.Themes;

#nullable disable annotations

/// <summary>
/// Draws the Luna look of a button around its child: a soft outer highlight, a rounded fill with shades along its edges, a colored
/// ring for the default button and for the button under the pointer, and a rounded border, in the blue, olive or silver color scheme.
/// </summary>
public sealed class ButtonChrome : Decorator
{
    /// <summary>Identifies the <see cref="ThemeColor"/> dependency property.</summary>
    public static readonly DependencyProperty ThemeColorProperty = DependencyProperty.Register(
        nameof(ThemeColor),
        typeof(ThemeColor),
        typeof(ButtonChrome),
        new FrameworkPropertyMetadata(ThemeColor.NormalColor, FrameworkPropertyMetadataOptions.AffectsRender),
        IsValidThemeColor);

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
    private const double FillRadius = 4;

    /// <summary>The corner radius of the outer highlight, of the ring and of the border.</summary>
    private const double BorderRadius = 3;

    /// <summary>The inset of the middle of the outer highlight from the edge.</summary>
    private const double HighlightInset = 2.0 / 3.0;

    /// <summary>The thickness of the outer highlight; the smallest size in which anything is drawn; also the inset of the middle of the ring.</summary>
    private const double HighlightSize = 4.0 / 3.0;

    /// <summary>The thickness of the outer highlight as WPF rounds it.</summary>
    private const double HighlightThickness = 1.3333333333;

    /// <summary>The relative width the outer highlight runs across while it runs down the button.</summary>
    private const double HighlightSlant = 0.4;

    /// <summary>The inset of everything inside the outer highlight.</summary>
    private const double ContentInset = 0.75;

    /// <summary>The smallest size in which more than the fill is drawn; also twice the inset of the shades.</summary>
    private const double MinimumSize = 0.6;

    /// <summary>The inset of the shades from the edge of the fill.</summary>
    private const double ShadeInset = 0.3;

    /// <summary>The depth of a shade.</summary>
    private const double ShadeDepth = 6;

    /// <summary>The thickness of the ring.</summary>
    private const double RingThickness = 2.6666666667;

    /// <summary>The offset at which a pressed shade has faded out.</summary>
    private const double PressedFade = 0.6;

    /// <summary>The soft highlight around an enabled button: a shadow at the upper left that turns into a highlight at the lower right.</summary>
    private static readonly Pen OuterHighlight = CreatePen(
        Gradient(
            default,
            new(HighlightSlant, 1),
            (Color.FromArgb(0x20, 0x00, 0x00, 0x00), 0),
            (Color.FromArgb(0x00, 0xFF, 0xFF, 0xFF), Half),
            (Color.FromArgb(0x80, 0xFF, 0xFF, 0xFF), 1)),
        HighlightThickness);

    /// <summary>The highlight along the lower edge of a pressed button.</summary>
    private static readonly Brush PressedBottomShade =
        Gradient(new(Half, 0), new(Half, 1), (Color.FromArgb(0x00, 0xFF, 0xFF, 0xFF), PressedFade), (Color.FromArgb(0xFF, 0xFF, 0xFF, 0xFF), 1));

    /// <summary>The shadow along the upper edge of a pressed button.</summary>
    private static readonly Brush PressedTopShade =
        Gradient(new(Half, 1), new(Half, 0), (Color.FromArgb(0xFF, 0x97, 0x8B, 0x72), 1), (Color.FromArgb(0x00, 0xFF, 0xFF, 0xFF), PressedFade));

    /// <summary>The shadow along the left edge of a pressed button.</summary>
    private static readonly Brush PressedLeftShade =
        Gradient(new(1, Half), new(0, Half), (Color.FromArgb(0xFF, 0xAA, 0x9D, 0x87), 1), (Color.FromArgb(0x00, 0xFF, 0xFF, 0xFF), PressedFade));

    /// <summary>The colors of the blue color scheme.</summary>
    private static readonly ButtonPalette Blue = new(
        CreatePen(Solid(Color.FromArgb(0xFF, 0xC9, 0xC7, 0xBA)), 1),
        Ring((Color.FromArgb(0xFF, 0xCE, 0xE7, 0xFF), 0), (Color.FromArgb(0xFF, 0xBC, 0xD4, 0xF6), 0.3), (Color.FromArgb(0xFF, 0x89, 0xAD, 0xE4), 0.97), (Color.FromArgb(0xFF, 0x69, 0x82, 0xEE), 1)),
        Ring((Color.FromArgb(0xFF, 0xFF, 0xF0, 0xCF), 0), (Color.FromArgb(0xFF, 0xFC, 0xD2, 0x79), 0.03), (Color.FromArgb(0xFF, 0xF8, 0xB7, 0x3B), 0.75), (Color.FromArgb(0xFF, 0xE5, 0x97, 0x00), 1)),
        Gradient(new(Half, 0), new(Half, 1), (Color.FromArgb(0x00, 0xFF, 0xFF, 0xFF), Half), (Color.FromArgb(0x35, 0x59, 0x2F, 0x00), 1)),
        Gradient(new(0, Half), new(1, Half), (Color.FromArgb(0x00, 0x59, 0x2F, 0x00), Half), (Color.FromArgb(0x28, 0x59, 0x2F, 0x00), 1)),
        Solid(Color.FromArgb(0xFF, 0xF5, 0xF4, 0xEA)),
        Gradient(new(Half, 1), new(Half, 0), (Color.FromArgb(0xFF, 0xE6, 0xE6, 0xE0), 0), (Color.FromArgb(0xFF, 0xE2, 0xE2, 0xDA), 1)),
        null);

    /// <summary>The colors of the olive color scheme.</summary>
    private static readonly ButtonPalette Olive = new(
        CreatePen(Solid(Color.FromArgb(0xFF, 0xCA, 0xC4, 0xB8)), 1),
        Ring((Color.FromArgb(0xFF, 0xC2, 0xD1, 0x8F), 0), (Color.FromArgb(0xFF, 0xB1, 0xCB, 0x80), 0.3), (Color.FromArgb(0xFF, 0x90, 0xC1, 0x54), 0.97), (Color.FromArgb(0xFF, 0xA8, 0xA7, 0x66), 1)),
        Ring((Color.FromArgb(0xFF, 0xFC, 0xC5, 0x95), 0), (Color.FromArgb(0xFF, 0xED, 0xBD, 0x96), 0.03), (Color.FromArgb(0xFF, 0xE3, 0x91, 0x4F), 0.97), (Color.FromArgb(0xFF, 0xCF, 0x72, 0x25), 1)),
        Gradient(new(Half, 0), new(Half, 1), (Color.FromArgb(0x00, 0xFF, 0xFF, 0xFF), Half), (Color.FromArgb(0xFF, 0xE3, 0xD1, 0xB8), 1)),
        Gradient(new(0, Half), new(1, Half), (Color.FromArgb(0x00, 0xE3, 0xD1, 0xB8), Half), (Color.FromArgb(0xFF, 0xE3, 0xD1, 0xB8), 1)),
        Solid(Color.FromArgb(0xFF, 0xF6, 0xF2, 0xE9)),
        Gradient(new(Half, 1), new(Half, 0), (Color.FromArgb(0xFF, 0xEE, 0xE9, 0xD5), 0), (Color.FromArgb(0xFF, 0xEC, 0xE4, 0xCE), 1)),
        null);

    /// <summary>The colors of the silver color scheme, which shares its rings and its right shade with the blue one and has a fill of its own under the pointer.</summary>
    private static readonly ButtonPalette Silver = Blue with
    {
        DisabledBorder = CreatePen(Solid(Color.FromArgb(0xFF, 0xC4, 0xC3, 0xBF)), 1),
        BottomShade = Gradient(new(Half, 0), new(Half, 1), (Color.FromArgb(0x00, 0xE3, 0xD1, 0xB8), Half), (Color.FromArgb(0xFF, 0xE3, 0xD1, 0xB8), 1)),
        DisabledFill = Solid(Color.FromArgb(0xFF, 0xF1, 0xF1, 0xED)),
        PressedFill = Gradient(
            new(Half, 0),
            new(Half, 1),
            (Color.FromArgb(0xFF, 0xB3, 0xB2, 0xC5), 0),
            (Color.FromArgb(0xFF, 0xDA, 0xDB, 0xE5), PressedFade),
            (Color.FromArgb(0xFF, 0xFF, 0xFF, 0xFF), 0.8)),
        HoverFill = Gradient(
            new(Half, 0),
            new(Half, 1),
            (Color.FromArgb(0xFF, 0xFF, 0xFF, 0xFF), 0),
            (Color.FromArgb(0xFF, 0xE3, 0xE5, 0xF0), 0.7),
            (Color.FromArgb(0xFF, 0xC6, 0xC5, 0xD7), 1)),
    };

    /// <summary>Stores the border brush the cached pen was created for.</summary>
    private Brush _borderPenSource;

    /// <summary>Stores the pen created for the current border brush.</summary>
    private Pen _borderPen;

    /// <summary>Initializes static members of the <see cref="ButtonChrome"/> class: a change of the enabled state draws the chrome again.</summary>
    static ButtonChrome() =>
        IsEnabledProperty.OverrideMetadata(typeof(ButtonChrome), new FrameworkPropertyMetadata(true, FrameworkPropertyMetadataOptions.AffectsRender));

    /// <summary>Gets or sets the color scheme of the button: blue, olive or silver.</summary>
    /// <exception cref="ArgumentException">The value is no color scheme.</exception>
    public ThemeColor ThemeColor
    {
        get => (ThemeColor)GetValue(ThemeColorProperty);
        set => SetValue(ThemeColorProperty, value);
    }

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

    /// <summary>Gets the colors of the color scheme.</summary>
    private ButtonPalette Palette
    {
        get
        {
            var themeColor = ThemeColor;
            if (themeColor == ThemeColor.Metallic)
            {
                return Silver;
            }

            return themeColor == ThemeColor.Homestead ? Olive : Blue;
        }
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
        var (width, height) = (ActualWidth, ActualHeight);
        if (width < HighlightSize || height < HighlightSize)
        {
            return;
        }

        var enabled = IsEnabled;
        if (enabled)
        {
            var highlight = new Rect(HighlightInset, HighlightInset, width - HighlightSize, height - HighlightSize);
            drawingContext.DrawRoundedRectangle(null, OuterHighlight, highlight, BorderRadius, BorderRadius);
        }

        if (width < ContentInset + ContentInset || height < ContentInset + ContentInset)
        {
            return;
        }

        DrawContent(drawingContext, new(ContentInset, ContentInset, width - ContentInset - ContentInset, height - ContentInset - ContentInset), enabled);
    }

    /// <summary>Determines whether a value is a color scheme.</summary>
    /// <param name="o">The value.</param>
    /// <returns>Whether the value can be set.</returns>
    private static bool IsValidThemeColor(object o) => o is ThemeColor.NormalColor or ThemeColor.Homestead or ThemeColor.Metallic;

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

    /// <summary>Creates the pen of a ring, whose colors run from the upper to the lower edge.</summary>
    /// <param name="stops">The colors and offsets of the gradient stops.</param>
    /// <returns>The frozen pen.</returns>
    private static Pen Ring(params ReadOnlySpan<(Color Color, double Offset)> stops) => CreatePen(Gradient(new(Half, 0), new(Half, 1), stops), RingThickness);

    /// <summary>Draws the shades along the edges: the shadows of a button at rest along its lower and right edge, or the sunken look of a pressed one.</summary>
    /// <param name="dc">The drawing context.</param>
    /// <param name="bounds">The bounds of the fill.</param>
    /// <param name="palette">The colors of the color scheme.</param>
    /// <param name="pressed">Whether the button is pressed.</param>
    private static void DrawShades(DrawingContext dc, Rect bounds, ButtonPalette palette, bool pressed)
    {
        var (left, top) = (bounds.Left + ShadeInset, bounds.Top + ShadeInset);
        var (width, height) = (bounds.Width - MinimumSize, bounds.Height - MinimumSize);
        var (right, bottom) = (left + width, top + height);
        if (!pressed)
        {
            dc.DrawRoundedRectangle(palette.BottomShade, null, new(left, bottom - ShadeDepth, width, ShadeDepth), FillRadius, FillRadius);
            dc.DrawRoundedRectangle(palette.RightShade, null, new(right - ShadeDepth, top, ShadeDepth, height), FillRadius, FillRadius);
            return;
        }

        dc.DrawRoundedRectangle(PressedTopShade, null, new(left, top, width, ShadeDepth), FillRadius, FillRadius);
        dc.DrawRoundedRectangle(PressedBottomShade, null, new(left, bottom - ShadeDepth, width, ShadeDepth), FillRadius, FillRadius);
        dc.DrawRoundedRectangle(PressedLeftShade, null, new(left, top, ShadeDepth, height), FillRadius, FillRadius);
    }

    /// <summary>Draws the border.</summary>
    /// <param name="dc">The drawing context.</param>
    /// <param name="bounds">The bounds of the fill.</param>
    /// <param name="pen">The pen of the border; may be null.</param>
    private static void DrawBorder(DrawingContext dc, Rect bounds, Pen pen)
    {
        if (pen is null || bounds.Width < 1 || bounds.Height < 1)
        {
            return;
        }

        dc.DrawRoundedRectangle(null, pen, new(bounds.Left + Half, bounds.Top + Half, bounds.Width - 1, bounds.Height - 1), BorderRadius, BorderRadius);
    }

    /// <summary>Draws everything inside the outer highlight: the fill, the shades, the ring and the border.</summary>
    /// <param name="dc">The drawing context.</param>
    /// <param name="bounds">The bounds inside the outer highlight.</param>
    /// <param name="enabled">Whether the button is enabled.</param>
    private void DrawContent(DrawingContext dc, Rect bounds, bool enabled)
    {
        var palette = Palette;
        var pressed = RenderPressed;
        if (GetBackground(palette, enabled, pressed) is { } background)
        {
            dc.DrawRoundedRectangle(background, null, bounds, FillRadius, FillRadius);
        }

        if (bounds.Width < MinimumSize || bounds.Height < MinimumSize)
        {
            return;
        }

        if (enabled)
        {
            DrawShades(dc, bounds, palette, pressed);
            DrawRing(dc, bounds, palette, pressed);
        }

        DrawBorder(dc, bounds, enabled ? GetBorderPen() : palette.DisabledBorder);
    }

    /// <summary>Gets the fill for the state of the button.</summary>
    /// <param name="palette">The colors of the color scheme.</param>
    /// <param name="enabled">Whether the button is enabled.</param>
    /// <param name="pressed">Whether the button is pressed.</param>
    /// <returns>The disabled or the pressed fill of the color scheme, its fill under the pointer if it has one, else <see cref="Fill"/>; may be null.</returns>
    private Brush GetBackground(ButtonPalette palette, bool enabled, bool pressed)
    {
        if (!enabled)
        {
            return palette.DisabledFill;
        }

        if (pressed)
        {
            return palette.PressedFill;
        }

        return RenderMouseOver && palette.HoverFill is { } hover ? hover : Fill;
    }

    /// <summary>Draws the ring of the button under the pointer or of the default button; a pressed button has none.</summary>
    /// <param name="dc">The drawing context.</param>
    /// <param name="bounds">The bounds of the fill.</param>
    /// <param name="palette">The colors of the color scheme.</param>
    /// <param name="pressed">Whether the button is pressed.</param>
    private void DrawRing(DrawingContext dc, Rect bounds, ButtonPalette palette, bool pressed)
    {
        if (pressed || bounds.Width < HighlightSize + HighlightSize || bounds.Height < HighlightSize + HighlightSize)
        {
            return;
        }

        var hovered = RenderMouseOver;
        if (!hovered && !RenderDefaulted)
        {
            return;
        }

        var ring = new Rect(
            bounds.Left + HighlightSize,
            bounds.Top + HighlightSize,
            bounds.Width - HighlightSize - HighlightSize,
            bounds.Height - HighlightSize - HighlightSize);
        dc.DrawRoundedRectangle(null, hovered ? palette.HoverRing : palette.DefaultedRing, ring, BorderRadius, BorderRadius);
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

    /// <summary>The colors of a color scheme.</summary>
    /// <param name="DisabledBorder">The border of a disabled button.</param>
    /// <param name="DefaultedRing">The ring of the default button.</param>
    /// <param name="HoverRing">The ring of the button under the pointer.</param>
    /// <param name="BottomShade">The shade along the lower edge.</param>
    /// <param name="RightShade">The shade along the right edge.</param>
    /// <param name="DisabledFill">The fill of a disabled button.</param>
    /// <param name="PressedFill">The fill of a pressed button.</param>
    /// <param name="HoverFill">The fill of the button under the pointer; null when the color scheme keeps the fill of the button.</param>
    private sealed record ButtonPalette(
        Pen DisabledBorder,
        Pen DefaultedRing,
        Pen HoverRing,
        Brush BottomShade,
        Brush RightShade,
        Brush DisabledFill,
        Brush PressedFill,
        Brush HoverFill);
}
