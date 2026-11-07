// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Buffers.Binary;

namespace System.Windows.Media;

/// <summary>Resolves the named glyph components of a Type 2 composite outline.</summary>
internal sealed partial class OpenTypeCffFont
{
    /// <summary>The final predefined charset selector (ExpertSubset).</summary>
    private const int LastPredefinedCharset = 2;

    /// <summary>The largest SID used by StandardEncoding.</summary>
    private const int LastStandardEncodingSid = 149;

    /// <summary>The Adobe CFF StandardEncoding code-to-SID table from Technical Note #5176, Appendix B.</summary>
    private const string StandardEncodingSids =
        "\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00" +
        "\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00" +
        "\x01\x02\x03\x04\x05\x06\x07\x08\x09\x0A\x0B\x0C\x0D\x0E\x0F\x10" +
        "\x11\x12\x13\x14\x15\x16\x17\x18\x19\x1A\x1B\x1C\x1D\x1E\x1F\x20" +
        "\x21\x22\x23\x24\x25\x26\x27\x28\x29\x2A\x2B\x2C\x2D\x2E\x2F\x30" +
        "\x31\x32\x33\x34\x35\x36\x37\x38\x39\x3A\x3B\x3C\x3D\x3E\x3F\x40" +
        "\x41\x42\x43\x44\x45\x46\x47\x48\x49\x4A\x4B\x4C\x4D\x4E\x4F\x50" +
        "\x51\x52\x53\x54\x55\x56\x57\x58\x59\x5A\x5B\x5C\x5D\x5E\x5F\x00" +
        "\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00" +
        "\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00" +
        "\x00\x60\x61\x62\x63\x64\x65\x66\x67\x68\x69\x6A\x6B\x6C\x6D\x6E" +
        "\x00\x6F\x70\x71\x72\x00\x73\x74\x75\x76\x77\x78\x79\x7A\x00\x7B" +
        "\x00\x7C\x7D\x7E\x7F\x80\x81\x82\x83\x00\x84\x85\x00\x86\x87\x88" +
        "\x89\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00\x00" +
        "\x00\x8A\x00\x8B\x00\x00\x00\x00\x8C\x8D\x8E\x8F\x00\x00\x00\x00" +
        "\x00\x90\x00\x00\x00\x91\x00\x00\x92\x93\x94\x95\x00\x00\x00\x00";

    /// <summary>The first glyph for each StandardEncoding SID, or an empty array for an unusable charset.</summary>
    private ushort[]? _compositeCharset;

    /// <summary>The lazily allocated lock for indexing the custom charset once.</summary>
    private object? _compositeCharsetLock;

    /// <summary>Bounds a custom charset without requiring it to decode for ordinary glyphs.</summary>
    /// <param name="data">The CFF table bytes.</param>
    /// <param name="offset">The validated Top DICT charset selector.</param>
    /// <param name="otherStructures">The known ranges surrounding the custom charset.</param>
    /// <returns>The available charset bytes, or empty for predefined or overlapping data.</returns>
    private static ReadOnlyMemory<byte> SliceCustomCharset(ReadOnlyMemory<byte> data, int offset, ReadOnlySpan<(int Start, int End)> otherStructures)
    {
        if (offset <= LastPredefinedCharset)
        {
            return default;
        }

        var end = data.Length;
        foreach (var range in otherStructures)
        {
            if (range.Start == range.End)
            {
                continue;
            }

            if (offset <= range.Start)
            {
                end = Math.Min(end, range.Start);
            }
            else if (offset < range.End)
            {
                return default;
            }
        }

        return data[offset..end];
    }

    /// <summary>Resolves a Type 2 composite operand through StandardEncoding and the font's charset.</summary>
    /// <param name="code">The encoded component character code.</param>
    /// <returns>The component glyph, or null when WPF falls back for the composite.</returns>
    private int? GetCompositeGlyph(double code)
    {
        if (code is < byte.MinValue or > byte.MaxValue || !double.IsInteger(code))
        {
            return null;
        }

        var sid = StandardEncodingSids[(int)code];
        if (_charsetOffset == 0)
        {
            // ISOAdobe SIDs are glyph IDs. WPF rejects a reference beyond CharStrings.
            return sid < _charStrings.Count ? sid : null;
        }

        // WPF falls back for predefined Expert and ExpertSubset charsets.
        var charset = Volatile.Read(ref _compositeCharset) ??
            LazyInitializer.EnsureInitialized(ref _compositeCharset, ref _compositeCharsetLock, ReadCompositeCharset);
        return charset.Length != 0 ? charset[sid] : null;
    }

    /// <summary>Indexes the first glyph for each SID used by StandardEncoding in a custom charset.</summary>
    /// <returns>A SID-to-glyph lookup, or an empty array if the charset is unavailable or invalid.</returns>
    private ushort[] ReadCompositeCharset()
    {
        var data = _customCharset.Span;
        if (data.IsEmpty)
        {
            return [];
        }

        var rangeBytes = (int)data[0]; // Formats 0, 1 and 2 store zero, one or two range-count bytes.
        if (rangeBytes > sizeof(ushort))
        {
            return [];
        }

        var charset = new ushort[LastStandardEncodingSid + 1];
        var entrySize = sizeof(ushort) + rangeBytes;
        data = data[1..];
        for (var glyph = 1; glyph < _charStrings.Count;)
        {
            if (data.Length < entrySize)
            {
                return [];
            }

            var firstSid = BinaryPrimitives.ReadUInt16BigEndian(data);
            var additionalGlyphs = rangeBytes switch
            {
                0 => 0,
                1 => data[sizeof(ushort)],
                _ => BinaryPrimitives.ReadUInt16BigEndian(data[sizeof(ushort)..]),
            };
            var lastSid = firstSid + additionalGlyphs;
            if (lastSid > ushort.MaxValue || additionalGlyphs >= _charStrings.Count - glyph)
            {
                return [];
            }

            // SID 0 always resolves to .notdef, as do missing SIDs.
            for (var sid = Math.Max(1, (int)firstSid); sid <= Math.Min(lastSid, LastStandardEncodingSid); sid++)
            {
                if (charset[sid] == 0)
                {
                    charset[sid] = (ushort)(glyph + sid - firstSid);
                }
            }

            glyph += additionalGlyphs + 1;
            data = data[entrySize..];
        }

        return charset;
    }
}
