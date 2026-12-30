// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Buffers.Binary;

namespace System.Windows.Media;

/// <summary>Reads the glyph variations ('gvar') of a TrueType variable font and applies them to the points of a glyph at an instance.</summary>
internal sealed partial class OpenTypeGlyphVariations
{
    /// <summary>The gvar table tag.</summary>
    internal const uint GvarTag = 0x67766172;

    /// <summary>The number of phantom points that follow the points of a glyph.</summary>
    internal const int PhantomPointCount = 4;

    /// <summary>The size of the gvar header.</summary>
    private const int HeaderSize = 20;

    /// <summary>The offset of the axis count in the header.</summary>
    private const int AxisCountField = 4;

    /// <summary>The offset of the shared tuple count in the header.</summary>
    private const int SharedTupleCountField = 6;

    /// <summary>The offset of the shared tuples offset in the header.</summary>
    private const int SharedTuplesField = 8;

    /// <summary>The offset of the glyph count in the header.</summary>
    private const int GlyphCountField = 12;

    /// <summary>The offset of the flags in the header.</summary>
    private const int FlagsField = 14;

    /// <summary>The offset of the glyph variation data array offset in the header.</summary>
    private const int DataArrayField = 16;

    /// <summary>The flag of the header that selects 32-bit offsets.</summary>
    private const int LongOffsetsFlag = 1;

    /// <summary>The flag of the tuple count that says the tuples share point numbers.</summary>
    private const int SharedPointNumbersFlag = 0x8000;

    /// <summary>The mask of the tuple count.</summary>
    private const int TupleCountMask = 0x0FFF;

    /// <summary>The flag of the tuple index that says the header has its own peak tuple.</summary>
    private const int EmbeddedPeakFlag = 0x8000;

    /// <summary>The flag of the tuple index that says the header has an intermediate region.</summary>
    private const int IntermediateFlag = 0x4000;

    /// <summary>The flag of the tuple index that says the tuple has private point numbers.</summary>
    private const int PrivatePointsFlag = 0x2000;

    /// <summary>The mask of the shared tuple index.</summary>
    private const int TupleIndexMask = 0x0FFF;

    /// <summary>The size of a 16-bit value.</summary>
    private const int WordSize = 2;

    /// <summary>The size of a 32-bit value.</summary>
    private const int DWordSize = 4;

    /// <summary>The divisor of a 2.14 fixed-point number.</summary>
    private const double FixedDivisor = 16384.0;

    /// <summary>The scalar below which a tuple does not change the glyph.</summary>
    private const double Epsilon = 1e-9;

    /// <summary>The bytes of the table, owned by the instance.</summary>
    private readonly byte[] _bytes;

    /// <summary>The offsets of the glyph variation data, one more than the glyphs.</summary>
    private readonly long[] _offsets;

    /// <summary>The shared tuples, axis by axis.</summary>
    private readonly double[] _sharedTuples;

    /// <summary>The offset of the glyph variation data array in the table.</summary>
    private readonly int _dataStart;

    /// <summary>Initializes a new instance of the <see cref="OpenTypeGlyphVariations"/> class.</summary>
    /// <param name="bytes">The bytes of the table.</param>
    /// <param name="axisCount">The number of axes.</param>
    /// <param name="offsets">The offsets of the glyph variation data.</param>
    /// <param name="sharedTuples">The shared tuples.</param>
    /// <param name="dataStart">The offset of the glyph variation data array.</param>
    private OpenTypeGlyphVariations(byte[] bytes, int axisCount, long[] offsets, double[] sharedTuples, int dataStart)
    {
        _bytes = bytes;
        AxisCount = axisCount;
        _offsets = offsets;
        _sharedTuples = sharedTuples;
        _dataStart = dataStart;
    }

    /// <summary>Gets the number of axes.</summary>
    internal int AxisCount { get; }

    /// <summary>Gets a value indicating whether to round each varied point before combining glyphs and computing metrics.</summary>
    private bool RoundPoints { get; init; }

