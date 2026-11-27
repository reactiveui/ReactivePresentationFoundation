// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Buffers.Binary;

namespace System.Windows.Media;

/// <summary>Applies the glyph variations of a TrueType variable font at an instance and writes the outlines of that instance as static 'glyf' and 'loca' tables.</summary>
internal sealed class OpenTypeTrueTypeInstancer
{
    /// <summary>The size of the glyph header: contour count and bounding box.</summary>
    private const int GlyphHeaderSize = 10;

    /// <summary>The size of a 16-bit value.</summary>
    private const int WordSize = 2;

    /// <summary>The size of a 32-bit value.</summary>
    private const int DWordSize = 4;

    /// <summary>The flag of a point that says it is on the curve.</summary>
    private const byte OnCurveFlag = 1;

    /// <summary>The flag of a point that repeats.</summary>
    private const byte RepeatFlag = 8;

    /// <summary>The flag of a point whose x coordinate has one byte.</summary>
    private const byte XShortFlag = 2;

    /// <summary>The flag of a point whose y coordinate has one byte.</summary>
    private const byte YShortFlag = 4;

    /// <summary>The flag of a point whose x coordinate is positive or repeated.</summary>
    private const byte XSameFlag = 0x10;

    /// <summary>The flag of a point whose y coordinate is positive or repeated.</summary>
    private const byte YSameFlag = 0x20;

    /// <summary>The component flag that says the arguments are 16 bits.</summary>
    private const int ArgsAreWords = 0x0001;

    /// <summary>The component flag that says the arguments are offsets.</summary>
    private const int ArgsAreOffsets = 0x0002;

    /// <summary>The component flag that says a uniform scale follows.</summary>
    private const int HaveScale = 0x0008;

    /// <summary>The component flag that says another component follows.</summary>
    private const int MoreComponents = 0x0020;

    /// <summary>The component flag that says separate x and y scales follow.</summary>
    private const int HaveXYScale = 0x0040;

    /// <summary>The component flag that says a two by two transform follows.</summary>
    private const int HaveTwoByTwo = 0x0080;

    /// <summary>The component flag that says instructions follow the components.</summary>
    private const int HaveInstructions = 0x0100;

    /// <summary>The number of bytes of a component transform of one scale.</summary>
    private const int ScaleBytes = 2;

    /// <summary>The number of bytes of a component transform of two scales.</summary>
    private const int XYScaleBytes = 4;

    /// <summary>The number of bytes of a component transform of two by two.</summary>
    private const int TwoByTwoBytes = 8;

    /// <summary>The divisor of a 2.14 fixed-point number.</summary>
    private const double FixedDivisor = 16384.0;

    /// <summary>The largest value of a signed byte.</summary>
    private const int SignedByteMaximum = 127;

    /// <summary>The smallest value of a signed byte.</summary>
    private const int SignedByteMinimum = -128;

    /// <summary>The padding mask of four bytes.</summary>
    private const int FourByteMask = 3;

    /// <summary>The number of corners of a rectangle.</summary>
    private const int CornerCount = 4;

    /// <summary>The number of bits of a byte.</summary>
    private const int ByteBits = 8;

    /// <summary>The state of a glyph whose bounding box is not known yet.</summary>
    private const byte Unknown = 0;

    /// <summary>The state of a glyph whose bounding box is being computed.</summary>
    private const byte Computing = 1;

    /// <summary>The state of a glyph whose bounding box is known.</summary>
    private const byte Known = 2;

    /// <summary>The index of the minimum x coordinate of a bounding box.</summary>
    private const int MinimumXIndex = 0;

    /// <summary>The index of the minimum y coordinate of a bounding box.</summary>
    private const int MinimumYIndex = 1;

    /// <summary>The index of the maximum x coordinate of a bounding box.</summary>
    private const int MaximumXIndex = 2;

    /// <summary>The index of the maximum y coordinate of a bounding box.</summary>
    private const int MaximumYIndex = 3;

    /// <summary>The size of the flags and the glyph index of a component.</summary>
    private const int ComponentHeaderSize = 4;

    /// <summary>The maximum depth of nested composite glyphs.</summary>
    private const int MaximumDepth = 64;

