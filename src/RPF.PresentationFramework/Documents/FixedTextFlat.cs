// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Text;

namespace System.Windows.Documents;

/// <summary>
/// The text of all pages of a fixed document as one string in reading order, with the stops a caret can take.
/// A stop is the place before a character; the end of a run and the start of the next run are the same stop, and the last stop is the end of the text.
/// Between runs, the string holds the separator that the copied text has: a space or a line break.
/// </summary>
internal sealed class FixedTextFlat
{
    /// <summary>The text of the document.</summary>
    private readonly FixedTextContainer _container;

    /// <summary>The place of each stop.</summary>
    private readonly List<FixedTextPosition> _stops = [];

    /// <summary>The index in the string of the character at each stop.</summary>
    private readonly List<int> _stopToText = [];

    /// <summary>The stop of the first character of each run, by page and run.</summary>
    private readonly Dictionary<(int Page, int Run), int> _runStarts = [];

    /// <summary>The stops where a paragraph starts.</summary>
    private readonly List<int> _paragraphStops = [];

    /// <summary>The characters of all runs and the separators.</summary>
    private readonly StringBuilder _text = new();

    /// <summary>The text as a string, created when first needed.</summary>
    private string? _string;

    /// <summary>Initializes a new instance of the <see cref="FixedTextFlat"/> class.</summary>
    /// <param name="container">The text of the document.</param>
    internal FixedTextFlat(FixedTextContainer container)
    {
        _container = container;
        for (var page = 0; page < container.PageCount; page++)
        {
            var runs = container.GetRuns(page);
            for (var index = 0; index < runs.Count; index++)
            {
                AddRun(page, index, runs[index]);
            }
        }

        AddEnd(container);
    }

    /// <summary>Gets the number of stops.</summary>
    internal int Count => _stops.Count;

    /// <summary>Gets the text with its separators.</summary>
    internal string Text => _string ??= _text.ToString();

    /// <summary>Gets the stops where a paragraph starts.</summary>
    internal IReadOnlyList<int> ParagraphStops => _paragraphStops;

    /// <summary>Gets the place of a stop.</summary>
    /// <param name="stop">The index of the stop.</param>
    /// <returns>The position that starts the character at the stop, or the end of the text for the last stop.</returns>
    internal FixedTextPosition GetPosition(int stop) => _stops[stop];

    /// <summary>Gets the index in the string of the character at a stop.</summary>
    /// <param name="stop">The index of the stop.</param>
    /// <returns>The index; the length of the string for the last stop.</returns>
    internal int GetTextIndex(int stop) => _stopToText[stop];

    /// <summary>Gets the stop of a position.</summary>
    /// <param name="position">The position.</param>
    /// <returns>The index of the stop; the nearest stop when the position lies outside of the text.</returns>
    internal int GetStop(FixedTextPosition position)
    {
        if (_runStarts.TryGetValue((position.Page, position.Run), out var start))
        {
            return Math.Min(start + position.Offset, _stops.Count - 1);
        }

        var index = _stops.BinarySearch(position);
        return index >= 0 ? index : Math.Min(~index, _stops.Count - 1);
    }

    /// <summary>Gets the stop of a position of the container.</summary>
    /// <param name="pointer">The position.</param>
    /// <param name="atEnd">Whether the position ends a range, so the character before it decides.</param>
    /// <returns>The index of the stop.</returns>
    internal int GetStop(ITextPointer pointer, bool atEnd) => GetStop(atEnd ? _container.GetEndPlace(pointer) : _container.GetStartPlace(pointer));

    /// <summary>Gets the position of a stop.</summary>
    /// <param name="stop">The index of the stop.</param>
    /// <param name="gravity">The direction in which the position clings.</param>
    /// <returns>The frozen position of the container.</returns>
    internal ITextPointer GetPointer(int stop, LogicalDirection gravity) => _container.CreateFrozenPointer(_stops[stop], gravity);

    /// <summary>Adds the stop at the end of the text.</summary>
    /// <param name="container">The text of the document.</param>
    private void AddEnd(FixedTextContainer container)
    {
        if (_stops.Count == 0 || container.GetAllSpan() is not { } whole)
        {
            return;
        }

        _stops.Add(whole.End);
        _stopToText.Add(_text.Length);
    }

    /// <summary>Adds the characters of a run, and the separator before it.</summary>
    /// <param name="page">The page index.</param>
    /// <param name="index">The index of the run on the page.</param>
    /// <param name="run">The run.</param>
    private void AddRun(int page, int index, FixedTextRun run)
    {
        if (_text.Length > 0 && run.Break != FixedTextBreak.None)
        {
            _ = _text.Append('\n');
        }

        _runStarts[(page, index)] = _stops.Count;
        if (run.Break == FixedTextBreak.Paragraph)
        {
            _paragraphStops.Add(_stops.Count);
        }

        for (var offset = 0; offset < run.Text.Length; offset++)
        {
            _stops.Add(new(page, index, offset));
            _stopToText.Add(_text.Length);
            _ = _text.Append(run.Text[offset]);
        }
    }
}
