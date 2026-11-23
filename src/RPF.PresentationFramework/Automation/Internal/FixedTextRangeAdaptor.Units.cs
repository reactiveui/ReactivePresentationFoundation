// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationFramework/System/Windows/Controls/TextRangeAdaptor.cs.
using System.Windows.Automation.Provider;
using System.Windows.Automation.Text;
using System.Windows.Documents;

namespace MS.Internal.Automation;

/// <content>Moving and expanding a range by units of text.</content>
internal sealed partial class FixedTextRangeAdaptor
{
    /// <inheritdoc/>
    public void ExpandToEnclosingUnit(TextUnit unit)
    {
        var flat = new FixedTextFlat(_adaptor.Container);
        if (flat.Count == 0)
        {
            return;
        }

        var boundaries = FixedTextBoundaries.Create(_adaptor.Container, flat, unit);
        var (start, end) = TextStopMovement.Expand(boundaries, flat.GetStop(_start), flat.GetStop(_end));
        _start = flat.GetPosition(start);
        _end = flat.GetPosition(end);
    }

    /// <inheritdoc/>
    public int Move(TextUnit unit, int count)
    {
        var flat = new FixedTextFlat(_adaptor.Container);
        if (flat.Count == 0)
        {
            return 0;
        }

        var boundaries = FixedTextBoundaries.Create(_adaptor.Container, flat, unit);
        var (start, end, moved) = TextStopMovement.Move(boundaries, flat.GetStop(_start), flat.GetStop(_end), count);
        _start = flat.GetPosition(start);
        _end = flat.GetPosition(end);
        return moved;
    }

    /// <inheritdoc/>
    public int MoveEndpointByUnit(TextPatternRangeEndpoint endpoint, TextUnit unit, int count)
    {
        var flat = new FixedTextFlat(_adaptor.Container);
        if (flat.Count == 0)
        {
            return 0;
        }

        var boundaries = FixedTextBoundaries.Create(_adaptor.Container, flat, unit);
        var start = flat.GetStop(_start);
        var end = flat.GetStop(_end);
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

        Assign(flat, endpoint, flat.GetStop(target.Get(targetEndpoint)));
    }

    /// <summary>Puts an end of the range at a stop; the other end follows when the range would turn around.</summary>
    /// <param name="flat">The flat text of the document.</param>
    /// <param name="endpoint">The end to move.</param>
    /// <param name="stop">The new stop.</param>
    private void Assign(FixedTextFlat flat, TextPatternRangeEndpoint endpoint, int stop)
    {
        var position = flat.GetPosition(stop);
        if (endpoint == TextPatternRangeEndpoint.Start)
        {
            _start = position;
            _end = _end < position ? position : _end;
        }
        else
        {
            _end = position;
            _start = _start > position ? position : _start;
        }
    }
}