    /// <summary>The new glyph records, one for each glyph.</summary>
    private readonly byte[][] _glyphs;

    /// <summary>The components of each composite glyph, or null for any other glyph.</summary>
    private readonly Component[]?[] _components;

    /// <summary>The bounding box of each glyph: minimum x, minimum y, maximum x, maximum y.</summary>
    private readonly int[]?[] _bounds;

    /// <summary>The state of the bounding box of each glyph: zero unknown, one being computed, two known.</summary>
    private readonly byte[] _state;

    /// <summary>Initializes a new instance of the <see cref="OpenTypeTrueTypeInstancer"/> class.</summary>
    /// <param name="glyphCount">The number of glyphs.</param>
    private OpenTypeTrueTypeInstancer(int glyphCount)
    {
        _glyphs = new byte[glyphCount][];
        _components = new Component[glyphCount][];
        _bounds = new int[glyphCount][];
        _state = new byte[glyphCount];
        AdvanceChanges = new double[glyphCount];
        MinimumX = new int[glyphCount];
    }

    /// <summary>Gets the change of the advance of each glyph that the phantom points give, in design units.</summary>
    internal double[] AdvanceChanges { get; }

    /// <summary>Gets the minimum x coordinate of each glyph at the instance.</summary>
    internal int[] MinimumX { get; }

    /// <summary>Gets the 'glyf' table of the instance.</summary>
    internal byte[] Glyf { get; private set; } = [];

    /// <summary>Gets the 'loca' table of the instance, with 32-bit offsets.</summary>
    internal byte[] Loca { get; private set; } = [];

    /// <summary>Gets the bounding box of the whole font at the instance: minimum x, minimum y, maximum x, maximum y.</summary>
    internal int[] FontBounds { get; } = new int[CornerCount];

    /// <summary>Writes the outlines of an instance.</summary>
    /// <param name="glyf">The 'glyf' table.</param>
    /// <param name="loca">The 'loca' table.</param>
    /// <param name="longLoca">Whether the 'loca' table has 32-bit offsets.</param>
    /// <param name="glyphCount">The number of glyphs.</param>
    /// <param name="variations">The glyph variations.</param>
    /// <param name="coordinates">The normalized coordinates of the instance.</param>
    /// <param name="horizontal">The advance and the left side bearing of each glyph at the default instance.</param>
    /// <returns>The instance, or null when the tables are malformed.</returns>
    internal static OpenTypeTrueTypeInstancer? TryCreate(
        ReadOnlySpan<byte> glyf,
        ReadOnlySpan<byte> loca,
        bool longLoca,
        int glyphCount,
        OpenTypeGlyphVariations variations,
        ReadOnlySpan<double> coordinates,
        (ushort Advance, short Bearing)[] horizontal)
    {
        var entry = longLoca ? DWordSize : WordSize;
        if (loca.Length < entry * (glyphCount + 1))
        {
            return null;
        }

        var instancer = new OpenTypeTrueTypeInstancer(glyphCount);
        for (var glyph = 0; glyph < glyphCount; glyph++)
        {
            var start = ReadLoca(loca, glyph, longLoca);
            var end = ReadLoca(loca, glyph + 1, longLoca);
            if (start > end || end > glyf.Length)
            {
                return null;
            }

            instancer.AddGlyph(glyph, glyf[(int)start..(int)end], variations, coordinates, horizontal[glyph]);
        }

        instancer.Finish();
        return instancer;
    }

    /// <summary>Reads an offset of the 'loca' table.</summary>
    /// <param name="loca">The table.</param>
    /// <param name="index">The index of the offset.</param>
    /// <param name="longLoca">Whether the offsets have 32 bits.</param>
    /// <returns>The offset in bytes.</returns>
    private static long ReadLoca(ReadOnlySpan<byte> loca, int index, bool longLoca) => longLoca
        ? BinaryPrimitives.ReadUInt32BigEndian(loca[(index * DWordSize)..])
        : (long)BinaryPrimitives.ReadUInt16BigEndian(loca[(index * WordSize)..]) * WordSize;

    /// <summary>Rounds a coordinate to design units.</summary>
    /// <param name="value">The coordinate.</param>
    /// <returns>The nearest integer, with halves away from zero.</returns>
    private static int Round(double value) => (int)Math.Round(value, MidpointRounding.AwayFromZero);

