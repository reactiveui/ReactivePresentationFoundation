// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Presentation.Spelling;

/// <content>Follows the edits of the text and checks the words that changed.</content>
internal sealed partial class SpellCheckSession
{
    /// <summary>Moves an offset of the old text to the new text; an offset inside the replaced text moves to its start.</summary>
    /// <param name="offset">The offset in the old text.</param>
    /// <param name="editStart">The start of the replaced text.</param>
    /// <param name="editEnd">The end of the replaced text, in the old text.</param>
    /// <param name="delta">The change of the length of the text.</param>
    /// <returns>The offset in the new text.</returns>
    private static int Shift(int offset, int editStart, int editEnd, int delta)
    {
        if (offset <= editStart)
        {
            return offset;
        }

        return offset >= editEnd ? offset + delta : editStart;
    }

    /// <summary>Compares the text of the control with the text the errors are for, moves the errors behind an edit, and marks the edited words as dirty.</summary>
    /// <returns>Whether the text was different.</returns>
    private bool Synchronize()
    {
        var current = _owner.SpellText;
        if (string.Equals(current, _text, StringComparison.Ordinal))
        {
            return false;
        }

        var previous = _text;
        var prefix = 0;
        var shortest = Math.Min(previous.Length, current.Length);
        while (prefix < shortest && previous[prefix] == current[prefix])
        {
            prefix++;
        }

        var suffix = 0;
        while (suffix < shortest - prefix && previous[previous.Length - 1 - suffix] == current[current.Length - 1 - suffix])
        {
            suffix++;
        }

        _text = current;
        MoveErrors(prefix, previous.Length - suffix, current.Length - previous.Length);
        if (_hasDirtyRange)
        {
            _dirtyStart = Shift(_dirtyStart, prefix, previous.Length - suffix, current.Length - previous.Length);
            _dirtyEnd = Shift(_dirtyEnd, prefix, previous.Length - suffix, current.Length - previous.Length);
        }

        var extra = _engine.GetWordCharacters(_owner.SpellDefaultLanguage);
        MarkDirty(SpellWordBreaker.WordStart(current, prefix, extra), SpellWordBreaker.WordEnd(current, current.Length - suffix, extra));
        return true;
    }

    /// <summary>Moves the errors behind an edit and drops the errors that the edit touched.</summary>
    /// <param name="editStart">The start of the replaced text, in the old text.</param>
    /// <param name="editEnd">The end of the replaced text, in the old text.</param>
    /// <param name="delta">The change of the length of the text.</param>
    private void MoveErrors(int editStart, int editEnd, int delta)
    {
        for (var index = _errors.Count - 1; index >= 0; index--)
        {
            var error = _errors[index];
            if (error.End <= editStart)
            {
                continue;
            }

            if (error.Start >= editEnd)
            {
                _errors[index] = error with { Start = error.Start + delta };
                continue;
            }

            _errors.RemoveAt(index);
        }
    }

    /// <summary>Adds a part of the text to the part that has to be checked.</summary>
    /// <param name="start">The start of the part.</param>
    /// <param name="end">The end of the part.</param>
    private void MarkDirty(int start, int end)
    {
        if (_allDirty)
        {
            return;
        }

        _dirtyStart = _hasDirtyRange ? Math.Min(_dirtyStart, start) : start;
        _dirtyEnd = _hasDirtyRange ? Math.Max(_dirtyEnd, end) : end;
        _hasDirtyRange = true;
    }

    /// <summary>Checks the words of a part of the text, which has to start and end at the edge of a word.</summary>
    /// <param name="start">The start of the part.</param>
    /// <param name="end">The end of the part.</param>
    private void CheckRange(int start, int end)
    {
        var first = 0;
        while (first < _errors.Count && _errors[first].End <= start)
        {
            first++;
        }

        var last = first;
        while (last < _errors.Count && _errors[last].Start < end)
        {
            last++;
        }

        _errors.RemoveRange(first, last - first);
        var found = FindErrors(start, end);
        _errors.InsertRange(first, found);
    }

    /// <summary>Checks the words of a part of the text.</summary>
    /// <param name="start">The start of the part.</param>
    /// <param name="end">The end of the part.</param>
    /// <returns>The misspelled words.</returns>
    private List<SpellingErrorSpan> FindErrors(int start, int end)
    {
        var found = new List<SpellingErrorSpan>();
        var runs = new List<SpellLanguageRun>();
        _owner.FillSpellLanguageRuns(runs, _text.Length);
        var position = start;
        var extra = _engine.GetWordCharacters(_owner.SpellDefaultLanguage);
        while (SpellWordBreaker.TryNext(_text, ref position, end, extra, out var wordStart, out var wordLength))
        {
            if (!SpellWordBreaker.IsCheckable(_text, wordStart, wordLength))
            {
                continue;
            }

            if (!_engine.IsCorrect(LanguageAt(runs, wordStart), _text.Substring(wordStart, wordLength)))
            {
                found.Add(new(wordStart, wordLength));
            }
        }

        return found;
    }
}
