// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Controls;

/// <summary>Provides grid behavior.</summary>
public partial class Grid : Panel
{
    /// <summary>Tracks execution of the grid-specific measurement pass.</summary>
    private bool _measuringDefinitions;

    /// <summary>Tracks execution of the grid-specific arrangement pass.</summary>
    private bool _arrangingDefinitions;

    /// <summary>Gets whether definition collection writes are restricted by active layout.</summary>
    internal bool DefinitionCollectionsReadOnly => _measuringDefinitions || _arrangingDefinitions;

    /// <summary>Performs the measure core operation.</summary>
    /// <param name="availableSize">The available extent.</param>
    /// <returns>The desired extent.</returns>
    protected override Size MeasureOverride(Size availableSize)
    {
        _measuringDefinitions = true;
        try
        {
            return MeasureGridCore(availableSize);
        }
        finally
        {
            _measuringDefinitions = false;
        }
    }

    /// <summary>Performs the arrange core operation.</summary>
    /// <param name="finalSize">The final extent.</param>
    /// <returns>The size the panel used.</returns>
    protected override Size ArrangeOverride(Size finalSize)
    {
        _arrangingDefinitions = true;
        try
        {
            ArrangeGridCore(finalSize);
        }
        finally
        {
            _arrangingDefinitions = false;
        }

        return finalSize;
    }

    /// <summary>Performs measurement while the grid-specific layout guard is active.</summary>
    /// <param name="availableSize">The available extent.</param>
    /// <returns>The desired extent.</returns>
    private Size MeasureGridCore(Size availableSize)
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

    /// <summary>Performs arrangement while the grid-specific layout guard is active.</summary>
    /// <param name="finalSize">The final extent.</param>
    private void ArrangeGridCore(Size finalSize)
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
