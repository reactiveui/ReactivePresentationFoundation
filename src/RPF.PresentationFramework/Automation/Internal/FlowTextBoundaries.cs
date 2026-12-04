// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Globalization;
using System.Windows.Automation.Text;
using System.Windows.Documents;

namespace MS.Internal.Automation;

/// <summary>Finds the boundaries of the text units of UI Automation in the text of a control.</summary>
internal static class FlowTextBoundaries
{
    /// <summary>Finds the boundaries of a unit.</summary>
    /// <param name="surface">The control whose formatting and lines count.</param>
    /// <param name="text">The text that the units divide.</param>
    /// <param name="unit">The unit.</param>
    /// <returns>The offsets where a unit of text starts, with the start and the end of the text.</returns>
    internal static FixedTextBoundaries Create(IFlowTextSurface surface, string text, TextUnit unit)
    {
        SortedSet<int> stops = [0, text.Length];
        AddUnitStops(surface, text, unit, stops);
        return new([.. stops]);
    }

    /// <summary>Adds the offsets where a unit starts; a page and the document have only the edges of the text.</summary>
    /// <param name="surface">The control whose formatting and lines count.</param>
    /// <param name="text">The text that the unit divides.</param>
    /// <param name="unit">The unit.</param>
    /// <param name="stops">Receives the offsets.</param>
    private static void AddUnitStops(IFlowTextSurface surface, string text, TextUnit unit, SortedSet<int> stops)
    {
        if (unit == TextUnit.Character)
        {
            AddCharacterStops(text, stops);
        }
        else if (unit == TextUnit.Format)
        {
            AddFormatStops(surface, text, stops);
        }
        else if (unit == TextUnit.Word)
        {
            AddWordStops(text, stops);
        }
        else if (unit == TextUnit.Line)
        {
            AddLineStops(surface, text, stops);
        }
        else if (unit == TextUnit.Paragraph)
        {
            AddParagraphStops(text, stops);
        }
    }

    /// <summary>Adds the offsets where a character starts; a surrogate pair, a combining sequence and a line break are one character.</summary>
    /// <param name="text">The text.</param>
    /// <param name="stops">Receives the offsets.</param>
    private static void AddCharacterStops(string text, SortedSet<int> stops)
    {
        var offset = 0;
        while (offset < text.Length)
        {
            _ = stops.Add(offset);
            offset += StringInfo.GetNextTextElementLength(text.AsSpan(offset));
        }
    }

    /// <summary>Adds the offsets where the formatting changes.</summary>
    /// <param name="surface">The text of the control.</param>
    /// <param name="text">The text.</param>
    /// <param name="stops">Receives the offsets.</param>
    private static void AddFormatStops(IFlowTextSurface surface, string text, SortedSet<int> stops)
    {
        List<FlowTextRun> runs = [];
        surface.GetRuns(0, text.Length, runs);
        foreach (var run in runs)
        {
            _ = stops.Add(Math.Clamp(run.Start, 0, text.Length));
            _ = stops.Add(Math.Clamp(run.End, 0, text.Length));
        }
    }

    /// <summary>Adds the offsets where a word starts and where a paragraph starts, by the word breaker of the text editor, which is the port of the breaker WPF uses for text ranges.</summary>
    /// <param name="text">The text.</param>
    /// <param name="stops">Receives the offsets.</param>
    private static void AddWordStops(string text, SortedSet<int> stops)
    {
        var offset = 0;
        while (offset < text.Length)
        {
            _ = stops.Add(offset);
            var next = TextEditorWordBreaker.NextCommandBoundary(text, offset, true);
            if (next <= offset)
            {
                break;
            }

            offset = next;
        }

        AddParagraphStops(text, stops);
    }

    /// <summary>Adds the offsets where a visual line starts; a control without layout has the lines of its paragraphs.</summary>
    /// <param name="surface">The text of the control.</param>
    /// <param name="text">The text.</param>
    /// <param name="stops">Receives the offsets.</param>
    private static void AddLineStops(IFlowTextSurface surface, string text, SortedSet<int> stops)
    {
        var offset = 0;
        while (offset < text.Length && surface.TryGetLine(offset, out var start, out var end))
        {
            _ = stops.Add(Math.Clamp(start, 0, text.Length));
            _ = stops.Add(Math.Clamp(end, 0, text.Length));
            if (end <= offset)
            {
                return;
            }

            offset = end;
        }

        if (offset != 0)
        {
            return;
        }

        AddParagraphStops(text, stops);
    }

    /// <summary>Adds the offsets after each line break.</summary>
    /// <param name="text">The text.</param>
    /// <param name="stops">Receives the offsets.</param>
    private static void AddParagraphStops(string text, SortedSet<int> stops)
    {
        for (var offset = 0; offset < text.Length; offset++)
        {
            var current = text[offset];
            if (current == '\n' || (current == '\r' && (offset + 1 >= text.Length || text[offset + 1] != '\n')))
            {
                _ = stops.Add(offset + 1);
            }
        }
    }
}
