// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/Themes/PresentationFramework.Aero/Microsoft/Windows/Themes/BulletChrome.cs.
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace Microsoft.Windows.Themes;

#nullable disable annotations

/// <summary>Draws the Aero look of check box and radio button bullets.</summary>
/// <remarks>State changes are drawn immediately, which is what WPF does when client area animation is unavailable.</remarks>
public sealed class BulletChrome : FrameworkElement
{
    /// <summary>Identifies the background dependency property.</summary>
    public static readonly DependencyProperty BackgroundProperty = Control.BackgroundProperty.AddOwner(
        typeof(BulletChrome),
        new FrameworkPropertyMetadata(null, FrameworkPropertyMetadataOptions.AffectsRender));

    /// <summary>Identifies the border brush dependency property.</summary>
    public static readonly DependencyProperty BorderBrushProperty = Border.BorderBrushProperty.AddOwner(
        typeof(BulletChrome),
        new FrameworkPropertyMetadata(null, FrameworkPropertyMetadataOptions.AffectsRender));

    /// <summary>Identifies the render mouse over dependency property.</summary>
    public static readonly DependencyProperty RenderMouseOverProperty = DependencyProperty.Register(
        nameof(RenderMouseOver),
        typeof(bool),
        typeof(BulletChrome),
        new FrameworkPropertyMetadata(false, FrameworkPropertyMetadataOptions.AffectsRender));

    /// <summary>Identifies the render pressed dependency property.</summary>
    public static readonly DependencyProperty RenderPressedProperty = DependencyProperty.Register(
        nameof(RenderPressed),
        typeof(bool),
        typeof(BulletChrome),
        new FrameworkPropertyMetadata(false, FrameworkPropertyMetadataOptions.AffectsRender));

    /// <summary>Identifies the is checked dependency property.</summary>
    public static readonly DependencyProperty IsCheckedProperty = DependencyProperty.Register(
        nameof(IsChecked),
        typeof(bool?),
        typeof(BulletChrome),
        new FrameworkPropertyMetadata((bool?)false, FrameworkPropertyMetadataOptions.AffectsRender));

    /// <summary>Identifies the is round dependency property.</summary>
    public static readonly DependencyProperty IsRoundProperty = DependencyProperty.Register(
        nameof(IsRound),
        typeof(bool),
        typeof(BulletChrome),
        new FrameworkPropertyMetadata(false, FrameworkPropertyMetadataOptions.AffectsRender));

    /// <summary>The size of a square bullet.</summary>
    private const double SquareSize = 13;

    /// <summary>The size of a round bullet.</summary>
    private const double RoundSize = 12;

    /// <summary>The thickness of the border and of the inner border.</summary>
    private const double LineThickness = 1;

    /// <summary>The offset that centers a one pixel line on a pixel, and the factor that halves a size.</summary>
    private const double HalfLine = 0.5;

    /// <summary>The border taken from both sides of a dimension.</summary>
    private const double BorderBoth = 2;

    /// <summary>The size the bullet must exceed for the background to be drawn.</summary>
    private const double MinimumBackgroundSize = 4;

    /// <summary>The smallest size at which the border is drawn.</summary>
    private const double MinimumBorderSize = 5;

    /// <summary>The smallest size at which the inner fill and the inner border are drawn.</summary>
    private const double MinimumInnerSize = 6;

    /// <summary>The inset of the inner fill and of the round glyph from the outer edge.</summary>
    private const double InnerFillInset = 3;

    /// <summary>The inner fill inset taken from both sides of a dimension.</summary>
    private const double InnerFillInsetBoth = InnerFillInset + InnerFillInset;

    /// <summary>The inset of the center of the inner border line from the outer edge.</summary>
    private const double InnerBorderInset = 2.5;

    /// <summary>The inner border inset taken from both sides of a dimension.</summary>
    private const double InnerBorderInsetBoth = InnerBorderInset + InnerBorderInset;

    /// <summary>The horizontal center of the check mark, around which it is mirrored for right to left content.</summary>
    private const double CheckMarkCenter = 6.5;

    /// <summary>The thickness of the white outline of the check mark.</summary>
    private const double CheckMarkStrokeThickness = 1.5;

    /// <summary>The opacity of the check mark preview while pressed and of the disabled radio glyph.</summary>
    private const double FadedOpacity = 0.7;

    /// <summary>The offset at which the inner fill gradients start to change.</summary>
    private const double FillStart = 0.2;