    /// <summary>Reads the 'gvar' table.</summary>
    /// <param name="table">The table.</param>
    /// <param name="roundPoints">Whether to apply design-unit rounding.</param>
    /// <returns>The glyph variations, or null when the table is malformed.</returns>
    internal static OpenTypeGlyphVariations? TryRead(ReadOnlySpan<byte> table, bool roundPoints)
    {
        if (table.Length < HeaderSize)
        {
            return null;
        }

        var axisCount = BinaryPrimitives.ReadUInt16BigEndian(table[AxisCountField..]);
        var sharedCount = BinaryPrimitives.ReadUInt16BigEndian(table[SharedTupleCountField..]);
        var sharedOffset = BinaryPrimitives.ReadUInt32BigEndian(table[SharedTuplesField..]);
        var glyphCount = BinaryPrimitives.ReadUInt16BigEndian(table[GlyphCountField..]);
        var isLong = (BinaryPrimitives.ReadUInt16BigEndian(table[FlagsField..]) & LongOffsetsFlag) != 0;
        var dataStart = BinaryPrimitives.ReadUInt32BigEndian(table[DataArrayField..]);
        var offsetSize = isLong ? DWordSize : WordSize;
        var offsetsEnd = HeaderSize + ((long)offsetSize * (glyphCount + 1));
        var sharedEnd = sharedOffset + ((long)sharedCount * axisCount * WordSize);
        if (offsetsEnd > table.Length || dataStart > table.Length || sharedEnd > table.Length)
        {
            return null;
        }

        var offsets = new long[glyphCount + 1];
        for (var index = 0; index < offsets.Length; index++)
        {
            var at = HeaderSize + (offsetSize * index);
            offsets[index] = isLong ? BinaryPrimitives.ReadUInt32BigEndian(table[at..]) : (long)BinaryPrimitives.ReadUInt16BigEndian(table[at..]) * WordSize;
        }

        var shared = new double[sharedCount * axisCount];
        for (var index = 0; index < shared.Length; index++)
        {
            shared[index] = BinaryPrimitives.ReadInt16BigEndian(table[((int)sharedOffset + (WordSize * index))..]) / FixedDivisor;
        }

        return new(table.ToArray(), axisCount, offsets, shared, (int)dataStart) { RoundPoints = roundPoints };
    }

    /// <summary>Adds the deltas of a glyph at an instance to its point coordinates.</summary>
    /// <param name="glyph">The glyph index.</param>
    /// <param name="coordinates">The normalized coordinates of the instance.</param>
    /// <param name="x">The x coordinates of the points followed by the four phantom points; the deltas are added in place.</param>
    /// <param name="y">The y coordinates of the points followed by the four phantom points.</param>
    /// <param name="contourEnds">The index of the last point of each contour, or an empty array when the points are the components of a composite glyph.</param>
    internal void Apply(int glyph, ReadOnlySpan<double> coordinates, double[] x, double[] y, ReadOnlySpan<int> contourEnds)
    {
        var data = GetGlyphData(glyph);
        if (data.Length < DWordSize)
        {
            return;
        }

        var countField = BinaryPrimitives.ReadUInt16BigEndian(data);
        var serializedOffset = BinaryPrimitives.ReadUInt16BigEndian(data[WordSize..]);
        if (serializedOffset > data.Length)
        {
            return;
        }

        var body = new PackedReader(data, serializedOffset);
        int[]? sharedPoints = null;
        if ((countField & SharedPointNumbersFlag) != 0 && !TryReadPoints(ref body, x.Length, out sharedPoints))
        {
            return;
        }

        var sums = new PointSet(x, y, new double[x.Length], new double[y.Length], contourEnds);
        var headers = new PackedReader(data, DWordSize);
        if (!TryApplyTuples(ref headers, ref body, countField & TupleCountMask, sharedPoints, coordinates, sums))
        {
            return;
        }

        for (var index = 0; index < x.Length; index++)
        {
            x[index] += sums.SumX[index];
            y[index] += sums.SumY[index];
            if (RoundPoints)
            {
                x[index] = Math.Round(x[index], MidpointRounding.AwayFromZero);
                y[index] = Math.Round(y[index], MidpointRounding.AwayFromZero);
            }
        }
    }

