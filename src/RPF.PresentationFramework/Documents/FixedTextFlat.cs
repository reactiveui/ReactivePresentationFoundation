// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Documents;

/// <summary>
/// The stops of all pages of a fixed document in reading order that a caret can take, for the moves by character and by line and the units of the UI Automation
/// text pattern that are not words or paragraphs. A stop is the place before a character; the end of a run and the start of the next run are the same stop, and the
/// last stop is the end of the text. It reads every page.
/// </summary>
internal sealed class FixedTextFlat
{
    /// <summary>The text of the document.</summary>
    private readonly FixedTextContainer _container;

    /// <summary>The place of each stop.</summary>
    private readonly List<FixedTextPosition> _stops = [];

    /// <summary>The stop of the first character of each run, by page and run.</summary>
    private readonly Dictionary<(int Page, int Run), int> _runStarts = [];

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

    /// <summary>Gets the place of a stop.</summary>
    /// <param name="stop">The index of the stop.</param>
    /// <returns>The position that starts the character at the stop, or the end of the text for the last stop.</returns>
    internal FixedTextPosition GetPosition(int stop) => _stops[stop];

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
    }

    /// <summary>Adds the stops of the characters of a run.</summary>
    /// <param name="page">The page index.</param>
    /// <param name="index">The index of the run on the page.</param>
    /// <param name="run">The run.</param>
    private void AddRun(int page, int index, FixedTextRun run)
    {
        _runStarts[(page, index)] = _stops.Count;
        for (var offset = 0; offset < run.Text.Length; offset++)
        {
            _stops.Add(new(page, index, offset));
        }
    }
}
