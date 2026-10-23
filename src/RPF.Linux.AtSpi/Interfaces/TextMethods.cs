// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using RPF.Accessibility;
using RPF.Accessibility.Mirror;
using Tmds.DBus.Protocol;

namespace RPF.Linux.AtSpi.Interfaces;

/// <summary>
/// Answers the methods of <c>org.a11y.atspi.Text</c>, which is how a screen reader moves through text by character, word, sentence and line.
/// Text is sliced as spans of the node's string, so reading a stretch allocates nothing.
/// </summary>
internal static class TextMethods
{
    /// <summary>The boundary type for a character.</summary>
    private const uint BoundaryCharacter = 0;

    /// <summary>The boundary type for the start of a word.</summary>
    private const uint BoundaryWordStart = 1;

    /// <summary>The boundary type for the end of a word.</summary>
    private const uint BoundaryWordEnd = 2;

    /// <summary>The boundary type for the start of a sentence.</summary>
    private const uint BoundarySentenceStart = 3;

    /// <summary>The boundary type for the end of a sentence.</summary>
    private const uint BoundarySentenceEnd = 4;

    /// <summary>The granularity number for a word.</summary>
    private const uint GranularityWord = 1;

    /// <summary>The granularity number for a sentence.</summary>
    private const uint GranularitySentence = 2;

    /// <summary>The granularity number for a line.</summary>
    private const uint GranularityLine = 3;

    /// <summary>The granularity number for a paragraph.</summary>
    private const uint GranularityParagraph = 4;

    /// <summary>How many offsets a request for the box around one character carries.</summary>
    private const int CharacterOffsets = 1;

    /// <summary>How many offsets a request for the box around a range carries.</summary>
    private const int RangeOffsets = 2;

    /// <summary>Which stretch around an offset is asked for.</summary>
    private enum Around
    {
        /// <summary>The stretch that holds the offset.</summary>
        At = 0,

        /// <summary>The stretch before the one that holds the offset.</summary>
        Before = 1,

        /// <summary>The stretch after the one that holds the offset.</summary>
        After = 2,
    }

    /// <summary>Answers a method.</summary>
    /// <param name="call">The request.</param>
    /// <param name="member">The method name as UTF-8.</param>
    /// <param name="reader">The arguments.</param>
    internal static void Handle(in AtSpiCall call, ReadOnlySpan<byte> member, ref Reader reader)
    {
        if (member.SequenceEqual("GetText"u8))
        {
            ReplyText(in call, reader.ReadInt32(), reader.ReadInt32());
        }
        else if (member.SequenceEqual("GetStringAtOffset"u8))
        {
            ReplyStretch(in call, reader.ReadInt32(), FromGranularity(reader.ReadUInt32()), Around.At);
        }
        else if (member.SequenceEqual("GetTextAtOffset"u8))
        {
            ReplyStretch(in call, reader.ReadInt32(), FromBoundary(reader.ReadUInt32()), Around.At);
        }
        else if (member.SequenceEqual("GetTextBeforeOffset"u8))
        {
            ReplyStretch(in call, reader.ReadInt32(), FromBoundary(reader.ReadUInt32()), Around.Before);
        }
        else if (member.SequenceEqual("GetTextAfterOffset"u8))
        {
            ReplyStretch(in call, reader.ReadInt32(), FromBoundary(reader.ReadUInt32()), Around.After);
        }
        else if (member.SequenceEqual("GetCharacterAtOffset"u8))
        {
            ReplyCharacter(in call, reader.ReadInt32());
        }
        else if (member.SequenceEqual("SetCaretOffset"u8))
        {
            call.ReplyBool(call.Mirror.Requests.SetCaret(call.Slot, reader.ReadInt32()));
        }
        else
        {
            HandleSelectionAndExtents(in call, member, ref reader);
        }
    }

