// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/Themes/PresentationFramework.Royale/Microsoft/Windows/Themes/ScrollChrome.cs.
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace Microsoft.Windows.Themes;

#nullable disable annotations

/// <summary>Draws the Royale look of scroll bar thumbs and scroll bar arrow buttons: a rounded frame with a soft fill, and a gripper or an arrow.</summary>
public sealed class ScrollChrome : FrameworkElement
{
    /// <summary>Identifies the <see cref="HasOuterBorder"/> dependency property.</summary>
    public static readonly DependencyProperty HasOuterBorderProperty = DependencyProperty.Register(
        nameof(HasOuterBorder),
        typeof(bool),
        typeof(ScrollChrome),
        new FrameworkPropertyMetadata(true, FrameworkPropertyMetadataOptions.AffectsRender));

    /// <summary>Identifies the scroll glyph attached dependency property.</summary>
    public static readonly DependencyProperty ScrollGlyphProperty = DependencyProperty.RegisterAttached(
        nameof(ScrollGlyph),
        typeof(ScrollGlyph),
        typeof(ScrollChrome),
        new FrameworkPropertyMetadata(ScrollGlyph.None, FrameworkPropertyMetadataOptions.AffectsRender),
        ScrollChromeParts.IsValidScrollGlyph);

    /// <summary>Identifies the <see cref="Padding"/> dependency property.</summary>
    public static readonly DependencyProperty PaddingProperty = Control.PaddingProperty.AddOwner(typeof(ScrollChrome));

    /// <summary>Identifies the <see cref="RenderMouseOver"/> dependency property.</summary>
    public static readonly DependencyProperty RenderMouseOverProperty = ButtonChrome.RenderMouseOverProperty.AddOwner(
        typeof(ScrollChrome),
        new FrameworkPropertyMetadata(false, FrameworkPropertyMetadataOptions.AffectsRender));

    /// <summary>Identifies the <see cref="RenderPressed"/> dependency property.</summary>
    public static readonly DependencyProperty RenderPressedProperty = ButtonChrome.RenderPressedProperty.AddOwner(
        typeof(ScrollChrome),
        new FrameworkPropertyMetadata(false, FrameworkPropertyMetadataOptions.AffectsRender));

    /// <summary>Half, which places a line of one unit on its pixel and centers a glyph.</summary>
    private const double Half = 0.5;

    /// <summary>The smallest size in which a frame line is drawn; also the corner radius of the outer line.</summary>
    private const double TwoUnits = 2;

    /// <summary>The corner radius of the inner line.</summary>
    private const double InnerRadius = 1.5;

    /// <summary>The fill of a vertical thumb.</summary>
    private static readonly Brush VerticalFill = Gradient(default, new(1, 0), (Colors.White, 0), (Color.FromArgb(0xFF, 0xBD, 0xD1, 0xE9), 0.8));

    /// <summary>The fill of everything but a vertical thumb.</summary>
    private static readonly Brush HorizontalFill = Gradient(new(Half, 0), new(Half, 1), (Colors.White, 0), (Color.FromArgb(0xFF, 0xC1, 0xD5, 0xED), 0.7));

    /// <summary>The fill of a vertical thumb under the pointer.</summary>
    private static readonly Brush HoverVerticalFill = Gradient(default, new(1, 0), (Colors.White, 0.2), (Color.FromArgb(0xFF, 0xBD, 0xD1, 0xE9), 1));

    /// <summary>The fill of everything but a vertical thumb under the pointer.</summary>
    private static readonly Brush HoverHorizontalFill = Gradient(new(Half, 0), new(Half, 1), (Colors.White, 0.3), (Color.FromArgb(0xFF, 0xC1, 0xD5, 0xED), 1));

    /// <summary>The fill of a pressed vertical thumb.</summary>
    private static readonly Brush PressedVerticalFill = Gradient(new(1, 0), default, (Colors.White, 0.2), (Color.FromArgb(0xFF, 0xC1, 0xD5, 0xED), 0.7));

    /// <summary>The fill of everything but a vertical thumb while pressed.</summary>
    private static readonly Brush PressedHorizontalFill = Gradient(new(0, 1), default, (Colors.White, 0.3), (Color.FromArgb(0xFF, 0xC1, 0xD5, 0xED), 0.7));

    /// <summary>The fill of a disabled chrome.</summary>
    private static readonly Brush DisabledFill = Gradient(default, new(1, 1), (Color.FromArgb(0xFF, 0xF2, 0xF7, 0xFF), 0), (Color.FromArgb(0xFF, 0xD5, 0xE7, 0xFF), 1));

