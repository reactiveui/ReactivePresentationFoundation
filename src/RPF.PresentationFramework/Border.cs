// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Controls;

/// <summary>Provides border behavior.</summary>
public partial class Border : Decorator
{
    /// <summary>Identifies the Background dependency property.</summary>
    public static readonly DependencyProperty BackgroundProperty = Panel.BackgroundProperty.AddOwner(
        typeof(Border),
        new FrameworkPropertyMetadata(null, FrameworkPropertyMetadataOptions.AffectsRender | FrameworkPropertyMetadataOptions.SubPropertiesDoNotAffectRender));

    /// <summary>Identifies the BorderBrush dependency property.</summary>
    public static readonly DependencyProperty BorderBrushProperty = DependencyProperty.Register(
        nameof(BorderBrush),
        typeof(Brush),
        typeof(Border),
        new FrameworkPropertyMetadata(null, FrameworkPropertyMetadataOptions.AffectsRender | FrameworkPropertyMetadataOptions.SubPropertiesDoNotAffectRender, OnClearPenCache));

    /// <summary>Identifies the BorderThickness dependency property.</summary>
    public static readonly DependencyProperty BorderThicknessProperty = DependencyProperty.Register(
        nameof(BorderThickness),
        typeof(Thickness),
        typeof(Border),
        new FrameworkPropertyMetadata(default(Thickness), FrameworkPropertyMetadataOptions.AffectsMeasure | FrameworkPropertyMetadataOptions.AffectsRender, OnClearPenCache),
        static value => value is Thickness thickness && IsValidThickness(thickness));

    /// <summary>Identifies the Padding dependency property.</summary>
    public static readonly DependencyProperty PaddingProperty = DependencyProperty.Register(
        nameof(Padding),
        typeof(Thickness),
        typeof(Border),
        new FrameworkPropertyMetadata(default(Thickness), FrameworkPropertyMetadataOptions.AffectsMeasure | FrameworkPropertyMetadataOptions.AffectsRender),
        static value => value is Thickness thickness && IsValidThickness(thickness));

    /// <summary>Identifies the CornerRadius dependency property.</summary>
    public static readonly DependencyProperty CornerRadiusProperty = DependencyProperty.Register(
        nameof(CornerRadius),
        typeof(CornerRadius),
        typeof(Border),
        new FrameworkPropertyMetadata(default(CornerRadius), FrameworkPropertyMetadataOptions.AffectsMeasure | FrameworkPropertyMetadataOptions.AffectsRender),
        static value => value is CornerRadius radius && IsValidCornerRadius(radius));

    /// <summary>Gets or sets the background.</summary>
    public Brush? Background { get => (Brush?)GetValue(BackgroundProperty); set => SetValue(BackgroundProperty, value); }

    /// <summary>Gets or sets the border brush.</summary>
    public Brush? BorderBrush { get => (Brush?)GetValue(BorderBrushProperty); set => SetValue(BorderBrushProperty, value); }

    /// <summary>Gets or sets the border thickness.</summary>
    public Thickness BorderThickness { get => (Thickness?)GetValue(BorderThicknessProperty) ?? default; set => SetValue(BorderThicknessProperty, value); }

    /// <summary>Gets or sets the padding.</summary>
    public Thickness Padding { get => (Thickness?)GetValue(PaddingProperty) ?? default; set => SetValue(PaddingProperty, value); }

    /// <summary>Gets or sets the corner radius.</summary>
    public CornerRadius CornerRadius { get => (CornerRadius?)GetValue(CornerRadiusProperty) ?? default; set => SetValue(CornerRadiusProperty, value); }

    /// <summary>Measures the child after subtracting asymmetric padding and border thickness.</summary>
    /// <param name="constraint">The available content size.</param>
    /// <returns>The decorated desired size.</returns>
    protected override Size MeasureOverride(Size constraint)
    {
        var borders = GetLayoutBorderThickness();
        var horizontal = Padding.Left + Padding.Right + borders.Left + borders.Right;
        var vertical = Padding.Top + Padding.Bottom + borders.Top + borders.Bottom;
        Child?.Measure(new(Math.Max(0, constraint.Width - horizontal), Math.Max(0, constraint.Height - vertical)));
        return new((Child?.DesiredSize.Width ?? 0) + horizontal, (Child?.DesiredSize.Height ?? 0) + vertical);
    }

