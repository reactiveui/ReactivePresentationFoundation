// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/Themes/PresentationFramework.AeroLite/Microsoft/Windows/Themes/ScrollChrome.cs.
using System.Windows;
using System.Windows.Media;

namespace Microsoft.Windows.Themes;

#nullable disable annotations

/// <summary>Draws the AeroLite look of scroll bar thumbs: a flat fill with a border and three gripper lines. Without a gripper glyph nothing is drawn.</summary>
public sealed class ScrollChrome : FrameworkElement
{
    /// <summary>Identifies the scroll glyph attached dependency property.</summary>
    public static readonly DependencyProperty ScrollGlyphProperty = DependencyProperty.RegisterAttached(
        nameof(ScrollGlyph),
        typeof(ScrollGlyph),
        typeof(ScrollChrome),
        new FrameworkPropertyMetadata(ScrollGlyph.None, FrameworkPropertyMetadataOptions.AffectsRender),
        IsValidScrollGlyph);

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

    /// <summary>The offset that centers a one pixel line on a pixel.</summary>
    private const double HalfLine = 0.5;

    /// <summary>The smallest size in which the border is drawn.</summary>
    private const double TwoLines = 2;

    /// <summary>The length a thumb must exceed along its bar to show a gripper.</summary>
    private const double MinimumGripperLength = 15;

    /// <summary>The largest length of a gripper line.</summary>
    private const double GripperLineLength = 7;

    /// <summary>The thickness of a gripper line.</summary>
    private const double GripperLineThickness = 2;

    /// <summary>The distance between the starts of two gripper lines.</summary>
    private const int GripperLineStep = 3;

    /// <summary>The span from the first gripper line to the last.</summary>
    private const int GripperSpan = 9;

    /// <summary>The distance from the middle of the thumb to the first gripper line.</summary>
    private const double GripperStart = 4;

    /// <summary>The fill of a thumb at rest.</summary>
    private static readonly SolidColorBrush ThumbFill = Solid(Color.FromArgb(0xFF, 0xDD, 0xDD, 0xDD));

    /// <summary>The fill of a thumb under the pointer and of a pressed thumb.</summary>
    private static readonly SolidColorBrush ThumbActiveFill = Solid(Color.FromArgb(0xFF, 0xBD, 0xE6, 0xFD));

    /// <summary>The border of a thumb at rest.</summary>
    private static readonly Pen ThumbBorder = CreatePen(Color.FromRgb(0xA3, 0xA3, 0xA3));

    /// <summary>The border of a thumb under the pointer.</summary>
    private static readonly Pen ThumbHoverBorder = CreatePen(Color.FromRgb(0x21, 0xA1, 0xC4));

    /// <summary>The border of a pressed thumb.</summary>
    private static readonly Pen ThumbPressedBorder = CreatePen(Color.FromRgb(0x00, 0x73, 0x94));

    /// <summary>The gripper lines of an enabled thumb.</summary>
    private static readonly SolidColorBrush EnabledGlyph = Solid(Color.FromArgb(0xFF, 0x00, 0x00, 0x00));

    /// <summary>Initializes static members of the <see cref="ScrollChrome"/> class: a change of the enabled state draws the chrome again.</summary>
    static ScrollChrome() =>
        IsEnabledProperty.OverrideMetadata(typeof(ScrollChrome), new FrameworkPropertyMetadata(true, FrameworkPropertyMetadataOptions.AffectsRender));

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

    /// <summary>Gets the fill of the thumb for its state.</summary>
    private SolidColorBrush Fill => RenderPressed || RenderMouseOver ? ThumbActiveFill : ThumbFill;

    /// <summary>Gets the border of the thumb for its state.</summary>
    private Pen Border
    {
        get
        {
            if (RenderPressed)
            {
                return ThumbPressedBorder;
            }

            return RenderMouseOver ? ThumbHoverBorder : ThumbBorder;
        }
    }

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
    protected override Size MeasureOverride(Size availableSize) => default;