    /// <summary>The offset at which the inner fill gradients stop changing.</summary>
    private const double FillEnd = 0.8;

    /// <summary>The first offset of the resting and disabled check box inner borders.</summary>
    private const double Quarter = 0.25;

    /// <summary>The first offset of the hover and pressed check box inner borders.</summary>
    private const double StateEdge = 0.3;

    /// <summary>The middle offset of the linear gradients.</summary>
    private const double Middle = 0.5;

    /// <summary>The offset at which the bright core of the radio glyph ends.</summary>
    private const double RadioCore = 0.1;

    /// <summary>The offset of the middle color of the radio glyph.</summary>
    private const double RadioMiddle = 0.35;

    /// <summary>The check mark of a checked square bullet.</summary>
    private static readonly Geometry CheckMark = CreateCheckMark(
        new(9, 1.833),
        new(10.667, 3.167),
        new(7, 10.667),
        new(5.333, 10.667),
        new(3.333, 8.167),
        new(3.333, 6.833),
        new(4.833, 6.5),
        new(6, 8));

    /// <summary>The area of the highlight drawn over an indeterminate square bullet.</summary>
    private static readonly Rect IndeterminateHighlightBounds = new(3.5, 3.5, 6, 6);

    /// <summary>The white outline of the check mark.</summary>
    private static readonly Pen CheckMarkStroke = CreatePen(CreateSolid(Colors.White, 1), CheckMarkStrokeThickness);

    /// <summary>The white outline of the check mark while pressed.</summary>
    private static readonly Pen CheckMarkPressedStroke = CreatePen(CreateSolid(Colors.White, FadedOpacity), CheckMarkStrokeThickness);

    /// <summary>The fill of the check mark.</summary>
    private static readonly Brush CheckMarkFill = CreateSolid(Color.FromRgb(0x31, 0x34, 0x7C), 1);

    /// <summary>The fill of the check mark while pressed.</summary>
    private static readonly Brush CheckMarkPressedFill = CreateSolid(Color.FromRgb(0x31, 0x34, 0x7C), FadedOpacity);

    /// <summary>The fill of the check mark while disabled.</summary>
    private static readonly Brush CheckMarkDisabledFill = CreateSolid(Color.FromRgb(0xAE, 0xB7, 0xCF), 1);

    /// <summary>The outline of the radio glyph.</summary>
    private static readonly Pen RadioGlyphStroke = CreatePen(CreateSolid(Color.FromRgb(0x19, 0x3B, 0x55), 1), LineThickness);

    /// <summary>The outline of the radio glyph while disabled.</summary>
    private static readonly Pen RadioGlyphDisabledStroke = CreatePen(CreateSolid(Color.FromRgb(0xA2, 0xAE, 0xB9), 1), LineThickness);

    /// <summary>The fill of the radio glyph.</summary>
    private static readonly Brush RadioGlyphFill = CreateRadial(
        1,
        (Color.FromRgb(0xE5, 0xE5, 0xE5), RadioCore),
        (Color.FromRgb(0x5D, 0xCE, 0xDD), RadioMiddle),
        (Color.FromRgb(0x0B, 0x82, 0xC7), 1));

    /// <summary>The fill of the radio glyph under the pointer.</summary>
    private static readonly Brush RadioGlyphHoverFill = CreateRadial(
        1,
        (Color.FromRgb(0xFF, 0xFF, 0xFF), RadioCore),
        (Color.FromRgb(0x74, 0xFF, 0xFF), RadioMiddle),
        (Color.FromRgb(0x0D, 0xA0, 0xF3), 1));

    /// <summary>The fill of the radio glyph while pressed.</summary>
    private static readonly Brush RadioGlyphPressedFill = CreateRadial(
        1,
        (Color.FromRgb(0x95, 0xD9, 0xFC), 0),
        (Color.FromRgb(0x3A, 0x84, 0xAA), RadioMiddle),
        (Color.FromRgb(0x07, 0x54, 0x83), 1));

    /// <summary>The fill of the radio glyph while disabled.</summary>
    private static readonly Brush RadioGlyphDisabledFill = CreateRadial(
        FadedOpacity,
        (Color.FromRgb(0xC9, 0xD5, 0xDE), 0),
        (Color.FromRgb(0xC0, 0xE3, 0xE8), RadioMiddle),
        (Color.FromRgb(0xB0, 0xD4, 0xE9), 1));

