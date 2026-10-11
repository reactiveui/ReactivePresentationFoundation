// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Automation.Provider;
using System.Windows.Automation.Text;

namespace MS.Internal.Automation;

/// <content>Moving and expanding a range by units of text.</content>
internal sealed partial class FlowTextRangeAdaptor
{
    /// <inheritdoc/>
    public void ExpandToEnclosingUnit(TextUnit unit)
    {
        Normalize();
        var surface = _adaptor.Surface;
        var text = surface.Text;
        (_start, _end) = TextStopMovement.Expand(FlowTextBoundaries.Create(surface, text, unit), _start, _end);
    }

    /// <inheritdoc/>
    public int Move(TextUnit unit, int count)
    {
        Normalize();
        var surface = _adaptor.Surface;
        var text = surface.Text;
        (_start, _end, var moved) = TextStopMovement.Move(FlowTextBoundaries.Create(surface, text, unit), _start, _end, count);
        return moved;
    }

    /// <inheritdoc/>
    public int MoveEndpointByUnit(TextPatternRangeEndpoint endpoint, TextUnit unit, int count)
    {
        Normalize();
        var surface = _adaptor.Surface;
        var text = surface.Text;
        var (stop, moved) = TextStopMovement.MoveStop(FlowTextBoundaries.Create(surface, text, unit), Get(endpoint), count);
        Assign(endpoint, stop);
        return moved;
    }

    /// <inheritdoc/>
    public void MoveEndpointByRange(TextPatternRangeEndpoint endpoint, ITextRangeProvider targetRange, TextPatternRangeEndpoint targetEndpoint)
    {
        var target = Check(targetRange);
        Assign(endpoint, target.Get(targetEndpoint));
    }

    /// <summary>Puts an end of the range at an offset; the other end follows when the range would turn around.</summary>
    /// <param name="endpoint">The end to move.</param>
    /// <param name="offset">The new offset.</param>
    private void Assign(TextPatternRangeEndpoint endpoint, int offset)
    {
        if (endpoint == TextPatternRangeEndpoint.Start)
        {
            _start = offset;
            _end = Math.Max(_end, offset);
            return;
        }

        _end = offset;
        _start = Math.Min(_start, offset);
    }
}
