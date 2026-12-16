// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Documents;

/// <summary>Stands in for a user interface element of the document in the copies that the paginator lays out: it takes the room of the element without taking it from its owner.</summary>
/// <param name="source">The element whose size the proxy reports.</param>
internal sealed class FlowMeasureProxy(UIElement source) : FrameworkElement
{
    /// <summary>Gets the element that the stand-in measures, which a page shows in place of the stand-in.</summary>
    internal UIElement Target => source;

    /// <summary>Measures the element the way the stand-in measures it, without the measurement that the stand-in kept: a copy that is used again must see what the element reports now.</summary>
    /// <param name="availableSize">The size that the stand-in is measured with.</param>
    /// <returns>The size that the element reports.</returns>
    internal Size MeasureTarget(Size availableSize)
    {
        source.Measure(availableSize);
        return source.DesiredSize;
    }

    /// <inheritdoc/>
    protected override Size MeasureOverride(Size availableSize) => MeasureTarget(availableSize);
}