    /// <summary>Reads the bounding box from the header of a glyph record.</summary>
    /// <param name="data">The glyph record.</param>
    /// <returns>The bounding box.</returns>
    private static int[] ReadHeaderBounds(ReadOnlySpan<byte> data)
    {
        var bounds = new int[CornerCount];
        for (var index = 0; index < bounds.Length; index++)
        {
            bounds[index] = BinaryPrimitives.ReadInt16BigEndian(data[(WordSize + (WordSize * index))..]);
        }

        return bounds;
    }

    /// <summary>Reads a simple glyph.</summary>
    /// <param name="data">The glyph record.</param>
    /// <param name="ends">The index of the last point of each contour.</param>
    /// <param name="flags">The flags of the points.</param>
    /// <param name="xs">The x coordinates.</param>
    /// <param name="ys">The y coordinates.</param>
    /// <returns>Whether the glyph is well formed.</returns>
    private static bool TryReadSimple(ReadOnlySpan<byte> data, out int[] ends, out byte[] flags, out int[] xs, out int[] ys)
    {
        ends = [];
        flags = [];
        xs = [];
        ys = [];
        var contours = BinaryPrimitives.ReadInt16BigEndian(data);
        var position = GlyphHeaderSize;
        if (position + (WordSize * contours) + WordSize > data.Length)
        {
            return false;
        }

        ends = new int[contours];
        for (var index = 0; index < contours; index++)
        {
            ends[index] = BinaryPrimitives.ReadUInt16BigEndian(data[(position + (WordSize * index))..]);
            if (index > 0 && ends[index] <= ends[index - 1])
            {
                return false;
            }
        }

        position += WordSize * contours;
        var count = contours == 0 ? 0 : ends[^1] + 1;
        position += WordSize + BinaryPrimitives.ReadUInt16BigEndian(data[position..]);
        flags = new byte[count];
        if (!TryReadFlags(data, ref position, flags))
        {
            return false;
        }

        xs = new int[count];
        ys = new int[count];
        return TryReadCoordinates(data, ref position, flags, xs, XShortFlag, XSameFlag) && TryReadCoordinates(data, ref position, flags, ys, YShortFlag, YSameFlag);
    }

    /// <summary>Reads the flags of the points of a simple glyph.</summary>
    /// <param name="data">The glyph record.</param>
    /// <param name="position">The position of the flags; it is moved past them.</param>
    /// <param name="flags">The array that receives the flags.</param>
    /// <returns>Whether the flags are well formed.</returns>
    private static bool TryReadFlags(ReadOnlySpan<byte> data, ref int position, byte[] flags)
    {
        var index = 0;
        while (index < flags.Length)
        {
            if (position >= data.Length)
            {
                return false;
            }

            var flag = data[position];
            position++;
            flags[index] = flag;
            index++;
            if ((flag & RepeatFlag) == 0)
            {
                continue;
            }

            if (position >= data.Length)
            {
                return false;
            }

            var repeat = data[position];
            position++;
            if (index + repeat > flags.Length)
            {
                return false;
            }

            for (var count = 0; count < repeat; count++)
            {
                flags[index] = flag;
                index++;
            }
        }

        return true;
    }

    /// <summary>Reads the coordinates of one axis of a simple glyph.</summary>
    /// <param name="data">The glyph record.</param>
    /// <param name="position">The position of the coordinates; it is moved past them.</param>
    /// <param name="flags">The flags of the points.</param>
    /// <param name="values">The array that receives the coordinates.</param>
    /// <param name="shortFlag">The flag of a one-byte coordinate.</param>
    /// <param name="sameFlag">The flag of a repeated or positive coordinate.</param>
    /// <returns>Whether the coordinates are well formed.</returns>
    private static bool TryReadCoordinates(ReadOnlySpan<byte> data, ref int position, byte[] flags, int[] values, byte shortFlag, byte sameFlag)
    {
        var value = 0;
        for (var index = 0; index < values.Length; index++)
        {
            var flag = flags[index];
            if ((flag & shortFlag) != 0)
            {
                if (position >= data.Length)
                {
                    return false;
                }

                var step = data[position];
                position++;
                value += (flag & sameFlag) != 0 ? step : -step;
            }
            else if ((flag & sameFlag) == 0)
            {
                if (position + WordSize > data.Length)
                {
                    return false;
                }

                value += BinaryPrimitives.ReadInt16BigEndian(data[position..]);
                position += WordSize;
            }

            values[index] = value;
        }

        return true;
    }

