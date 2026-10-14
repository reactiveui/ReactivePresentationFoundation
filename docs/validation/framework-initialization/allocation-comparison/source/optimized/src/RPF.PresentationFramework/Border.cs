// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Controls;

/// <summary>Provides border behavior.</summary>
public class Border : FrameworkElement
{
    /// <summary>Identifies the Background dependency property.</summary>
    public static readonly DependencyProperty BackgroundProperty = DependencyProperty.Register(nameof(Background), typeof(Brush), typeof(Border));

    /// <summary>Identifies the BorderBrush dependency property.</summary>
    public static readonly DependencyProperty BorderBrushProperty = DependencyProperty.Register(nameof(BorderBrush), typeof(Brush), typeof(Border));

    /// <summary>Identifies the BorderThickness dependency property.</summary>
    public static readonly DependencyProperty BorderThicknessProperty = DependencyProperty.Register(nameof(BorderThickness), typeof(Thickness), typeof(Border));

    /// <summary>Identifies the Padding dependency property.</summary>
    public static readonly DependencyProperty PaddingProperty = DependencyProperty.Register(nameof(Padding), typeof(Thickness), typeof(Border));

    /// <summary>Identifies the CornerRadius dependency property.</summary>
    public static readonly DependencyProperty CornerRadiusProperty = DependencyProperty.Register(nameof(CornerRadius), typeof(CornerRadius), typeof(Border));

    /// <summary>Gets or sets the child.</summary>
    public UIElement? Child
    {
        get => field;
        set
        {
            VerifyAccess();
            if (ReferenceEquals(field, value))
            {
                return;
            }

            var (detached, attached) = CommitChildReplacement(field, value);
            field = value;
            NotifyChildReplacement(detached, attached, value);
        }
    }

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
    protected override Size MeasureCore(Size availableSize)
    {
        var horizontal = Padding.Left + Padding.Right + BorderThickness.Left + BorderThickness.Right;
        var vertical = Padding.Top + Padding.Bottom + BorderThickness.Top + BorderThickness.Bottom;
        Child?.Measure(new(Math.Max(0, availableSize.Width - horizontal), Math.Max(0, availableSize.Height - vertical)));
        return new((Child?.DesiredSize.Width ?? 0) + horizontal, (Child?.DesiredSize.Height ?? 0) + vertical);
    }

    /// <summary>Performs the arrange core operation.</summary>
    /// <param name = "finalSize">The finalSize value.</param>
    protected override void ArrangeCore(Size finalSize) => Child?.Arrange(new(
        Padding.Left + BorderThickness.Left,
        Padding.Top + BorderThickness.Top,
        Math.Max(0, finalSize.Width - Padding.Left - Padding.Right - BorderThickness.Left - BorderThickness.Right),
        Math.Max(0, finalSize.Height - Padding.Top - Padding.Bottom - BorderThickness.Top - BorderThickness.Bottom)));

    /// <summary>Invalidates the visual when a dependency property changes.</summary>
    /// <param name="args">The property change.</param>
    protected override void OnPropertyChanged(DependencyPropertyChangedEventArgs args)
    {
        base.OnPropertyChanged(args);
        InvalidateVisual();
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

    /// <summary>Validates and commits both child transitions before the owner field is published.</summary>
    /// <param name="previous">The current child.</param>
    /// <param name="child">The proposed replacement.</param>
    /// <returns>The captured detached and attached notification phases.</returns>
    private (VisualParentChange? Detached, VisualParentChange? Attached) CommitChildReplacement(UIElement? previous, UIElement? child)
    {
        if (child is not null)
        {
            ValidateChildAttachment(child);
        }

        var detached = previous is null ? null : CommitChildDetachment(previous);
        VisualParentChange? attached = child is null ? null : CommitChildAttachment(child, VisualChildren.Count);
        return (detached, attached);
    }

    /// <summary>Publishes a committed replacement without retrying stale ownership after reentry.</summary>
    /// <param name="detached">The old child's captured transition.</param>
    /// <param name="attached">The new child's captured transition.</param>
    /// <param name="child">The originally committed replacement.</param>
    private void NotifyChildReplacement(VisualParentChange? detached, VisualParentChange? attached, UIElement? child)
    {
        Runtime.ExceptionServices.ExceptionDispatchInfo? failure = null;
        if (detached.HasValue)
        {
            CaptureInitializationFailure(detached.Value, ref failure);
        }

        if (attached.HasValue)
        {
            CaptureInitializationFailure(attached.Value, ref failure);
        }

        if (child is not null && ReferenceEquals(Child, child) && ReferenceEquals(child.VisualParent, this))
        {
            InitializeSubtreePreservingFailure(child, ref failure);
        }

        try
        {
            InvalidateVisual();
        }
        catch (Exception exception)
        {
            failure ??= Runtime.ExceptionServices.ExceptionDispatchInfo.Capture(exception);
        }

        failure?.Throw();
    }
}
