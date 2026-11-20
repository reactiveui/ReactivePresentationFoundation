// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Automation.Text;

namespace System.Windows.Documents;

/// <summary>The stops of a fixed document where a unit of text starts or ends, for the ranges of the UI Automation text pattern.</summary>
/// <param name="stops">The stops in ascending order, from the start of the text to its end.</param>
internal sealed class FixedTextBoundaries(List<int> stops)
{
    /// <summary>Finds the boundaries of a unit.</summary>
    /// <param name="container">The text of the document.</param>
    /// <param name="flat">The flat text of the document.</param>
    /// <param name="unit">The unit.</param>
    /// <returns>The boundaries; the unit Format is the text run.</returns>
    internal static FixedTextBoundaries Create(FixedTextContainer container, FixedTextFlat flat, TextUnit unit)
    {
        List<int> stops = [];
        var last = flat.Count - 1;
        AddUnitStops(container, flat, unit, stops);
        AddEdges(stops, last);
        return new(stops);
    }

    /// <summary>Gets the first boundary that is not before a stop.</summary>
    /// <param name="stop">The stop.</param>
    /// <returns>The boundary.</returns>
    internal int AtOrAfter(int stop)
    {
        var index = stops.BinarySearch(stop);
        return stops[index >= 0 ? index : Math.Min(~index, stops.Count - 1)];
    }

    /// <summary>Gets the last boundary that is not after a stop.</summary>
    /// <param name="stop">The stop.</param>
    /// <returns>The boundary.</returns>
    internal int AtOrBefore(int stop)
    {
        var index = stops.BinarySearch(stop);
        return stops[index >= 0 ? index : Math.Max(~index - 1, 0)];
    }

    /// <summary>Gets the first boundary after a stop.</summary>
    /// <param name="stop">The stop.</param>
    /// <returns>The boundary, or the stop when there is none.</returns>
    internal int After(int stop)
    {
        var index = stops.BinarySearch(stop);
        var next = index >= 0 ? index + 1 : ~index;
        return next < stops.Count ? stops[next] : stop;
    }

    /// <summary>Gets the last boundary before a stop.</summary>
    /// <param name="stop">The stop.</param>
    /// <returns>The boundary, or the stop when there is none.</returns>
    internal int Before(int stop)
    {
        var index = stops.BinarySearch(stop);
        var previous = (index >= 0 ? index : ~index) - 1;
        return previous >= 0 ? stops[previous] : stop;
    }

    /// <summary>Adds the stops where a unit starts.</summary>
    /// <param name="container">The text of the document.</param>
    /// <param name="flat">The flat text of the document.</param>
    /// <param name="unit">The unit.</param>
    /// <param name="stops">Receives the stops.</param>
    private static void AddUnitStops(FixedTextContainer container, FixedTextFlat flat, TextUnit unit, List<int> stops)
    {
        if (unit == TextUnit.Character)
        {
            for (var stop = 0; stop < flat.Count; stop++)
            {
                stops.Add(stop);
            }
        }
        else if (unit == TextUnit.Word)
        {
            AddWordStops(flat, stops);
        }
        else if (unit == TextUnit.Paragraph)
        {
            stops.AddRange(flat.ParagraphStops);
        }
        else if (unit != TextUnit.Document)
        {
            AddRunStops(container, flat, unit, stops);
        }
    }

    /// <summary>Adds the first and the last stop when they are missing.</summary>
    /// <param name="stops">The stops so far, in ascending order.</param>
    /// <param name="last">The last stop of the text.</param>
    private static void AddEdges(List<int> stops, int last)
    {
        if (stops.Count == 0 || stops[0] != 0)
        {
            stops.Insert(0, 0);
        }

        if (stops[^1] == last)
        {
            return;
        }

        stops.Add(last);
    }

    /// <summary>Adds the stops where a word or a paragraph starts.</summary>
    /// <param name="flat">The flat text of the document.</param>
    /// <param name="stops">Receives the stops.</param>
    private static void AddWordStops(FixedTextFlat flat, List<int> stops)
    {
        var text = flat.Text;
        for (var stop = 0; stop < flat.Count - 1; stop++)
        {
            if (FixedTextContainer.IsWordStart(text, flat.GetTextIndex(stop)))
            {
                stops.Add(stop);
            }
        }

        foreach (var paragraph in flat.ParagraphStops)
        {
            var index = stops.BinarySearch(paragraph);
            if (index < 0)
            {
                stops.Insert(~index, paragraph);
            }
        }
    }

    /// <summary>Adds the stops where a line, a page or a text run starts.</summary>
    /// <param name="container">The text of the document.</param>
    /// <param name="flat">The flat text of the document.</param>
    /// <param name="unit">The unit: a line, a page or a text run.</param>
    /// <param name="stops">Receives the stops.</param>
    private static void AddRunStops(FixedTextContainer container, FixedTextFlat flat, TextUnit unit, List<int> stops)
    {
        for (var page = 0; page < container.PageCount; page++)
        {
            var runs = container.GetRuns(page);
            for (var index = 0; index < runs.Count; index++)
            {
                var starts = unit switch
                {
                    TextUnit.Line => index == 0 || runs[index].Line != runs[index - 1].Line,
                    TextUnit.Page => index == 0,
                    _ => true,
                };
                if (starts)
                {
                    stops.Add(flat.GetStop(new FixedTextPosition(page, index, 0)));
                }
            }
        }
    }
}