    /// <summary>Writes a simple glyph record without instructions and with 16-bit coordinates.</summary>
    /// <param name="ends">The index of the last point of each contour.</param>
    /// <param name="flags">The flags of the points.</param>
    /// <param name="xs">The x coordinates.</param>
    /// <param name="ys">The y coordinates.</param>
    /// <param name="bounds">The bounding box.</param>
    /// <returns>The record, padded to four bytes.</returns>
    private static byte[] WriteSimple(int[] ends, byte[] flags, int[] xs, int[] ys, int[] bounds)
    {
        var size = GlyphHeaderSize + (WordSize * ends.Length) + WordSize + flags.Length + (WordSize * flags.Length * WordSize);
        var record = new byte[(size + FourByteMask) & ~FourByteMask];
        BinaryPrimitives.WriteInt16BigEndian(record, (short)ends.Length);
        WriteBounds(record, bounds);
        var position = GlyphHeaderSize;
        foreach (var end in ends)
        {
            BinaryPrimitives.WriteUInt16BigEndian(record.AsSpan(position), (ushort)end);
            position += WordSize;
        }

        position += WordSize;
        foreach (var flag in flags)
        {
            record[position] = (byte)(flag & OnCurveFlag);
            position++;
        }

        WriteDeltas(record, ref position, xs);
        WriteDeltas(record, ref position, ys);
        return record;
    }

    /// <summary>Writes the differences of coordinates as 16-bit values.</summary>
    /// <param name="record">The record.</param>
    /// <param name="position">The position; it is moved past the values.</param>
    /// <param name="values">The coordinates.</param>
    private static void WriteDeltas(byte[] record, ref int position, int[] values)
    {
        var previous = 0;
        foreach (var value in values)
        {
            BinaryPrimitives.WriteInt16BigEndian(record.AsSpan(position), (short)(value - previous));
            position += WordSize;
            previous = value;
        }
    }

    /// <summary>Writes a bounding box into the header of a glyph record.</summary>
    /// <param name="record">The record.</param>
    /// <param name="bounds">The bounding box.</param>
    private static void WriteBounds(byte[] record, int[] bounds)
    {
        for (var index = 0; index < CornerCount; index++)
        {
            BinaryPrimitives.WriteInt16BigEndian(record.AsSpan(WordSize + (WordSize * index)), (short)bounds[index]);
        }
    }

    /// <summary>Reads the components of a composite glyph.</summary>
    /// <param name="data">The glyph record.</param>
    /// <returns>The components, or null when the record is malformed.</returns>
    private static Component[]? TryReadComponents(ReadOnlySpan<byte> data)
    {
        var components = new List<Component>();
        var position = GlyphHeaderSize;
        int flags;
        do
        {
            if (position + ComponentHeaderSize > data.Length || components.Count > ushort.MaxValue)
            {
                return null;
            }

            flags = BinaryPrimitives.ReadUInt16BigEndian(data[position..]);
            var glyph = BinaryPrimitives.ReadUInt16BigEndian(data[(position + WordSize)..]);
            position += ComponentHeaderSize;
            var words = (flags & ArgsAreWords) != 0;
            var transform = GetTransformSize(flags);
            if (position + (words ? DWordSize : WordSize) + transform > data.Length)
            {
                return null;
            }

            var offsets = (flags & ArgsAreOffsets) != 0;
            var first = ReadArgument(data, ref position, words, offsets);
            var second = ReadArgument(data, ref position, words, offsets);
            components.Add(new((ushort)flags, glyph, first, second, data.Slice(position, transform).ToArray()));
            position += transform;
        }
        while ((flags & MoreComponents) != 0);
        return [.. components];
    }