    /// <summary>Arranges the child inside the asymmetric decoration.</summary>
    /// <param name="finalSize">The allocated size.</param>
    /// <returns>The unchanged outer allocation.</returns>
    [SuppressMessage("Naming", "CA1725", Justification = "Retains the pinned WPF Border override parameter name.")]
    [SuppressMessage("Style", "SST1318", Justification = "Retains the pinned WPF Border override parameter name.")]
    protected override Size ArrangeOverride(Size finalSize)
    {
        var borders = GetLayoutBorderThickness();
        Child?.Arrange(new(
            Padding.Left + borders.Left,
            Padding.Top + borders.Top,
            Math.Max(0, finalSize.Width - Padding.Left - Padding.Right - borders.Left - borders.Right),
            Math.Max(0, finalSize.Height - Padding.Top - Padding.Bottom - borders.Top - borders.Bottom)));
        _isGeometryCacheValid = false;
        return finalSize;
    }

    /// <summary>Invalidates the visual when a dependency property changes.</summary>
    /// <param name="e">The property change.</param>
    /// <remarks>
    /// A brush that changes in place is drawn in its current state by what was recorded, so the border is only painted again, as WPF does for its
    /// brushes. It is recorded again only when the new color changes whether the border is drawn as lines or as geometry.
    /// </remarks>
    protected override void OnPropertyChanged(DependencyPropertyChangedEventArgs e)
    {
        base.OnPropertyChanged(e);
        if (IsChangedInPlace(e) && (e.Property == BackgroundProperty || (e.Property == BorderBrushProperty && DrawsAsGeometry() == _drawnAsGeometry)))
        {
            return;
        }

        _isGeometryCacheValid = false;
        InvalidateRenderOnly();
    }

    /// <summary>Draws the background and the border.</summary>
    /// <param name="drawingContext">The context to draw into.</param>
    protected override void OnRender(DrawingContext drawingContext)
    {
        var radii = CornerRadius;
        var borders = GetLayoutBorderThickness();
        _drawnAsGeometry = DrawsAsGeometry();
        if (_drawnAsGeometry)
        {
            DrawGeometryBorder(drawingContext, borders);
            return;
        }

        if (IsUniformThickness(BorderThickness))
        {
            DrawUniformBorder(drawingContext, radii.TopLeft);
            return;
        }

        DrawSidedBorder(drawingContext, borders);
    }

    /// <summary>Moves the kept pen aside when the brush or the thickness of the border changes, so that the next recording does not reuse it unless it still matches.</summary>
    /// <param name="d">The border.</param>
    /// <param name="e">The property change.</param>
    private static void OnClearPenCache(DependencyObject d, DependencyPropertyChangedEventArgs e) => ((Border)d).RetireUniformPen();

    /// <summary>Gets whether a change reports that a brush changed in place, such as its color, rather than that it was replaced.</summary>
    /// <param name="e">The property change.</param>
    /// <returns>Whether the old and new values are the same freezable.</returns>
    private static bool IsChangedInPlace(DependencyPropertyChangedEventArgs e) =>
        e.IsValueChange && e.OldValueIdentity is Freezable changed && ReferenceEquals(changed, e.NewValue);

    /// <summary>Validates finite nonnegative border and padding values.</summary>
    /// <param name="thickness">The requested thickness.</param>
    /// <returns>Whether every edge matches WPF's Border validation contract.</returns>
    private static bool IsValidThickness(Thickness thickness) =>
        double.IsFinite(thickness.Left) && thickness.Left >= 0
        && double.IsFinite(thickness.Top) && thickness.Top >= 0
        && double.IsFinite(thickness.Right) && thickness.Right >= 0
        && double.IsFinite(thickness.Bottom) && thickness.Bottom >= 0;

    /// <summary>Gets the border thickness with layout rounding applied to each side, as Border measure and arrange use it.</summary>
    /// <returns>The border thickness, rounded to device pixels when layout rounding is on.</returns>
    private Thickness GetLayoutBorderThickness()
    {
        var rounder = GetLayoutRounder();
        var thickness = BorderThickness;
        return rounder.IsEnabled
            ? new(rounder.RoundX(thickness.Left), rounder.RoundY(thickness.Top), rounder.RoundX(thickness.Right), rounder.RoundY(thickness.Bottom))
            : thickness;
    }

    /// <summary>Gets whether the border is drawn as geometry rather than as lines and rectangles.</summary>
    /// <returns>Whether the corners differ or the brush, the corners and the thickness need geometry.</returns>
    private bool DrawsAsGeometry()
    {
        var radii = CornerRadius;
        return !AreUniformCorners(radii) || UsesGeometryForUniformCorners(radii, IsUniformThickness(BorderThickness));
    }
}
