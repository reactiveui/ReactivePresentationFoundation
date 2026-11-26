// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Buffers.Binary;
using System.Text;

namespace RPF.Platform.Windows;

/// <summary>Builds the <c>RECONVERTSTRING</c> structure that answers a <c>WM_IME_REQUEST</c> for reconversion or document feed, from the text around the caret.</summary>
internal static class ImeReconversion
{
    /// <summary>The size of the fixed part of the structure: eight values of four bytes.</summary>
    internal const int HeaderSize = 32;

    /// <summary>The number of bytes of a UTF-16 code unit.</summary>
    private const int CharBytes = 2;

    /// <summary>The size of one value of the structure.</summary>
    private const int ValueBytes = 4;

    /// <summary>The index of <c>dwSize</c>.</summary>
    private const int SizeIndex = 0;

    /// <summary>The index of <c>dwStrLen</c>.</summary>
    private const int StringLengthIndex = 2;

    /// <summary>The index of <c>dwStrOffset</c>.</summary>
    private const int StringOffsetIndex = 3;

    /// <summary>The index of <c>dwCompStrLen</c>.</summary>
    private const int CompositionLengthIndex = 4;

    /// <summary>The index of <c>dwCompStrOffset</c>.</summary>
    private const int CompositionOffsetIndex = 5;

    /// <summary>The index of <c>dwTargetStrLen</c>.</summary>
    private const int TargetLengthIndex = 6;

    /// <summary>The index of <c>dwTargetStrOffset</c>.</summary>
    private const int TargetOffsetIndex = 7;

    /// <summary>Gets the size that the answer needs.</summary>
    /// <param name="text">The text around the caret.</param>
    /// <returns>The size of the structure and the text with its terminator, in bytes.</returns>
    internal static int RequiredSize(string text) => HeaderSize + ((text.Length + 1) * CharBytes);

    /// <summary>Writes the structure into a buffer that the input method supplied.</summary>
    /// <param name="text">The text around the caret.</param>
    /// <param name="cursor">The index of the caret in the text.</param>
    /// <param name="anchor">The index of the other end of the selection in the text.</param>
    /// <param name="documentFeed">Whether the request is a document feed, which takes no selection and marks the caret, rather than a reconversion of the selection.</param>
    /// <param name="destination">The buffer, or an empty span to ask for the size.</param>
    /// <returns>The size of the answer, or zero when the window declines: a reconversion needs a selection, and the buffer must hold the answer.</returns>
    internal static int Write(string text, int cursor, int anchor, bool documentFeed, Span<byte> destination)
    {
        var start = Math.Clamp(Math.Min(cursor, anchor), 0, text.Length);
        var end = Math.Clamp(Math.Max(cursor, anchor), 0, text.Length);
        if (!documentFeed && start == end)
        {
            return 0;
        }

        var size = RequiredSize(text);
        if (destination.IsEmpty)
        {
            return size;
        }

        if (destination.Length < size)
        {
            return 0;
        }

        var markedStart = documentFeed ? Math.Clamp(cursor, 0, text.Length) : start;
        var markedLength = documentFeed ? 0 : end - start;
        Set(destination, SizeIndex, (uint)size);
        Set(destination, 1, 0);
        Set(destination, StringLengthIndex, (uint)text.Length);
        Set(destination, StringOffsetIndex, HeaderSize);
        Set(destination, CompositionLengthIndex, (uint)markedLength);
        Set(destination, CompositionOffsetIndex, (uint)(markedStart * CharBytes));
        Set(destination, TargetLengthIndex, (uint)markedLength);
        Set(destination, TargetOffsetIndex, (uint)(markedStart * CharBytes));
        var written = Encoding.Unicode.GetBytes(text, destination[HeaderSize..]);
        destination.Slice(HeaderSize + written, CharBytes).Clear();
        return size;
    }

    /// <summary>Writes one value of the structure.</summary>
    /// <param name="destination">The buffer.</param>
    /// <param name="index">The index of the value.</param>
    /// <param name="value">The value.</param>
    private static void Set(Span<byte> destination, int index, uint value) => BinaryPrimitives.WriteUInt32LittleEndian(destination[(index * ValueBytes)..], value);
}