    /// <summary>Gets the size of the transform of a component.</summary>
    /// <param name="flags">The component flags.</param>
    /// <returns>The size in bytes.</returns>
    private static int GetTransformSize(int flags)
    {
        if ((flags & HaveScale) != 0)
        {
            return ScaleBytes;
        }

        if ((flags & HaveXYScale) != 0)
        {
            return XYScaleBytes;
        }

        return (flags & HaveTwoByTwo) != 0 ? TwoByTwoBytes : 0;
    }

    /// <summary>Reads an argument of a component.</summary>
    /// <param name="data">The glyph record.</param>
    /// <param name="position">The position; it is moved past the argument.</param>
    /// <param name="words">Whether the argument has 16 bits.</param>
    /// <param name="signed">Whether the argument is signed.</param>
    /// <returns>The argument.</returns>
    private static int ReadArgument(ReadOnlySpan<byte> data, ref int position, bool words, bool signed)
    {
        if (words)
        {
            var wide = signed ? (int)BinaryPrimitives.ReadInt16BigEndian(data[position..]) : BinaryPrimitives.ReadUInt16BigEndian(data[position..]);
            position += WordSize;
            return wide;
        }

        var value = signed ? (int)(sbyte)data[position] : data[position];
        position++;
        return value;
    }

    /// <summary>Writes a composite glyph record whose bounding box is still zero.</summary>
    /// <param name="components">The components.</param>
    /// <returns>The record, padded to four bytes.</returns>
    private static byte[] WriteComposite(Component[] components)
    {
        var record = new List<byte>(new byte[GlyphHeaderSize]);
        record[1] = byte.MaxValue;
        record[0] = byte.MaxValue;
        for (var index = 0; index < components.Length; index++)
        {
            var component = components[index];
            var words = (component.Flags & ArgsAreWords) != 0 || !FitsByte(component.First) || !FitsByte(component.Second);
            var flags = (component.Flags & ~(HaveInstructions | MoreComponents | ArgsAreWords)) | (words ? ArgsAreWords : 0) | (index < components.Length - 1 ? MoreComponents : 0);
            AddWord(record, flags);
            AddWord(record, component.Glyph);
            AddArgument(record, component.First, words);
            AddArgument(record, component.Second, words);
            record.AddRange(component.Transform);
        }

        while ((record.Count & FourByteMask) != 0)
        {
            record.Add(0);
        }

        return [.. record];
    }

    /// <summary>Checks whether an argument fits into a signed byte.</summary>
    /// <param name="value">The argument.</param>
    /// <returns>Whether it fits.</returns>
    private static bool FitsByte(int value) => value is >= SignedByteMinimum and <= SignedByteMaximum;

    /// <summary>Adds a 16-bit value.</summary>
    /// <param name="record">The record.</param>
    /// <param name="value">The value.</param>
    private static void AddWord(List<byte> record, int value)
    {
        record.Add((byte)(value >> ByteBits));
        record.Add((byte)value);
    }

    /// <summary>Adds an argument of a component.</summary>
    /// <param name="record">The record.</param>
    /// <param name="value">The argument.</param>
    /// <param name="words">Whether the argument has 16 bits.</param>
    private static void AddArgument(List<byte> record, int value, bool words)
    {
        if (words)
        {
            AddWord(record, value);
            return;
        }

        record.Add((byte)value);
    }

    /// <summary>Includes the transformed bounding box of a component.</summary>
    /// <param name="result">The bounding box that grows.</param>
    /// <param name="box">The bounding box of the component glyph.</param>
    /// <param name="component">The component.</param>
    private static void IncludeComponent(int[] result, int[] box, Component component)
    {
        var (a, b, c, d) = ReadTransform(component);
        var offsetX = (component.Flags & ArgsAreOffsets) != 0 ? component.First : 0;
        var offsetY = (component.Flags & ArgsAreOffsets) != 0 ? component.Second : 0;
        for (var corner = 0; corner < CornerCount; corner++)
        {
            var px = (corner & 1) == 0 ? box[MinimumXIndex] : box[MaximumXIndex];
            var py = (corner & WordSize) == 0 ? box[MinimumYIndex] : box[MaximumYIndex];
            var x = Round((a * px) + (c * py) + offsetX);
            var y = Round((b * px) + (d * py) + offsetY);
            result[MinimumXIndex] = Math.Min(result[MinimumXIndex], x);
            result[MinimumYIndex] = Math.Min(result[MinimumYIndex], y);
            result[MaximumXIndex] = Math.Max(result[MaximumXIndex], x);
            result[MaximumYIndex] = Math.Max(result[MaximumYIndex], y);
        }
    }

