// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Automation;
using System.Windows.Automation.Provider;

namespace MS.Internal.Automation;

/// <content>The text attributes of a range.</content>
internal sealed partial class FlowTextRangeAdaptor
{
    /// <inheritdoc/>
    public ITextRangeProvider FindAttribute(int attribute, object value, bool backward)
    {
        var identifier = AutomationTextAttribute.LookupById(attribute) ?? throw new ArgumentNullException(nameof(attribute));
        ArgumentNullException.ThrowIfNull(value);
        if (!FlowTextAttributes.IsSupported(identifier))
        {
            return null!;
        }

        Normalize();
        var runs = GetCoveredRuns();
        var flags = new bool[runs.Count];
        for (var index = 0; index < flags.Length; index++)
        {
            flags[index] = FlowTextAttributes.TryGetValue(identifier, runs[index].Source, _adaptor.Surface.IsReadOnly, out var actual) && actual.Equals(value);
        }

        var (from, to) = TextStopMovement.FindSequence(flags, backward);
        return from < 0 ? null! : new FlowTextRangeAdaptor(_adaptor, Math.Max(_start, runs[from].Start), Math.Min(_end, runs[to].End));
    }

    /// <inheritdoc/>
    public object GetAttributeValue(int attribute)
    {
        if (AutomationTextAttribute.LookupById(attribute) is not { } identifier || !FlowTextAttributes.IsSupported(identifier))
        {
            return AutomationElementIdentifiers.NotSupported;
        }

        Normalize();
        object? result = null;
        foreach (var run in GetCoveredRuns())
        {
            _ = FlowTextAttributes.TryGetValue(identifier, run.Source, _adaptor.Surface.IsReadOnly, out var value);
            if (result?.Equals(value) == false)
            {
                return TextPatternIdentifiers.MixedAttributeValue;
            }

            result = value;
        }

        return result ?? AutomationElementIdentifiers.NotSupported;
    }

    /// <summary>Lists the stretches of text of the range; for an empty range the stretch that holds its position.</summary>
    /// <returns>The stretches, cut to the range.</returns>
    private List<FlowTextRun> GetCoveredRuns()
    {
        List<FlowTextRun> runs = [];
        _adaptor.Surface.GetRuns(_start, _end, runs);
        return runs;
    }
}