    /// <summary>The highlight over an indeterminate square bullet.</summary>
    private static readonly Pen IndeterminateHighlight = CreatePen(
        CreateDiagonal(
            (Color.FromArgb(0x80, 0xFF, 0xFF, 0xFF), 0),
            (Color.FromArgb(0x00, 0xFF, 0xFF, 0xFF), Middle),
            (Color.FromArgb(0x00, 0x33, 0x33, 0xA0), Middle),
            (Color.FromArgb(0x00, 0x33, 0x33, 0xA0), 1)),
        LineThickness);

    /// <summary>The highlight over an indeterminate square bullet under the pointer.</summary>
    private static readonly Pen IndeterminateHoverHighlight = CreatePen(
        CreateDiagonal(
            (Color.FromArgb(0x80, 0xFF, 0xFF, 0xFF), 0),
            (Color.FromArgb(0x00, 0xFF, 0xFF, 0xFF), Middle),
            (Color.FromArgb(0x00, 0x33, 0x33, 0xA0), Middle),
            (Color.FromArgb(0x80, 0x33, 0x33, 0xA0), 1)),
        LineThickness);

    /// <summary>The highlight over an indeterminate square bullet while pressed.</summary>
    private static readonly Pen IndeterminatePressedHighlight = CreatePen(
        CreateDiagonal(
            (Color.FromArgb(0x00, 0xFF, 0xFF, 0xFF), Middle),
            (Color.FromArgb(0x20, 0xFF, 0xFF, 0xFF), 1)),
        LineThickness);

    /// <summary>The overlay drawn over the background under the pointer.</summary>
    private static readonly Brush HoverBackgroundOverlay = CreateSolid(Color.FromRgb(0xDE, 0xF9, 0xFA), 1);

    /// <summary>The overlay drawn over the background while pressed.</summary>
    private static readonly Brush PressedBackgroundOverlay = CreateSolid(Color.FromRgb(0xC2, 0xE4, 0xF6), 1);

    /// <summary>The overlay drawn over the background while disabled.</summary>
    private static readonly Brush DisabledBackgroundOverlay = CreateSolid(Color.FromRgb(0xF4, 0xF4, 0xF4), 1);

    /// <summary>The border drawn under the pointer.</summary>
    private static readonly Pen HoverBorderOverlay = CreatePen(CreateSolid(Color.FromRgb(0x3C, 0x7F, 0xB1), 1), LineThickness);

    /// <summary>The border drawn while pressed.</summary>
    private static readonly Pen PressedBorderOverlay = CreatePen(CreateSolid(Color.FromRgb(0x2C, 0x62, 0x8B), 1), LineThickness);

    /// <summary>The border drawn while disabled.</summary>
    private static readonly Pen DisabledBorderOverlay = CreatePen(CreateSolid(Color.FromRgb(0xAD, 0xB2, 0xB5), 1), LineThickness);

    /// <summary>The inner border of a check box.</summary>
    private static readonly Pen CheckBoxInnerBorder = CreatePen(
        CreateDiagonal(
            (Color.FromRgb(0xAE, 0xB3, 0xB9), Quarter),
            (Color.FromRgb(0xC2, 0xC4, 0xC6), Middle),
            (Color.FromRgb(0xEA, 0xEB, 0xEB), 1)),
        LineThickness);

    /// <summary>The inner border of a check box under the pointer.</summary>
    private static readonly Pen CheckBoxHoverInnerBorder = CreatePen(
        CreateDiagonal(
            (Color.FromRgb(0x79, 0xC6, 0xF9), StateEdge),
            (Color.FromRgb(0x79, 0xC6, 0xF9), Middle),
            (Color.FromRgb(0xD2, 0xED, 0xFD), 1)),
        LineThickness);

    /// <summary>The inner border of a check box while pressed.</summary>
    private static readonly Pen CheckBoxPressedInnerBorder = CreatePen(
        CreateDiagonal(
            (Color.FromRgb(0x54, 0xA6, 0xD5), StateEdge),
            (Color.FromRgb(0x5E, 0xB5, 0xE4), Middle),
            (Color.FromRgb(0xC4, 0xE5, 0xF6), 1)),
        LineThickness);

    /// <summary>The inner border of a disabled bullet that is not indeterminate.</summary>
    private static readonly Pen CheckBoxDisabledInnerBorder = CreatePen(
        CreateDiagonal(
            (Color.FromRgb(0xE1, 0xE3, 0xE5), Quarter),
            (Color.FromRgb(0xE8, 0xE9, 0xEA), Middle),
            (Color.FromRgb(0xF3, 0xF3, 0xF3), 1)),
        LineThickness);

