// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Documents;

namespace RPF.Presentation.Spelling;

/// <content>Answers where the errors are.</content>
internal sealed partial class SpellCheckSession
{
    /// <summary>Finds the error that contains a character.</summary>
    /// <param name="offset">The UTF-16 offset of the character.</param>
    /// <returns>The error, or null when the character is not part of a misspelled word.</returns>
    internal SpellingErrorSpan? GetErrorAt(int offset)
    {
        EnsureChecked();
        var index = IndexOfErrorAt(offset);
        return index < 0 ? null : _errors[index];
    }

    /// <summary>Finds the error next to a position in a direction.</summary>
    /// <param name="offset">The offset of the position.</param>
    /// <param name="direction">The direction: forward looks at the character behind the position, backward at the character before it.</param>
    /// <returns>The error, or null when the character is not part of a misspelled word.</returns>
    internal SpellingErrorSpan? GetErrorAt(int offset, LogicalDirection direction) =>
        GetErrorAt(direction == LogicalDirection.Forward ? offset : offset - 1);

    /// <summary>Finds the start of the next error, as <c>TextBox.GetNextSpellingErrorCharacterIndex</c> defines it.</summary>
    /// <param name="offset">The offset to search from.</param>
    /// <param name="direction">
    /// Forward finds the first error that ends behind the offset, so it includes the error that contains the offset;
    /// backward finds the last error that starts before the offset.
    /// </param>
    /// <returns>The start of the error, or -1 when there is none.</returns>
    internal int GetNextErrorStart(int offset, LogicalDirection direction)
    {
        EnsureChecked();
        if (direction == LogicalDirection.Forward)
        {
            foreach (var error in _errors)
            {
                if (error.End > offset)
                {
                    return error.Start;
                }
            }

            return -1;
        }

        for (var index = _errors.Count - 1; index >= 0; index--)
        {
            if (_errors[index].Start < offset)
            {
                return _errors[index].Start;
            }
        }

        return -1;
    }

    /// <summary>Finds the index of the error that contains a character, without checking what is dirty.</summary>
    /// <param name="offset">The UTF-16 offset of the character.</param>
    /// <returns>The index into <see cref="CurrentErrors"/>, or -1.</returns>
    internal int IndexOfErrorAt(int offset)
    {
        var low = 0;
        var high = _errors.Count - 1;
        while (low <= high)
        {
            var middle = low + ((high - low) >> 1);
            if (offset < _errors[middle].Start)
            {
                high = middle - 1;
                continue;
            }

            if (offset >= _errors[middle].End)
            {
                low = middle + 1;
                continue;
            }

            return middle;
        }

        return -1;
    }
}
