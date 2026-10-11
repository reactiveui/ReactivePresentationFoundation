// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/Themes/Shared/Microsoft/Windows/Themes/BulletChrome.cs.
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace Microsoft.Windows.Themes;

#nullable disable annotations

/// <summary>Draws the Luna and Royale look of a check box or, when round, of a radio button: the box, its glyph, and a glow under the pointer.</summary>
public sealed class BulletChrome : FrameworkElement
{
    /// <summary>Identifies the <see cref="Background"/> dependency property.</summary>
    public static readonly DependencyProperty BackgroundProperty = Control.BackgroundProperty.AddOwner(
        typeof(BulletChrome),
        new FrameworkPropertyMetadata(null, FrameworkPropertyMetadataOptions.AffectsRender));

    /// <summary>Identifies the <see cref="BorderBrush"/> dependency property.</summary>
    public static readonly DependencyProperty BorderBrushProperty = Border.BorderBrushProperty.AddOwner(
        typeof(BulletChrome),
        new FrameworkPropertyMetadata(null, FrameworkPropertyMetadataOptions.AffectsRender));

    /// <summary>Identifies the <see cref="BorderThickness"/> dependency property.</summary>
    public static readonly DependencyProperty BorderThicknessProperty = Border.BorderThicknessProperty.AddOwner(typeof(BulletChrome));

    /// <summary>Identifies the <see cref="RenderMouseOver"/> dependency property.</summary>
    public static readonly DependencyProperty RenderMouseOverProperty = DependencyProperty.Register(
        nameof(RenderMouseOver),
        typeof(bool),
        typeof(BulletChrome),
        new FrameworkPropertyMetadata(false, FrameworkPropertyMetadataOptions.AffectsRender));

    /// <summary>Identifies the <see cref="RenderPressed"/> dependency property.</summary>
    public static readonly DependencyProperty RenderPressedProperty = DependencyProperty.Register(
        nameof(RenderPressed),
        typeof(bool),
        typeof(BulletChrome),
        new FrameworkPropertyMetadata(false, FrameworkPropertyMetadataOptions.AffectsRender));

    /// <summary>Identifies the <see cref="IsChecked"/> dependency property.</summary>
    public static readonly DependencyProperty IsCheckedProperty = DependencyProperty.Register(
        nameof(IsChecked),
        typeof(bool?),
        typeof(BulletChrome),
        new FrameworkPropertyMetadata((bool?)false, FrameworkPropertyMetadataOptions.AffectsRender));

    /// <summary>Identifies the <see cref="IsRound"/> dependency property.</summary>
    public static readonly DependencyProperty IsRoundProperty = DependencyProperty.Register(
        nameof(IsRound),
        typeof(bool),
        typeof(BulletChrome),
        new FrameworkPropertyMetadata(false, FrameworkPropertyMetadataOptions.AffectsRender));

    /// <summary>The size of the box inside its border.</summary>
    private const double BoxSize = 11;

    /// <summary>The space the border of a radio button takes from a dimension; also the thickness of the glow and the inset of the indeterminate mark.</summary>
    private const double TwoUnits = 2;

    /// <summary>Half, which finds the center and places a line of one unit on its pixel.</summary>
    private const double Half = 0.5;

    /// <summary>The size a box must reach to show the glow, and must exceed to show a glyph; also the inset of the dot of a radio button.</summary>
    private const double FourUnits = 4;

    /// <summary>The smallest size in which the border is drawn.</summary>
    private const double MinimumBorderSize = 5;

    /// <summary>The size a radio button must exceed to show its dot.</summary>
    private const double MinimumDotSize = 8;

    /// <summary>The axis the check mark is mirrored at in a right to left layout.</summary>
    private const double CheckMarkCenter = 6.5;

    /// <summary>The border and the glyph of a disabled bullet.</summary>
    private static readonly SolidColorBrush DisabledBorder = Solid(Color.FromRgb(0xCA, 0xC8, 0xBB));

    /// <summary>The border pen of a disabled bullet.</summary>
    private static readonly Pen DisabledBorderPen = CreatePen(DisabledBorder, 1);

    /// <summary>The check mark.</summary>
    private static readonly Brush CheckMarkFill = Solid(Color.FromRgb(0x21, 0xA1, 0x21));

    /// <summary>The check mark and the indeterminate mark while pressed.</summary>
    private static readonly Brush CheckMarkPressedFill = Solid(Color.FromRgb(0x1A, 0x7E, 0x18));

    /// <summary>The indeterminate mark.</summary>
    private static readonly Brush IndeterminateFill = Solid(Color.FromRgb(0x73, 0xC2, 0x73));