    /// <summary>Reads the transform of a component.</summary>
    /// <param name="component">The component.</param>
    /// <returns>The x scale, the first shear, the second shear and the y scale.</returns>
    private static (double A, double B, double C, double D) ReadTransform(Component component)
    {
        var data = component.Transform;
        return data.Length switch
        {
            ScaleBytes => (Fixed(data, 0), 0, 0, Fixed(data, 0)),
            XYScaleBytes => (Fixed(data, 0), 0, 0, Fixed(data, WordSize)),
            TwoByTwoBytes => (Fixed(data, 0), Fixed(data, WordSize), Fixed(data, XYScaleBytes), Fixed(data, XYScaleBytes + WordSize)),
            _ => (1, 0, 0, 1),
        };
    }

    /// <summary>Reads a 2.14 number.</summary>
    /// <param name="data">The data.</param>
    /// <param name="offset">The offset.</param>
    /// <returns>The value.</returns>
    private static double Fixed(byte[] data, int offset) => BinaryPrimitives.ReadInt16BigEndian(data.AsSpan(offset)) / FixedDivisor;

    /// <summary>Adds the instance of one glyph.</summary>
    /// <param name="glyph">The glyph index.</param>
    /// <param name="data">The glyph record at the default instance.</param>
    /// <param name="variations">The glyph variations.</param>
    /// <param name="coordinates">The normalized coordinates.</param>
    /// <param name="horizontal">The advance and left side bearing of the glyph.</param>
    private void AddGlyph(int glyph, ReadOnlySpan<byte> data, OpenTypeGlyphVariations variations, ReadOnlySpan<double> coordinates, (ushort Advance, short Bearing) horizontal)
    {
        _state[glyph] = Unknown;
        if (data.Length < GlyphHeaderSize)
        {
            AddEmptyGlyph(glyph, variations, coordinates, horizontal);
            return;
        }

        var contours = BinaryPrimitives.ReadInt16BigEndian(data);
        var leftEdge = BinaryPrimitives.ReadInt16BigEndian(data[WordSize..]);
        var instance = contours >= 0
            ? TryInstanceSimple(glyph, data, variations, coordinates, horizontal, leftEdge)
            : TryInstanceComposite(glyph, data, variations, coordinates, horizontal, leftEdge);
        if (instance)
        {
            return;
        }

        // A glyph that cannot be read keeps its record as it is.
        _glyphs[glyph] = data.ToArray();
        MinimumX[glyph] = leftEdge;
        _components[glyph] = null;
        _bounds[glyph] = ReadHeaderBounds(data);
        _state[glyph] = Known;
    }

    /// <summary>Adds a glyph without an outline; only its phantom points vary.</summary>
    /// <param name="glyph">The glyph index.</param>
    /// <param name="variations">The glyph variations.</param>
    /// <param name="coordinates">The normalized coordinates.</param>
    /// <param name="horizontal">The advance and left side bearing of the glyph.</param>
    private void AddEmptyGlyph(int glyph, OpenTypeGlyphVariations variations, ReadOnlySpan<double> coordinates, (ushort Advance, short Bearing) horizontal)
    {
        var x = new double[OpenTypeGlyphVariations.PhantomPointCount];
        var y = new double[OpenTypeGlyphVariations.PhantomPointCount];
        x[1] = horizontal.Advance - horizontal.Bearing;
        x[0] = -horizontal.Bearing;
        var changed = (double[])x.Clone();
        variations.Apply(glyph, coordinates, changed, y, []);
        AdvanceChanges[glyph] = changed[1] - x[1] - (changed[0] - x[0]);
        MinimumX[glyph] = horizontal.Bearing;
        _glyphs[glyph] = [];
        _bounds[glyph] = new int[CornerCount];
        _state[glyph] = Known;
    }