    /// <summary>The glyph of a disabled chrome.</summary>
    private static readonly Brush DisabledGlyph = Solid(Color.FromArgb(0xFF, 0xB7, 0xCB, 0xE3));

    /// <summary>The arrow at rest.</summary>
    private static readonly Brush ArrowGlyph = Solid(Color.FromArgb(0xFF, 0x5B, 0x64, 0x73));

    /// <summary>The arrow under the pointer and while pressed.</summary>
    private static readonly Brush HoverArrowGlyph = Solid(Color.FromArgb(0xFF, 0x6B, 0x7B, 0x84));

    /// <summary>The lines of a gripper.</summary>
    private static readonly Brush GripperGlyph = Solid(Colors.White);

    /// <summary>The shadow of the lines of a gripper.</summary>
    private static readonly Brush GripperShadow = Solid(Color.FromArgb(0xFF, 0x83, 0x97, 0xAF));

    /// <summary>The shadow of the lines of a disabled gripper.</summary>
    private static readonly Brush DisabledGripperShadow = Solid(Color.FromArgb(0xFF, 0xB9, 0xB9, 0xB2));

    /// <summary>The outer line of the frame.</summary>
    private static readonly Pen OuterBorder = CreatePen(Solid(Color.FromArgb(0xFF, 0x85, 0x99, 0xB1)));

    /// <summary>The outer line of the frame under the pointer and while pressed.</summary>
    private static readonly Pen HoverOuterBorder = CreatePen(Solid(Color.FromArgb(0xFF, 0x52, 0x66, 0x7E)));

    /// <summary>The outer line of the frame of a disabled chrome.</summary>
    private static readonly Pen DisabledOuterBorder =
        CreatePen(Gradient(default, new(1, 1), (Color.FromArgb(0xFF, 0xE1, 0xEE, 0xFF), Half), (Color.FromArgb(0xFF, 0xB1, 0xC5, 0xDD), 1)));

    /// <summary>The inner line of the frame.</summary>
    private static readonly Pen InnerBorder = CreatePen(Solid(Colors.White));

    /// <summary>Draws the arrow and keeps its place until the chrome is laid out again.</summary>
    private readonly ScrollArrowPlacement _arrow = new();

    /// <summary>Initializes static members of the <see cref="ScrollChrome"/> class: a change of the enabled state draws the chrome again.</summary>
    static ScrollChrome() =>
        IsEnabledProperty.OverrideMetadata(typeof(ScrollChrome), new FrameworkPropertyMetadata(true, FrameworkPropertyMetadataOptions.AffectsRender));

    /// <summary>Gets or sets a value indicating whether the chrome has an outer border. The Royale theme draws its frame either way, as in WPF.</summary>
    public bool HasOuterBorder
    {
        get => (bool)GetValue(HasOuterBorderProperty);
        set => SetValue(HasOuterBorderProperty, value);
    }

