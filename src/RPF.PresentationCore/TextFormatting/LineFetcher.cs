// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationCore/MS/internal/TextFormatting/TextStore.cs.

using System.Text;

namespace System.Windows.Media.TextFormatting;

/// <summary>Fetches the runs of a line from a text source and splits them into unshaped pieces: character runs at tabs and newlines, with the modifier scopes applied.</summary>
internal sealed class LineFetcher
{
    /// <summary>The character that stands for an embedded object in the bidirectional text.</summary>
    private const char ObjectReplacement = (char)0xFFFC;

    /// <summary>The left-to-right embedding control.</summary>
    private const char LeftToRightEmbedding = (char)0x202A;

    /// <summary>The right-to-left embedding control.</summary>
    private const char RightToLeftEmbedding = (char)0x202B;

    /// <summary>The pop directional format control.</summary>
    private const char PopDirectionalFormat = (char)0x202C;

    /// <summary>The line context.</summary>
    private readonly LineContext _context;

    /// <summary>The open modifier scopes, outermost first.</summary>
    private readonly List<TextModifier> _scopes = [];

    /// <summary>Records which open scopes embed a direction.</summary>
    private readonly List<bool> _embeds = [];

    /// <summary>The number of characters of text, tabs included and line ends and hidden text excluded, that were fetched so far.</summary>
    private int _textCount;

    /// <summary>Initializes a new instance of the <see cref="LineFetcher"/> class.</summary>
    /// <param name="context">The line context.</param>
    /// <param name="previousBreak">The break of the previous line, or null.</param>
    internal LineFetcher(LineContext context, TextLineBreak? previousBreak)
    {
        _context = context;
        if (previousBreak is null)
        {
            return;
        }

        foreach (var scope in previousBreak.Scopes)
        {
            _scopes.Add(scope);
            _embeds.Add(scope.HasDirectionalEmbedding);
        }
    }

    /// <summary>Gets the text for the bidirectional analysis of the fetched content.</summary>
    internal string BidiText { get; private set; } = string.Empty;

    /// <summary>Gets a value indicating whether fetching stopped before the end of a line.</summary>
    internal bool IsTruncated { get; private set; }

    /// <summary>Gets the number of characters of text after which the line is cut as if a line break stood there (TextStore.MaxCharactersPerLine in WPF).</summary>
    internal int MaximumTextCharacters { get; init; } = int.MaxValue;

    /// <summary>Gets the modifier scopes that are open before the first fetched run.</summary>
    /// <returns>The scopes, outermost first.</returns>
    internal TextModifier[] GetInitialScopes() => [.. _scopes];

    /// <summary>Fetches the runs of one line.</summary>
    /// <param name="budget">The number of characters after which fetching stops.</param>
    /// <returns>The pieces in logical order.</returns>
    internal List<LineSegment> Fetch(int budget)
    {
        List<LineSegment> pieces = [];
        StringBuilder bidi = new();
        var index = _context.FirstIndex;
        var characters = 0;
        var finished = false;
        while (!finished)
        {
            if (characters >= budget)
            {
                IsTruncated = true;
                break;
            }

            var (run, offset) = FetchRun(index);
            var length = run.Length - offset;
            var before = pieces.Count;
            finished = AddRun(pieces, bidi, run, index, offset, length, budget - characters);
            for (var piece = before; piece < pieces.Count; piece++)
            {
                characters += pieces[piece].Kind == LineSegmentKind.Hidden ? 0 : pieces[piece].Length;
            }

            index += SumLength(pieces, before);
        }

        BidiText = bidi.ToString();
        return pieces;
    }

    /// <summary>Gets the effective properties of a run inside the open scopes.</summary>
    /// <param name="properties">The properties of the run.</param>
    /// <returns>The properties after every open modifier changed them, innermost first.</returns>
    internal TextRunProperties Modify(TextRunProperties properties)
    {
        for (var scope = _scopes.Count - 1; scope >= 0; scope--)
        {
            properties = _scopes[scope].ModifyProperties(properties);
        }

        return properties;
    }

    /// <summary>Creates a segment for a run that has no characters of its own and records its place in the bidirectional text.</summary>
    /// <param name="kind">The kind of the segment.</param>
    /// <param name="run">The run.</param>
    /// <param name="index">The text source index.</param>
    /// <param name="length">The length.</param>
    /// <param name="properties">The effective properties.</param>
    /// <param name="bidi">The bidirectional text.</param>
    /// <param name="marker">The character that stands for the segment in the bidirectional text, or null.</param>
    /// <returns>The segment.</returns>
    private static LineSegment Mark(LineSegmentKind kind, TextRun run, int index, int length, TextRunProperties? properties, StringBuilder bidi, char? marker = null)
    {
        var segment = new LineSegment(kind, run, index, length, properties) { BidiStart = bidi.Length };
        if (marker is { } value)
        {
            _ = bidi.Append(value);
        }

        return segment;
    }

