// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using RPF.Accessibility;
using RPF.Accessibility.Mirror;

namespace RPF.Platform.MacOS;

/// <summary>
/// Answers the text attributes of <c>NSAccessibility</c> (<c>accessibilityStringForRange:</c> and its siblings) from the text the mirror holds.
/// Ranges count UTF-16 code units, as <c>NSRange</c> does.
/// </summary>
internal static class MacAccessibilityText
{
    /// <summary>The value of <c>NSNotFound</c>, which is <c>NSIntegerMax</c>.</summary>
    internal const long NotFound = long.MaxValue;

    /// <summary>The number of UTF-16 code units of a character outside the basic plane.</summary>
    private const int SurrogatePairLength = 2;

    /// <summary>The character that ends a line.</summary>
    private const char LineFeed = '\n';

    /// <summary>Tells whether a node has text to read by range.</summary>
    /// <param name="store">The nodes.</param>
    /// <param name="slot">The node.</param>
    /// <returns>Whether it does.</returns>
    internal static bool HasText(NodeStore store, int slot)
    {
        lock (store.Gate)
        {
            return (store.At(slot).Capabilities & AccessibleCapabilities.Text) != 0;
        }
    }

    /// <summary>Gets the number of characters (<c>accessibilityNumberOfCharacters</c>).</summary>
    /// <param name="store">The nodes.</param>
    /// <param name="slot">The node.</param>
    /// <returns>The length of the text in UTF-16 code units.</returns>
    internal static int NumberOfCharacters(NodeStore store, int slot)
    {
        lock (store.Gate)
        {
            return store.At(slot).Text?.Length ?? 0;
        }
    }

    /// <summary>Gets the selected range (<c>accessibilitySelectedTextRange</c>): the selection, or an empty range at the caret.</summary>
    /// <param name="store">The nodes.</param>
    /// <param name="slot">The node.</param>
    /// <returns>The location and length; an empty range at the end of the text when there is neither selection nor caret.</returns>
    internal static (long Location, long Length) SelectedRange(NodeStore store, int slot)
    {
        lock (store.Gate)
        {
            ref var node = ref store.At(slot);
            var length = node.Text?.Length ?? 0;
            var start = Math.Clamp(node.SelectionStart, 0, length);
            var end = Math.Clamp(node.SelectionEnd, start, length);
            if (end > start)
            {
                return (start, end - start);
            }

            return (node.Caret >= 0 ? Math.Min(node.Caret, length) : length, 0);
        }
    }

    /// <summary>Gets the selected text (<c>accessibilitySelectedText</c>).</summary>
    /// <param name="store">The nodes.</param>
    /// <param name="slot">The node.</param>
    /// <returns>The selected text; empty when nothing is selected.</returns>
    internal static string SelectedText(NodeStore store, int slot)
    {
        var (location, length) = SelectedRange(store, slot);
        return StringForRange(store, slot, location, length) ?? string.Empty;
    }

    /// <summary>Gets the text of a range (<c>accessibilityStringForRange:</c>).</summary>
    /// <param name="store">The nodes.</param>
    /// <param name="slot">The node.</param>
    /// <param name="location">The first character.</param>
    /// <param name="length">The number of characters; a range that runs past the end is cut.</param>
    /// <returns>The text, or null when the range starts past the end of the text or the node has no text.</returns>
    internal static string? StringForRange(NodeStore store, int slot, long location, long length)
    {
        lock (store.Gate)
        {
            if (store.At(slot).Text is not { } text || location < 0 || length < 0 || location > text.Length)
            {
                return null;
            }

            var count = (int)Math.Min(length, text.Length - location);
            return text.Substring((int)location, count);
        }
    }

    /// <summary>Gets the visible range (<c>accessibilityVisibleCharacterRange</c>), which is the whole text because the mirror holds no scroll position.</summary>
    /// <param name="store">The nodes.</param>
    /// <param name="slot">The node.</param>
    /// <returns>The location and length.</returns>
    internal static (long Location, long Length) VisibleRange(NodeStore store, int slot) => (0, NumberOfCharacters(store, slot));

    /// <summary>Gets the number of the line the caret is in (<c>accessibilityInsertionPointLineNumber</c>).</summary>
    /// <param name="store">The nodes.</param>
    /// <param name="slot">The node.</param>
    /// <returns>The zero-based line number.</returns>
    internal static int InsertionPointLine(NodeStore store, int slot)
    {
        var (location, _) = SelectedRange(store, slot);
        return LineForIndex(store, slot, location);
    }

