// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/Themes/PresentationFramework.Aero/Microsoft/Windows/Themes/ScrollChrome.cs.
using System.Windows;
using System.Windows.Media;

namespace Microsoft.Windows.Themes;

#nullable disable annotations

/// <summary>Draws the Aero look of scroll bar thumbs and scroll bar arrow buttons.</summary>
/// <remarks>State changes are drawn immediately, which is what WPF does when client area animation is unavailable.</remarks>
public sealed class ScrollChrome : FrameworkElement
{
    /// <summary>Identifies the render mouse over dependency property.</summary>
    public static readonly DependencyProperty RenderMouseOverProperty = DependencyProperty.Register(
        nameof(RenderMouseOver),
        typeof(bool),
        typeof(ScrollChrome),
        new FrameworkPropertyMetadata(false, FrameworkPropertyMetadataOptions.AffectsRender));

    /// <summary>Identifies the render pressed dependency property.</summary>
    public static readonly DependencyProperty RenderPressedProperty = DependencyProperty.Register(
        nameof(RenderPressed),
        typeof(bool),
        typeof(ScrollChrome),
        new FrameworkPropertyMetadata(false, FrameworkPropertyMetadataOptions.AffectsRender));

    /// <summary>Identifies the scroll glyph attached dependency property.</summary>
    public static readonly DependencyProperty ScrollGlyphProperty = DependencyProperty.RegisterAttached(
        nameof(ScrollGlyph),
        typeof(ScrollGlyph),
        typeof(ScrollChrome),
        new FrameworkPropertyMetadata(ScrollGlyph.None, FrameworkPropertyMetadataOptions.AffectsRender),
        IsValidScrollGlyph);

    /// <summary>The thickness of every line of the chrome.</summary>
    private const double LineThickness = 1;

    /// <summary>The offset that centers a one pixel line on a pixel.</summary>
    private const double HalfLine = 0.5;

    /// <summary>The smallest size in which a frame line is drawn, and the space a line takes from both sides.</summary>
    private const double TwoLines = 2;

    /// <summary>The corner radius of the shadow below the frame.</summary>
    private const double ShadowRadius = 3;

    /// <summary>The opacity of the white inner border and of the white gripper shadow.</summary>
    private const double HighlightOpacity = 0.63;

    /// <summary>The opacity of the shadow below the frame.</summary>
    private const double ShadowOpacity = 0.5;

    /// <summary>The offset at which a thumb fill switches from its light half to its dark half.</summary>
    private const double FillSplit = 0.5;

    /// <summary>The offset at which a glyph gradient reaches its middle color.</summary>
    private const double GlyphMiddle = 0.7;

    /// <summary>The cross-axis end of a gripper gradient, which tilts it slightly.</summary>
    private const double GripperTilt = 0.05;

    /// <summary>The length of an arrow along the direction it points in.</summary>
    private const double ArrowLength = 4;

    /// <summary>The width of the base of an arrow.</summary>
    private const double ArrowBase = 7;

    /// <summary>The middle of the base of an arrow.</summary>
    private const double ArrowTip = 3.5;

    /// <summary>The largest length of a gripper line.</summary>
    private const double GripperLineLength = 7;

    /// <summary>The thickness of a gripper line.</summary>
    private const double GripperLineThickness = 2;

    /// <summary>The distance between the starts of two gripper lines, and the thickness of a gripper line shadow.</summary>
    private const double GripperStep = 3;

    /// <summary>The number of lines of a gripper.</summary>
    private const int GripperLineCount = 3;

    /// <summary>Half the length the three gripper lines take along the scroll direction.</summary>
    private const double GripperHalfSpan = 4;

    /// <summary>The length a thumb must exceed along the scroll direction for the gripper to be drawn.</summary>
    private const double GripperMinimumLength = 15;

    /// <summary>The fill of a horizontal thumb or arrow button at rest.</summary>
    private static readonly LinearGradientBrush HorizontalFill = CreateFill(
        new(0, 1),
        Color.FromRgb(0xF3, 0xF3, 0xF3),
        Color.FromRgb(0xE8, 0xE8, 0xE9),
        Color.FromRgb(0xD6, 0xD6, 0xD8),
        Color.FromRgb(0xBC, 0xBD, 0xC0));