    /// <summary>The inner border of an indeterminate check box.</summary>
    private static readonly Pen IndeterminateInnerBorder = CreatePen(
        CreateDiagonal(
            (Color.FromRgb(0x2A, 0x62, 0x8D), 0),
            (Color.FromRgb(0x24, 0x54, 0x79), Middle),
            (Color.FromRgb(0x19, 0x3B, 0x55), 1)),
        LineThickness);

    /// <summary>The inner border of an indeterminate check box under the pointer.</summary>
    private static readonly Pen IndeterminateHoverInnerBorder = CreatePen(
        CreateDiagonal(
            (Color.FromRgb(0x29, 0x62, 0x8D), 0),
            (Color.FromRgb(0x24, 0x54, 0x79), Middle),
            (Color.FromRgb(0x19, 0x3B, 0x55), 1)),
        LineThickness);

    /// <summary>The inner border of an indeterminate check box while pressed.</summary>
    private static readonly Pen IndeterminatePressedInnerBorder = CreatePen(
        CreateDiagonal(
            (Color.FromRgb(0x19, 0x3B, 0x55), 0),
            (Color.FromRgb(0x24, 0x54, 0x79), Middle),
            (Color.FromRgb(0x29, 0x62, 0x8D), 1)),
        LineThickness);

    /// <summary>The inner border of a disabled indeterminate bullet.</summary>
    private static readonly Pen IndeterminateDisabledInnerBorder = CreatePen(
        CreateDiagonal(
            (Color.FromRgb(0xBF, 0xD0, 0xDD), 0),
            (Color.FromRgb(0xBD, 0xCB, 0xD7), Middle),
            (Color.FromRgb(0xBA, 0xC4, 0xCC), 1)),
        LineThickness);

    /// <summary>The inner border of a radio button.</summary>
    private static readonly Pen RadioInnerBorder = CreatePen(
        CreateDiagonal(
            (Color.FromRgb(0xB3, 0xB8, 0xBD), 0),
            (Color.FromRgb(0xEB, 0xEB, 0xEB), 1)),
        LineThickness);

    /// <summary>The inner border of a radio button under the pointer.</summary>
    private static readonly Pen RadioHoverInnerBorder = CreatePen(
        CreateDiagonal(
            (Color.FromRgb(0x80, 0xCA, 0xF9), 0),
            (Color.FromRgb(0xD2, 0xEE, 0xFD), 1)),
        LineThickness);

    /// <summary>The inner border of a radio button while pressed.</summary>
    private static readonly Pen RadioPressedInnerBorder = CreatePen(
        CreateDiagonal(
            (Color.FromRgb(0x5C, 0xAA, 0xD7), 0),
            (Color.FromRgb(0xC3, 0xE4, 0xF6), 1)),
        LineThickness);

    /// <summary>The inner fill of a bullet that is not indeterminate.</summary>
    private static readonly GradientBrush CheckBoxInnerFill = CreateDiagonal(
        (Color.FromRgb(0xCB, 0xCF, 0xD5), FillStart),
        (Color.FromRgb(0xF7, 0xF7, 0xF7), FillEnd));

    /// <summary>The inner fill of a bullet that is not indeterminate, under the pointer.</summary>
    private static readonly GradientBrush CheckBoxHoverInnerFill = CreateDiagonal(
        (Color.FromRgb(0xB1, 0xDF, 0xFD), FillStart),
        (Color.FromRgb(0xE9, 0xF7, 0xFE), FillEnd));

    /// <summary>The inner fill of a bullet that is not indeterminate, while pressed.</summary>
    private static readonly GradientBrush CheckBoxPressedInnerFill = CreateDiagonal(
        (Color.FromRgb(0x7F, 0xBA, 0xDC), FillStart),
        (Color.FromRgb(0xD6, 0xED, 0xF9), FillEnd));

    /// <summary>The inner fill of an indeterminate bullet.</summary>
    private static readonly GradientBrush IndeterminateFill = CreateDiagonal(
        (Color.FromRgb(0x2F, 0xA8, 0xD5), FillStart),
        (Color.FromRgb(0x25, 0x59, 0x8C), FillEnd));