    /// <summary>The dot of a checked radio button.</summary>
    private static readonly Brush RadioButtonGlyphFill = Diagonal(
        (Color.FromRgb(0x60, 0xCF, 0x5D), 0),
        (Color.FromRgb(0xAC, 0xEF, 0xAA), 0.302469134),
        (Color.FromRgb(0x13, 0x92, 0x10), 1));

    /// <summary>The fill of a pressed bullet.</summary>
    private static readonly Brush PressedBackground = Diagonal((Color.FromRgb(0xB2, 0xB2, 0xA9), 0), (Color.FromRgb(0xEB, 0xEA, 0xDA), 1));

    /// <summary>The glow of a check box under the pointer.</summary>
    private static readonly Pen CheckBoxHoverHighlight = CreatePen(Diagonal((Color.FromRgb(0xFF, 0xF0, 0xCF), 0), (Color.FromRgb(0xF8, 0xB3, 0x30), 1)), TwoUnits);

    /// <summary>The glow of a radio button under the pointer.</summary>
    private static readonly Pen RadioButtonHoverHighlight = CreatePen(Diagonal((Color.FromRgb(0xFE, 0xDF, 0x9C), 0), (Color.FromRgb(0xF9, 0xBB, 0x43), 1)), TwoUnits);

    /// <summary>The check mark, drawn for a box of thirteen units.</summary>
    private static readonly Geometry CheckMark = CreateCheckMark(new(3, 5), new(3, 7.8), new(5.5, 10.4), new(10.1, 5.8), new(10.1, 3), new(5.5, 7.6));

    /// <summary>Stores the border brush the cached pen was created for.</summary>
    private Brush _borderPenSource;

    /// <summary>Stores the pen created for the current border brush.</summary>
    private Pen _borderPen;

    /// <summary>Initializes static members of the <see cref="BulletChrome"/> class: a change of the enabled state draws the chrome again.</summary>
    static BulletChrome() =>
        IsEnabledProperty.OverrideMetadata(typeof(BulletChrome), new FrameworkPropertyMetadata(true, FrameworkPropertyMetadataOptions.AffectsRender));

    /// <summary>Gets or sets the fill of a bullet that is enabled and not pressed.</summary>
    public Brush Background
    {
        get => (Brush)GetValue(BackgroundProperty);
        set => SetValue(BackgroundProperty, value);
    }

    /// <summary>Gets or sets the brush of the border of an enabled bullet.</summary>
    public Brush BorderBrush
    {
        get => (Brush)GetValue(BorderBrushProperty);
        set => SetValue(BorderBrushProperty, value);
    }