    /// <summary>Takes the size it is given.</summary>
    /// <param name="finalSize">The size the parent gives the chrome.</param>
    /// <returns>The same size.</returns>
    protected override Size ArrangeOverride(Size finalSize) => finalSize;

    /// <summary>Draws the thumb.</summary>
    /// <param name="drawingContext">The drawing context.</param>
    protected override void OnRender(DrawingContext drawingContext)
    {
        ArgumentNullException.ThrowIfNull(drawingContext);
        var glyph = ScrollGlyph;
        if (glyph == ScrollGlyph.None)
        {
            return;
        }

        var bounds = GetThumbBounds(glyph);
        if (bounds.Width >= TwoLines && bounds.Height >= TwoLines)
        {
            drawingContext.DrawRectangle(Fill, Border, bounds);
        }

        if (bounds.Width <= 0 || bounds.Height <= 0)
        {
            return;
        }

        DrawGripper(drawingContext, glyph, bounds);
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

    /// <summary>Creates a frozen pen of one pixel.</summary>
    /// <param name="color">The color.</param>
    /// <returns>The frozen pen.</returns>
    private static Pen CreatePen(Color color)
    {
        var pen = new Pen { Thickness = 1, Brush = new SolidColorBrush(color) };
        pen.Freeze();
        return pen;
    }

    /// <summary>Determines whether a value is a glyph this theme knows.</summary>
    /// <param name="o">The value.</param>
    /// <returns>Whether the value can be set.</returns>
    private static bool IsValidScrollGlyph(object o) => (ScrollGlyph)o is ScrollGlyph.None or ScrollGlyph.VerticalGripper or ScrollGlyph.HorizontalGripper;

    /// <summary>Gets the bounds of the thumb inside the chrome.</summary>
    /// <param name="glyph">The gripper.</param>
    /// <returns>The bounds: the middle of the one pixel border, with a one pixel gap towards the content next to the bar.</returns>
    private Rect GetThumbBounds(ScrollGlyph glyph)
    {
        var (x, y, width, height) = (0.0, 0.0, ActualWidth, ActualHeight);
        if (width >= 1 && height >= 1)
        {
            (x, y, width, height) = (HalfLine, HalfLine, width - 1, height - 1);
        }

        if (glyph == ScrollGlyph.HorizontalGripper && height >= 1)
        {
            return new(x, y + 1, width, height - 1);
        }

        return glyph == ScrollGlyph.VerticalGripper && width >= 1 ? new(x + 1, y, width - 1, height) : new(x, y, width, height);
    }

    /// <summary>Draws the three gripper lines across the middle of a thumb that is long enough for them.</summary>
    /// <param name="dc">The drawing context.</param>
    /// <param name="glyph">The gripper.</param>
    /// <param name="bounds">The bounds of the thumb.</param>
    private void DrawGripper(DrawingContext dc, ScrollGlyph glyph, Rect bounds)
    {
        var brush = IsEnabled ? EnabledGlyph : SystemColors.GrayTextBrush;
        var isHorizontal = glyph == ScrollGlyph.HorizontalGripper;
        var along = isHorizontal ? bounds.Width : bounds.Height;
        var across = isHorizontal ? bounds.Height : bounds.Width;
        if (along <= MinimumGripperLength || across <= GripperLineThickness)
        {
            return;
        }

        var length = Math.Min(GripperLineLength, across);
        var alongStart = (along / TwoLines) - GripperStart;
        var acrossStart = (across - length) / TwoLines;
        for (var offset = 0; offset < GripperSpan; offset += GripperLineStep)
        {
            dc.DrawRectangle(
                brush,
                null,
                isHorizontal
                    ? new(bounds.X + alongStart + offset, bounds.Y + acrossStart, GripperLineThickness, length)
                    : new(bounds.X + acrossStart, bounds.Y + alongStart + offset, length, GripperLineThickness));
        }
    }
}
