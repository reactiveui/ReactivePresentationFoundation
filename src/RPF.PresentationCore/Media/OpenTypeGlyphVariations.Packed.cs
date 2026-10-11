// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Buffers.Binary;

namespace System.Windows.Media;

/// <summary>Reads the packed point numbers and deltas of the tuple variations and interpolates the points a tuple does not move.</summary>
internal sealed partial class OpenTypeGlyphVariations
{
    /// <summary>The flag of a packed run that says the values are 16 bits.</summary>
    private const int WordRunFlag = 0x40;

    /// <summary>The flag of a packed delta run that says all deltas are zero.</summary>
    private const int ZeroRunFlag = 0x80;

    /// <summary>The flag of the first point count byte and of a point run that says the values are 16 bits.</summary>
    private const int LargeCountFlag = 0x80;

    /// <summary>The mask of the count of a run.</summary>
    private const int RunCountMask = 0x3F;

    /// <summary>The mask of the high byte of a large point count.</summary>
    private const int LargeCountMask = 0x7F;

    /// <summary>The number of bits of a byte.</summary>
    private const int ByteBits = 8;

    /// <summary>Reads packed point numbers.</summary>
    /// <param name="reader">The reader, positioned at the packed numbers.</param>
    /// <param name="pointCount">The number of points of the glyph, including the phantom points.</param>
    /// <param name="points">The point numbers, or null for all points.</param>
    /// <returns>Whether the numbers are well formed.</returns>
    private static bool TryReadPoints(ref PackedReader reader, int pointCount, out int[]? points)
    {
        points = null;
        if (!reader.TryReadByte(out var count))
        {
            return false;
        }

        if ((count & LargeCountFlag) != 0)
        {
            if (!reader.TryReadByte(out var low))
            {
                return false;
            }

            count = ((count & LargeCountMask) << ByteBits) | low;
        }

        if (count == 0)
        {
            return true;
        }

        var result = new int[count];
        var filled = 0;
        var number = 0;
        while (filled < count)
        {
            if (!TryReadPointRun(ref reader, result, ref filled, ref number, pointCount))
            {
                return false;
            }
        }

        points = result;
        return true;
    }

    /// <summary>Reads a run of packed point numbers.</summary>
    /// <param name="reader">The reader.</param>
    /// <param name="result">The array that receives the numbers.</param>
    /// <param name="filled">The number of numbers read so far; it grows by the run.</param>
    /// <param name="number">The last number read; each number is stored as the difference to it.</param>
    /// <param name="pointCount">The number of points of the glyph.</param>
    /// <returns>Whether the run is well formed.</returns>
    private static bool TryReadPointRun(ref PackedReader reader, int[] result, ref int filled, ref int number, int pointCount)
    {
        if (!reader.TryReadByte(out var control))
        {
            return false;
        }

        var run = (control & RunCountMask) + 1;
        if (filled + run > result.Length)
        {
            return false;
        }

        var words = (control & LargeCountFlag) != 0;
        for (var index = 0; index < run; index++)
        {
            if (!reader.TryReadValue(words, false, out var step))
            {
                return false;
            }

            number += step;
            if (number >= pointCount)
            {
                return false;
            }

            result[filled] = number;
            filled++;
        }

        return true;
    }

    /// <summary>Reads packed deltas.</summary>
    /// <param name="reader">The reader, positioned at the packed deltas.</param>
    /// <param name="deltas">The array that receives the deltas.</param>
    /// <returns>Whether the deltas are well formed.</returns>
    private static bool TryReadDeltas(ref PackedReader reader, double[] deltas)
    {
        var filled = 0;
        while (filled < deltas.Length)
        {
            if (!TryReadDeltaRun(ref reader, deltas, ref filled))
            {
                return false;
            }
        }

        return true;
    }

