// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Controls;

/// <summary>Provides border behavior.</summary>
public class Border : FrameworkElement
{
    /// <summary>Gets or sets the child.</summary>
    public UIElement? Child
    {
        get => field;
        set
        {
            if (ReferenceEquals(field, value))
            {
                return;
            }

            if (field is not null)
            {
                RemoveChildVisual(field);
            }

            field = value;
            if (value is not null)
            {
                AddChildVisual(value);
            }

            InvalidateVisual();
        }
    }

    /// <summary>Gets or sets the background.</summary>
    public Brush? Background { get; set; }

    /// <summary>Gets or sets the border brush.</summary>
    public Brush? BorderBrush { get; set; }

    /// <summary>Gets or sets the border thickness.</summary>
    public Thickness BorderThickness { get; set; }

    /// <summary>Gets or sets the padding.</summary>
    public Thickness Padding { get; set; }

    /// <summary>Gets or sets the corner radius.</summary>
    public CornerRadius CornerRadius { get; set; }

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
}