    /// <summary>Builds the instance of a simple glyph.</summary>
    /// <param name="glyph">The glyph index.</param>
    /// <param name="data">The glyph record.</param>
    /// <param name="variations">The glyph variations.</param>
    /// <param name="coordinates">The normalized coordinates.</param>
    /// <param name="horizontal">The advance and left side bearing.</param>
    /// <param name="leftEdge">The minimum x coordinate of the glyph at the default instance.</param>
    /// <returns>Whether the glyph is well formed.</returns>
    private bool TryInstanceSimple(int glyph, ReadOnlySpan<byte> data, OpenTypeGlyphVariations variations, ReadOnlySpan<double> coordinates, (ushort Advance, short Bearing) horizontal, int leftEdge)
    {
        if (!TryReadSimple(data, out var ends, out var flags, out var xs, out var ys))
        {
            return false;
        }

        var count = flags.Length;
        var x = new double[count + OpenTypeGlyphVariations.PhantomPointCount];
        var y = new double[count + OpenTypeGlyphVariations.PhantomPointCount];
        for (var index = 0; index < count; index++)
        {
            x[index] = xs[index];
            y[index] = ys[index];
        }

        x[count] = leftEdge - horizontal.Bearing;
        x[count + 1] = x[count] + horizontal.Advance;
        var original = (double[])x.Clone();
        variations.Apply(glyph, coordinates, x, y, ends);
        AdvanceChanges[glyph] = x[count + 1] - original[count + 1] - (x[count] - original[count]);
        var bounds = new[] { int.MaxValue, int.MaxValue, int.MinValue, int.MinValue };
        for (var index = 0; index < count; index++)
        {
            xs[index] = Round(x[index]);
            ys[index] = Round(y[index]);
            bounds[MinimumXIndex] = Math.Min(bounds[MinimumXIndex], xs[index]);
            bounds[MinimumYIndex] = Math.Min(bounds[MinimumYIndex], ys[index]);
            bounds[MaximumXIndex] = Math.Max(bounds[MaximumXIndex], xs[index]);
            bounds[MaximumYIndex] = Math.Max(bounds[MaximumYIndex], ys[index]);
        }

        if (count == 0)
        {
            bounds = new int[CornerCount];
        }

        _glyphs[glyph] = WriteSimple(ends, flags, xs, ys, bounds);
        _bounds[glyph] = bounds;
        _state[glyph] = Known;
        MinimumX[glyph] = bounds[MinimumXIndex];
        return true;
    }

    /// <summary>Builds the instance of a composite glyph: the offsets of its components change, its instructions are dropped.</summary>
    /// <param name="glyph">The glyph index.</param>
    /// <param name="data">The glyph record.</param>
    /// <param name="variations">The glyph variations.</param>
    /// <param name="coordinates">The normalized coordinates.</param>
    /// <param name="horizontal">The advance and left side bearing.</param>
    /// <param name="leftEdge">The minimum x coordinate of the glyph at the default instance.</param>
    /// <returns>Whether the glyph is well formed.</returns>
    private bool TryInstanceComposite(
        int glyph,
        ReadOnlySpan<byte> data,
        OpenTypeGlyphVariations variations,
        ReadOnlySpan<double> coordinates,
        (ushort Advance, short Bearing) horizontal,
        int leftEdge)
    {
        var components = TryReadComponents(data);
        if (components is null)
        {
            return false;
        }

        var count = components.Length;
        var x = new double[count + OpenTypeGlyphVariations.PhantomPointCount];
        var y = new double[count + OpenTypeGlyphVariations.PhantomPointCount];
        for (var index = 0; index < count; index++)
        {
            x[index] = (components[index].Flags & ArgsAreOffsets) != 0 ? components[index].First : 0;
            y[index] = (components[index].Flags & ArgsAreOffsets) != 0 ? components[index].Second : 0;
        }

        x[count] = leftEdge - horizontal.Bearing;
        x[count + 1] = x[count] + horizontal.Advance;
        var original = (double[])x.Clone();
        variations.Apply(glyph, coordinates, x, y, []);
        AdvanceChanges[glyph] = x[count + 1] - original[count + 1] - (x[count] - original[count]);
        for (var index = 0; index < count; index++)
        {
            if ((components[index].Flags & ArgsAreOffsets) != 0)
            {
                components[index] = components[index] with { First = Round(x[index]), Second = Round(y[index]) };
            }
        }

        _components[glyph] = components;
        _glyphs[glyph] = WriteComposite(components);
        MinimumX[glyph] = leftEdge;
        _state[glyph] = Unknown;
        return true;
    }