    /// <summary>Gets the number of the line a character is in (<c>accessibilityLineForIndex:</c>).</summary>
    /// <param name="store">The nodes.</param>
    /// <param name="slot">The node.</param>
    /// <param name="index">The character index.</param>
    /// <returns>The zero-based line number; the last line for an index past the end.</returns>
    internal static int LineForIndex(NodeStore store, int slot, long index)
    {
        lock (store.Gate)
        {
            var text = store.At(slot).Text.AsSpan();
            var end = (int)Math.Clamp(index, 0, text.Length);
            var line = 0;
            for (var offset = 0; offset < end; offset++)
            {
                line += text[offset] == LineFeed ? 1 : 0;
            }

            return line;
        }
    }

    /// <summary>Gets the range of a line (<c>accessibilityRangeForLine:</c>).</summary>
    /// <param name="store">The nodes.</param>
    /// <param name="slot">The node.</param>
    /// <param name="line">The zero-based line number.</param>
    /// <returns>The location and length, including the line feed that ends the line; an empty range at <see cref="NotFound"/> when there is no such line.</returns>
    internal static (long Location, long Length) RangeForLine(NodeStore store, int slot, long line)
    {
        lock (store.Gate)
        {
            var text = store.At(slot).Text.AsSpan();
            var start = 0;
            if (line < 0)
            {
                return (NotFound, 0);
            }

            for (long current = 0; current < line; current++)
            {
                var feed = text[start..].IndexOf(LineFeed);
                if (feed < 0)
                {
                    return (NotFound, 0);
                }

                start += feed + 1;
            }

            var next = text[start..].IndexOf(LineFeed);
            return (start, next < 0 ? text.Length - start : next + 1);
        }
    }

    /// <summary>Gets the range of the character at an index (<c>accessibilityRangeForIndex:</c>), which is two code units for a surrogate pair.</summary>
    /// <param name="store">The nodes.</param>
    /// <param name="slot">The node.</param>
    /// <param name="index">The character index.</param>
    /// <returns>The location and length; an empty range at <see cref="NotFound"/> when the index is outside the text.</returns>
    internal static (long Location, long Length) RangeForIndex(NodeStore store, int slot, long index)
    {
        lock (store.Gate)
        {
            var text = store.At(slot).Text.AsSpan();
            if (index < 0 || index >= text.Length)
            {
                return (NotFound, 0);
            }

            var start = (int)index;
            if (char.IsLowSurrogate(text[start]) && start > 0 && char.IsHighSurrogate(text[start - 1]))
            {
                start--;
            }

            var isPair = char.IsHighSurrogate(text[start]) && start + 1 < text.Length && char.IsLowSurrogate(text[start + 1]);
            return (start, isPair ? SurrogatePairLength : 1);
        }
    }

    /// <summary>Selects a range (<c>setAccessibilitySelectedTextRange:</c>).</summary>
    /// <param name="store">The nodes.</param>
    /// <param name="requests">The requests of the mirror.</param>
    /// <param name="slot">The node.</param>
    /// <param name="location">The first selected character.</param>
    /// <param name="length">The number of selected characters; the range is cut to the text.</param>
    /// <returns>Whether the request was started.</returns>
    internal static bool SetSelectedRange(NodeStore store, IMacAccessibilityRequests requests, int slot, long location, long length)
    {
        int start;
        int end;
        lock (store.Gate)
        {
            if (store.At(slot).Text is not { } text || location < 0 || length < 0)
            {
                return false;
            }

            start = (int)Math.Min(location, text.Length);
            end = (int)Math.Min(start + length, text.Length);
        }

        return requests.SetSelection(slot, start, end);
    }

    /// <summary>Replaces the text of an editable element (<c>setAccessibilityValue:</c> with a string).</summary>
    /// <param name="store">The nodes.</param>
    /// <param name="requests">The requests of the mirror.</param>
    /// <param name="slot">The node.</param>
    /// <param name="text">The new text.</param>
    /// <returns>Whether the request was started; false when the element cannot be edited.</returns>
    internal static bool SetText(NodeStore store, IMacAccessibilityRequests requests, int slot, string text)
    {
        lock (store.Gate)
        {
            if ((store.At(slot).Capabilities & AccessibleCapabilities.EditableText) == 0)
            {
                return false;
            }
        }

        return requests.SetText(slot, text);
    }
}