    /// <summary>Reads the peak and the intermediate region of a tuple header.</summary>
    /// <param name="headers">The reader of the tuple headers, positioned after the tuple index.</param>
    /// <param name="index">The tuple index field.</param>
    /// <param name="axisCount">The number of axes.</param>
    /// <param name="sharedTuples">The shared tuples, axis by axis.</param>
    /// <param name="region">The region of the tuple.</param>
    /// <returns>Whether the header is well formed.</returns>
    private static bool TryReadRegion(ref PackedReader headers, int index, int axisCount, double[] sharedTuples, out Region region)
    {
        var peak = new double[axisCount];
        region = new(peak, [], [], false);
        if ((index & EmbeddedPeakFlag) != 0)
        {
            if (!headers.TryReadTuple(peak))
            {
                return false;
            }
        }
        else
        {
            var shared = index & TupleIndexMask;
            if ((shared + 1) * axisCount > sharedTuples.Length)
            {
                return false;
            }

            Array.Copy(sharedTuples, shared * axisCount, peak, 0, axisCount);
        }

        if ((index & IntermediateFlag) == 0)
        {
            return true;
        }

        var start = new double[axisCount];
        var end = new double[axisCount];
        region = new(peak, start, end, true);
        return headers.TryReadTuple(start) && headers.TryReadTuple(end);
    }

    /// <summary>Gets the variation data of a glyph.</summary>
    /// <param name="glyph">The glyph index.</param>
    /// <returns>The data, or an empty span when the glyph has none.</returns>
    private ReadOnlySpan<byte> GetGlyphData(int glyph)
    {
        if ((uint)glyph >= (uint)(_offsets.Length - 1))
        {
            return default;
        }

        var start = _dataStart + _offsets[glyph];
        var end = _dataStart + _offsets[glyph + 1];
        return end <= start || end > _bytes.Length ? default : _bytes.AsSpan((int)start, (int)(end - start));
    }

    /// <summary>Applies the tuple variations of a glyph.</summary>
    /// <param name="headers">The reader of the tuple headers.</param>
    /// <param name="body">The reader of the serialized data of the tuples.</param>
    /// <param name="count">The number of tuples.</param>
    /// <param name="sharedPoints">The shared point numbers, or null for all points.</param>
    /// <param name="coordinates">The normalized coordinates of the instance.</param>
    /// <param name="set">The original points and the sums of the deltas.</param>
    /// <returns>Whether every tuple is well formed.</returns>
    private bool TryApplyTuples(ref PackedReader headers, ref PackedReader body, int count, int[]? sharedPoints, ReadOnlySpan<double> coordinates, in PointSet set)
    {
        for (var tuple = 0; tuple < count; tuple++)
        {
            if (!TryApplyTuple(ref headers, ref body, sharedPoints, coordinates, set))
            {
                return false;
            }
        }

        return true;
    }

    /// <summary>Applies one tuple variation.</summary>
    /// <param name="headers">The reader of the tuple headers.</param>
    /// <param name="body">The reader of the serialized data of the tuples.</param>
    /// <param name="sharedPoints">The shared point numbers, or null for all points.</param>
    /// <param name="coordinates">The normalized coordinates of the instance.</param>
    /// <param name="set">The original points and the sums of the deltas.</param>
    /// <returns>Whether the tuple is well formed.</returns>
    private bool TryApplyTuple(ref PackedReader headers, ref PackedReader body, int[]? sharedPoints, ReadOnlySpan<double> coordinates, in PointSet set)
    {
        if (!TryReadTuple(ref headers, ref body, sharedPoints, set.X.Length, out var tuple))
        {
            return false;
        }

        var scalar = tuple.Region.GetScalar(coordinates);
        if (scalar <= Epsilon)
        {
            return true;
        }

        AddDeltas(tuple.Points, tuple.Dx, tuple.Dy, scalar, set);
        return true;
    }