    /// <summary>The inner fill of an indeterminate bullet under the pointer.</summary>
    private static readonly GradientBrush IndeterminateHoverFill = CreateDiagonal(
        (Color.FromRgb(0x33, 0xD7, 0xED), FillStart),
        (Color.FromRgb(0x20, 0x94, 0xCE), FillEnd));

    /// <summary>The inner fill of an indeterminate bullet while pressed.</summary>
    private static readonly GradientBrush IndeterminatePressedFill = CreateDiagonal(
        (Color.FromRgb(0x17, 0x44, 0x7A), FillStart),
        (Color.FromRgb(0x21, 0x8B, 0xC3), FillEnd));

    /// <summary>The inner fill of a disabled indeterminate bullet.</summary>
    private static readonly GradientBrush IndeterminateDisabledFill = CreateDiagonal(
        (Color.FromRgb(0xC0, 0xE5, 0xF3), FillStart),
        (Color.FromRgb(0xBD, 0xCD, 0xDC), FillEnd));

    /// <summary>The transform that mirrors the check mark for right to left content.</summary>
    private static readonly Transform MirrorCheckMark = CreateMirror();

    /// <summary>Stores the border brush the cached pen was created for.</summary>
    private Brush _borderPenSource;

    /// <summary>Stores the pen created for the current border brush.</summary>
    private Pen _borderPen;

    /// <summary>Initializes static members of the <see cref="BulletChrome"/> class.</summary>
    static BulletChrome() =>
        IsEnabledProperty.OverrideMetadata(typeof(BulletChrome), new FrameworkPropertyMetadata(true, FrameworkPropertyMetadataOptions.AffectsRender));

    /// <summary>Gets or sets the brush that fills the bullet.</summary>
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

    /// <summary>Gets or sets a value indicating whether the bullet is drawn with the pointer over it.</summary>
    public bool RenderMouseOver
    {
        get => (bool)GetValue(RenderMouseOverProperty);
        set => SetValue(RenderMouseOverProperty, value);
    }

    /// <summary>Gets or sets a value indicating whether the bullet is drawn pressed.</summary>
    public bool RenderPressed
    {
        get => (bool)GetValue(RenderPressedProperty);
        set => SetValue(RenderPressedProperty, value);
    }

    /// <summary>Gets or sets the checked state the bullet draws; null is the indeterminate state.</summary>
    public bool? IsChecked
    {
        get => (bool?)GetValue(IsCheckedProperty);
        set => SetValue(IsCheckedProperty, value);
    }

    /// <summary>Gets or sets a value indicating whether the bullet is the round bullet of a radio button.</summary>
    public bool IsRound
    {
        get => (bool)GetValue(IsRoundProperty);
        set => SetValue(IsRoundProperty, value);
    }

    /// <inheritdoc/>
    protected override Size MeasureOverride(Size availableSize) => IsRound ? new(RoundSize, RoundSize) : new(SquareSize, SquareSize);

    /// <inheritdoc/>
    protected override void OnRender(DrawingContext drawingContext)
    {
        ArgumentNullException.ThrowIfNull(drawingContext);
        var bounds = new Rect(0, 0, ActualWidth, ActualHeight);
        var round = IsRound;
        var isChecked = IsChecked;
        DrawBackground(drawingContext, bounds, round);
        DrawInnerBorder(drawingContext, bounds, round, isChecked);
        if (round)
        {
            DrawRadioGlyph(drawingContext, bounds, isChecked);
        }
        else
        {
            DrawCheckGlyph(drawingContext, isChecked);
        }

        DrawBorder(drawingContext, bounds, round);
    }

    /// <summary>Creates the frozen check mark.</summary>
    /// <param name="points">The corners of the check mark.</param>
    /// <returns>The frozen geometry.</returns>
    private static PathGeometry CreateCheckMark(params ReadOnlySpan<Point> points)
    {
        var figure = new PathFigure { StartPoint = points[0], IsClosed = true };
        foreach (var point in points[1..])
        {
            figure.Segments.Add(new LineSegment(point, true));
        }

        var geometry = new PathGeometry();
        geometry.Figures.Add(figure);
        geometry.Freeze();
        return geometry;
    }

