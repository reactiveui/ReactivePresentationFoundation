// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Documents;

/// <summary>Stands in for a user interface element of the document in the copies that the paginator lays out: it takes the room of the element without taking it from its owner.</summary>
/// <param name="source">The element whose size the proxy reports.</param>
internal sealed class FlowMeasureProxy(UIElement source) : FrameworkElement
{
    /// <summary>Stores the size that the element was last measured with in a line of text, or null when it was not.</summary>
    private Size? _lineAvailable;

    /// <summary>Stores the size that the element reported when it was last measured in a line of text.</summary>
    private Size _lineSize;

    /// <summary>Gets the element that the stand-in measures, which a page shows in place of the stand-in.</summary>
    internal UIElement Target => source;

    /// <summary>Gets the constraint and result recorded when the proxy was measured in a line.</summary>
    internal (Size? Constraint, Size DesiredSize) LineMeasurement => (_lineAvailable, _lineSize);

    /// <summary>Measures the element the way the stand-in measures it, without the measurement that the stand-in kept: a copy that is used again must see what the element reports now.</summary>
    /// <param name="availableSize">The size that the stand-in is measured with.</param>
    /// <returns>The size that the element reports.</returns>
    internal Size MeasureTarget(Size availableSize)
    {
        source.Measure(availableSize);
        return source.DesiredSize;
    }

    /// <summary>Measures the element in a line of text, and keeps the size that it was measured with and the size that it reported, which the line was laid out with.</summary>
    /// <param name="availableSize">The size that the element is measured with.</param>
    /// <returns>The size that the element reports.</returns>
    internal Size MeasureInLine(Size availableSize)
    {
        var size = MeasureTarget(availableSize);
        _lineAvailable = availableSize;
        _lineSize = size;
        return size;
    }

    /// <summary>Checks whether the element still reports the size that a line was laid out with, when it is measured as it was then.</summary>
    /// <returns>Whether the element reports the same size; false when it was not measured in a line.</returns>
    internal bool IsMeasuredAsInLine() => _lineAvailable is { } available && MeasureTarget(available) == _lineSize;

    /// <summary>Takes the size that another stand-in for the same element was measured with in a line, when this stand-in takes the place of that one in a layout.</summary>
    /// <param name="other">The stand-in whose glyph this stand-in takes.</param>
    internal void TakeLineMeasure(FlowMeasureProxy other)
    {
        _lineAvailable = other._lineAvailable;
        _lineSize = other._lineSize;
    }

    /// <inheritdoc/>
    protected override Size MeasureOverride(Size availableSize) => MeasureTarget(availableSize);
}