    /// <summary>Computes the bounding boxes of the composite glyphs and joins the tables.</summary>
    private void Finish()
    {
        var glyphs = _glyphs.Length;
        for (var glyph = 0; glyph < glyphs; glyph++)
        {
            if (_components[glyph] is not null)
            {
                var bounds = GetBounds(glyph, 0);
                WriteBounds(_glyphs[glyph], bounds);
                MinimumX[glyph] = bounds[MinimumXIndex];
            }
        }

        var size = 0;
        foreach (var record in _glyphs)
        {
            size += record.Length;
        }

        Glyf = new byte[size];
        Loca = new byte[DWordSize * (glyphs + 1)];
        var position = 0;
        FontBounds[MinimumXIndex] = int.MaxValue;
        FontBounds[MinimumYIndex] = int.MaxValue;
        FontBounds[MaximumXIndex] = int.MinValue;
        FontBounds[MaximumYIndex] = int.MinValue;
        for (var glyph = 0; glyph < glyphs; glyph++)
        {
            BinaryPrimitives.WriteUInt32BigEndian(Loca.AsSpan(DWordSize * glyph), (uint)position);
            _glyphs[glyph].CopyTo(Glyf, position);
            position += _glyphs[glyph].Length;
            AddToFontBounds(glyph);
        }

        BinaryPrimitives.WriteUInt32BigEndian(Loca.AsSpan(DWordSize * glyphs), (uint)position);
        if (FontBounds[MinimumXIndex] != int.MaxValue)
        {
            return;
        }

        Array.Clear(FontBounds);
    }

    /// <summary>Includes the bounding box of a glyph in the bounding box of the font.</summary>
    /// <param name="glyph">The glyph index.</param>
    private void AddToFontBounds(int glyph)
    {
        if (_glyphs[glyph].Length == 0)
        {
            return;
        }

        var bounds = GetBounds(glyph, 0);
        FontBounds[MinimumXIndex] = Math.Min(FontBounds[MinimumXIndex], bounds[MinimumXIndex]);
        FontBounds[MinimumYIndex] = Math.Min(FontBounds[MinimumYIndex], bounds[MinimumYIndex]);
        FontBounds[MaximumXIndex] = Math.Max(FontBounds[MaximumXIndex], bounds[MaximumXIndex]);
        FontBounds[MaximumYIndex] = Math.Max(FontBounds[MaximumYIndex], bounds[MaximumYIndex]);
    }

    /// <summary>Gets the bounding box of a glyph, computing the box of a composite glyph from its components.</summary>
    /// <param name="glyph">The glyph index.</param>
    /// <param name="depth">The nesting depth.</param>
    /// <returns>The bounding box: minimum x, minimum y, maximum x, maximum y.</returns>
    private int[] GetBounds(int glyph, int depth)
    {
        if (_state[glyph] == Known || _components[glyph] is not { } components || depth > MaximumDepth || _state[glyph] == Computing)
        {
            return _bounds[glyph] ?? new int[CornerCount];
        }

        _state[glyph] = Computing;
        var result = new[] { int.MaxValue, int.MaxValue, int.MinValue, int.MinValue };
        foreach (var component in components)
        {
            if (component.Glyph >= _glyphs.Length || _glyphs[component.Glyph].Length == 0)
            {
                continue;
            }

            IncludeComponent(result, GetBounds(component.Glyph, depth + 1), component);
        }

        if (result[MinimumXIndex] == int.MaxValue)
        {
            result = new int[CornerCount];
        }

        _bounds[glyph] = result;
        _state[glyph] = Known;
        return result;
    }

    /// <summary>Describes a component of a composite glyph.</summary>
    /// <param name="Flags">The component flags.</param>
    /// <param name="Glyph">The index of the component glyph.</param>
    /// <param name="First">The first argument, the x offset for an offset component.</param>
    /// <param name="Second">The second argument, the y offset for an offset component.</param>
    /// <param name="Transform">The bytes of the transform.</param>
    private readonly record struct Component(ushort Flags, ushort Glyph, int First, int Second, byte[] Transform);
}