    /// <summary>Adds one piece of text that has one set of text effects.</summary>
    /// <param name="pieces">Receives the piece.</param>
    /// <param name="bidi">Receives the bidirectional text.</param>
    /// <param name="run">The run.</param>
    /// <param name="index">The text source index.</param>
    /// <param name="text">The characters.</param>
    /// <param name="properties">The effective properties.</param>
    /// <param name="effects">The text effects that apply, or null.</param>
    private static void AddPiece(List<LineSegment> pieces, StringBuilder bidi, TextRun run, int index, ReadOnlySpan<char> text, TextRunProperties properties, TextEffect[]? effects)
    {
        var segment = new LineSegment(LineSegmentKind.Text, run, index, text.Length, properties)
        {
            Text = new(text),
            BidiStart = bidi.Length,
            Effects = effects,
        };
        _ = bidi.Append(text);
        pieces.Add(segment);
    }

    /// <summary>Adds up the lengths of pieces.</summary>
    /// <param name="pieces">The pieces.</param>
    /// <param name="first">The first piece to count.</param>
    /// <returns>The total length.</returns>
    private static int SumLength(List<LineSegment> pieces, int first)
    {
        var total = 0;
        for (var index = first; index < pieces.Count; index++)
        {
            total += pieces[index].Length;
        }

        return total;
    }

    /// <summary>Adds a piece of text, split where the text effects of the run start or end.</summary>
    /// <param name="pieces">Receives the pieces.</param>
    /// <param name="bidi">Receives the bidirectional text.</param>
    /// <param name="run">The run.</param>
    /// <param name="index">The text source index.</param>
    /// <param name="text">The characters.</param>
    /// <param name="properties">The effective properties.</param>
    private void AddText(List<LineSegment> pieces, StringBuilder bidi, TextRun run, int index, ReadOnlySpan<char> text, TextRunProperties properties)
    {
        if (text.IsEmpty)
        {
            return;
        }

        if (properties.TextEffects is not { Count: > 0 } effects)
        {
            AddPiece(pieces, bidi, run, index, text, properties, null);
            return;
        }

        var offset = index - _context.Source.GetTextEffectCharacterIndexFromTextSourceCharacterIndex(index);
        foreach (var (start, length, active) in TextEffectRanges.Split(effects, (long)index - offset, text.Length))
        {
            AddPiece(pieces, bidi, run, index + start, text.Slice(start, length), properties, active);
        }
    }

    /// <summary>Fetches the run at an index, from the store when it is cached.</summary>
    /// <param name="index">The text source index.</param>
    /// <returns>The run and the offset of the index inside it.</returns>
    private (TextRun Run, int Offset) FetchRun(int index)
    {
        var (cached, remaining) = _context.Cache.Get(index);
        if (cached is not null)
        {
            cached.Properties?.PixelsPerDip = _context.Source.PixelsPerDip;
            var length = cached.Length;
            return (cached, (length - (remaining % length)) % length);
        }

        var run = _context.Source.GetTextRun(index)
            ?? throw new ArgumentException("The text source returned no run.", nameof(index));
        if (run.Length > int.MaxValue - index)
        {
            throw new NotSupportedException("Portable TextFormatter supports only runs whose end source index fits in Int32.");
        }

        if (run.Length <= 0)
        {
            throw new ArgumentException("The text source returned a run with an invalid length.", nameof(index));
        }

        run.Properties?.PixelsPerDip = _context.Source.PixelsPerDip;
        _context.Cache.Set(index, run);
        return (run, 0);
    }

    /// <summary>Adds the pieces of one run.</summary>
    /// <param name="pieces">Receives the pieces.</param>
    /// <param name="bidi">Receives the bidirectional text.</param>
    /// <param name="run">The run.</param>
    /// <param name="index">The text source index of the first remaining position.</param>
    /// <param name="offset">The offset of the first remaining position inside the run.</param>
    /// <param name="length">The number of remaining positions.</param>
    /// <param name="budget">The characters that may still be fetched.</param>
    /// <returns>Whether the line ends in this run.</returns>
    private bool AddRun(List<LineSegment> pieces, StringBuilder bidi, TextRun run, int index, int offset, int length, int budget)
    {
        if (run is TextCharacters characters)
        {
            return AddCharacters(pieces, bidi, characters, index, offset, length, budget);
        }

        var properties = run.Properties is null ? null : Modify(run.Properties);
        if (run is TextEndOfLine or TextEmbeddedObject)
        {
            var embedded = run is TextEmbeddedObject;
            pieces.Add(Mark(embedded ? LineSegmentKind.Embedded : LineSegmentKind.EndOfLine, run, index, length, properties, bidi, embedded ? ObjectReplacement : null));
            return !embedded;
        }

        // Every other kind of run, a custom subclass of TextRun included, is hidden text to the line services (TextRunInfo.GetRunType).
        pieces.Add(run switch
        {
            TextModifier modifier => AddModifier(modifier, index, length, bidi),
            TextEndOfSegment => AddEndOfSegment(run, index, length, bidi),
            _ => Mark(LineSegmentKind.Hidden, run, index, length, null, bidi),
        });
        return false;
    }

