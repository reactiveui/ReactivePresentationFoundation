// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Controls;

/// <summary>Provides canvas behavior.</summary>
public class Canvas : Panel, RPF.Presentation.IVisualLayoutClipProvider
{
    /// <summary>Identifies the attached Left property.</summary>
    public static readonly DependencyProperty LeftProperty = DependencyProperty.RegisterAttached(
        "Left",
        typeof(double),
        typeof(Canvas),
        new FrameworkPropertyMetadata(double.NaN, FrameworkPropertyMetadataOptions.None) { PropertyChangedCallback = OffsetChanged },
        IsValidOffset);

    /// <summary>Identifies the attached Top property.</summary>
    public static readonly DependencyProperty TopProperty = DependencyProperty.RegisterAttached(
        "Top",
        typeof(double),
        typeof(Canvas),
        new FrameworkPropertyMetadata(double.NaN, FrameworkPropertyMetadataOptions.None) { PropertyChangedCallback = OffsetChanged },
        IsValidOffset);

    /// <summary>Identifies the attached Right property.</summary>
    public static readonly DependencyProperty RightProperty = DependencyProperty.RegisterAttached(
        "Right",
        typeof(double),
        typeof(Canvas),
        new FrameworkPropertyMetadata(double.NaN, FrameworkPropertyMetadataOptions.None) { PropertyChangedCallback = OffsetChanged },
        IsValidOffset);

    /// <summary>Identifies the attached Bottom property.</summary>
    public static readonly DependencyProperty BottomProperty = DependencyProperty.RegisterAttached(
        "Bottom",
        typeof(double),
        typeof(Canvas),
        new FrameworkPropertyMetadata(double.NaN, FrameworkPropertyMetadataOptions.None) { PropertyChangedCallback = OffsetChanged },
        IsValidOffset);

    /// <summary>Gets the attached Left value.</summary>
    /// <param name="element">The target element.</param>
    /// <returns>The left offset.</returns>
    public static double GetLeft(UIElement element)
    {
        ArgumentNullException.ThrowIfNull(element);
        return (double)element.GetValue(LeftProperty)!;
    }

    /// <summary>Sets the attached Left value.</summary>
    /// <param name="element">The target element.</param>
    /// <param name="value">The left offset.</param>
    public static void SetLeft(UIElement element, double value)
    {
        ArgumentNullException.ThrowIfNull(element);
        element.SetValue(LeftProperty, value);
    }

    /// <summary>Gets the attached Top value.</summary>
    /// <param name="element">The target element.</param>
    /// <returns>The top offset.</returns>
    public static double GetTop(UIElement element)
    {
        ArgumentNullException.ThrowIfNull(element);
        return (double)element.GetValue(TopProperty)!;
    }

    /// <summary>Sets the attached Top value.</summary>
    /// <param name="element">The target element.</param>
    /// <param name="value">The top offset.</param>
    public static void SetTop(UIElement element, double value)
    {
        ArgumentNullException.ThrowIfNull(element);
        element.SetValue(TopProperty, value);
    }

    /// <summary>Gets the attached Right value.</summary>
    /// <param name="element">The target element.</param>
    /// <returns>The right offset.</returns>
    public static double GetRight(UIElement element)
    {
        ArgumentNullException.ThrowIfNull(element);
        return (double)element.GetValue(RightProperty)!;
    }

    /// <summary>Sets the attached Right value.</summary>
    /// <param name="element">The target element.</param>
    /// <param name="value">The right offset.</param>
    public static void SetRight(UIElement element, double value)
    {
        ArgumentNullException.ThrowIfNull(element);
        element.SetValue(RightProperty, value);
    }

    /// <summary>Gets the attached Bottom value.</summary>
    /// <param name="element">The target element.</param>
    /// <returns>The bottom offset.</returns>
    public static double GetBottom(UIElement element)
    {
        ArgumentNullException.ThrowIfNull(element);
        return (double)element.GetValue(BottomProperty)!;
    }

    /// <summary>Sets the attached Bottom value.</summary>
    /// <param name="element">The target element.</param>
    /// <param name="value">The bottom offset.</param>
    public static void SetBottom(UIElement element, double value)
    {
        ArgumentNullException.ThrowIfNull(element);
        element.SetValue(BottomProperty, value);
    }

    Rect? RPF.Presentation.IVisualLayoutClipProvider.LayoutClip => null;

    /// <inheritdoc />
#nullable disable annotations
    protected override Geometry GetLayoutClip(Size layoutSlotSize) => ClipToBounds ? new RectangleGeometry(new Rect(RenderSize)) : null;
#nullable restore annotations

    /// <summary>Measures children without contributing to the desired size.</summary>
    /// <param name="availableSize">The available size.</param>
    /// <returns>An empty desired size.</returns>
    protected override Size MeasureOverride(Size availableSize)
    {
        var infiniteSize = new Size(double.PositiveInfinity, double.PositiveInfinity);
        var enumerator = Children.GetLayoutEnumerator();
        try
        {
            while (enumerator.MoveNext())
            {
                enumerator.Current.Measure(infiniteSize);
            }
        }
        finally
        {
            enumerator.Dispose();
        }

        return new(0, 0);
    }

    /// <summary>Arranges children at their attached offsets.</summary>
    /// <param name="finalSize">The final size.</param>
    /// <returns>The size the panel used.</returns>
    protected override Size ArrangeOverride(Size finalSize)
    {
        var enumerator = Children.GetLayoutEnumerator();
        try
        {
            while (enumerator.MoveNext())
            {
                var child = enumerator.Current;
                var desiredSize = child.DesiredSize;
                var left = GetLeft(child);
                var top = GetTop(child);
                var right = GetRight(child);
                var bottom = GetBottom(child);
                var fallbackX = double.IsNaN(right) ? 0 : finalSize.Width - desiredSize.Width - right;
                var x = double.IsNaN(left) ? fallbackX : left;
                var fallbackY = double.IsNaN(bottom) ? 0 : finalSize.Height - desiredSize.Height - bottom;
                var y = double.IsNaN(top) ? fallbackY : top;

                child.Arrange(new(x, y, desiredSize.Width, desiredSize.Height));
            }
        }
        finally
        {
            enumerator.Dispose();
        }

        return finalSize;
    }

    /// <summary>Determines whether an attached offset is valid.</summary>
    /// <param name="value">The requested offset.</param>
    /// <returns><see langword="true"/> when the offset is finite or NaN.</returns>
    private static bool IsValidOffset(object? value) => value is double offset && (double.IsNaN(offset) || double.IsFinite(offset));

    /// <summary>Invalidates the arranging of the containing canvas when an offset changes.</summary>
    /// <param name="target">The object whose attached property changed.</param>
    /// <param name="args">The property change details.</param>
    private static void OffsetChanged(DependencyObject target, DependencyPropertyChangedEventArgs args)
    {
        if (target is not UIElement { ParentVisual: Canvas canvas })
        {
            return;
        }

        canvas.InvalidateArrange();
    }
}