    /// <summary>Gets or sets the thickness of the border of a check box. A radio button always has a border of one unit.</summary>
    public Thickness BorderThickness
    {
        get => (Thickness)GetValue(BorderThicknessProperty);
        set => SetValue(BorderThicknessProperty, value);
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

    /// <summary>Gets or sets whether the bullet is checked; null for the indeterminate state.</summary>
    public bool? IsChecked
    {
        get => (bool?)GetValue(IsCheckedProperty);
        set => SetValue(IsCheckedProperty, value);
    }

    /// <summary>Gets or sets a value indicating whether the bullet is a radio button instead of a check box.</summary>
    public bool IsRound
    {
        get => (bool)GetValue(IsRoundProperty);
        set => SetValue(IsRoundProperty, value);
    }

    /// <summary>Asks for the size of the box and its border.</summary>
    /// <param name="availableSize">The available size.</param>
    /// <returns>Eleven units plus the border in each dimension, at most the available size.</returns>
    protected override Size MeasureOverride(Size availableSize)
    {
        var thickness = BorderThickness;
        var isRound = IsRound;
        var borderWidth = isRound ? TwoUnits : thickness.Left + thickness.Right;
        var borderHeight = isRound ? TwoUnits : thickness.Top + thickness.Bottom;
        return new(Math.Min(BoxSize + borderWidth, availableSize.Width), Math.Min(BoxSize + borderHeight, availableSize.Height));
    }

    /// <summary>Draws the bullet.</summary>
    /// <param name="drawingContext">The drawing context.</param>
    protected override void OnRender(DrawingContext drawingContext)
    {
        ArgumentNullException.ThrowIfNull(drawingContext);
        var bounds = new Rect(0, 0, ActualWidth, ActualHeight);
        if (IsRound)
        {
            DrawRound(drawingContext, bounds);
            return;
        }

        var thickness = BorderThickness;
        var isUnitThickness = thickness == new Thickness(1);
        var inner = new Rect(
            thickness.Left,
            thickness.Top,
            Math.Max(0, bounds.Width - thickness.Left - thickness.Right),
            Math.Max(0, bounds.Height - thickness.Top - thickness.Bottom));
        var enabled = IsEnabled;
        if (GetBackground(enabled) is { } fill && inner.Width > TwoUnits && inner.Height > TwoUnits)
        {
            drawingContext.DrawRectangle(fill, null, inner);
        }

        if (HasGlow(enabled) && inner.Width >= FourUnits && inner.Height >= FourUnits)
        {
            drawingContext.DrawRectangle(null, CheckBoxHoverHighlight, new(inner.Left + 1, inner.Top + 1, inner.Width - TwoUnits, inner.Height - TwoUnits));
        }

        DrawBoxGlyph(drawingContext, inner, isUnitThickness, enabled);
        DrawBoxBorder(drawingContext, bounds, thickness, isUnitThickness, enabled);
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

    /// <summary>Creates a frozen gradient from the upper left to the lower right corner.</summary>
    /// <param name="stops">The colors and offsets of the gradient stops.</param>
    /// <returns>The frozen brush.</returns>
    private static LinearGradientBrush Diagonal(params ReadOnlySpan<(Color Color, double Offset)> stops)
    {
        var brush = new LinearGradientBrush { StartPoint = default, EndPoint = new(1, 1) };
        foreach (var (color, offset) in stops)
        {
            brush.GradientStops.Add(new(color, offset));
        }

        brush.Freeze();
        return brush;
    }

    /// <summary>Creates the check mark: a filled, closed figure without an outline.</summary>
    /// <param name="points">The corners of the check mark.</param>
    /// <returns>The frozen geometry.</returns>
    private static StreamGeometry CreateCheckMark(params ReadOnlySpan<Point> points)
    {
        var geometry = new StreamGeometry();
        using (var context = geometry.Open())
        {
            context.BeginFigure(points[0], true, true);
            foreach (var point in points[1..])
            {
                context.LineTo(point, false, false);
            }
        }

        geometry.Freeze();
        return geometry;
    }

    /// <summary>Creates the geometry of a frame: a rectangle with the rectangle inside its border cut out.</summary>
    /// <param name="rect">The outer rectangle.</param>
    /// <param name="thickness">The thickness of the frame.</param>
    /// <returns>The geometry.</returns>
    private static PathGeometry CreateFrame(Rect rect, Thickness thickness)
    {
        var inner = new Rect(
            rect.Left + thickness.Left,
            rect.Top + thickness.Top,
            Math.Max(0.0, rect.Width - thickness.Left - thickness.Right),
            Math.Max(0.0, rect.Height - thickness.Top - thickness.Bottom));
        var geometry = new PathGeometry();
        geometry.Figures.Add(CreateRectangleFigure(rect));
        geometry.Figures.Add(CreateRectangleFigure(inner));
        return geometry;
    }

    /// <summary>Creates the closed figure of a rectangle.</summary>
    /// <param name="rect">The rectangle.</param>
    /// <returns>The figure.</returns>
    private static PathFigure CreateRectangleFigure(Rect rect)
    {
        var figure = new PathFigure { StartPoint = rect.TopLeft, IsClosed = true };
        figure.Segments.Add(new LineSegment(rect.TopRight, true));
        figure.Segments.Add(new LineSegment(rect.BottomRight, true));
        figure.Segments.Add(new LineSegment(rect.BottomLeft, true));
        return figure;
    }

    /// <summary>Gets the fill for the state of the bullet.</summary>
    /// <param name="enabled">Whether the bullet is enabled.</param>
    /// <returns>White for a disabled bullet, the pressed fill, else <see cref="Background"/>; may be null.</returns>
    private Brush GetBackground(bool enabled)
    {
        if (!enabled)
        {
            return Brushes.White;
        }

        return RenderPressed ? PressedBackground : Background;
    }

    /// <summary>Determines whether the bullet shows the glow of the pointer.</summary>
    /// <param name="enabled">Whether the bullet is enabled.</param>
    /// <returns>Whether the pointer is over an enabled bullet that is not pressed.</returns>
    private bool HasGlow(bool enabled) => enabled && RenderMouseOver && !RenderPressed;

    /// <summary>Draws a radio button: its round face, the glow, the dot and the round border.</summary>
    /// <param name="dc">The drawing context.</param>
    /// <param name="bounds">The bounds of the chrome.</param>
    private void DrawRound(DrawingContext dc, Rect bounds)
    {
        var enabled = IsEnabled;
        var center = new Point(bounds.Width * Half, bounds.Height * Half);
        var smallest = Math.Min(bounds.Width, bounds.Height);
        if (GetBackground(enabled) is { } fill && smallest > TwoUnits)
        {
            dc.DrawEllipse(fill, null, center, center.X - 1, center.Y - 1);
        }

        if (HasGlow(enabled) && smallest >= FourUnits)
        {
            dc.DrawEllipse(null, RadioButtonHoverHighlight, center, center.X - TwoUnits, center.Y - TwoUnits);
        }

        if (GetRoundGlyph(enabled) is { } dot && smallest > MinimumDotSize)
        {
            dc.DrawEllipse(dot, null, center, center.X - FourUnits, center.Y - FourUnits);
        }

        if (smallest < MinimumBorderSize || (enabled ? GetBorderPen() : DisabledBorderPen) is not { } pen)
        {
            return;
        }

        dc.DrawEllipse(null, pen, center, center.X - Half, center.Y - Half);
    }

    /// <summary>Gets the dot of a radio button for its state.</summary>
    /// <param name="enabled">Whether the radio button is enabled.</param>
    /// <returns>The green dot of a checked radio button; the gray dot of a disabled one that is not unchecked; else null.</returns>
    private Brush GetRoundGlyph(bool enabled)
    {
        var isChecked = IsChecked;
        if (!enabled)
        {
            return isChecked == false ? null : DisabledBorder;
        }

        return isChecked == true ? RadioButtonGlyphFill : null;
    }

    /// <summary>Gets the glyph of a check box for its state.</summary>
    /// <param name="enabled">Whether the check box is enabled.</param>
    /// <param name="isChecked">Whether the check box is checked; null for the indeterminate state.</param>
    /// <returns>The brush of the check mark or of the indeterminate mark; null for an unchecked box.</returns>
    private Brush GetBoxGlyph(bool enabled, bool? isChecked)
    {
        if (isChecked == false)
        {
            return null;
        }

        if (!enabled)
        {
            return DisabledBorder;
        }

        if (RenderPressed)
        {
            return CheckMarkPressedFill;
        }

        return isChecked == true ? CheckMarkFill : IndeterminateFill;
    }

    /// <summary>Draws the check mark or the indeterminate mark of a check box.</summary>
    /// <param name="dc">The drawing context.</param>
    /// <param name="inner">The bounds inside the border.</param>
    /// <param name="isUnitThickness">Whether the border is one unit thick on every side, which is what the check mark is drawn for.</param>
    /// <param name="enabled">Whether the check box is enabled.</param>
    private void DrawBoxGlyph(DrawingContext dc, Rect inner, bool isUnitThickness, bool enabled)
    {
        var isChecked = IsChecked;
        if (GetBoxGlyph(enabled, isChecked) is not { } glyph || inner.Width <= FourUnits || inner.Height <= FourUnits)
        {
            return;
        }

        if (isChecked is null)
        {
            dc.DrawRectangle(glyph, null, new(inner.Left + TwoUnits, inner.Top + TwoUnits, inner.Width - FourUnits, inner.Height - FourUnits));
            return;
        }

        var mirrored = FlowDirection == FlowDirection.RightToLeft;
        if (!isUnitThickness)
        {
            dc.PushTransform(new TranslateTransform(inner.Left - 1, inner.Top - 1));
        }

        if (mirrored)
        {
            dc.PushTransform(new ScaleTransform(-1, 1, CheckMarkCenter, 0));
        }

        dc.DrawGeometry(glyph, null, CheckMark);
        if (mirrored)
        {
            dc.Pop();
        }

        if (isUnitThickness)
        {
            return;
        }

        dc.Pop();
    }

    /// <summary>Draws the border of a check box: a line for a border of one unit, else a frame of the border thickness.</summary>
    /// <param name="dc">The drawing context.</param>
    /// <param name="bounds">The bounds of the chrome.</param>
    /// <param name="thickness">The thickness of the border.</param>
    /// <param name="isUnitThickness">Whether the border is one unit thick on every side.</param>
    /// <param name="enabled">Whether the check box is enabled.</param>
    private void DrawBoxBorder(DrawingContext dc, Rect bounds, Thickness thickness, bool isUnitThickness, bool enabled)
    {
        if (bounds.Width < MinimumBorderSize || bounds.Height < MinimumBorderSize)
        {
            return;
        }

        if (!isUnitThickness)
        {
            if ((enabled ? BorderBrush : DisabledBorder) is { } brush)
            {
                dc.DrawGeometry(brush, null, CreateFrame(bounds, thickness));
            }

            return;
        }

        if ((enabled ? GetBorderPen() : DisabledBorderPen) is not { } pen)
        {
            return;
        }

        dc.DrawRectangle(null, pen, new(bounds.Left + Half, bounds.Top + Half, bounds.Width - 1, bounds.Height - 1));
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