    /// <summary>Reads the header and the serialized data of one tuple variation.</summary>
    /// <param name="headers">The reader of the tuple headers.</param>
    /// <param name="body">The reader of the serialized data of the tuples.</param>
    /// <param name="sharedPoints">The shared point numbers, or null for all points.</param>
    /// <param name="pointCount">The number of points of the glyph, including the phantom points.</param>
    /// <param name="tuple">The tuple.</param>
    /// <returns>Whether the tuple is well formed.</returns>
    private bool TryReadTuple(ref PackedReader headers, ref PackedReader body, int[]? sharedPoints, int pointCount, out TupleData tuple)
    {
        tuple = default;
        if (!headers.TryReadValue(true, false, out var size) || !headers.TryReadValue(true, false, out var index) || !TryReadRegion(ref headers, index, AxisCount, _sharedTuples, out var region))
        {
            return false;
        }

        var start = body.Position;
        var points = sharedPoints;
        if ((index & PrivatePointsFlag) != 0 && !TryReadPoints(ref body, pointCount, out points))
        {
            return false;
        }

        var count = points?.Length ?? pointCount;
        var dx = new double[count];
        var dy = new double[count];
        if (!TryReadDeltas(ref body, dx) || !TryReadDeltas(ref body, dy))
        {
            return false;
        }

        body.Seek(start + size);
        tuple = new(region, points, dx, dy);
        return true;
    }

    /// <summary>The original points of a glyph and the sums of the deltas of its tuples.</summary>
    private readonly ref struct PointSet
    {
        /// <summary>Initializes a new instance of the <see cref="PointSet"/> struct.</summary>
        /// <param name="x">The original x coordinates.</param>
        /// <param name="y">The original y coordinates.</param>
        /// <param name="sumX">The sum of the scaled x deltas.</param>
        /// <param name="sumY">The sum of the scaled y deltas.</param>
        /// <param name="contourEnds">The index of the last point of each contour.</param>
        internal PointSet(double[] x, double[] y, double[] sumX, double[] sumY, ReadOnlySpan<int> contourEnds)
        {
            X = x;
            Y = y;
            SumX = sumX;
            SumY = sumY;
            ContourEnds = contourEnds;
        }

        /// <summary>Gets the original x coordinates.</summary>
        internal double[] X { get; }

        /// <summary>Gets the original y coordinates.</summary>
        internal double[] Y { get; }

        /// <summary>Gets the sum of the scaled x deltas.</summary>
        internal double[] SumX { get; }

        /// <summary>Gets the sum of the scaled y deltas.</summary>
        internal double[] SumY { get; }

        /// <summary>Gets the index of the last point of each contour.</summary>
        internal ReadOnlySpan<int> ContourEnds { get; }
    }

    /// <summary>The region and the deltas of one tuple variation.</summary>
    /// <param name="Region">The region of the tuple.</param>
    /// <param name="Points">The point numbers the deltas belong to, or null for all points.</param>
    /// <param name="Dx">The x deltas.</param>
    /// <param name="Dy">The y deltas.</param>
    private readonly record struct TupleData(Region Region, int[]? Points, double[] Dx, double[] Dy);

    /// <summary>The region of a tuple: its peak and, for an intermediate region, its start and end.</summary>
    /// <param name="Peak">The peak coordinate of each axis.</param>
    /// <param name="Start">The start coordinate of each axis of an intermediate region.</param>
    /// <param name="End">The end coordinate of each axis of an intermediate region.</param>
    /// <param name="Intermediate">Whether the region is intermediate.</param>
    private readonly record struct Region(double[] Peak, double[] Start, double[] End, bool Intermediate)
    {
        /// <summary>Computes the scalar of the region at an instance.</summary>
        /// <param name="coordinates">The normalized coordinates of the instance.</param>
        /// <returns>The scalar from zero to one.</returns>
        internal double GetScalar(ReadOnlySpan<double> coordinates)
        {
            var scalar = 1.0;
            for (var axis = 0; axis < Peak.Length && scalar > Epsilon; axis++)
            {
                var coordinate = axis < coordinates.Length ? coordinates[axis] : 0;
                var low = Intermediate ? Start[axis] : Math.Min(0, Peak[axis]);
                var high = Intermediate ? End[axis] : Math.Max(0, Peak[axis]);
                scalar *= OpenTypeVariationStore.GetAxisScalar(low, Peak[axis], high, coordinate);
            }

            return scalar;
        }
    }
}