    /// <summary>The fill of a horizontal thumb or arrow button under the pointer.</summary>
    private static readonly LinearGradientBrush HorizontalHoverFill = CreateFill(
        new(0, 1),
        Color.FromRgb(0xE3, 0xF4, 0xFC),
        Color.FromRgb(0xD6, 0xEE, 0xFB),
        Color.FromRgb(0xA9, 0xDB, 0xF6),
        Color.FromRgb(0xA4, 0xD5, 0xEF));

    /// <summary>The fill of a pressed horizontal thumb or arrow button.</summary>
    private static readonly LinearGradientBrush HorizontalPressedFill = CreateFill(
        new(0, 1),
        Color.FromRgb(0xCA, 0xEC, 0xF9),
        Color.FromRgb(0xAF, 0xE1, 0xF7),
        Color.FromRgb(0x6F, 0xCA, 0xF0),
        Color.FromRgb(0x66, 0xBA, 0xDD));

    /// <summary>The fill of a vertical thumb or arrow button at rest.</summary>
    private static readonly LinearGradientBrush VerticalFill = CreateFill(
        new(1, 0),
        Color.FromRgb(0xF3, 0xF3, 0xF3),
        Color.FromRgb(0xE8, 0xE8, 0xE9),
        Color.FromRgb(0xD6, 0xD6, 0xD8),
        Color.FromRgb(0xBC, 0xBD, 0xC0));

    /// <summary>The fill of a vertical thumb or arrow button under the pointer.</summary>
    private static readonly LinearGradientBrush VerticalHoverFill = CreateFill(
        new(1, 0),
        Color.FromRgb(0xE3, 0xF4, 0xFC),
        Color.FromRgb(0xD6, 0xEE, 0xFB),
        Color.FromRgb(0xA9, 0xDB, 0xF6),
        Color.FromRgb(0xA4, 0xD5, 0xEF));

    /// <summary>The fill of a pressed vertical thumb or arrow button.</summary>
    private static readonly LinearGradientBrush VerticalPressedFill = CreateFill(
        new(1, 0),
        Color.FromRgb(0xCA, 0xEC, 0xF9),
        Color.FromRgb(0xAF, 0xE1, 0xF7),
        Color.FromRgb(0x6F, 0xCA, 0xF0),
        Color.FromRgb(0x66, 0xBA, 0xDD));

    /// <summary>The outer border at rest.</summary>
    private static readonly Pen OuterBorder = CreatePen(Color.FromRgb(0x95, 0x95, 0x95), 1);

    /// <summary>The outer border under the pointer.</summary>
    private static readonly Pen HoverOuterBorder = CreatePen(Color.FromRgb(0x3C, 0x7F, 0xB1), 1);

    /// <summary>The outer border while pressed.</summary>
    private static readonly Pen PressedOuterBorder = CreatePen(Color.FromRgb(0x15, 0x59, 0x8A), 1);

    /// <summary>The translucent white border inside the outer border.</summary>
    private static readonly Pen InnerBorder = CreatePen(Colors.White, HighlightOpacity);

    /// <summary>The translucent shadow below the frame.</summary>
    private static readonly Pen Shadow = CreatePen(Color.FromRgb(0xCF, 0xCF, 0xCF), ShadowOpacity);

    /// <summary>The gripper lines of a horizontal thumb at rest.</summary>
    private static readonly LinearGradientBrush HorizontalGripperGlyph = CreateGripperGlyph(
        new(1, GripperTilt),
        Color.FromRgb(0x00, 0x00, 0x00),
        Color.FromRgb(0x97, 0x97, 0x97),
        Color.FromRgb(0xCA, 0xCA, 0xCA));

    /// <summary>The gripper lines of a horizontal thumb under the pointer.</summary>
    private static readonly LinearGradientBrush HorizontalGripperHoverGlyph = CreateGripperGlyph(
        new(1, GripperTilt),
        Color.FromRgb(0x15, 0x30, 0x3E),
        Color.FromRgb(0x3C, 0x7F, 0xB1),
        Color.FromRgb(0x9C, 0xCE, 0xE9));