    /// <summary>Creates the frozen transform that mirrors the check mark around its center.</summary>
    /// <returns>The frozen transform.</returns>
    private static ScaleTransform CreateMirror()
    {
        var mirror = new ScaleTransform(-1, 1, CheckMarkCenter, 0);
        mirror.Freeze();
        return mirror;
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

    /// <summary>Creates a frozen gradient that runs from the top left to the bottom right.</summary>
    /// <param name="stops">The colors and offsets of the gradient stops.</param>
    /// <returns>The frozen brush.</returns>
    private static LinearGradientBrush CreateDiagonal(params ReadOnlySpan<(Color Color, double Offset)> stops)
    {
        var brush = new LinearGradientBrush { StartPoint = new(0, 0), EndPoint = new(1, 1) };
        foreach (var (color, offset) in stops)
        {
            brush.GradientStops.Add(new(color, offset));
        }

        brush.Freeze();
        return brush;
    }

    /// <summary>Creates the frozen off-center radial gradient of a radio glyph.</summary>
    /// <param name="opacity">The opacity of the brush.</param>
    /// <param name="stops">The colors and offsets of the gradient stops.</param>
    /// <returns>The frozen brush.</returns>
    private static RadialGradientBrush CreateRadial(double opacity, params ReadOnlySpan<(Color Color, double Offset)> stops)
    {
        const double Origin = 0.25;
        const double Radius = 0.75;
        var brush = new RadialGradientBrush
        {
            Center = new(Origin, Origin),
            GradientOrigin = new(Origin, Origin),
            RadiusX = Radius,
            RadiusY = Radius,
            Opacity = opacity,
        };
        foreach (var (color, offset) in stops)
        {
            brush.GradientStops.Add(new(color, offset));
        }

        brush.Freeze();
        return brush;
    }

    /// <summary>Creates a frozen pen.</summary>
    /// <param name="brush">The brush of the pen.</param>
    /// <param name="thickness">The thickness of the pen.</param>
    /// <returns>The frozen pen, or the unfrozen pen when the brush cannot be frozen.</returns>
    private static Pen CreatePen(Brush brush, double thickness)
    {
        var pen = new Pen(brush, thickness);
        if (pen.CanFreeze)
        {
            pen.Freeze();
        }

        return pen;
    }

    /// <summary>Draws an ellipse centered in the bullet, when there is anything to draw it with.</summary>
    /// <param name="drawingContext">The drawing context.</param>
    /// <param name="brush">The fill, or null.</param>
    /// <param name="pen">The outline, or null.</param>
    /// <param name="bounds">The bounds of the bullet.</param>
    /// <param name="inset">The distance of the ellipse from the edge of the bullet.</param>
    private static void DrawEllipse(DrawingContext drawingContext, Brush brush, Pen pen, Rect bounds, double inset)
    {
        if (brush is null && pen is null)
        {
            return;
        }

        var centerX = bounds.Width * HalfLine;
        var centerY = bounds.Height * HalfLine;
        drawingContext.DrawEllipse(brush, pen, new(centerX, centerY), Math.Abs(centerX - inset), Math.Abs(centerY - inset));
    }

    /// <summary>Selects one of three resources by the pressed and pointer-over states.</summary>
    /// <typeparam name="T">The type of the resource.</typeparam>
    /// <param name="pressed">The resource used while pressed.</param>
    /// <param name="hover">The resource used under the pointer.</param>
    /// <param name="rest">The resource used otherwise.</param>
    /// <returns>The resource for the current state.</returns>
    private T SelectByState<T>(T pressed, T hover, T rest)
        where T : class
    {
        if (RenderPressed)
        {
            return pressed;
        }

        return RenderMouseOver ? hover : rest;
    }

    /// <summary>Selects the fill inside the inner border.</summary>
    /// <param name="isChecked">The checked state.</param>
    /// <returns>The fill, or null when a disabled bullet has none.</returns>
    private GradientBrush SelectInnerFill(bool? isChecked)
    {
        if (!IsEnabled)
        {
            return isChecked is null ? IndeterminateDisabledFill : null;
        }

        return isChecked is null
            ? SelectByState(IndeterminatePressedFill, IndeterminateHoverFill, IndeterminateFill)
            : SelectByState(CheckBoxPressedInnerFill, CheckBoxHoverInnerFill, CheckBoxInnerFill);
    }

    /// <summary>Selects the inner border.</summary>
    /// <param name="round">Whether the bullet is round.</param>
    /// <param name="isChecked">The checked state.</param>
    /// <returns>The pen.</returns>
    private Pen SelectInnerBorder(bool round, bool? isChecked)
    {
        if (!IsEnabled)
        {
            return isChecked is null ? IndeterminateDisabledInnerBorder : CheckBoxDisabledInnerBorder;
        }

        if (round)
        {
            return SelectByState(RadioPressedInnerBorder, RadioHoverInnerBorder, RadioInnerBorder);
        }

        return isChecked is null
            ? SelectByState(IndeterminatePressedInnerBorder, IndeterminateHoverInnerBorder, IndeterminateInnerBorder)
            : SelectByState(CheckBoxPressedInnerBorder, CheckBoxHoverInnerBorder, CheckBoxInnerBorder);
    }

    /// <summary>Selects the white outline of the check mark.</summary>
    /// <param name="isChecked">The checked state.</param>
    /// <returns>The pen, or null when no check mark is drawn.</returns>
    private Pen SelectCheckMarkStroke(bool? isChecked)
    {
        if (!IsEnabled || isChecked is null)
        {
            return null;
        }

        // Pressing an unchecked box previews the check mark it is about to get.
        if (RenderPressed)
        {
            return CheckMarkPressedStroke;
        }

        return isChecked.Value ? CheckMarkStroke : null;
    }

    /// <summary>Selects the fill of the check mark.</summary>
    /// <param name="isChecked">The checked state.</param>
    /// <returns>The brush, or null when no check mark is drawn.</returns>
    private Brush SelectCheckMarkFill(bool? isChecked)
    {
        if (isChecked is null)
        {
            return null;
        }

        if (!IsEnabled)
        {
            return isChecked.Value ? CheckMarkDisabledFill : null;
        }

        if (RenderPressed)
        {
            return CheckMarkPressedFill;
        }

        return isChecked.Value ? CheckMarkFill : null;
    }

    /// <summary>Selects the fill of the radio glyph.</summary>
    /// <param name="isChecked">Whether the bullet is checked.</param>
    /// <returns>The brush, or null when no glyph is drawn.</returns>
    private Brush SelectRadioGlyphFill(bool isChecked)
    {
        if (!IsEnabled)
        {
            return isChecked ? RadioGlyphDisabledFill : null;
        }

        if (isChecked)
        {
            return SelectByState(RadioGlyphPressedFill, RadioGlyphHoverFill, RadioGlyphFill);
        }

        return RenderPressed ? RadioGlyphPressedFill : null;
    }

    /// <summary>Selects the outline of the radio glyph.</summary>
    /// <param name="isChecked">Whether the bullet is checked.</param>
    /// <returns>The pen, or null when no outline is drawn.</returns>
    private Pen SelectRadioGlyphStroke(bool isChecked)
    {
        if (!IsEnabled)
        {
            return isChecked ? RadioGlyphDisabledStroke : null;
        }

        return isChecked || RenderPressed ? RadioGlyphStroke : null;
    }

    /// <summary>Selects the overlay drawn over the background.</summary>
    /// <returns>The brush, or null at rest.</returns>
    private Brush SelectBackgroundOverlay() => IsEnabled ? SelectByState(PressedBackgroundOverlay, HoverBackgroundOverlay, null) : DisabledBackgroundOverlay;

    /// <summary>Selects the border drawn over the border brush.</summary>
    /// <returns>The pen, or null at rest.</returns>
    private Pen SelectBorderOverlay() => IsEnabled ? SelectByState(PressedBorderOverlay, HoverBorderOverlay, null) : DisabledBorderOverlay;

    /// <summary>Draws the background and its state overlay inside the border.</summary>
    /// <param name="drawingContext">The drawing context.</param>
    /// <param name="bounds">The bounds of the bullet.</param>
    /// <param name="round">Whether the bullet is round.</param>
    private void DrawBackground(DrawingContext drawingContext, Rect bounds, bool round)
    {
        if (bounds.Width <= MinimumBackgroundSize || bounds.Height <= MinimumBackgroundSize)
        {
            return;
        }

        var background = Background;
        var overlay = SelectBackgroundOverlay();
        if (round)
        {
            DrawEllipse(drawingContext, background, null, bounds, LineThickness);
            DrawEllipse(drawingContext, overlay, null, bounds, LineThickness);
            return;
        }

        var area = new Rect(bounds.Left + LineThickness, bounds.Top + LineThickness, bounds.Width - BorderBoth, bounds.Height - BorderBoth);
        if (background is not null)
        {
            drawingContext.DrawRectangle(background, null, area);
        }

        if (overlay is null)
        {
            return;
        }

        drawingContext.DrawRectangle(overlay, null, area);
    }

    /// <summary>Draws the inner fill and the inner border.</summary>
    /// <param name="drawingContext">The drawing context.</param>
    /// <param name="bounds">The bounds of the bullet.</param>
    /// <param name="round">Whether the bullet is round.</param>
    /// <param name="isChecked">The checked state.</param>
    private void DrawInnerBorder(DrawingContext drawingContext, Rect bounds, bool round, bool? isChecked)
    {
        if (bounds.Width < MinimumInnerSize || bounds.Height < MinimumInnerSize)
        {
            return;
        }

        var fill = SelectInnerFill(isChecked);
        var pen = SelectInnerBorder(round, isChecked);
        if (round)
        {
            DrawEllipse(drawingContext, fill, null, bounds, InnerFillInset);
            DrawEllipse(drawingContext, null, pen, bounds, InnerBorderInset);
            return;
        }

        if (fill is not null)
        {
            drawingContext.DrawRectangle(
                fill,
                null,
                new(bounds.Left + InnerFillInset, bounds.Top + InnerFillInset, bounds.Width - InnerFillInsetBoth, bounds.Height - InnerFillInsetBoth));
        }

        drawingContext.DrawRectangle(
            null,
            pen,
            new(bounds.Left + InnerBorderInset, bounds.Top + InnerBorderInset, bounds.Width - InnerBorderInsetBoth, bounds.Height - InnerBorderInsetBoth));
    }

    /// <summary>Draws the check mark of a square bullet, or the highlight of its indeterminate state.</summary>
    /// <param name="drawingContext">The drawing context.</param>
    /// <param name="isChecked">The checked state.</param>
    private void DrawCheckGlyph(DrawingContext drawingContext, bool? isChecked)
    {
        if (isChecked is null)
        {
            drawingContext.DrawRectangle(
                null,
                SelectByState(IndeterminatePressedHighlight, IndeterminateHoverHighlight, IndeterminateHighlight),
                IndeterminateHighlightBounds);
            return;
        }

        var stroke = SelectCheckMarkStroke(isChecked);
        var fill = SelectCheckMarkFill(isChecked);
        if (stroke is null && fill is null)
        {
            return;
        }

        var mirrored = FlowDirection == FlowDirection.RightToLeft;
        if (mirrored)
        {
            drawingContext.PushTransform(MirrorCheckMark);
        }

        if (stroke is not null)
        {
            drawingContext.DrawGeometry(null, stroke, CheckMark);
        }

        if (fill is not null)
        {
            drawingContext.DrawGeometry(fill, null, CheckMark);
        }

        if (!mirrored)
        {
            return;
        }

        drawingContext.Pop();
    }

    /// <summary>Draws the glyph of a round bullet.</summary>
    /// <param name="drawingContext">The drawing context.</param>
    /// <param name="bounds">The bounds of the bullet.</param>
    /// <param name="isChecked">The checked state.</param>
    private void DrawRadioGlyph(DrawingContext drawingContext, Rect bounds, bool? isChecked)
    {
        var selected = isChecked is true;
        DrawEllipse(drawingContext, SelectRadioGlyphFill(selected), SelectRadioGlyphStroke(selected), bounds, InnerFillInset);
    }

    /// <summary>Draws the border and its state overlay.</summary>
    /// <param name="drawingContext">The drawing context.</param>
    /// <param name="bounds">The bounds of the bullet.</param>
    /// <param name="round">Whether the bullet is round.</param>
    private void DrawBorder(DrawingContext drawingContext, Rect bounds, bool round)
    {
        if (bounds.Width < MinimumBorderSize || bounds.Height < MinimumBorderSize)
        {
            return;
        }

        var pen = GetBorderPen();
        var overlay = SelectBorderOverlay();
        if (round)
        {
            DrawEllipse(drawingContext, null, pen, bounds, HalfLine);
            DrawEllipse(drawingContext, null, overlay, bounds, HalfLine);
            return;
        }

        var outline = new Rect(bounds.Left + HalfLine, bounds.Top + HalfLine, bounds.Width - LineThickness, bounds.Height - LineThickness);
        if (pen is not null)
        {
            drawingContext.DrawRectangle(null, pen, outline);
        }

        if (overlay is null)
        {
            return;
        }

        drawingContext.DrawRectangle(null, overlay, outline);
    }

    /// <summary>Gets the pen for the current border brush, creating it when the brush changed.</summary>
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

        return _borderPen = CreatePen(border, LineThickness);
    }
}
