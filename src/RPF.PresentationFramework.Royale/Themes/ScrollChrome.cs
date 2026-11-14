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
        IsValidScrollGlyph);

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

    /// <summary>The length a thumb must exceed along its bar to show a gripper; also the span of the gripper lines.</summary>
    private const double GripperSpan = 8;

    /// <summary>The largest length of a gripper line, with its shadow.</summary>
    private const double GripperLength = 6;

    /// <summary>The distance from the middle of the thumb to the first gripper line.</summary>
    private const double GripperStart = 4;

    /// <summary>The longer side of an arrow.</summary>
    private const double ArrowLong = 9;

    /// <summary>The shorter side of an arrow, along the direction it points in.</summary>
    private const double ArrowShort = 8;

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

    /// <summary>The arrow that points left.</summary>
    private static readonly Geometry LeftArrow = CreateArrow(new(4.5, 0), new(0, 4.5), new(4.5, 9), new(6, 7.5), new(3, 4.5), new(6, 1.5));

    /// <summary>The arrow that points right.</summary>
    private static readonly Geometry RightArrow = CreateArrow(new(3.5, 0), new(8, 4.5), new(3.5, 9), new(2, 7.5), new(5, 4.5), new(2, 1.5));

    /// <summary>The arrow that points up.</summary>
    private static readonly Geometry UpArrow = CreateArrow(new(0, 4.5), new(4.5, 0), new(9, 4.5), new(7.5, 6), new(4.5, 3), new(1.5, 6));

    /// <summary>The arrow that points down.</summary>
    private static readonly Geometry DownArrow = CreateArrow(new(0, 3.5), new(4.5, 8), new(9, 3.5), new(7.5, 2), new(4.5, 5), new(1.5, 2));

    /// <summary>Stores the transform that places the arrow, until the chrome is laid out again.</summary>
    private MatrixTransform _arrowTransform;

    /// <summary>Stores the glyph the arrow transform was created for.</summary>
    private ScrollGlyph _arrowTransformGlyph;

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
        _arrowTransform = null;
        return default;
    }

    /// <summary>Takes the size it is given.</summary>
    /// <param name="finalSize">The size the parent gives the chrome.</param>
    /// <returns>The same size.</returns>
    protected override Size ArrangeOverride(Size finalSize)
    {
        _arrowTransform = null;
        return finalSize;
    }

    /// <summary>Draws the frame and the glyph.</summary>
    /// <param name="drawingContext">The drawing context.</param>
    protected override void OnRender(DrawingContext drawingContext)
    {
        ArgumentNullException.ThrowIfNull(drawingContext);
        var glyph = ScrollGlyph;
        var bounds = DrawBorders(drawingContext, AlignToBar(GetPaddedBounds(), glyph), glyph);
        if (glyph == ScrollGlyph.None || bounds.Width <= 0 || bounds.Height <= 0)
        {
            return;
        }

        if (IsGripper(glyph))
        {
            DrawGripper(drawingContext, bounds, glyph == ScrollGlyph.HorizontalGripper);
            return;
        }

        DrawArrow(drawingContext, bounds, glyph);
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

    /// <summary>Creates a frozen arrow: a chevron with a closed outline.</summary>
    /// <param name="start">The first corner.</param>
    /// <param name="corners">The other corners, in order.</param>
    /// <returns>The frozen geometry.</returns>
    private static PathGeometry CreateArrow(Point start, params ReadOnlySpan<Point> corners)
    {
        var figure = new PathFigure { StartPoint = start, IsClosed = true };
        foreach (var corner in corners)
        {
            figure.Segments.Add(new LineSegment(corner, true));
        }

        figure.Freeze();
        var geometry = new PathGeometry();
        geometry.Figures.Add(figure);
        geometry.Freeze();
        return geometry;
    }

    /// <summary>Determines whether a value is a glyph this theme knows.</summary>
    /// <param name="o">The value.</param>
    /// <returns>Whether the value can be set.</returns>
    private static bool IsValidScrollGlyph(object o) => (ScrollGlyph)o is >= ScrollGlyph.None and <= ScrollGlyph.HorizontalGripper;

    /// <summary>Determines whether a glyph is a gripper.</summary>
    /// <param name="glyph">The glyph.</param>
    /// <returns>Whether the chrome is a thumb.</returns>
    private static bool IsGripper(ScrollGlyph glyph) => glyph is ScrollGlyph.HorizontalGripper or ScrollGlyph.VerticalGripper;

    /// <summary>Places the frame on whole pixels and leaves a gap of one unit towards the content next to the bar.</summary>
    /// <param name="bounds">The bounds inside the padding.</param>
    /// <param name="glyph">The glyph, which tells the direction of the bar.</param>
    /// <returns>The bounds of the middle of the outer line of the frame.</returns>
    private static Rect AlignToBar(Rect bounds, ScrollGlyph glyph)
    {
        var (x, y, width, height) = (bounds.X, bounds.Y, bounds.Width, bounds.Height);
        if (width >= 1 && height >= 1)
        {
            (x, y, width, height) = (x + Half, y + Half, width - 1, height - 1);
        }

        if (glyph is ScrollGlyph.LeftArrow or ScrollGlyph.RightArrow or ScrollGlyph.HorizontalGripper)
        {
            return height >= 1 ? new(x, y + 1, width, height - 1) : new(x, y, width, height);
        }

        return glyph != ScrollGlyph.None && width >= 1 ? new(x + 1, y, width - 1, height) : new(x, y, width, height);
    }

    /// <summary>Creates the transform that centers an arrow in the bounds, shrinking it when the bounds are smaller than the arrow.</summary>
    /// <param name="bounds">The bounds inside the frame.</param>
    /// <param name="glyphWidth">The natural width of the arrow.</param>
    /// <param name="glyphHeight">The natural height of the arrow.</param>
    /// <returns>The transform, or null when the bounds cannot hold a finite transform.</returns>
    private static MatrixTransform CreateArrowTransform(Rect bounds, double glyphWidth, double glyphHeight)
    {
        var matrix = default(Matrix);
        if (bounds.Width >= glyphWidth && bounds.Height >= glyphHeight)
        {
            matrix.Translate(bounds.X + (bounds.Width * Half) - (glyphWidth * Half), bounds.Y + (bounds.Height * Half) - (glyphHeight * Half));
            return new(matrix);
        }

        var widthScale = Math.Min(glyphWidth, bounds.Width) / glyphWidth;
        var heightScale = Math.Min(glyphHeight, bounds.Height) / glyphHeight;
        var x = ((bounds.X + (bounds.Width * Half)) / widthScale) - (glyphWidth * Half);
        var y = ((bounds.Y + (bounds.Height * Half)) / heightScale) - (glyphHeight * Half);
        if (!double.IsFinite(widthScale) || !double.IsFinite(heightScale) || !double.IsFinite(x) || !double.IsFinite(y))
        {
            return null;
        }

        matrix.Translate(x, y);
        matrix.Scale(widthScale, heightScale);
        return new(matrix);
    }

    /// <summary>Selects the geometry of an arrow.</summary>
    /// <param name="glyph">The arrow.</param>
    /// <returns>The geometry.</returns>
    private static Geometry SelectArrow(ScrollGlyph glyph)
    {
        if (glyph == ScrollGlyph.LeftArrow)
        {
            return LeftArrow;
        }

        if (glyph == ScrollGlyph.RightArrow)
        {
            return RightArrow;
        }

        return glyph == ScrollGlyph.UpArrow ? UpArrow : DownArrow;
    }

    /// <summary>Draws the four lines of a gripper, each with a shadow one unit down and across.</summary>
    /// <param name="dc">The drawing context.</param>
    /// <param name="brushes">The brush of the lines and the brush of their shadows.</param>
    /// <param name="start">The place of the first line: along the bar, then across it.</param>
    /// <param name="length">The length of a line.</param>
    /// <param name="horizontal">Whether the thumb belongs to a horizontal bar.</param>
    private static void DrawGripperLines(DrawingContext dc, (Brush Glyph, Brush Shadow) brushes, (double Along, double Across) start, double length, bool horizontal)
    {
        for (var offset = 0; offset < GripperSpan; offset += (int)TwoUnits)
        {
            var line = start.Along + offset;
            dc.DrawRectangle(brushes.Glyph, null, horizontal ? new(line, start.Across, 1, length) : new(start.Across, line, length, 1));
            dc.DrawRectangle(brushes.Shadow, null, horizontal ? new(line + 1, start.Across + 1, 1, length) : new(start.Across + 1, line + 1, length, 1));
        }
    }

    /// <summary>Gets the bounds of the chrome inside its padding. Padding that nothing set is not applied; padding that does not fit leaves no room.</summary>
    /// <returns>The bounds.</returns>
    private Rect GetPaddedBounds()
    {
        var (width, height) = (ActualWidth, ActualHeight);
        var source = DependencyPropertyHelper.GetValueSource(this, PaddingProperty);
        if (source is { BaseValueSource: BaseValueSource.Default, IsExpression: false, IsAnimated: false, IsCoerced: false, IsCurrent: false })
        {
            return new(0, 0, width, height);
        }

        var padding = Padding;
        var horizontal = padding.Left + padding.Right;
        var vertical = padding.Top + padding.Bottom;
        return new(
            horizontal >= width ? 0 : padding.Left,
            vertical >= height ? 0 : padding.Top,
            horizontal >= width ? 0 : width - horizontal,
            vertical >= height ? 0 : height - vertical);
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

    /// <summary>Draws the four lines of a gripper across the middle of a thumb that is long enough for them, each with a shadow.</summary>
    /// <param name="dc">The drawing context.</param>
    /// <param name="bounds">The bounds inside the frame.</param>
    /// <param name="horizontal">Whether the thumb belongs to a horizontal bar.</param>
    private void DrawGripper(DrawingContext dc, Rect bounds, bool horizontal)
    {
        var along = horizontal ? bounds.Width : bounds.Height;
        var across = horizontal ? bounds.Height : bounds.Width;
        if (along <= GripperSpan || across <= TwoUnits)
        {
            return;
        }

        var length = Math.Min(GripperLength, across);
        var alongStart = (horizontal ? bounds.X : bounds.Y) + ((along * Half) - GripperStart);
        var acrossStart = (horizontal ? bounds.Y : bounds.X) + ((across - length) * Half);
        var brushes = IsEnabled ? (GripperGlyph, GripperShadow) : (DisabledGlyph, DisabledGripperShadow);
        DrawGripperLines(dc, brushes, (alongStart, acrossStart), length - 1, horizontal);
    }

    /// <summary>Draws the arrow of an arrow button in the middle of the bounds, smaller when the bounds are.</summary>
    /// <param name="dc">The drawing context.</param>
    /// <param name="bounds">The bounds inside the frame.</param>
    /// <param name="glyph">The arrow.</param>
    private void DrawArrow(DrawingContext dc, Rect bounds, ScrollGlyph glyph)
    {
        if (_arrowTransform is null || _arrowTransformGlyph != glyph)
        {
            var sideways = glyph is ScrollGlyph.LeftArrow or ScrollGlyph.RightArrow;
            _arrowTransform = CreateArrowTransform(bounds, sideways ? ArrowShort : ArrowLong, sideways ? ArrowLong : ArrowShort);
            _arrowTransformGlyph = glyph;
        }

        if (_arrowTransform is null)
        {
            return;
        }

        dc.PushTransform(_arrowTransform);
        dc.DrawGeometry(SelectArrowBrush(), null, SelectArrow(glyph));
        dc.Pop();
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
