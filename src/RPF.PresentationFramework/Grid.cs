// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Controls;

/// <summary>Provides grid behavior.</summary>
public partial class Grid : Panel
{
    /// <summary>Performs the measure core operation.</summary>
    /// <param name = "availableSize">The availableSize value.</param>
    /// <returns>The operation result.</returns>
    protected override Size MeasureCore(Size availableSize)
    {
        if (_rowDefinitions is { Count: > 0 } || _columnDefinitions is { Count: > 0 })
        {
            return MeasureTracks(availableSize);
        }

        double width = 0;
        double height = 0;
        var enumerator = Children.GetLayoutEnumerator();
        try
        {
            while (enumerator.MoveNext())
            {
                var child = enumerator.Current;
                child.Measure(availableSize);
                width = Math.Max(width, child.DesiredSize.Width);
                height = Math.Max(height, child.DesiredSize.Height);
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
        if (_rowDefinitions is { Count: > 0 } || _columnDefinitions is { Count: > 0 })
        {
            ArrangeTracks(finalSize);
            return;
        }

        var enumerator = Children.GetLayoutEnumerator();
        try
        {
            while (enumerator.MoveNext())
            {
                enumerator.Current.Arrange(new(0, 0, finalSize.Width, finalSize.Height));
            }
        }
        finally
        {
            enumerator.Dispose();
        }
    }
}
