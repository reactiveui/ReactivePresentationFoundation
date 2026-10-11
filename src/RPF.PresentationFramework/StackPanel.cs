// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Controls.Primitives;

namespace System.Windows.Controls;

/// <summary>Provides stack panel behavior.</summary>
public partial class StackPanel : Panel, IScrollInfo
{
    /// <summary>Identifies the layout direction.</summary>
    public static readonly DependencyProperty OrientationProperty = DependencyProperty.Register(nameof(Orientation), typeof(Orientation), typeof(StackPanel), new(Orientation.Vertical));

    /// <summary>Gets or sets the orientation.</summary>
    public Orientation Orientation { get => (Orientation)GetValue(OrientationProperty)!; set => SetValue(OrientationProperty, value); }

    /// <summary>Performs the measure core operation.</summary>
    /// <param name = "availableSize">The availableSize value.</param>
    /// <returns>The operation result.</returns>
    protected override Size MeasureOverride(Size availableSize)
    {
        double width = 0;
        double height = 0;
        var vertical = Orientation == Orientation.Vertical;
        var constraint = vertical
            ? new Size(CanHorizontallyScroll ? double.PositiveInfinity : availableSize.Width, double.PositiveInfinity)
            : new Size(double.PositiveInfinity, CanVerticallyScroll ? double.PositiveInfinity : availableSize.Height);
        var enumerator = Children.GetLayoutEnumerator();
        try
        {
            while (enumerator.MoveNext())
            {
                var child = enumerator.Current;
                child.Measure(constraint);
                width = vertical ? Math.Max(width, child.DesiredSize.Width) : width + child.DesiredSize.Width;
                height = vertical ? height + child.DesiredSize.Height : Math.Max(height, child.DesiredSize.Height);
            }
        }
        finally
        {
            enumerator.Dispose();
        }

        var desired = new Size(width, height);
        return ScrollOwner is null ? desired : UpdateScrollData(desired, availableSize);
    }

    /// <summary>Performs the arrange core operation.</summary>
    /// <param name = "finalSize">The finalSize value.</param>
    /// <returns>The size the panel used.</returns>
    protected override Size ArrangeOverride(Size finalSize)
    {
        var scrolling = ScrollOwner is not null;
        var origin = scrolling ? new Vector(-HorizontalOffset, -VerticalOffset) : default;
        var crossWidth = scrolling ? Math.Max(finalSize.Width, ExtentWidth) : finalSize.Width;
        var crossHeight = scrolling ? Math.Max(finalSize.Height, ExtentHeight) : finalSize.Height;
        var offset = Orientation == Orientation.Vertical ? origin.Y : origin.X;
        var enumerator = Children.GetLayoutEnumerator();
        try
        {
            while (enumerator.MoveNext())
            {
                var child = enumerator.Current;
                if (Orientation == Orientation.Vertical)
                {
                    child.Arrange(new(origin.X, offset, crossWidth, child.DesiredSize.Height));
                    offset += child.DesiredSize.Height;
                }
                else
                {
                    child.Arrange(new(offset, origin.Y, child.DesiredSize.Width, crossHeight));
                    offset += child.DesiredSize.Width;
                }
            }
        }
        finally
        {
            enumerator.Dispose();
        }

        return finalSize;
    }
}
