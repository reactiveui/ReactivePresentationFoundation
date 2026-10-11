// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Buffers.Binary;

namespace System.Windows.Media;

/// <summary>Reads glyph records and composite dependencies from the TrueType glyph tables.</summary>
internal sealed class TrueTypeGlyphTable
{
    /// <summary>The size of a glyph header.</summary>
    private const int GlyphHeaderLength = 10;

    /// <summary>The size of the flags and glyph index that start each component.</summary>
    private const int ComponentHeaderLength = 4;

    /// <summary>The byte length of two word arguments.</summary>
    private const int WordArgumentsLength = 4;

    /// <summary>The byte length of two byte arguments.</summary>
    private const int ByteArgumentsLength = 2;

    /// <summary>The byte length of a single scale value.</summary>
    private const int ScaleLength = 2;

    /// <summary>The byte length of separate x and y scale values.</summary>
    private const int XyScaleLength = 4;

    /// <summary>The byte length of a two-by-two transform.</summary>
    private const int TwoByTwoLength = 8;

    /// <summary>The multiplier that converts a short location entry to a byte offset.</summary>
    private const int ShortLocationScale = 2;

    /// <summary>The component flag for word-sized arguments.</summary>
    private const int ArgumentsAreWords = 0x0001;

    /// <summary>The component flag announcing another component.</summary>
    private const int MoreComponents = 0x0020;

    /// <summary>The component flag for one scale value.</summary>
    private const int HaveScale = 0x0008;

    /// <summary>The component flag for separate x and y scale values.</summary>
    private const int HaveXyScale = 0x0040;

    /// <summary>The component flag for a two-by-two transform.</summary>
    private const int HaveTwoByTwo = 0x0080;

    /// <summary>The glyph data.</summary>
    private readonly byte[] _glyphs;

    /// <summary>The start of each glyph followed by the end of the final glyph.</summary>
    private readonly int[] _offsets;

    /// <summary>Initializes a new instance of the <see cref="TrueTypeGlyphTable"/> class.</summary>
    /// <param name="glyphs">The glyph table.</param>
    /// <param name="locations">The location table.</param>
    /// <param name="longFormat">Whether locations use the long four-byte format rather than the short word format.</param>
    /// <param name="glyphCount">The glyph count.</param>
    /// <exception cref="InvalidDataException">The locations are truncated or out of order.</exception>
    internal TrueTypeGlyphTable(byte[] glyphs, byte[] locations, bool longFormat, int glyphCount)
    {
        _glyphs = glyphs;
        _offsets = ReadOffsets(locations, longFormat, glyphCount, glyphs.Length);
    }

    /// <summary>Gets the number of glyphs.</summary>
    internal int GlyphCount => _offsets.Length - 1;

    /// <summary>Gets the stored bytes of a glyph.</summary>
    /// <param name="glyphId">The glyph index.</param>
    /// <returns>The glyph record, which is empty for blank glyphs.</returns>
    internal ReadOnlySpan<byte> GetGlyph(int glyphId) => _glyphs.AsSpan(_offsets[glyphId], _offsets[glyphId + 1] - _offsets[glyphId]);

    /// <summary>Finds the requested glyphs and every composite component they use.</summary>
    /// <param name="requested">The requested glyph indices.</param>
    /// <returns>A flag for each glyph in the face; glyph zero is always included.</returns>
    /// <exception cref="ArgumentOutOfRangeException">A requested glyph is not in the face.</exception>
    /// <exception cref="InvalidDataException">A composite glyph is malformed.</exception>
    internal bool[] CollectClosure(IEnumerable<ushort> requested)
    {
        var included = new bool[GlyphCount];
        var pending = new Stack<int>();
        Include(0, included, pending);
        foreach (var glyph in requested)
        {
            if (glyph >= GlyphCount)
            {
                throw new ArgumentOutOfRangeException(nameof(requested), glyph, "A glyph index is outside the font.");
            }

            Include(glyph, included, pending);
        }

        while (pending.Count != 0)
        {
            AddComponents(GetGlyph(pending.Pop()), included, pending);
        }

        return included;
    }

    /// <summary>Reads and validates glyph offsets.</summary>
    /// <param name="locations">The location table.</param>
    /// <param name="longFormat">Whether entries are four-byte offsets.</param>
    /// <param name="glyphCount">The glyph count.</param>
    /// <param name="glyphLength">The glyph table length.</param>
    /// <returns>The offsets.</returns>
    private static int[] ReadOffsets(byte[] locations, bool longFormat, int glyphCount, int glyphLength)
    {
        var entrySize = longFormat ? sizeof(uint) : sizeof(ushort);
        if ((long)(glyphCount + 1) * entrySize > locations.Length)
        {
            throw new InvalidDataException("The glyph location table is truncated.");
        }

        var offsets = new int[glyphCount + 1];
        long previous = 0;
        for (var index = 0; index <= glyphCount; index++)
        {
            var span = locations.AsSpan(index * entrySize);
            var value = longFormat ? BinaryPrimitives.ReadUInt32BigEndian(span) : (long)BinaryPrimitives.ReadUInt16BigEndian(span) * ShortLocationScale;
            if (value < previous || value > glyphLength)
            {
                throw new InvalidDataException("The glyph location table is not valid.");
            }

            offsets[index] = (int)value;
            previous = value;
        }

        return offsets;
    }

    /// <summary>Gets the size of the arguments and transform following a component header.</summary>
    /// <param name="flags">The component flags.</param>
    /// <returns>The byte length.</returns>
    private static int GetComponentPayloadLength(int flags)
    {
        var length = (flags & ArgumentsAreWords) != 0 ? WordArgumentsLength : ByteArgumentsLength;
        if ((flags & HaveScale) != 0)
        {
            return length + ScaleLength;
        }

        if ((flags & HaveXyScale) != 0)
        {
            return length + XyScaleLength;
        }

        return (flags & HaveTwoByTwo) != 0 ? length + TwoByTwoLength : length;
    }

    /// <summary>Marks a glyph and queues it for component discovery.</summary>
    /// <param name="glyphId">The glyph index.</param>
    /// <param name="included">The inclusion flags.</param>
    /// <param name="pending">The glyphs still to inspect.</param>
    private static void Include(int glyphId, bool[] included, Stack<int> pending)
    {
        if (included[glyphId])
        {
            return;
        }

        included[glyphId] = true;
        pending.Push(glyphId);
    }

    /// <summary>Includes the components of a composite glyph.</summary>
    /// <param name="glyph">The glyph record.</param>
    /// <param name="included">The inclusion flags.</param>
    /// <param name="pending">The glyphs still to inspect.</param>
    private void AddComponents(ReadOnlySpan<byte> glyph, bool[] included, Stack<int> pending)
    {
        if (glyph.Length < GlyphHeaderLength || BinaryPrimitives.ReadInt16BigEndian(glyph) >= 0)
        {
            return;
        }

        var position = GlyphHeaderLength;
        int flags;
        do
        {
            if (position + ComponentHeaderLength > glyph.Length)
            {
                throw new InvalidDataException("A composite glyph is truncated.");
            }

            flags = BinaryPrimitives.ReadUInt16BigEndian(glyph[position..]);
            var component = BinaryPrimitives.ReadUInt16BigEndian(glyph[(position + sizeof(ushort))..]);
            if (component >= GlyphCount)
            {
                throw new InvalidDataException("A composite glyph references a missing glyph.");
            }

            Include(component, included, pending);
            position += ComponentHeaderLength + GetComponentPayloadLength(flags);
        }
        while ((flags & MoreComponents) != 0);
    }
}
