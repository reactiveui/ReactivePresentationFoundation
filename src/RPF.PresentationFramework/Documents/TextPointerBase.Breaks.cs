// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationFramework/System/Windows/Documents/TextPointerBase.cs.
using System.Buffers;

namespace System.Windows.Documents;

/// <content>The breaks next to a position: a newline character, a line break element or the edge of a paragraph, which the line moves of the editor ask about.</content>
internal static partial class TextPointerBase
{
    /// <summary>Gets whether a position is next to a break: a newline character in the text, or the edge of a line break element or a paragraph past formatting tags.</summary>
    /// <param name="thisPosition">The position; one that is not at an insertion position is looked at from the insertion position in the direction.</param>
    /// <param name="direction">The direction to look in.</param>
    /// <returns>True when a break is next to the position.</returns>
    internal static bool IsNextToAnyBreak(ITextPointer thisPosition, LogicalDirection direction)
    {
        if (!thisPosition.IsAtInsertionPosition)
        {
            thisPosition = thisPosition.GetInsertionPosition(direction);
        }

        return IsNextToPlainLineBreak(thisPosition, direction) || IsNextToRichBreak(thisPosition, direction);
    }

    /// <summary>Gets whether the character next to a position is a newline character.</summary>
    /// <param name="thisPosition">The position.</param>
    /// <param name="direction">The direction to look in.</param>
    /// <returns>True when the next character in the direction is a newline character.</returns>
    internal static bool IsNextToPlainLineBreak(ITextPointer thisPosition, LogicalDirection direction)
    {
        if (thisPosition.GetPointerContext(direction) != TextPointerContext.Text)
        {
            return false;
        }

        var textBuffer = ArrayPool<char>.Shared.Rent(1);
        try
        {
            return thisPosition.GetTextInRun(direction, textBuffer, 0, 1) == 1 && IsCharUnicodeNewLine(textBuffer[0]);
        }
        finally
        {
            ArrayPool<char>.Shared.Return(textBuffer);
        }
    }

    /// <summary>Gets whether a character is a newline as Unicode defines it, with the vertical tab and the form feed.</summary>
    /// <param name="ch">The character.</param>
    /// <returns>True for a newline character.</returns>
    internal static bool IsCharUnicodeNewLine(char ch) => ch is '\n' or '\r' or '\v' or '\f' or '\u0085' or '\u2028' or '\u2029';

    /// <summary>Gets whether the edge of a line break element is next to a position, past the formatting tags in the direction.</summary>
    /// <param name="thisPosition">The position.</param>
    /// <param name="direction">The direction to look in.</param>
    /// <returns>True when such an edge is next to the position.</returns>
    internal static bool IsNextToRichLineBreak(ITextPointer thisPosition, LogicalDirection direction) => IsNextToRichBreak(thisPosition, direction, typeof(LineBreak));

    /// <summary>Gets whether the edge of a paragraph is next to a position, past the formatting tags in the direction.</summary>
    /// <param name="thisPosition">The position.</param>
    /// <param name="direction">The direction to look in.</param>
    /// <returns>True when such an edge is next to the position.</returns>
    internal static bool IsNextToParagraphBreak(ITextPointer thisPosition, LogicalDirection direction) => IsNextToRichBreak(thisPosition, direction, typeof(Paragraph));

    /// <summary>Gets whether the edge of a line break element or a paragraph is next to a position, past the formatting tags in the direction.</summary>
    /// <param name="thisPosition">The position.</param>
    /// <param name="direction">The direction to look in.</param>
    /// <returns>True when such an edge is next to the position.</returns>
    private static bool IsNextToRichBreak(ITextPointer thisPosition, LogicalDirection direction) => IsNextToRichBreak(thisPosition, direction, null);

    /// <summary>Gets whether the edge of a break element is next to a position, past the formatting tags in the direction.</summary>
    /// <param name="thisPosition">The position.</param>
    /// <param name="direction">The direction to look in.</param>
    /// <param name="lineBreakType">The type of the break element, <see cref="LineBreak"/> or <see cref="Paragraph"/>; null for either.</param>
    /// <returns>True when such an edge is next to the position.</returns>
    private static bool IsNextToRichBreak(ITextPointer thisPosition, LogicalDirection direction, Type? lineBreakType)
    {
        var position = thisPosition;
        while (position is not null)
        {
            var neighbor = position.GetElementType(direction);
            if (lineBreakType is null
                ? typeof(LineBreak).IsAssignableFrom(neighbor) || typeof(Paragraph).IsAssignableFrom(neighbor)
                : lineBreakType.IsAssignableFrom(neighbor))
            {
                return true;
            }

            if (!TextSchema.IsFormattingType(neighbor))
            {
                return false;
            }

            position = position.GetNextContextPosition(direction);
        }

        return false;
    }
}