    /// <summary>Answers the selection, extent and attribute methods.</summary>
    /// <param name="call">The request.</param>
    /// <param name="member">The method name as UTF-8.</param>
    /// <param name="reader">The arguments.</param>
    private static void HandleSelectionAndExtents(in AtSpiCall call, ReadOnlySpan<byte> member, ref Reader reader)
    {
        if (member.SequenceEqual("GetNSelections"u8))
        {
            var (start, end) = SelectionOf(in call);
            call.ReplyInt32(end > start ? 1 : 0);
        }
        else if (member.SequenceEqual("GetSelection"u8))
        {
            ReplySelection(in call, reader.ReadInt32());
        }
        else if (member.SequenceEqual("AddSelection"u8) || member.SequenceEqual("SetSelection"u8))
        {
            var isSet = member.SequenceEqual("SetSelection"u8);
            var index = isSet ? reader.ReadInt32() : 0;
            call.ReplyBool(index == 0 && call.Mirror.Requests.SetSelection(call.Slot, reader.ReadInt32(), reader.ReadInt32()));
        }
        else if (member.SequenceEqual("RemoveSelection"u8))
        {
            var caret = AccessibleMethods.Read(in call, static (ref NodeData node) => node.Caret);
            call.ReplyBool(reader.ReadInt32() == 0 && call.Mirror.Requests.SetSelection(call.Slot, caret, caret));
        }
        else
        {
            HandleAttributes(in call, member, ref reader);
        }
    }

    /// <summary>Answers the extent, attribute and point lookup methods.</summary>
    /// <param name="call">The request.</param>
    /// <param name="member">The method name as UTF-8.</param>
    /// <param name="reader">The arguments.</param>
    private static void HandleAttributes(in AtSpiCall call, ReadOnlySpan<byte> member, ref Reader reader)
    {
        if (member.SequenceEqual("GetCharacterExtents"u8))
        {
            ReplyExtents(in call, ref reader, CharacterOffsets);
        }
        else if (member.SequenceEqual("GetRangeExtents"u8))
        {
            ReplyExtents(in call, ref reader, RangeOffsets);
        }
        else if (member.SequenceEqual("GetOffsetAtPoint"u8))
        {
            call.ReplyInt32(0);
        }
        else if (member.SequenceEqual("GetAttributes"u8) || member.SequenceEqual("GetAttributeRun"u8))
        {
            ReplyAttributeRun(in call, reader.ReadInt32());
        }
        else if (member.SequenceEqual("GetAttributeValue"u8))
        {
            call.ReplyString(string.Empty);
        }
        else if (member.SequenceEqual("GetDefaultAttributes"u8) || member.SequenceEqual("GetDefaultAttributeSet"u8))
        {
            call.ReplyEmptyStringMap();
        }
        else
        {
            call.ReplyUnknownMethod();
        }
    }

    /// <summary>Maps an old style boundary type to a size of stretch.</summary>
    /// <param name="boundary">The boundary type.</param>
    /// <returns>The granularity.</returns>
    private static TextGranularity FromBoundary(uint boundary) => boundary switch
    {
        BoundaryCharacter => TextGranularity.Character,
        BoundaryWordStart or BoundaryWordEnd => TextGranularity.Word,
        BoundarySentenceStart or BoundarySentenceEnd => TextGranularity.Sentence,
        _ => TextGranularity.Line,
    };

    /// <summary>Maps a granularity number to a size of stretch.</summary>
    /// <param name="granularity">The granularity number.</param>
    /// <returns>The granularity.</returns>
    private static TextGranularity FromGranularity(uint granularity) => granularity switch
    {
        GranularityWord => TextGranularity.Word,
        GranularitySentence => TextGranularity.Sentence,
        GranularityLine or GranularityParagraph => TextGranularity.Line,
        _ => TextGranularity.Character,
    };

    /// <summary>Gets the text of the node.</summary>
    /// <param name="call">The request.</param>
    /// <returns>The text, which is immutable so it can be used after the lock is released.</returns>
    private static string TextOf(in AtSpiCall call) => AccessibleMethods.Read(in call, static (ref NodeData node) => node.Text) ?? string.Empty;

    /// <summary>Gets the selection of the node.</summary>
    /// <param name="call">The request.</param>
    /// <returns>The selection as a start and end; the end is not after the start when nothing is selected.</returns>
    private static (int Start, int End) SelectionOf(in AtSpiCall call) =>
        AccessibleMethods.Read(in call, static (ref NodeData node) => (node.SelectionStart, node.SelectionEnd));