    /// <summary>The gripper lines of a pressed horizontal thumb.</summary>
    private static readonly LinearGradientBrush HorizontalGripperPressedGlyph = CreateGripperGlyph(
        new(1, GripperTilt),
        Color.FromRgb(0x0F, 0x24, 0x30),
        Color.FromRgb(0x2E, 0x73, 0x97),
        Color.FromRgb(0x8F, 0xB8, 0xCE));

    /// <summary>The gripper lines of a vertical thumb at rest.</summary>
    private static readonly LinearGradientBrush VerticalGripperGlyph = CreateGripperGlyph(
        new(GripperTilt, 1),
        Color.FromRgb(0x00, 0x00, 0x00),
        Color.FromRgb(0x97, 0x97, 0x97),
        Color.FromRgb(0xCA, 0xCA, 0xCA));

    /// <summary>The gripper lines of a vertical thumb under the pointer.</summary>
    private static readonly LinearGradientBrush VerticalGripperHoverGlyph = CreateGripperGlyph(
        new(GripperTilt, 1),
        Color.FromRgb(0x15, 0x30, 0x3E),
        Color.FromRgb(0x3C, 0x7F, 0xB1),
        Color.FromRgb(0x9C, 0xCE, 0xE9));

    /// <summary>The gripper lines of a pressed vertical thumb.</summary>
    private static readonly LinearGradientBrush VerticalGripperPressedGlyph = CreateGripperGlyph(
        new(GripperTilt, 1),
        Color.FromRgb(0x0F, 0x24, 0x30),
        Color.FromRgb(0x2E, 0x73, 0x97),
        Color.FromRgb(0x8F, 0xB8, 0xCE));

    /// <summary>The arrow of a disabled arrow button.</summary>
    private static readonly LinearGradientBrush ArrowDisabledGlyph = CreateArrowGlyph(
        Color.FromRgb(0x70, 0x70, 0x70),
        Color.FromRgb(0x76, 0x76, 0x76),
        Color.FromRgb(0xCB, 0xCB, 0xCB));

    /// <summary>The arrow of an enabled arrow button.</summary>
    private static readonly LinearGradientBrush ArrowGlyph = CreateArrowGlyph(
        Color.FromRgb(0x21, 0x21, 0x21),
        Color.FromRgb(0x57, 0x57, 0x57),
        Color.FromRgb(0xB3, 0xB3, 0xB3));

    /// <summary>The arrow of an arrow button under the pointer.</summary>
    private static readonly LinearGradientBrush ArrowHoverGlyph = CreateArrowGlyph(
        Color.FromRgb(0x0D, 0x2A, 0x3A),
        Color.FromRgb(0x1F, 0x63, 0x8A),
        Color.FromRgb(0x2E, 0x97, 0xCF));

    /// <summary>The arrow of a pressed arrow button.</summary>
    private static readonly LinearGradientBrush ArrowPressedGlyph = CreateArrowGlyph(
        Color.FromRgb(0x0E, 0x22, 0x2D),
        Color.FromRgb(0x2F, 0x79, 0x9E),
        Color.FromRgb(0x6B, 0xA0, 0xBC));

    /// <summary>The translucent white drawn behind every gripper line.</summary>
    private static readonly SolidColorBrush GripperShadow = CreateSolid(Colors.White, HighlightOpacity);

    /// <summary>The arrow that points left.</summary>
    private static readonly Geometry LeftArrow = CreateArrow(new(ArrowLength, 0), new(0, ArrowTip), new(ArrowLength, ArrowBase));

    /// <summary>The arrow that points right.</summary>
    private static readonly Geometry RightArrow = CreateArrow(new(0, 0), new(ArrowLength, ArrowTip), new(0, ArrowBase));

    /// <summary>The arrow that points up.</summary>
    private static readonly Geometry UpArrow = CreateArrow(new(0, ArrowLength), new(ArrowTip, 0), new(ArrowBase, ArrowLength));

