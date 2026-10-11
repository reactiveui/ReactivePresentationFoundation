// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Ported from jxrlib (image/sys/strcodec.c),
// Copyright (c) Microsoft Corporation, BSD-2-Clause; see third-party/jxrlib/LICENSE.
namespace System.Windows.Media.Imaging;

/// <summary>Reads the most-significant-first bits of the JPEG XR headers one byte at a time.</summary>
internal sealed class JpegXrHeaderReader
{
    /// <summary>The number of bits in a byte.</summary>
    private const int ByteBits = 8;

    /// <summary>The codestream.</summary>
    private readonly byte[] _data;

    /// <summary>The end of the codestream.</summary>
    private readonly int _end;

    /// <summary>The bits of the current byte that are not read yet, in the high bits.</summary>
    private int _accumulator;

    /// <summary>The number of unread bits in the accumulator.</summary>
    private int _bitsLeft;

    /// <summary>Initializes a new instance of the <see cref="JpegXrHeaderReader"/> class.</summary>
    /// <param name="data">The codestream.</param>
    /// <param name="start">The first header byte.</param>
    /// <param name="end">The end of the codestream.</param>
    internal JpegXrHeaderReader(byte[] data, int start, int end)
    {
        _data = data;
        Position = start;
        _end = end;
    }

    /// <summary>Gets the position of the next byte to load.</summary>
    internal int Position { get; private set; }

    /// <summary>Reads up to thirty-two bits.</summary>
    /// <param name="count">The number of bits.</param>
    /// <returns>The bits.</returns>
    /// <exception cref="FileFormatException">The header ends early.</exception>
    internal uint Read(int count)
    {
        uint result = 0;
        while (_bitsLeft < count)
        {
            result = (result << _bitsLeft) | (uint)(_accumulator >> (ByteBits - _bitsLeft));
            count -= _bitsLeft;
            if (Position >= _end)
            {
                throw new FileFormatException(ImagingFailures.DecoderErrorMessage);
            }

            _accumulator = _data[Position];
            Position++;
            _bitsLeft = ByteBits;
        }

        result = (result << count) | (uint)(_accumulator >> (ByteBits - count));
        _accumulator = (_accumulator << count) & byte.MaxValue;
        _bitsLeft -= count;
        return result;
    }

    /// <summary>Reads one bit.</summary>
    /// <returns><see langword="true"/> when the bit is set.</returns>
    internal bool ReadBit() => Read(1) != 0;

    /// <summary>Reads an unsigned field of up to thirty-one bits.</summary>
    /// <param name="count">The number of bits.</param>
    /// <returns>The value.</returns>
    internal int ReadInt(int count) => (int)Read(count);

    /// <summary>Discards the unread bits of the current byte.</summary>
    internal void FlushToByte()
    {
        _accumulator = 0;
        _bitsLeft = 0;
    }
}