    /// <summary>Replies with part of the text.</summary>
    /// <param name="call">The request.</param>
    /// <param name="start">The offset of the first character.</param>
    /// <param name="end">The offset after the last character; -1 or past the end means the end of the text.</param>
    private static void ReplyText(in AtSpiCall call, int start, int end)
    {
        var value = TextOf(in call);
        var from = Math.Clamp(start, 0, value.Length);
        var to = end < 0 || end > value.Length ? value.Length : Math.Max(from, end);
        call.ReplyString(value.AsSpan(from, to - from));
    }

    /// <summary>Replies with a stretch of text and where it starts and ends.</summary>
    /// <param name="call">The request.</param>
    /// <param name="offset">The offset the stretch is found from.</param>
    /// <param name="granularity">The size of stretch.</param>
    /// <param name="around">Which stretch around the offset is wanted.</param>
    private static void ReplyStretch(in AtSpiCall call, int offset, TextGranularity granularity, Around around)
    {
        var value = TextOf(in call);
        var span = around switch
        {
            Around.Before => TextSegmenter.Before(value, offset, granularity),
            Around.After => TextSegmenter.After(value, offset, granularity),
            _ => TextSegmenter.At(value, offset, granularity),
        };

        using var writer = call.Context.CreateReplyWriter("sii");
        writer.WriteString(value.AsSpan(span.Start, span.End - span.Start));
        writer.WriteInt32(span.Start);
        writer.WriteInt32(span.End);
        call.Context.Reply(writer.CreateMessage());
    }

    /// <summary>Replies with the character at an offset.</summary>
    /// <param name="call">The request.</param>
    /// <param name="offset">The offset.</param>
    private static void ReplyCharacter(in AtSpiCall call, int offset)
    {
        var value = TextOf(in call);
        call.ReplyInt32((uint)offset < (uint)value.Length ? value[offset] : 0);
    }

    /// <summary>
    /// Replies with the box around a character or a range of text, which is the whole node because the mirror keeps no glyph boxes.
    /// The offsets that come first in the request are read and ignored.
    /// </summary>
    /// <param name="call">The request.</param>
    /// <param name="reader">The arguments.</param>
    /// <param name="offsets">How many offsets come before the coordinate type.</param>
    private static void ReplyExtents(in AtSpiCall call, ref Reader reader, int offsets)
    {
        for (var index = 0; index < offsets; index++)
        {
            _ = reader.ReadInt32();
        }

        var coordinateType = reader.ReadUInt32();
        (int X, int Y, int Width, int Height) extents;
        lock (call.Store.Gate)
        {
            extents = AtSpiGeometry.Extents(call.Store, call.Slot, coordinateType);
        }

        call.ReplyRectangle(extents.X, extents.Y, extents.Width, extents.Height);
    }

    /// <summary>Replies with the selection.</summary>
    /// <param name="call">The request.</param>
    /// <param name="index">The selection's index; only the first exists.</param>
    private static void ReplySelection(in AtSpiCall call, int index)
    {
        var (start, end) = SelectionOf(in call);
        if (index != 0 || end <= start)
        {
            call.ReplyInvalidArgs("There is no such selection.");
            return;
        }

        call.ReplyInt32Pair(start, end);
    }

    /// <summary>Replies that the whole text has no formatting.</summary>
    /// <param name="call">The request.</param>
    /// <param name="offset">The offset asked about.</param>
    private static void ReplyAttributeRun(in AtSpiCall call, int offset)
    {
        var length = Math.Max(TextOf(in call).Length, Math.Max(offset, 0));
        var writer = call.Context.CreateReplyWriter("a{ss}ii");
        try
        {
            var start = writer.WriteDictionaryStart();
            writer.WriteDictionaryEnd(start);
            writer.WriteInt32(0);
            writer.WriteInt32(length);
            call.Context.Reply(writer.CreateMessage());
        }
        finally
        {
            writer.Dispose();
        }
    }
}
