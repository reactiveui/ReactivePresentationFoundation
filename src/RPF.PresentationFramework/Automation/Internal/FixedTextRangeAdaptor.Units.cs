// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationFramework/System/Windows/Controls/TextRangeAdaptor.cs.
using System.Windows.Automation.Provider;
using System.Windows.Automation.Text;
using System.Windows.Documents;

namespace MS.Internal.Automation;

/// <content>Moving and expanding a range by units of text and moving an end to an end of another range, over positions (see Pointers).</content>
internal sealed partial class FixedTextRangeAdaptor
{
    /// <inheritdoc/>
    public void ExpandToEnclosingUnit(TextUnit unit) => ExpandToUnitOfStart(unit);

    /// <inheritdoc/>
    public int Move(TextUnit unit, int count) => MoveByUnits(unit, count);

    /// <inheritdoc/>
    public int MoveEndpointByUnit(TextPatternRangeEndpoint endpoint, TextUnit unit, int count) => MoveEndpointByUnits(endpoint, unit, count);

    /// <inheritdoc/>
    public void MoveEndpointByRange(TextPatternRangeEndpoint endpoint, ITextRangeProvider targetRange, TextPatternRangeEndpoint targetEndpoint)
    {
        var target = ValidateAndThrow(targetRange);
        var targetPointer = targetEndpoint == TextPatternRangeEndpoint.Start ? target._start : target._end;
        var pointer = targetPointer.GetFrozenPointer(targetPointer.LogicalDirection);
        if (endpoint == TextPatternRangeEndpoint.Start)
        {
            _start = pointer;
            _end = _start.CompareTo(_end) > 0 ? pointer : _end;
        }
        else
        {
            _end = pointer;
            _start = _start.CompareTo(_end) > 0 ? pointer : _start;
        }
    }
}