    /// <summary>The arrow that points down.</summary>
    private static readonly Geometry DownArrow = CreateArrow(new(0, 0), new(ArrowTip, ArrowLength), new(ArrowBase, 0));

    /// <summary>Stores the transform that centers and scales the arrow for the current layout.</summary>
    private MatrixTransform _arrowTransform;

    /// <summary>Stores the glyph the cached arrow transform was created for.</summary>
    private ScrollGlyph _arrowTransformGlyph;

    /// <summary>Initializes static members of the <see cref="ScrollChrome"/> class.</summary>
    static ScrollChrome() =>
        IsEnabledProperty.OverrideMetadata(typeof(ScrollChrome), new FrameworkPropertyMetadata(true, FrameworkPropertyMetadataOptions.AffectsRender));

    /// <summary>Gets or sets a value indicating whether the element is drawn with the pointer over it.</summary>
    public bool RenderMouseOver
    {
        get => (bool)GetValue(RenderMouseOverProperty);
        set => SetValue(RenderMouseOverProperty, value);
    }

    /// <summary>Gets or sets a value indicating whether the element is drawn pressed.</summary>
    public bool RenderPressed
    {
        get => (bool)GetValue(RenderPressedProperty);
        set => SetValue(RenderPressedProperty, value);
    }

    /// <summary>Gets the glyph a scroll chrome draws for an element.</summary>
    /// <param name="element">The element to read the glyph from.</param>
    /// <returns>The glyph.</returns>
    public static ScrollGlyph GetScrollGlyph(DependencyObject element)
    {
        ArgumentNullException.ThrowIfNull(element);
        return (ScrollGlyph)element.GetValue(ScrollGlyphProperty);
    }

    /// <summary>Sets the glyph a scroll chrome draws for an element.</summary>
    /// <param name="element">The element to set the glyph on.</param>
    /// <param name="value">The glyph.</param>
    public static void SetScrollGlyph(DependencyObject element, ScrollGlyph value)
    {
        ArgumentNullException.ThrowIfNull(element);
        element.SetValue(ScrollGlyphProperty, value);
    }

    /// <inheritdoc/>
    protected override Size MeasureOverride(Size availableSize)
    {
        _arrowTransform = null;
        return default;
    }

    /// <inheritdoc/>
    protected override Size ArrangeOverride(Size finalSize)
    {
        _arrowTransform = null;
        return finalSize;
    }

    /// <inheritdoc/>
    protected override void OnRender(DrawingContext drawingContext)
    {
        ArgumentNullException.ThrowIfNull(drawingContext);
        var glyph = GetScrollGlyph(this);
        var bounds = AlignToPixels(new(0, 0, ActualWidth, ActualHeight), glyph);
        bounds = DrawShadow(drawingContext, bounds, glyph);
        bounds = DrawBorders(drawingContext, bounds, glyph);
        DrawGlyph(drawingContext, bounds, glyph);
    }

    /// <summary>Determines whether a value is a defined scroll glyph.</summary>
    /// <param name="value">The value to validate.</param>
    /// <returns>Whether the value is a defined glyph.</returns>
    private static bool IsValidScrollGlyph(object value) =>
        value is ScrollGlyph.None
            or ScrollGlyph.LeftArrow
            or ScrollGlyph.RightArrow
            or ScrollGlyph.UpArrow
            or ScrollGlyph.DownArrow
            or ScrollGlyph.VerticalGripper
            or ScrollGlyph.HorizontalGripper;

    /// <summary>Determines whether a glyph marks the thumb of a scroll bar.</summary>
    /// <param name="glyph">The glyph.</param>
    /// <returns>Whether the glyph is a gripper.</returns>
    private static bool IsGripper(ScrollGlyph glyph) => glyph is ScrollGlyph.HorizontalGripper or ScrollGlyph.VerticalGripper;

    /// <summary>Determines whether a glyph belongs to a horizontal scroll bar.</summary>
    /// <param name="glyph">The glyph.</param>
    /// <returns>Whether the glyph is the horizontal gripper or points left or right.</returns>
    private static bool IsHorizontal(ScrollGlyph glyph) => glyph is ScrollGlyph.HorizontalGripper or ScrollGlyph.LeftArrow or ScrollGlyph.RightArrow;

