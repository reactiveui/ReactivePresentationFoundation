// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationFramework/System/Windows/Controls/TextRangeAdaptor.cs.
using System.Windows.Automation;
using System.Windows.Automation.Provider;
using System.Windows.Documents;

namespace MS.Internal.Automation;

/// <content>The text attributes of a range.</content>
internal sealed partial class FixedTextRangeAdaptor
{
    /// <inheritdoc/>
    public ITextRangeProvider FindAttribute(int attribute, object value, bool backward)
    {
        var identifier = AutomationTextAttribute.LookupById(attribute) ?? throw new ArgumentNullException(nameof(attribute));
        ArgumentNullException.ThrowIfNull(value);
        var covered = GetCoveredRuns();
        var flags = new bool[covered.Count];
        for (var index = 0; index < flags.Length; index++)
        {
            flags[index] = HasValue(identifier, covered[index].Page, covered[index].Run, value);
        }

        var (from, to) = FindSequence(flags, backward);
        if (from < 0)
        {
            return null!;
        }

        var first = GetSpan(covered[from].Page, covered[from].Index, covered[from].Run);
        var last = GetSpan(covered[to].Page, covered[to].Index, covered[to].Run);
        return new FixedTextRangeAdaptor(_adaptor, new(first.Start, last.End));
    }

    /// <inheritdoc/>
    public object GetAttributeValue(int attribute)
    {
        if (AutomationTextAttribute.LookupById(attribute) is not { } identifier)
        {
            return AutomationElementIdentifiers.NotSupported;
        }

        var covered = GetCoveredRuns();
        object? result = null;
        foreach (var (page, _, text) in covered)
        {
            if (_adaptor.Container.GetPage(page) is not { } element || !FixedTextAttributes.TryGetValue(identifier, text, element, out var value))
            {
                return AutomationElementIdentifiers.NotSupported;
            }

            if (result?.Equals(value) == false)
            {
                return TextPatternIdentifiers.MixedAttributeValue;
            }

            result = value;
        }

        return result ?? AutomationElementIdentifiers.NotSupported;
    }

    /// <summary>Finds the first or the last stretch of consecutive flags that are set.</summary>
    /// <param name="flags">The flags.</param>
    /// <param name="backward">True to find the last stretch.</param>
    /// <returns>The first and the last index of the stretch, or -1 for both when no flag is set.</returns>
    private static (int From, int To) FindSequence(bool[] flags, bool backward)
    {
        var step = backward ? -1 : 1;
        var index = backward ? flags.Length - 1 : 0;
        while ((uint)index < (uint)flags.Length && !flags[index])
        {
            index += step;
        }

        if ((uint)index >= (uint)flags.Length)
        {
            return (-1, -1);
        }

        var edge = index;
        while ((uint)(edge + step) < (uint)flags.Length && flags[edge + step])
        {
            edge += step;
        }

        return backward ? (edge, index) : (index, edge);
    }

    /// <summary>Gets the whole range of a run, cut to the range.</summary>
    /// <param name="page">The page index.</param>
    /// <param name="run">The index of the run on its page.</param>
    /// <param name="text">The run.</param>
    /// <returns>The part of the run that the range covers.</returns>
    private FixedTextRange GetSpan(int page, int run, FixedTextRun text)
    {
        var first = new FixedTextPosition(page, run, 0);
        var last = new FixedTextPosition(page, run, text.Text.Length);
        return new(first < _start ? _start : first, last > _end ? _end : last);
    }

    /// <summary>Gets whether the run of a page has an attribute value.</summary>
    /// <param name="attribute">The attribute.</param>
    /// <param name="page">The page index.</param>
    /// <param name="run">The run.</param>
    /// <param name="value">The value that a client looks for.</param>
    /// <returns>True when fixed text answers the attribute and the value of the run equals the value.</returns>
    private bool HasValue(AutomationTextAttribute attribute, int page, FixedTextRun run, object value) =>
        _adaptor.Container.GetPage(page) is { } element && FixedTextAttributes.TryGetValue(attribute, run, element, out var actual) && actual.Equals(value);

    /// <summary>Lists the runs that have text in the range; for an empty range the run that holds its position.</summary>
    /// <returns>The page index, the index on the page and the run of each.</returns>
    private List<(int Page, int Index, FixedTextRun Run)> GetCoveredRuns()
    {
        List<(int, int, FixedTextRun)> covered = [];
        for (var page = _start.Page; page <= _end.Page; page++)
        {
            var runs = _adaptor.Container.GetRuns(page);
            for (var index = 0; index < runs.Count; index++)
            {
                var runStart = new FixedTextPosition(page, index, 0);
                var runEnd = new FixedTextPosition(page, index, runs[index].Text.Length);
                if (_end > runStart && _start < runEnd)
                {
                    covered.Add((page, index, runs[index]));
                }
            }
        }

        if (covered.Count == 0 && _adaptor.Container.GetRuns(_start.Page) is { Count: > 0 } all)
        {
            var index = Math.Min(_start.Run, all.Count - 1);
            covered.Add((_start.Page, index, all[index]));
        }

        return covered;
    }
}