    /// <summary>Reads a run of packed deltas.</summary>
    /// <param name="reader">The reader.</param>
    /// <param name="deltas">The array that receives the deltas.</param>
    /// <param name="filled">The number of deltas read so far; it grows by the run.</param>
    /// <returns>Whether the run is well formed.</returns>
    private static bool TryReadDeltaRun(ref PackedReader reader, double[] deltas, ref int filled)
    {
        if (!reader.TryReadByte(out var control))
        {
            return false;
        }

        var run = (control & RunCountMask) + 1;
        if (filled + run > deltas.Length)
        {
            return false;
        }

        if ((control & ZeroRunFlag) != 0)
        {
            filled += run;
            return true;
        }

        var words = (control & WordRunFlag) != 0;
        for (var index = 0; index < run; index++)
        {
            if (!reader.TryReadValue(words, true, out var value))
            {
                return false;
            }

            deltas[filled] = value;
            filled++;
        }

        return true;
    }

    /// <summary>Adds the scaled deltas of a tuple to the sums.</summary>
    /// <param name="points">The point numbers the deltas belong to, or null for all points.</param>
    /// <param name="dx">The x deltas.</param>
    /// <param name="dy">The y deltas.</param>
    /// <param name="scalar">The scalar of the tuple.</param>
    /// <param name="set">The original points and the sums of the deltas.</param>
    private static void AddDeltas(int[]? points, double[] dx, double[] dy, double scalar, in PointSet set)
    {
        var fullX = dx;
        var fullY = dy;
        if (points is not null)
        {
            fullX = new double[set.X.Length];
            fullY = new double[set.Y.Length];
            var touched = new bool[set.X.Length];
            for (var index = 0; index < points.Length; index++)
            {
                fullX[points[index]] = dx[index];
                fullY[points[index]] = dy[index];
                touched[points[index]] = true;
            }

            InterpolateUntouched(set.X, fullX, touched, set.ContourEnds);
            InterpolateUntouched(set.Y, fullY, touched, set.ContourEnds);
        }

        for (var index = 0; index < fullX.Length; index++)
        {
            set.SumX[index] += scalar * fullX[index];
            set.SumY[index] += scalar * fullY[index];
        }
    }

    /// <summary>Interpolates the deltas of the points a tuple does not move, contour by contour.</summary>
    /// <param name="values">The original coordinates of one axis.</param>
    /// <param name="deltas">The deltas; the entries of untouched points are filled in.</param>
    /// <param name="touched">Which points the tuple moves.</param>
    /// <param name="contourEnds">The index of the last point of each contour.</param>
    private static void InterpolateUntouched(double[] values, double[] deltas, bool[] touched, ReadOnlySpan<int> contourEnds)
    {
        var first = 0;
        foreach (var last in contourEnds)
        {
            InterpolateContour(values, deltas, touched, first, last);
            first = last + 1;
        }
    }

    /// <summary>Interpolates the untouched points of one contour.</summary>
    /// <param name="values">The original coordinates of one axis.</param>
    /// <param name="deltas">The deltas.</param>
    /// <param name="touched">Which points the tuple moves.</param>
    /// <param name="first">The first point of the contour.</param>
    /// <param name="last">The last point of the contour.</param>
    private static void InterpolateContour(double[] values, double[] deltas, bool[] touched, int first, int last)
    {
        var length = last - first + 1;
        var anchor = -1;
        var count = 0;
        for (var index = first; index <= last; index++)
        {
            anchor = touched[index] && anchor < 0 ? index : anchor;
            count += touched[index] ? 1 : 0;
        }

        if (count == 0)
        {
            return;
        }

        if (count == 1)
        {
            Array.Fill(deltas, deltas[anchor], first, length);
            return;
        }

        var previous = anchor;
        for (var step = 1; step <= length; step++)
        {
            var index = first + ((anchor - first + step) % length);
            if (touched[index])
            {
                InterpolateRun(values, deltas, (first, length), previous, index);
                previous = index;
            }
        }
    }