    /// <summary>Gets or sets the space kept free around the frame. Padding that nothing set is not applied.</summary>
    public Thickness Padding
    {
        get => (Thickness)GetValue(PaddingProperty);
        set => SetValue(PaddingProperty, value);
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

    /// <summary>Gets the glyph of this chrome.</summary>
    private ScrollGlyph ScrollGlyph => (ScrollGlyph)GetValue(ScrollGlyphProperty);

    /// <summary>Gets the glyph an element shows.</summary>
    /// <param name="element">The element.</param>
    /// <returns>The glyph.</returns>
    /// <exception cref="ArgumentNullException">The element is null.</exception>
    public static ScrollGlyph GetScrollGlyph(DependencyObject element)
    {
        ArgumentNullException.ThrowIfNull(element);
        return (ScrollGlyph)element.GetValue(ScrollGlyphProperty);
    }

    /// <summary>Sets the glyph an element shows.</summary>
    /// <param name="element">The element.</param>
    /// <param name="value">The glyph.</param>
    /// <exception cref="ArgumentNullException">The element is null.</exception>
    public static void SetScrollGlyph(DependencyObject element, ScrollGlyph value)
    {
        ArgumentNullException.ThrowIfNull(element);
        element.SetValue(ScrollGlyphProperty, value);
    }

    /// <summary>Asks for no space: the chrome fills whatever it is given.</summary>
    /// <param name="availableSize">The available size.</param>
    /// <returns>An empty size.</returns>
    protected override Size MeasureOverride(Size availableSize)
    {
        _arrow.Reset();
        return default;
    }

    /// <summary>Takes the size it is given.</summary>
    /// <param name="finalSize">The size the parent gives the chrome.</param>
    /// <returns>The same size.</returns>
    protected override Size ArrangeOverride(Size finalSize)
    {
        _arrow.Reset();
        return finalSize;
    }

    /// <summary>Draws the frame and the glyph.</summary>
    /// <param name="drawingContext">The drawing context.</param>
    protected override void OnRender(DrawingContext drawingContext)
    {
        ArgumentNullException.ThrowIfNull(drawingContext);
        var glyph = ScrollGlyph;
        var bounds = DrawBorders(drawingContext, ScrollChromeParts.AlignToBar(ScrollChromeParts.PaddedBounds(this, PaddingProperty), glyph), glyph);
        if (glyph == ScrollGlyph.None || bounds.Width <= 0 || bounds.Height <= 0)
        {
            return;
        }

        if (!ScrollChromeParts.IsGripper(glyph))
        {
            _arrow.Draw(drawingContext, bounds, glyph, SelectArrowBrush());
            return;
        }

        var enabled = IsEnabled;
        ScrollChromeParts.DrawGripper(
            drawingContext,
            bounds,
            glyph == ScrollGlyph.HorizontalGripper,
            enabled ? GripperGlyph : DisabledGlyph,
            enabled ? GripperShadow : DisabledGripperShadow);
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

    /// <summary>Creates a frozen pen of one unit.</summary>
    /// <param name="brush">The brush.</param>
    /// <returns>The frozen pen.</returns>
    private static Pen CreatePen(Brush brush)
    {
        var pen = new Pen { Brush = brush };
        pen.Freeze();
        return pen;
    }

    /// <summary>Creates a frozen gradient of two colors.</summary>
    /// <param name="start">The relative start point.</param>
    /// <param name="end">The relative end point.</param>
    /// <param name="first">The first color and its offset.</param>
    /// <param name="second">The second color and its offset.</param>
    /// <returns>The frozen brush.</returns>
    private static LinearGradientBrush Gradient(Point start, Point end, (Color Color, double Offset) first, (Color Color, double Offset) second)
    {
        var brush = new LinearGradientBrush { StartPoint = start, EndPoint = end };
        brush.GradientStops.Add(new(first.Color, first.Offset));
        brush.GradientStops.Add(new(second.Color, second.Offset));
        brush.Freeze();
        return brush;
    }

    /// <summary>Draws the two lines of the frame around the fill.</summary>
    /// <param name="dc">The drawing context.</param>
    /// <param name="bounds">The bounds of the middle of the outer line.</param>
    /// <param name="glyph">The glyph, which selects the fill.</param>
    /// <returns>The bounds inside the frame.</returns>
    private Rect DrawBorders(DrawingContext dc, Rect bounds, ScrollGlyph glyph)
    {
        if (bounds.Width < TwoUnits || bounds.Height < TwoUnits)
        {
            return bounds;
        }

        dc.DrawRoundedRectangle(SelectFill(glyph), SelectOuterBorder(), bounds, TwoUnits, TwoUnits);
        bounds = new(bounds.X + 1, bounds.Y + 1, bounds.Width - TwoUnits, bounds.Height - TwoUnits);
        if (bounds.Width < TwoUnits || bounds.Height < TwoUnits)
        {
            return bounds;
        }

        dc.DrawRoundedRectangle(null, InnerBorder, bounds, InnerRadius, InnerRadius);
        return new(bounds.X + 1, bounds.Y + 1, bounds.Width - TwoUnits, bounds.Height - TwoUnits);
    }

    /// <summary>Selects the fill for the state of the chrome. Only a vertical thumb has the fill that runs across the bar.</summary>
    /// <param name="glyph">The glyph.</param>
    /// <returns>The fill.</returns>
    private Brush SelectFill(ScrollGlyph glyph)
    {
        if (!IsEnabled)
        {
            return DisabledFill;
        }

        var vertical = glyph == ScrollGlyph.VerticalGripper;
        if (RenderPressed)
        {
            return vertical ? PressedVerticalFill : PressedHorizontalFill;
        }

        if (RenderMouseOver)
        {
            return vertical ? HoverVerticalFill : HoverHorizontalFill;
        }

        return vertical ? VerticalFill : HorizontalFill;
    }

    /// <summary>Selects the outer line of the frame for the state of the chrome.</summary>
    /// <returns>The pen.</returns>
    private Pen SelectOuterBorder()
    {
        if (!IsEnabled)
        {
            return DisabledOuterBorder;
        }

        return RenderMouseOver || RenderPressed ? HoverOuterBorder : OuterBorder;
    }

    /// <summary>Selects the brush of the arrow for the state of the chrome.</summary>
    /// <returns>The brush.</returns>
    private Brush SelectArrowBrush()
    {
        if (!IsEnabled)
        {
            return DisabledGlyph;
        }

        return RenderMouseOver || RenderPressed ? HoverArrowGlyph : ArrowGlyph;
    }
}
