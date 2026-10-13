// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Controls;

/// <summary>Provides stack panel behavior.</summary>
public class StackPanel : Panel
{
    /// <summary>Identifies the layout direction.</summary>
    public static readonly DependencyProperty OrientationProperty = DependencyProperty.Register(nameof(Orientation), typeof(Orientation), typeof(StackPanel), new(Orientation.Vertical));

    /// <summary>Gets or sets the orientation.</summary>
    public Orientation Orientation { get => (Orientation)GetValue(OrientationProperty)!; set => SetValue(OrientationProperty, value); }

    /// <summary>Performs the measure core operation.</summary>
    /// <param name = "availableSize">The availableSize value.</param>
    /// <returns>The operation result.</returns>
    protected override Size MeasureCore(Size availableSize)
    {
        double width = 0;
        double height = 0;
        var enumerator = Children.GetLayoutEnumerator();
        try
        {
            while (enumerator.MoveNext())
            {
                var child = enumerator.Current;
                child.Measure(Orientation == Orientation.Vertical ? new(availableSize.Width, double.PositiveInfinity) : new(double.PositiveInfinity, availableSize.Height));
                width = Orientation == Orientation.Vertical ? Math.Max(width, child.DesiredSize.Width) : width + child.DesiredSize.Width;
                height = Orientation == Orientation.Vertical ? height + child.DesiredSize.Height : Math.Max(height, child.DesiredSize.Height);
            }
        }
        finally
        {
            enumerator.Dispose();
        }

        return new(width, height);
    }

    /// <summary>Performs the arrange core operation.</summary>
    /// <param name = "finalSize">The finalSize value.</param>
    protected override void ArrangeCore(Size finalSize)
    {
        double offset = 0;
        var enumerator = Children.GetLayoutEnumerator();
        try
        {
            while (enumerator.MoveNext())
            {
                var child = enumerator.Current;
                if (Orientation == Orientation.Vertical)
                {
                    child.Arrange(new(0, offset, finalSize.Width, child.DesiredSize.Height));
                    offset += child.DesiredSize.Height;
                }
                else
                {
                    child.Arrange(new(offset, 0, child.DesiredSize.Width, finalSize.Height));
                    offset += child.DesiredSize.Width;
                }
            }
        }
        finally
        {
            enumerator.Dispose();
        }
    }
}
