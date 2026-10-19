// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Controls.Primitives;

/// <summary>Arranges tab headers side by side in a single row.</summary>
public class TabPanel : Panel
{
    /// <summary>Measures every header with unbounded width and sums their widths into one row.</summary>
    /// <param name="availableSize">The available space.</param>
    /// <returns>The row size.</returns>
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
                child.Measure(new(double.PositiveInfinity, availableSize.Height));
                width += child.DesiredSize.Width;
                height = Math.Max(height, child.DesiredSize.Height);
            }
        }
        finally
        {
            enumerator.Dispose();
        }

        return new(width, height);
    }

    /// <summary>Places each header at its running horizontal offset using the full row height.</summary>
    /// <param name="finalSize">The final row size.</param>
    protected override void ArrangeCore(Size finalSize)
    {
        double offset = 0;
        var enumerator = Children.GetLayoutEnumerator();
        try
        {
            while (enumerator.MoveNext())
            {
                var child = enumerator.Current;
                child.Arrange(new(offset, 0, child.DesiredSize.Width, finalSize.Height));
                offset += child.DesiredSize.Width;
            }
        }
        finally
        {
            enumerator.Dispose();
        }
    }
}
