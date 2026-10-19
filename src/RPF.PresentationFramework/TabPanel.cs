// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Controls.Primitives;

/// <summary>Arranges tab headers side by side in a single row.</summary>
public class TabPanel : Panel
{
    /// <summary>Measures every header with unbounded width and sums their widths into one row.</summary>
    /// <param name="constraint">The available space.</param>
    /// <returns>The row size.</returns>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Naming", "CA1725", Justification = "Retains the pinned WPF Panel override parameter name.")]
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Style", "SST1318", Justification = "Retains the pinned WPF Panel override parameter name.")]
    protected override Size MeasureOverride(Size constraint)
    {
        double width = 0;
        double height = 0;
        var enumerator = Children.GetLayoutEnumerator();
        try
        {
            while (enumerator.MoveNext())
            {
                var child = enumerator.Current;
                child.Measure(new(double.PositiveInfinity, constraint.Height));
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
    /// <param name="arrangeSize">The final row size.</param>
    /// <returns>The arranged size.</returns>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Naming", "CA1725", Justification = "Retains the pinned WPF Panel override parameter name.")]
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Style", "SST1318", Justification = "Retains the pinned WPF Panel override parameter name.")]
    protected override Size ArrangeOverride(Size arrangeSize)
    {
        double offset = 0;
        var enumerator = Children.GetLayoutEnumerator();
        try
        {
            while (enumerator.MoveNext())
            {
                var child = enumerator.Current;
                child.Arrange(new(offset, 0, child.DesiredSize.Width, arrangeSize.Height));
                offset += child.DesiredSize.Width;
            }
        }
        finally
        {
            enumerator.Dispose();
        }

        return arrangeSize;
    }
}
