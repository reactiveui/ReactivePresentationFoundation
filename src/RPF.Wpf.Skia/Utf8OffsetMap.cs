// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Text;

namespace RPF.Wpf.Skia;

/// <summary>Maps the UTF-8 byte offsets that the shaper reports as clusters to UTF-16 offsets, with one array or none for text of ASCII characters.</summary>
internal readonly struct Utf8OffsetMap : IEquatable<Utf8OffsetMap>
{
    /// <summary>Marks a byte offset that does not start a character.</summary>
    private const int Missing = -1;

    /// <summary>The UTF-16 offset of each UTF-8 byte offset, or null when both offsets are equal because the text holds ASCII characters only.</summary>
    private readonly int[]? _offsets;

    /// <summary>The number of characters of the ASCII text.</summary>
    private readonly int _length;

    /// <summary>Initializes a new instance of the <see cref="Utf8OffsetMap"/> struct.</summary>
    /// <param name="offsets">The offset of each byte offset, or null for the identity.</param>
    /// <param name="length">The number of characters of the identity map.</param>
    private Utf8OffsetMap(int[]? offsets, int length)
    {
        _offsets = offsets;
        _length = length;
    }

    /// <summary>Gets the UTF-16 offset of a UTF-8 byte offset.</summary>
    /// <param name="utf8Offset">The byte offset at the start of a character or at the end of the text.</param>
    /// <returns>The offset of the same position in the UTF-16 text.</returns>
    /// <exception cref="KeyNotFoundException">The byte offset is outside the text or inside a character.</exception>
    internal int this[int utf8Offset] => _offsets is null ? GetIdentity(utf8Offset) : GetMapped(_offsets, utf8Offset);

    /// <summary>Compares two maps.</summary>
    /// <param name="left">The first map.</param>
    /// <param name="right">The second map.</param>
    /// <returns>Whether both maps are the same.</returns>
    public static bool operator ==(Utf8OffsetMap left, Utf8OffsetMap right) => left.Equals(right);

    /// <summary>Compares two maps.</summary>
    /// <param name="left">The first map.</param>
    /// <param name="right">The second map.</param>
    /// <returns>Whether the maps differ.</returns>
    public static bool operator !=(Utf8OffsetMap left, Utf8OffsetMap right) => !left.Equals(right);

    /// <inheritdoc/>
    public bool Equals(Utf8OffsetMap other) => ReferenceEquals(_offsets, other._offsets) && _length == other._length;

    /// <inheritdoc/>
    public override bool Equals(object? obj) => obj is Utf8OffsetMap other && Equals(other);

    /// <inheritdoc/>
    public override int GetHashCode() => HashCode.Combine(_offsets, _length);

    /// <summary>Maps the byte offsets of the UTF-8 form of a text to its UTF-16 offsets.</summary>
    /// <param name="text">The text of the span.</param>
    /// <returns>The offset map.</returns>
    internal static Utf8OffsetMap Create(ReadOnlySpan<char> text)
    {
        if (Ascii.IsValid(text))
        {
            return new(null, text.Length);
        }

        var bytes = 0;
        foreach (var rune in text.EnumerateRunes())
        {
            bytes += rune.Utf8SequenceLength;
        }

        var offsets = new int[bytes + 1];
        Array.Fill(offsets, Missing);
        bytes = 0;
        var characters = 0;
        foreach (var rune in text.EnumerateRunes())
        {
            offsets[bytes] = characters;
            bytes += rune.Utf8SequenceLength;
            characters += rune.Utf16SequenceLength;
        }

        offsets[bytes] = characters;
        return new(offsets, characters);
    }

    /// <summary>Reads the offset of a text with other characters.</summary>
    /// <param name="offsets">The offsets of the map.</param>
    /// <param name="utf8Offset">The byte offset.</param>
    /// <returns>The UTF-16 offset.</returns>
    private static int GetMapped(int[] offsets, int utf8Offset)
    {
        if ((uint)utf8Offset >= (uint)offsets.Length || offsets[utf8Offset] == Missing)
        {
            throw new KeyNotFoundException();
        }

        return offsets[utf8Offset];
    }

    /// <summary>Reads the offset of an ASCII text, where both offsets are the same.</summary>
    /// <param name="utf8Offset">The byte offset.</param>
    /// <returns>The same offset.</returns>
    private int GetIdentity(int utf8Offset) => (uint)utf8Offset <= (uint)_length ? utf8Offset : throw new KeyNotFoundException();
}