    /// <summary>Interpolates the points between two touched points of a contour.</summary>
    /// <param name="values">The original coordinates of one axis.</param>
    /// <param name="deltas">The deltas.</param>
    /// <param name="contour">The first point and the number of points of the contour.</param>
    /// <param name="from">The touched point before the run.</param>
    /// <param name="to">The touched point after the run.</param>
    private static void InterpolateRun(double[] values, double[] deltas, (int First, int Length) contour, int from, int to)
    {
        var at = contour.First + ((from - contour.First + 1) % contour.Length);
        while (at != to)
        {
            deltas[at] = InterpolateDelta(values[at], (values[from], deltas[from]), (values[to], deltas[to]));
            at = contour.First + ((at - contour.First + 1) % contour.Length);
        }
    }

    /// <summary>Interpolates the delta of an untouched point between two touched points of one axis.</summary>
    /// <param name="value">The original coordinate of the point.</param>
    /// <param name="first">The original coordinate and the delta of the first touched point.</param>
    /// <param name="second">The original coordinate and the delta of the second touched point.</param>
    /// <returns>The delta of the point.</returns>
    private static double InterpolateDelta(double value, (double Value, double Delta) first, (double Value, double Delta) second)
    {
        var (low, high) = first.Value <= second.Value ? (first, second) : (second, first);
        if (high.Value - low.Value < Epsilon)
        {
            return Math.Abs(first.Delta - second.Delta) < Epsilon ? first.Delta : 0;
        }

        if (value <= low.Value)
        {
            return low.Delta;
        }

        return value >= high.Value ? high.Delta : low.Delta + ((high.Delta - low.Delta) * (value - low.Value) / (high.Value - low.Value));
    }

    /// <summary>Reads big-endian values from a buffer and keeps the position.</summary>
    private ref struct PackedReader
    {
        /// <summary>The bytes.</summary>
        private readonly ReadOnlySpan<byte> _data;

        /// <summary>Initializes a new instance of the <see cref="PackedReader"/> struct.</summary>
        /// <param name="data">The bytes.</param>
        /// <param name="position">The position of the first value.</param>
        internal PackedReader(ReadOnlySpan<byte> data, int position)
        {
            _data = data;
            Position = position;
        }

        /// <summary>Gets the position of the next value.</summary>
        internal int Position { get; private set; }

        /// <summary>Moves to a position.</summary>
        /// <param name="position">The new position.</param>
        internal void Seek(int position) => Position = position;

        /// <summary>Reads one byte.</summary>
        /// <param name="value">The byte.</param>
        /// <returns>Whether a byte was left.</returns>
        internal bool TryReadByte(out int value) => TryReadValue(false, false, out value);

        /// <summary>Reads a byte or a 16-bit value.</summary>
        /// <param name="words">Whether the value has 16 bits.</param>
        /// <param name="signed">Whether the value is signed.</param>
        /// <param name="value">The value.</param>
        /// <returns>Whether the value was left.</returns>
        internal bool TryReadValue(bool words, bool signed, out int value)
        {
            value = 0;
            var size = words ? WordSize : 1;
            if (Position + size > _data.Length)
            {
                return false;
            }

            value = words ? ReadWord(signed) : ReadSingleByte(signed);
            Position += size;
            return true;
        }

        /// <summary>Reads a tuple of 2.14 coordinates.</summary>
        /// <param name="values">The array that receives the coordinates.</param>
        /// <returns>Whether the coordinates were left.</returns>
        internal bool TryReadTuple(double[] values)
        {
            for (var axis = 0; axis < values.Length; axis++)
            {
                if (!TryReadValue(true, true, out var value))
                {
                    return false;
                }

                values[axis] = value / FixedDivisor;
            }

            return true;
        }

        /// <summary>Reads a 16-bit value at the position.</summary>
        /// <param name="signed">Whether the value is signed.</param>
        /// <returns>The value.</returns>
        private readonly int ReadWord(bool signed)
        {
            var value = BinaryPrimitives.ReadUInt16BigEndian(_data[Position..]);
            return signed ? (short)value : (int)value;
        }

        /// <summary>Reads a byte at the position.</summary>
        /// <param name="signed">Whether the value is signed.</param>
        /// <returns>The value.</returns>
        private readonly int ReadSingleByte(bool signed)
        {
            var value = _data[Position];
            return signed ? (sbyte)value : (int)value;
        }
    }
}