    /// <summary>Counts one more character of text against the limit of the line.</summary>
    /// <returns>False when the line already holds as many characters as it may.</returns>
    private bool TakeCharacter()
    {
        if (_textCount >= MaximumTextCharacters)
        {
            return false;
        }

        _textCount++;
        return true;
    }

    /// <summary>Opens the scope of a modifier.</summary>
    /// <param name="modifier">The modifier.</param>
    /// <param name="index">The text source index.</param>
    /// <param name="length">The length.</param>
    /// <param name="bidi">The bidirectional text.</param>
    /// <returns>The segment for the modifier.</returns>
    private LineSegment AddModifier(TextModifier modifier, int index, int length, StringBuilder bidi)
    {
        char? marker = null;
        if (modifier.HasDirectionalEmbedding)
        {
            marker = modifier.FlowDirection == FlowDirection.RightToLeft ? RightToLeftEmbedding : LeftToRightEmbedding;
        }

        var segment = Mark(LineSegmentKind.Modifier, modifier, index, length, null, bidi, marker);
        _scopes.Add(modifier);
        _embeds.Add(modifier.HasDirectionalEmbedding);
        return segment;
    }

    /// <summary>Closes the innermost modifier scope.</summary>
    /// <param name="run">The run that ends the scope.</param>
    /// <param name="index">The text source index.</param>
    /// <param name="length">The length.</param>
    /// <param name="bidi">The bidirectional text.</param>
    /// <returns>The segment for the end of the scope.</returns>
    private LineSegment AddEndOfSegment(TextRun run, int index, int length, StringBuilder bidi)
    {
        var embedded = _embeds.Count > 0 && _embeds[^1];
        var segment = Mark(LineSegmentKind.EndOfSegment, run, index, length, null, bidi, embedded ? PopDirectionalFormat : null);
        if (_scopes.Count > 0)
        {
            _scopes.RemoveAt(_scopes.Count - 1);
            _embeds.RemoveAt(_embeds.Count - 1);
        }

        return segment;
    }

    /// <summary>Splits a character run at tabs and newlines.</summary>
    /// <param name="pieces">Receives the pieces.</param>
    /// <param name="bidi">Receives the bidirectional text.</param>
    /// <param name="run">The run.</param>
    /// <param name="index">The text source index of the first remaining character.</param>
    /// <param name="offset">The offset of the first remaining character inside the run.</param>
    /// <param name="length">The number of remaining characters.</param>
    /// <param name="budget">The characters that may still be fetched.</param>
    /// <returns>Whether the line ends in this run.</returns>
    private bool AddCharacters(List<LineSegment> pieces, StringBuilder bidi, TextCharacters run, int index, int offset, int length, int budget)
    {
        var reference = run.CharacterBufferReference;
        var take = length;
        if (take > budget)
        {
            take = budget;
            IsTruncated = true;
        }

        var text = reference.CharacterBuffer.GetSpan(reference.OffsetToFirstChar + offset, take);
        var properties = Modify(run.Properties);
        var start = 0;
        for (var position = 0; position < text.Length; position++)
        {
            var newline = LineBreakClasses.GetNewlineLength(text, position);
            if (newline == 0 && !TakeCharacter())
            {
                // The line holds as many characters of text as WPF lets one line hold: it ends here without a line end run.
                AddText(pieces, bidi, run, index + start, text[start..position], properties);
                IsTruncated = false;
                return true;
            }

            if (newline == 0 && text[position] != '\t')
            {
                continue;
            }

            AddText(pieces, bidi, run, index + start, text[start..position], properties);
            if (newline > 0)
            {
                pieces.Add(Mark(LineSegmentKind.EndOfLine, run, index + position, newline, properties, bidi));
                IsTruncated = false;
                return true;
            }

            var tab = Mark(LineSegmentKind.Tab, run, index + position, 1, properties, bidi, '\t');
            tab.Text = "\t";
            pieces.Add(tab);
            start = position + 1;
        }

        AddText(pieces, bidi, run, index + start, text[start..], properties);
        return false;
    }
}
