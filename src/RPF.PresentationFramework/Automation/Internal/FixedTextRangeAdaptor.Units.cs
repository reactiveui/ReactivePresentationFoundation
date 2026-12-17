// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationFramework/System/Windows/Controls/TextRangeAdaptor.cs.
using System.Windows.Automation.Provider;
using System.Windows.Automation.Text;
using System.Windows.Documents;

namespace MS.Internal.Automation;

/// <content>Moving and expanding a range by units of text: the words and the paragraphs over positions (see Pointers), the other units over the stops of the flat text.</content>
internal sealed partial class FixedTextRangeAdaptor
{
    /// <inheritdoc/>
    public void ExpandToEnclosingUnit(TextUnit unit)
    {
        if (IsPositionUnit(unit))
        {
            ExpandByPositions(unit);
            return;
        }

        var flat = new FixedTextFlat(_adaptor.Container);
        if (flat.Count == 0)
        {
            return;
        }

        var boundaries = FixedTextBoundaries.Create(_adaptor.Container, flat, unit);
        var (currentStart, currentEnd) = GetStops(flat);
        var (start, end) = TextStopMovement.Expand(boundaries, currentStart, currentEnd);
        _start = flat.GetPointer(start, LogicalDirection.Backward);
        _end = flat.GetPointer(end, LogicalDirection.Forward);
    }

    /// <inheritdoc/>
    public int Move(TextUnit unit, int count)
    {
        if (IsPositionUnit(unit))
        {
            return MoveByPositions(unit, count);
        }

        var flat = new FixedTextFlat(_adaptor.Container);
        if (flat.Count == 0)
        {
            return 0;
        }

        var boundaries = FixedTextBoundaries.Create(_adaptor.Container, flat, unit);
        var (currentStart, currentEnd) = GetStops(flat);
        var (start, end, moved) = TextStopMovement.Move(boundaries, currentStart, currentEnd, count);
        _start = flat.GetPointer(start, LogicalDirection.Backward);
        _end = flat.GetPointer(end, LogicalDirection.Forward);
        return moved;
    }

    /// <inheritdoc/>
    public int MoveEndpointByUnit(TextPatternRangeEndpoint endpoint, TextUnit unit, int count)
    {
        if (IsPositionUnit(unit))
        {
            return MoveEndpointByPositions(endpoint, unit, count);
        }

        var flat = new FixedTextFlat(_adaptor.Container);
        if (flat.Count == 0)
        {
            return 0;
        }

        var boundaries = FixedTextBoundaries.Create(_adaptor.Container, flat, unit);
        var (start, end) = GetStops(flat);
        var (stop, moved) = TextStopMovement.MoveStop(boundaries, endpoint == TextPatternRangeEndpoint.Start ? start : end, count);
        Assign(flat, endpoint, stop);
        return moved;
    }

    /// <inheritdoc/>
    public void MoveEndpointByRange(TextPatternRangeEndpoint endpoint, ITextRangeProvider targetRange, TextPatternRangeEndpoint targetEndpoint)
    {
        var target = Check(targetRange) ?? throw new ArgumentException("The range belongs to another provider.", nameof(targetRange));
        var flat = new FixedTextFlat(_adaptor.Container);
        if (flat.Count == 0)
        {
            return;
        }

        Assign(flat, endpoint, target.GetStop(flat, targetEndpoint));
    }

    /// <summary>Puts an end of the range at a stop; the other end follows when the range would turn around.</summary>
    /// <param name="flat">The flat text of the document.</param>
    /// <param name="endpoint">The end to move.</param>
    /// <param name="stop">The new stop.</param>
    private void Assign(FixedTextFlat flat, TextPatternRangeEndpoint endpoint, int stop)
    {
        var (currentStart, currentEnd) = GetStops(flat);
        if (endpoint == TextPatternRangeEndpoint.Start)
        {
            _start = flat.GetPointer(stop, LogicalDirection.Backward);
            _end = currentEnd < stop ? flat.GetPointer(stop, LogicalDirection.Forward) : _end;
        }
        else
        {
            _end = flat.GetPointer(stop, LogicalDirection.Forward);
            _start = currentStart > stop ? flat.GetPointer(stop, LogicalDirection.Backward) : _start;
        }
    }
}
