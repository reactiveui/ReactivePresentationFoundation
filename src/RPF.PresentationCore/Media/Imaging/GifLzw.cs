// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Media.Imaging;

/// <summary>Variable-width LZW compression used by GIF image data.</summary>
internal static class GifLzw
{
    /// <summary>The largest code width in bits.</summary>
    private const int MaximumCodeSize = 12;

    /// <summary>The number of codes the table can hold.</summary>
    private const int TableLimit = 1 << MaximumCodeSize;

    /// <summary>The number of bits in a byte.</summary>
    private const int BitsPerByte = 8;

    /// <summary>Compresses palette indices into GIF sub-blocks.</summary>
    /// <param name="indices">The palette indices in row order.</param>
    /// <param name="minimumCodeSize">The minimum code size, written before the data.</param>
    /// <param name="output">The destination.</param>
    internal static void Encode(byte[] indices, int minimumCodeSize, Stream output)
    {
        output.WriteByte((byte)minimumCodeSize);
        var writer = new CodeWriter(output);
        var clear = 1 << minimumCodeSize;
        var endOfInformation = clear + 1;
        var codeSize = minimumCodeSize + 1;
        var next = endOfInformation + 1;
        Dictionary<int, int> table = [];
        writer.Write(clear, codeSize);
        var prefix = (int)indices[0];
        for (var i = 1; i < indices.Length; i++)
        {
            var key = (prefix << BitsPerByte) | indices[i];
            if (table.TryGetValue(key, out var existing))
            {
                prefix = existing;
                continue;
            }

            writer.Write(prefix, codeSize);
            prefix = indices[i];
            if (next < TableLimit)
            {
                table[key] = next;
                next++;
                codeSize = next > (1 << codeSize) && codeSize < MaximumCodeSize ? codeSize + 1 : codeSize;
                continue;
            }

            writer.Write(clear, codeSize);
            table.Clear();
            codeSize = minimumCodeSize + 1;
            next = endOfInformation + 1;
        }

        writer.Write(prefix, codeSize);
        writer.Write(endOfInformation, codeSize);
        writer.Finish();
    }

    /// <summary>Packs codes least-significant bit first into length-prefixed sub-blocks.</summary>
    /// <param name="output">The destination.</param>
    private sealed class CodeWriter(Stream output)
    {
        /// <summary>The largest sub-block payload.</summary>
        private const int BlockSize = 255;

        /// <summary>The pending sub-block payload.</summary>
        private readonly byte[] _block = new byte[BlockSize];

        /// <summary>The bits waiting to be emitted.</summary>
        private int _buffer;

        /// <summary>The number of pending bits.</summary>
        private int _bits;

        /// <summary>The number of bytes in the pending block.</summary>
        private int _length;

        /// <summary>Appends a code.</summary>
        /// <param name="code">The code value.</param>
        /// <param name="size">The code width in bits.</param>
        internal void Write(int code, int size)
        {
            _buffer |= code << _bits;
            _bits += size;
            while (_bits >= BitsPerByte)
            {
                AddByte((byte)_buffer);
                _buffer >>= BitsPerByte;
                _bits -= BitsPerByte;
            }
        }

        /// <summary>Flushes the final bits and the block terminator.</summary>
        internal void Finish()
        {
            if (_bits > 0)
            {
                AddByte((byte)_buffer);
            }

            FlushBlock();
            output.WriteByte(0);
        }

        /// <summary>Adds a byte to the current sub-block.</summary>
        /// <param name="value">The byte.</param>
        private void AddByte(byte value)
        {
            _block[_length] = value;
            _length++;
            if (_length != BlockSize)
            {
                return;
            }

            FlushBlock();
        }

        /// <summary>Writes the pending sub-block.</summary>
        private void FlushBlock()
        {
            if (_length == 0)
            {
                return;
            }

            output.WriteByte((byte)_length);
            output.Write(_block, 0, _length);
            _length = 0;
        }
    }
}
