// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Buffers.Binary;

namespace System.Windows.Media;

/// <summary>Reads checked loca-bounded glyph byte ranges.</summary>
internal sealed partial class OpenTypeGlyphGraph
{
    /// <summary>Reads within exactly one loca-bounded glyph, without retaining caller memory.</summary>
    private ref struct GlyphReader
    {
        /// <summary>The bounded glyph bytes.</summary>
        private readonly ReadOnlySpan<byte> _data;

        /// <summary>The current byte position.</summary>
        private int _position;

        /// <summary>Initializes a new instance of the <see cref="GlyphReader"/> struct.</summary>
        /// <param name="data">The complete bounded glyph bytes.</param>
        internal GlyphReader(ReadOnlySpan<byte> data)
        {
            _data = data;
            _position = 0;
        }

        /// <summary>Gets the remaining glyph bytes.</summary>
        internal readonly int Remaining => _data.Length - _position;

        /// <summary>Consumes a checked byte range.</summary>
        /// <param name="length">The nonnegative requested length.</param>
        /// <returns>The bounded bytes.</returns>
        internal ReadOnlySpan<byte> ReadBytes(int length)
        {
            Require(length <= Remaining);
            var bytes = _data.Slice(_position, length);
            _position += length;
            return bytes;
        }

        /// <summary>Consumes one unsigned byte.</summary>
        /// <returns>The unsigned byte.</returns>
        internal byte ReadByte() => ReadBytes(1)[0];

        /// <summary>Consumes one unsigned big-endian word.</summary>
        /// <returns>The unsigned word.</returns>
        internal ushort ReadUInt16() => BinaryPrimitives.ReadUInt16BigEndian(ReadBytes(WordSize));

        /// <summary>Consumes one signed big-endian word.</summary>
        /// <returns>The signed word.</returns>
        internal short ReadInt16() => unchecked((short)ReadUInt16());
    }
}