    /// <summary>Moves the bounds onto pixel centers and leaves a pixel free toward the edge of the scroll bar.</summary>
    /// <param name="bounds">The bounds of the element.</param>
    /// <param name="glyph">The glyph of the element.</param>
    /// <returns>The bounds of the chrome.</returns>
    private static Rect AlignToPixels(Rect bounds, ScrollGlyph glyph)
    {
        if (bounds.Width >= LineThickness && bounds.Height >= LineThickness)
        {
            bounds = new(bounds.X + HalfLine, bounds.Y + HalfLine, bounds.Width - LineThickness, bounds.Height - LineThickness);
        }

        if (IsHorizontal(glyph))
        {
            return bounds.Height >= LineThickness ? new(bounds.X, bounds.Y + LineThickness, bounds.Width, bounds.Height - LineThickness) : bounds;
        }

        var vertical = glyph is ScrollGlyph.VerticalGripper or ScrollGlyph.UpArrow or ScrollGlyph.DownArrow;
        return vertical && bounds.Width >= LineThickness ? new(bounds.X + LineThickness, bounds.Y, bounds.Width - LineThickness, bounds.Height) : bounds;
    }

    /// <summary>Creates the frozen four stop fill of a thumb or arrow button.</summary>
    /// <param name="end">The relative end point of the gradient.</param>
    /// <param name="lightStart">The color at the start of the light half.</param>
    /// <param name="lightEnd">The color at the end of the light half.</param>
    /// <param name="darkStart">The color at the start of the dark half.</param>
    /// <param name="darkEnd">The color at the end of the dark half.</param>
    /// <returns>The frozen brush.</returns>
    private static LinearGradientBrush CreateFill(Point end, Color lightStart, Color lightEnd, Color darkStart, Color darkEnd)
    {
        var brush = new LinearGradientBrush { StartPoint = new(0, 0), EndPoint = end };
        brush.GradientStops.Add(new(lightStart, 0));
        brush.GradientStops.Add(new(lightEnd, FillSplit));
        brush.GradientStops.Add(new(darkStart, FillSplit));
        brush.GradientStops.Add(new(darkEnd, 1));
        brush.Freeze();
        return brush;
    }

    /// <summary>Creates the frozen gradient of the gripper lines, relative to each line.</summary>
    /// <param name="end">The relative end point of the gradient.</param>
    /// <param name="dark">The color of the first half.</param>
    /// <param name="middle">The color the gradient reaches next.</param>
    /// <param name="light">The color at the end.</param>
    /// <returns>The frozen brush.</returns>
    private static LinearGradientBrush CreateGripperGlyph(Point end, Color dark, Color middle, Color light)
    {
        var brush = new LinearGradientBrush { StartPoint = new(0, 0), EndPoint = end };
        AddGlyphStops(brush, dark, middle, light);
        brush.Freeze();
        return brush;
    }

    /// <summary>Creates the frozen gradient of an arrow, which runs diagonally over the arrow in absolute units.</summary>
    /// <param name="dark">The color of the first half.</param>
    /// <param name="middle">The color the gradient reaches next.</param>
    /// <param name="light">The color at the end.</param>
    /// <returns>The frozen brush.</returns>
    private static LinearGradientBrush CreateArrowGlyph(Color dark, Color middle, Color light)
    {
        var brush = new LinearGradientBrush { MappingMode = BrushMappingMode.Absolute, StartPoint = new(0, 0), EndPoint = new(ArrowLength, ArrowLength) };
        AddGlyphStops(brush, dark, middle, light);
        brush.Freeze();
        return brush;
    }

    /// <summary>Adds the three stops every glyph gradient has.</summary>
    /// <param name="brush">The brush to add the stops to.</param>
    /// <param name="dark">The color of the first half.</param>
    /// <param name="middle">The color the gradient reaches next.</param>
    /// <param name="light">The color at the end.</param>
    private static void AddGlyphStops(LinearGradientBrush brush, Color dark, Color middle, Color light)
    {
        brush.GradientStops.Add(new(dark, FillSplit));
        brush.GradientStops.Add(new(middle, GlyphMiddle));
        brush.GradientStops.Add(new(light, 1));
    }

