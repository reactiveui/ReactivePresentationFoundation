// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Controls;

/// <summary>Provides border behavior.</summary>
public class Border : Decorator
{
    /// <summary>Identifies the Background dependency property.</summary>
    public static readonly DependencyProperty BackgroundProperty = Panel.BackgroundProperty.AddOwner(
        typeof(Border),
        new FrameworkPropertyMetadata(null, FrameworkPropertyMetadataOptions.AffectsRender));

    /// <summary>Identifies the BorderBrush dependency property.</summary>
    public static readonly DependencyProperty BorderBrushProperty = DependencyProperty.Register(
        nameof(BorderBrush),
        typeof(Brush),
        typeof(Border),
        new FrameworkPropertyMetadata(null, FrameworkPropertyMetadataOptions.AffectsRender));

    /// <summary>Identifies the BorderThickness dependency property.</summary>
    public static readonly DependencyProperty BorderThicknessProperty = DependencyProperty.Register(
        nameof(BorderThickness),
        typeof(Thickness),
        typeof(Border),
        new FrameworkPropertyMetadata(default(Thickness), FrameworkPropertyMetadataOptions.AffectsMeasure | FrameworkPropertyMetadataOptions.AffectsRender),
        static value => value is Thickness thickness && IsValidThickness(thickness));

    /// <summary>Identifies the Padding dependency property.</summary>
    public static readonly DependencyProperty PaddingProperty = DependencyProperty.Register(
        nameof(Padding),
        typeof(Thickness),
        typeof(Border),
        new FrameworkPropertyMetadata(default(Thickness), FrameworkPropertyMetadataOptions.AffectsMeasure | FrameworkPropertyMetadataOptions.AffectsRender),
        static value => value is Thickness thickness && IsValidThickness(thickness));

    /// <summary>Identifies the CornerRadius dependency property.</summary>
    public static readonly DependencyProperty CornerRadiusProperty = DependencyProperty.Register(nameof(CornerRadius), typeof(CornerRadius), typeof(Border));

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

    /// <summary>Performs the measure core operation.</summary>
    /// <param name = "availableSize">The availableSize value.</param>
    /// <returns>The operation result.</returns>
    protected override Size MeasureCore(Size availableSize) => MeasureOverride(availableSize);

    /// <summary>Measures the child after subtracting asymmetric padding and border thickness.</summary>
    /// <param name="constraint">The available content size.</param>
    /// <returns>The decorated desired size.</returns>
    protected override Size MeasureOverride(Size constraint)
    {
        var horizontal = Padding.Left + Padding.Right + BorderThickness.Left + BorderThickness.Right;
        var vertical = Padding.Top + Padding.Bottom + BorderThickness.Top + BorderThickness.Bottom;
        Child?.Measure(new(Math.Max(0, constraint.Width - horizontal), Math.Max(0, constraint.Height - vertical)));
        return new((Child?.DesiredSize.Width ?? 0) + horizontal, (Child?.DesiredSize.Height ?? 0) + vertical);
    }

    /// <summary>Performs the arrange core operation.</summary>
    /// <param name = "finalSize">The finalSize value.</param>
    [SuppressMessage("Style", "SST1181", Justification = "Retains the legacy RPF protected bridge while routing actual returned-size arrangement through FrameworkElement.")]
    protected override void ArrangeCore(Size finalSize) => base.ArrangeCore(finalSize);

    /// <summary>Arranges the child inside the asymmetric decoration.</summary>
    /// <param name="finalSize">The allocated size.</param>
    /// <returns>The unchanged outer allocation.</returns>
    [SuppressMessage("Naming", "CA1725", Justification = "Retains the pinned WPF Border override parameter name.")]
    [SuppressMessage("Style", "SST1318", Justification = "Retains the pinned WPF Border override parameter name.")]
    protected override Size ArrangeOverride(Size finalSize)
    {
        Child?.Arrange(new(
            Padding.Left + BorderThickness.Left,
            Padding.Top + BorderThickness.Top,
            Math.Max(0, finalSize.Width - Padding.Left - Padding.Right - BorderThickness.Left - BorderThickness.Right),
            Math.Max(0, finalSize.Height - Padding.Top - Padding.Bottom - BorderThickness.Top - BorderThickness.Bottom)));
        return finalSize;
    }

    /// <summary>Invalidates the visual when a dependency property changes.</summary>
    /// <param name="e">The property change.</param>
    protected override void OnPropertyChanged(DependencyPropertyChangedEventArgs e)
    {
        base.OnPropertyChanged(e);
        InvalidateRenderOnly();
    }

    /// <summary>Performs the on render operation.</summary>
    /// <param name = "drawingContext">The drawingContext value.</param>
    protected override void OnRender(DrawingContext drawingContext)
    {
        if (double.IsNaN(CornerRadius.TopLeft) ||
            !CornerRadius.TopLeft.CompareTo(CornerRadius.TopRight).Equals(0) ||
            !CornerRadius.TopLeft.CompareTo(CornerRadius.BottomLeft).Equals(0) ||
            !CornerRadius.TopLeft.CompareTo(CornerRadius.BottomRight).Equals(0))
        {
            throw new NotSupportedException("Only uniform corner radii are supported.");
        }

        drawingContext.DrawRoundedRectangle(
            Background,
            BorderBrush is null ? null : new(BorderBrush, BorderThickness.Left),
            new(0, 0, ActualWidth, ActualHeight),
            CornerRadius.TopLeft,
            CornerRadius.TopLeft);
    }

    /// <summary>Validates finite nonnegative border and padding values.</summary>
    /// <param name="thickness">The requested thickness.</param>
    /// <returns>Whether every edge matches WPF's Border validation contract.</returns>
    private static bool IsValidThickness(Thickness thickness) =>
        double.IsFinite(thickness.Left) && thickness.Left >= 0
        && double.IsFinite(thickness.Top) && thickness.Top >= 0
        && double.IsFinite(thickness.Right) && thickness.Right >= 0
        && double.IsFinite(thickness.Bottom) && thickness.Bottom >= 0;
}