    /// <summary>Creates a frozen solid brush.</summary>
    /// <param name="color">The color.</param>
    /// <param name="opacity">The opacity.</param>
    /// <returns>The frozen brush.</returns>
    private static SolidColorBrush CreateSolid(Color color, double opacity)
    {
        var brush = new SolidColorBrush(color) { Opacity = opacity };
        brush.Freeze();
        return brush;
    }

    /// <summary>Creates a frozen one pixel pen.</summary>
    /// <param name="color">The color of the pen.</param>
    /// <param name="opacity">The opacity of the pen's brush.</param>
    /// <returns>The frozen pen.</returns>
    private static Pen CreatePen(Color color, double opacity)
    {
        var pen = new Pen(CreateSolid(color, opacity), LineThickness);
        pen.Freeze();
        return pen;
    }

    /// <summary>Creates a frozen triangle.</summary>
    /// <param name="start">The first corner.</param>
    /// <param name="tip">The corner the arrow points with.</param>
    /// <param name="end">The last corner.</param>
    /// <returns>The frozen geometry.</returns>
    private static PathGeometry CreateArrow(Point start, Point tip, Point end)
    {
        var figure = new PathFigure { StartPoint = start, IsClosed = true };
        figure.Segments.Add(new LineSegment(tip, true));
        figure.Segments.Add(new LineSegment(end, true));
        var geometry = new PathGeometry();
        geometry.Figures.Add(figure);
        geometry.Freeze();
        return geometry;
    }

    /// <summary>Draws the three lines of the gripper of a horizontal thumb.</summary>
    /// <param name="drawingContext">The drawing context.</param>
    /// <param name="brush">The brush of the lines.</param>
    /// <param name="bounds">The bounds inside the frame.</param>
    private static void DrawHorizontalGripper(DrawingContext drawingContext, Brush brush, Rect bounds)
    {
        if (bounds.Width <= GripperMinimumLength || bounds.Height <= GripperLineThickness)
        {
            return;
        }

        var height = Math.Min(GripperLineLength, bounds.Height);
        var x = bounds.X + ((bounds.Width * HalfLine) - GripperHalfSpan);
        var y = bounds.Y + ((bounds.Height - height) * HalfLine);
        for (var i = 0; i < GripperLineCount; i++)
        {
            var offset = i * GripperStep;
            drawingContext.DrawRectangle(GripperShadow, null, new(x + offset - HalfLine, y - HalfLine, GripperStep, height + LineThickness));
            drawingContext.DrawRectangle(brush, null, new(x + offset, y, GripperLineThickness, height));
        }
    }

    /// <summary>Draws the three lines of the gripper of a vertical thumb.</summary>
    /// <param name="drawingContext">The drawing context.</param>
    /// <param name="brush">The brush of the lines.</param>
    /// <param name="bounds">The bounds inside the frame.</param>
    private static void DrawVerticalGripper(DrawingContext drawingContext, Brush brush, Rect bounds)
    {
        if (bounds.Width <= GripperLineThickness || bounds.Height <= GripperMinimumLength)
        {
            return;
        }

        var width = Math.Min(GripperLineLength, bounds.Width);
        var x = bounds.X + ((bounds.Width - width) * HalfLine);
        var y = bounds.Y + ((bounds.Height * HalfLine) - GripperHalfSpan);
        for (var i = 0; i < GripperLineCount; i++)
        {
            var offset = i * GripperStep;
            drawingContext.DrawRectangle(GripperShadow, null, new(x - HalfLine, y + offset - HalfLine, width + LineThickness, GripperStep));
            drawingContext.DrawRectangle(brush, null, new(x, y + offset, width, GripperLineThickness));
        }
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
            matrix.Translate(bounds.X + (bounds.Width * HalfLine) - (glyphWidth * HalfLine), bounds.Y + (bounds.Height * HalfLine) - (glyphHeight * HalfLine));
            return new(matrix);
        }

        var widthScale = Math.Min(glyphWidth, bounds.Width) / glyphWidth;
        var heightScale = Math.Min(glyphHeight, bounds.Height) / glyphHeight;
        var x = ((bounds.X + (bounds.Width * HalfLine)) / widthScale) - (glyphWidth * HalfLine);
        var y = ((bounds.Y + (bounds.Height * HalfLine)) / heightScale) - (glyphHeight * HalfLine);
        if (!double.IsFinite(widthScale) || !double.IsFinite(heightScale) || !double.IsFinite(x) || !double.IsFinite(y))
        {
            return null;
        }

        matrix.Translate(x, y);
        matrix.Scale(widthScale, heightScale);
        return new(matrix);
    }

    /// <summary>Gets a value indicating whether the frame is drawn without the pointer over the element.</summary>
    /// <param name="glyph">The glyph of the element.</param>
    /// <returns>Whether the element is enabled or is a thumb, whose frame is always drawn.</returns>
    private bool HasRestingFrame(ScrollGlyph glyph) => IsEnabled || IsGripper(glyph);

    /// <summary>Selects the fill for the current state.</summary>
    /// <param name="glyph">The glyph of the element.</param>
    /// <returns>The fill, or null when the element has no fill.</returns>
    private LinearGradientBrush SelectFill(ScrollGlyph glyph)
    {
        var horizontal = IsHorizontal(glyph);
        if (RenderPressed)
        {
            return horizontal ? HorizontalPressedFill : VerticalPressedFill;
        }

        if (RenderMouseOver)
        {
            return horizontal ? HorizontalHoverFill : VerticalHoverFill;
        }

        if (!HasRestingFrame(glyph))
        {
            return null;
        }

        return horizontal ? HorizontalFill : VerticalFill;
    }

    /// <summary>Selects the outer border for the current state.</summary>
    /// <param name="glyph">The glyph of the element.</param>
    /// <returns>The pen, or null when the element has no outer border.</returns>
    private Pen SelectOuterBorder(ScrollGlyph glyph)
    {
        if (RenderPressed)
        {
            return PressedOuterBorder;
        }

        if (RenderMouseOver)
        {
            return HoverOuterBorder;
        }

        return HasRestingFrame(glyph) ? OuterBorder : null;
    }

    /// <summary>Selects the brush of the gripper lines or of the arrow for the current state.</summary>
    /// <param name="glyph">The glyph of the element.</param>
    /// <returns>The brush.</returns>
    private LinearGradientBrush SelectGlyph(ScrollGlyph glyph)
    {
        if (glyph == ScrollGlyph.HorizontalGripper)
        {
            return SelectByState(HorizontalGripperPressedGlyph, HorizontalGripperHoverGlyph, HorizontalGripperGlyph);
        }

        if (glyph == ScrollGlyph.VerticalGripper)
        {
            return SelectByState(VerticalGripperPressedGlyph, VerticalGripperHoverGlyph, VerticalGripperGlyph);
        }

        return SelectByState(ArrowPressedGlyph, ArrowHoverGlyph, IsEnabled ? ArrowGlyph : ArrowDisabledGlyph);
    }

    /// <summary>Selects one of three brushes by the pressed and pointer-over states.</summary>
    /// <param name="pressed">The brush used while pressed.</param>
    /// <param name="hover">The brush used under the pointer.</param>
    /// <param name="rest">The brush used otherwise.</param>
    /// <returns>The brush for the current state.</returns>
    private LinearGradientBrush SelectByState(LinearGradientBrush pressed, LinearGradientBrush hover, LinearGradientBrush rest)
    {
        if (RenderPressed)
        {
            return pressed;
        }

        return RenderMouseOver ? hover : rest;
    }

    /// <summary>Draws the shadow below the frame and takes its space from the bounds.</summary>
    /// <param name="drawingContext">The drawing context.</param>
    /// <param name="bounds">The bounds of the chrome.</param>
    /// <param name="glyph">The glyph of the element.</param>
    /// <returns>The bounds left for the frame.</returns>
    private Rect DrawShadow(DrawingContext drawingContext, Rect bounds, ScrollGlyph glyph)
    {
        if (bounds.Width <= 0 || bounds.Height <= TwoLines)
        {
            return bounds;
        }

        if (HasRestingFrame(glyph))
        {
            drawingContext.DrawRoundedRectangle(null, Shadow, new(bounds.X, bounds.Y + TwoLines, bounds.Width, bounds.Height - TwoLines), ShadowRadius, ShadowRadius);
        }

        return new(bounds.X, bounds.Y, Math.Max(0, bounds.Width - LineThickness), bounds.Height - LineThickness);
    }

    /// <summary>Draws the fill, the outer border and the inner border, and takes their space from the bounds.</summary>
    /// <param name="drawingContext">The drawing context.</param>
    /// <param name="bounds">The bounds left by the shadow.</param>
    /// <param name="glyph">The glyph of the element.</param>
    /// <returns>The bounds left for the glyph.</returns>
    private Rect DrawBorders(DrawingContext drawingContext, Rect bounds, ScrollGlyph glyph)
    {
        if (bounds.Width < TwoLines || bounds.Height < TwoLines)
        {
            return bounds;
        }

        Brush fill = SelectFill(glyph);
        if (SelectOuterBorder(glyph) is { } outer)
        {
            drawingContext.DrawRoundedRectangle(fill, outer, bounds, LineThickness, LineThickness);
            fill = null;
        }

        bounds.Inflate(-LineThickness, -LineThickness);
        if (bounds.Width < TwoLines || bounds.Height < TwoLines)
        {
            return bounds;
        }

        // Without an outer border the fill is drawn here, inside the line the border would have taken.
        var inner = HasRestingFrame(glyph) ? InnerBorder : null;
        if (inner is not null || fill is not null)
        {
            drawingContext.DrawRoundedRectangle(fill, inner, bounds, HalfLine, HalfLine);
        }

        bounds.Inflate(-LineThickness, -LineThickness);
        return bounds;
    }

    /// <summary>Draws the gripper or the arrow inside the frame.</summary>
    /// <param name="drawingContext">The drawing context.</param>
    /// <param name="bounds">The bounds inside the frame.</param>
    /// <param name="glyph">The glyph of the element.</param>
    private void DrawGlyph(DrawingContext drawingContext, Rect bounds, ScrollGlyph glyph)
    {
        if (bounds.Width <= 0 || bounds.Height <= 0 || glyph == ScrollGlyph.None)
        {
            return;
        }

        var brush = SelectGlyph(glyph);
        if (glyph == ScrollGlyph.HorizontalGripper)
        {
            DrawHorizontalGripper(drawingContext, brush, bounds);
            return;
        }

        if (glyph == ScrollGlyph.VerticalGripper)
        {
            DrawVerticalGripper(drawingContext, brush, bounds);
            return;
        }

        DrawArrow(drawingContext, brush, bounds, glyph);
    }

    /// <summary>Draws the arrow of an arrow button, centered in the bounds.</summary>
    /// <param name="drawingContext">The drawing context.</param>
    /// <param name="brush">The brush of the arrow.</param>
    /// <param name="bounds">The bounds inside the frame.</param>
    /// <param name="glyph">The arrow to draw.</param>
    private void DrawArrow(DrawingContext drawingContext, Brush brush, Rect bounds, ScrollGlyph glyph)
    {
        if (_arrowTransform is null || _arrowTransformGlyph != glyph)
        {
            var sideways = glyph is ScrollGlyph.LeftArrow or ScrollGlyph.RightArrow;
            _arrowTransform = CreateArrowTransform(bounds, sideways ? ArrowLength : ArrowBase, sideways ? ArrowBase : ArrowLength);
            _arrowTransformGlyph = glyph;
        }

        if (_arrowTransform is null)
        {
            return;
        }

        var geometry = glyph switch
        {
            ScrollGlyph.LeftArrow => LeftArrow,
            ScrollGlyph.RightArrow => RightArrow,
            ScrollGlyph.UpArrow => UpArrow,
            _ => DownArrow,
        };
        drawingContext.PushTransform(_arrowTransform);
        drawingContext.DrawGeometry(brush, null, geometry);
        drawingContext.Pop();
    }
}
