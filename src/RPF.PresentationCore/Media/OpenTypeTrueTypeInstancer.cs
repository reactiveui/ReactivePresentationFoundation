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

    /// <summary>The largest number of points of a composite glyph whose exact points are placed, which is the limit of the 'maxp' table.</summary>
    private const int MaximumPlacedPoints = ushort.MaxValue;

    /// <summary>The component flag that says the offset passes through the transform of the component.</summary>
    private const int ScaledOffset = 0x0800;

    /// <summary>The component flag that says the offset does not pass through the transform; it wins over <see cref="ScaledOffset"/>.</summary>
    private const int UnscaledOffset = 0x1000;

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

    /// <summary>The position of the phantom point of the vertical origin after the points of a glyph.</summary>
    private const int VerticalOriginPhantom = 2;

    /// <summary>The position of the phantom point that ends the advance height after the points of a glyph.</summary>
    private const int VerticalBottomPhantom = 3;

    /// <summary>The size of the flags and the glyph index of a component.</summary>
    private const int ComponentHeaderSize = 4;

    /// <summary>The maximum depth of nested composite glyphs.</summary>
    private const int MaximumDepth = 64;

    /// <summary>The new glyph records, one for each glyph.</summary>
    private readonly byte[][] _glyphs;

    /// <summary>The components of each composite glyph, or null for any other glyph.</summary>
    private readonly Component[]?[] _components;

    /// <summary>The bounding box of each glyph: minimum x, minimum y, maximum x, maximum y.</summary>
    private readonly double[]?[] _bounds;

    /// <summary>The exact coordinates of each glyph: x then y of each point of a simple glyph, the offset of each component of a composite glyph.</summary>
    private readonly double[]?[] _exact;

    /// <summary>The state of the bounding box of each glyph: zero unknown, one being computed, two known.</summary>
    private readonly byte[] _state;

    /// <summary>The exact points of each composite glyph with its components placed, kept while the bounding boxes are computed.</summary>
    private double[]?[]? _placed;

    /// <summary>The state of the placed points of each glyph while the bounding boxes are computed: zero unknown, one being computed, two known.</summary>
    private byte[]? _placedState;

    /// <summary>Initializes a new instance of the <see cref="OpenTypeTrueTypeInstancer"/> class.</summary>
    /// <param name="glyphCount">The number of glyphs.</param>
    private OpenTypeTrueTypeInstancer(int glyphCount)
    {
        _glyphs = new byte[glyphCount][];
        _components = new Component[glyphCount][];
        _bounds = new double[glyphCount][];
        _exact = new double[glyphCount][];
        _state = new byte[glyphCount];
        AdvanceChanges = new double[glyphCount];
        OriginX = new double[glyphCount];
        OriginChanges = new double[glyphCount];
        HeightChanges = new double[glyphCount];
        DefaultMaximumY = new double[glyphCount];
        MinimumX = new int[glyphCount];
    }

    /// <summary>Gets the change of the advance of each glyph that the horizontal phantom points give, in design units.</summary>
    internal double[] AdvanceChanges { get; }

    /// <summary>Gets the x coordinate of the first phantom point of each glyph at the instance, which is the origin of the glyph.</summary>
    internal double[] OriginX { get; }

    /// <summary>Gets the change of the vertical origin of each glyph that the third phantom point gives, in design units.</summary>
    internal double[] OriginChanges { get; }

    /// <summary>Gets the change of the advance height of each glyph that the two vertical phantom points give, in design units.</summary>
    internal double[] HeightChanges { get; }

    /// <summary>Gets the maximum y coordinate of each glyph at the default instance, as its record declares it.</summary>
    internal double[] DefaultMaximumY { get; }

    /// <summary>Gets the minimum x coordinate of each glyph at the instance, rounded to design units.</summary>
    internal int[] MinimumX { get; }

    /// <summary>Gets the exact coordinates of each glyph: x then y of each point of a simple glyph, the offset of each component of a composite glyph, or null.</summary>
    internal double[]?[] ExactCoordinates => _exact;

    /// <summary>Gets the exact bounding box of each glyph at the instance: minimum x, minimum y, maximum x, maximum y.</summary>
    internal double[]?[] ExactBounds => _bounds;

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
    private static double[] ReadHeaderBounds(ReadOnlySpan<byte> data)
    {
        var bounds = new double[CornerCount];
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
    private static byte[] WriteSimple(int[] ends, byte[] flags, int[] xs, int[] ys, double[] bounds)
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
    /// <param name="bounds">The bounding box; the corners are rounded to design units.</param>
    private static void WriteBounds(byte[] record, double[] bounds)
    {
        for (var index = 0; index < CornerCount; index++)
        {
            BinaryPrimitives.WriteInt16BigEndian(record.AsSpan(WordSize + (WordSize * index)), (short)Round(bounds[index]));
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
            components.Add(new((ushort)flags, glyph, first, second, data.Slice(position, transform).ToArray(), offsets ? first : 0, offsets ? second : 0));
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
    private static void IncludeComponent(double[] result, double[] box, in Component component)
    {
        var (a, b, c, d) = ReadTransform(component);
        for (var corner = 0; corner < CornerCount; corner++)
        {
            var px = (corner & 1) == 0 ? box[MinimumXIndex] : box[MaximumXIndex];
            var py = (corner & WordSize) == 0 ? box[MinimumYIndex] : box[MaximumYIndex];
            var x = (a * px) + (c * py) + component.OffsetX;
            var y = (b * px) + (d * py) + component.OffsetY;
            result[MinimumXIndex] = Math.Min(result[MinimumXIndex], x);
            result[MinimumYIndex] = Math.Min(result[MinimumYIndex], y);
            result[MaximumXIndex] = Math.Max(result[MaximumXIndex], x);
            result[MaximumYIndex] = Math.Max(result[MaximumYIndex], y);
        }
    }

    /// <summary>Reads the transform of a component.</summary>
    /// <param name="component">The component.</param>
    /// <returns>The x scale, the first shear, the second shear and the y scale.</returns>
    private static (double A, double B, double C, double D) ReadTransform(in Component component)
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

    /// <summary>Gets the bounding box of the exact points of a glyph.</summary>
    /// <param name="points">The x and y coordinates of each point.</param>
    /// <returns>The bounding box, zero for a glyph without points.</returns>
    private static double[] GetPointBounds(double[] points)
    {
        if (points.Length == 0)
        {
            return new double[CornerCount];
        }

        var result = new[] { double.MaxValue, double.MaxValue, double.MinValue, double.MinValue };
        for (var index = 0; index + 1 < points.Length; index += WordSize)
        {
            result[MinimumXIndex] = Math.Min(result[MinimumXIndex], points[index]);
            result[MinimumYIndex] = Math.Min(result[MinimumYIndex], points[index + 1]);
            result[MaximumXIndex] = Math.Max(result[MaximumXIndex], points[index]);
            result[MaximumYIndex] = Math.Max(result[MaximumYIndex], points[index + 1]);
        }

        return result;
    }

    /// <summary>Gets the offset of a component in the coordinates of its parent.</summary>
    /// <param name="component">The component.</param>
    /// <param name="transform">The transform of the component.</param>
    /// <param name="parent">The points of the parent placed so far.</param>
    /// <param name="parentCount">The number of values of the parent placed so far.</param>
    /// <param name="child">The points of the component glyph.</param>
    /// <param name="offset">The offset.</param>
    /// <returns>Whether the offset is known; an attachment to a point that does not exist has none.</returns>
    private static bool TryGetOffset(
        in Component component,
        (double A, double B, double C, double D) transform,
        double[] parent,
        int parentCount,
        double[] child,
        out (double X, double Y) offset)
    {
        var (a, b, c, d) = transform;
        if ((component.Flags & ArgsAreOffsets) != 0)
        {
            // As in the outline reader, the offset passes through the transform only when it is scaled and not also unscaled.
            offset = (component.Flags & (ScaledOffset | UnscaledOffset)) == ScaledOffset
                ? ((a * component.OffsetX) + (c * component.OffsetY), (b * component.OffsetX) + (d * component.OffsetY))
                : (component.OffsetX, component.OffsetY);
            return true;
        }

        offset = default;
        var parentAt = (long)component.First * WordSize;
        var childAt = (long)component.Second * WordSize;
        if (parentAt + 1 >= parentCount || childAt + 1 >= child.Length)
        {
            return false;
        }

        var childX = child[childAt];
        var childY = child[childAt + 1];
        offset = (parent[parentAt] - ((a * childX) + (c * childY)), parent[parentAt + 1] - ((b * childX) + (d * childY)));
        return true;
    }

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
        DefaultMaximumY[glyph] = BinaryPrimitives.ReadInt16BigEndian(data[(WordSize * (MaximumYIndex + 1))..]);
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
        OriginX[glyph] = leftEdge - horizontal.Bearing;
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
        var original = (double[])x.Clone();
        variations.Apply(glyph, coordinates, x, y, []);
        RecordPhantoms(glyph, original, x, y, 0);
        MinimumX[glyph] = horizontal.Bearing;
        _glyphs[glyph] = [];
        _bounds[glyph] = new double[CornerCount];
        _state[glyph] = Known;
    }

    /// <summary>Keeps what the four phantom points of a glyph give at the instance.</summary>
    /// <param name="glyph">The glyph index.</param>
    /// <param name="original">The x coordinates of the points at the default instance, the phantom points last.</param>
    /// <param name="x">The x coordinates of the points at the instance.</param>
    /// <param name="y">The y coordinates of the points at the instance; the vertical phantom points start at zero, so their coordinates are their changes.</param>
    /// <param name="count">The number of points before the phantom points.</param>
    private void RecordPhantoms(int glyph, double[] original, double[] x, double[] y, int count)
    {
        var left = x[count] - original[count];
        AdvanceChanges[glyph] = x[count + 1] - original[count + 1] - left;
        OriginX[glyph] = x[count];
        OriginChanges[glyph] = y[count + VerticalOriginPhantom];
        HeightChanges[glyph] = y[count + VerticalOriginPhantom] - y[count + VerticalBottomPhantom];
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
        RecordPhantoms(glyph, original, x, y, count);
        var bounds = new[] { double.MaxValue, double.MaxValue, double.MinValue, double.MinValue };
        var exact = new double[count * WordSize];
        for (var index = 0; index < count; index++)
        {
            xs[index] = Round(x[index]);
            ys[index] = Round(y[index]);
            exact[WordSize * index] = x[index];
            exact[(WordSize * index) + 1] = y[index];
            bounds[MinimumXIndex] = Math.Min(bounds[MinimumXIndex], x[index]);
            bounds[MinimumYIndex] = Math.Min(bounds[MinimumYIndex], y[index]);
            bounds[MaximumXIndex] = Math.Max(bounds[MaximumXIndex], x[index]);
            bounds[MaximumYIndex] = Math.Max(bounds[MaximumYIndex], y[index]);
        }

        if (count == 0)
        {
            bounds = new double[CornerCount];
        }

        _glyphs[glyph] = WriteSimple(ends, flags, xs, ys, bounds);
        _bounds[glyph] = bounds;
        _exact[glyph] = exact;
        _state[glyph] = Known;
        MinimumX[glyph] = Round(bounds[MinimumXIndex]);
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
            x[index] = components[index].OffsetX;
            y[index] = components[index].OffsetY;
        }

        x[count] = leftEdge - horizontal.Bearing;
        x[count + 1] = x[count] + horizontal.Advance;
        var original = (double[])x.Clone();
        variations.Apply(glyph, coordinates, x, y, []);
        RecordPhantoms(glyph, original, x, y, count);
        var exact = new double[count * WordSize];
        for (var index = 0; index < count; index++)
        {
            if ((components[index].Flags & ArgsAreOffsets) != 0)
            {
                components[index] = components[index] with { First = Round(x[index]), Second = Round(y[index]), OffsetX = x[index], OffsetY = y[index] };
            }

            exact[WordSize * index] = components[index].OffsetX;
            exact[(WordSize * index) + 1] = components[index].OffsetY;
        }

        _components[glyph] = components;
        _exact[glyph] = exact;
        _glyphs[glyph] = WriteComposite(components);
        MinimumX[glyph] = leftEdge;
        _state[glyph] = Unknown;
        return true;
    }

    /// <summary>Computes the bounding boxes of the composite glyphs and joins the tables.</summary>
    private void Finish()
    {
        var glyphs = _glyphs.Length;
        _placed = new double[glyphs][];
        _placedState = new byte[glyphs];
        for (var glyph = 0; glyph < glyphs; glyph++)
        {
            if (_components[glyph] is not null)
            {
                var bounds = GetBounds(glyph, 0);
                WriteBounds(_glyphs[glyph], bounds);
                MinimumX[glyph] = Round(bounds[MinimumXIndex]);
            }
        }

        _placed = null;
        _placedState = null;

        var size = 0;
        foreach (var record in _glyphs)
        {
            size += record.Length;
        }

        Glyf = new byte[size];
        Loca = new byte[DWordSize * (glyphs + 1)];
        var position = 0;
        var font = new[] { double.MaxValue, double.MaxValue, double.MinValue, double.MinValue };
        for (var glyph = 0; glyph < glyphs; glyph++)
        {
            BinaryPrimitives.WriteUInt32BigEndian(Loca.AsSpan(DWordSize * glyph), (uint)position);
            _glyphs[glyph].CopyTo(Glyf, position);
            position += _glyphs[glyph].Length;
            AddToFontBounds(glyph, font);
        }

        BinaryPrimitives.WriteUInt32BigEndian(Loca.AsSpan(DWordSize * glyphs), (uint)position);
        if (font[MinimumXIndex] >= double.MaxValue)
        {
            Array.Clear(FontBounds);
            return;
        }

        for (var index = 0; index < CornerCount; index++)
        {
            FontBounds[index] = Round(font[index]);
        }
    }

    /// <summary>Includes the bounding box of a glyph in the bounding box of the font.</summary>
    /// <param name="glyph">The glyph index.</param>
    /// <param name="font">The bounding box of the font that grows.</param>
    private void AddToFontBounds(int glyph, double[] font)
    {
        if (_glyphs[glyph].Length == 0)
        {
            return;
        }

        var bounds = GetBounds(glyph, 0);
        font[MinimumXIndex] = Math.Min(font[MinimumXIndex], bounds[MinimumXIndex]);
        font[MinimumYIndex] = Math.Min(font[MinimumYIndex], bounds[MinimumYIndex]);
        font[MaximumXIndex] = Math.Max(font[MaximumXIndex], bounds[MaximumXIndex]);
        font[MaximumYIndex] = Math.Max(font[MaximumYIndex], bounds[MaximumYIndex]);
    }

    /// <summary>Gets the bounding box of a glyph, computing the box of a composite glyph from its components.</summary>
    /// <param name="glyph">The glyph index.</param>
    /// <param name="depth">The nesting depth.</param>
    /// <returns>The bounding box: minimum x, minimum y, maximum x, maximum y.</returns>
    /// <remarks>
    /// The box of a composite glyph is the box of its exact points with every component placed, as the outline draws them. When a point is unknown,
    /// because a component is malformed, missing or attached to a point that does not exist, the box joins the transformed boxes of the components.
    /// </remarks>
    private double[] GetBounds(int glyph, int depth)
    {
        if (_state[glyph] == Known || _components[glyph] is not { } components || depth > MaximumDepth || _state[glyph] == Computing)
        {
            return _bounds[glyph] ?? new double[CornerCount];
        }

        _state[glyph] = Computing;
        var result = TryGetPoints(glyph, 0) is { } points ? GetPointBounds(points) : GetComponentBounds(components, depth);
        _bounds[glyph] = result;
        _state[glyph] = Known;
        return result;
    }

    /// <summary>Joins the transformed bounding boxes of the components of a composite glyph.</summary>
    /// <param name="components">The components.</param>
    /// <param name="depth">The nesting depth of the composite glyph.</param>
    /// <returns>The bounding box.</returns>
    private double[] GetComponentBounds(Component[] components, int depth)
    {
        var result = new[] { double.MaxValue, double.MaxValue, double.MinValue, double.MinValue };
        foreach (var component in components)
        {
            if (component.Glyph >= _glyphs.Length || _glyphs[component.Glyph].Length == 0)
            {
                continue;
            }

            IncludeComponent(result, GetBounds(component.Glyph, depth + 1), component);
        }

        return result[MinimumXIndex] >= double.MaxValue ? new double[CornerCount] : result;
    }

    /// <summary>Gets the exact points of a glyph, with the components of a composite glyph placed.</summary>
    /// <param name="glyph">The glyph index.</param>
    /// <param name="depth">The nesting depth.</param>
    /// <returns>The x and y coordinates of each point, or null when a point is unknown.</returns>
    private double[]? TryGetPoints(int glyph, int depth)
    {
        if (_components[glyph] is not { } components)
        {
            // A glyph without an outline has no points; a simple glyph that cannot be read has none that are known.
            return _glyphs[glyph].Length == 0 ? [] : _exact[glyph];
        }

        var placed = _placed!;
        var state = _placedState!;
        if (state[glyph] == Known)
        {
            return placed[glyph];
        }

        if (state[glyph] == Computing || depth > MaximumDepth)
        {
            return null;
        }

        state[glyph] = Computing;
        placed[glyph] = PlaceComponents(components, depth);
        state[glyph] = Known;
        return placed[glyph];
    }

    /// <summary>Places the points of the components of a composite glyph.</summary>
    /// <param name="components">The components.</param>
    /// <param name="depth">The nesting depth of the composite glyph.</param>
    /// <returns>The x and y coordinates of each point, or null when a point is unknown or the glyph has more points than <see cref="MaximumPlacedPoints"/>.</returns>
    private double[]? PlaceComponents(Component[] components, int depth)
    {
        var children = new double[components.Length][];
        var size = 0;
        for (var index = 0; index < components.Length; index++)
        {
            var child = components[index].Glyph;
            if (child >= _glyphs.Length || TryGetPoints(child, depth + 1) is not { } points)
            {
                return null;
            }

            children[index] = points;
            size += points.Length;
            if (size > MaximumPlacedPoints * WordSize)
            {
                return null;
            }
        }

        var result = new double[size];
        var position = 0;
        for (var index = 0; index < components.Length; index++)
        {
            var transform = ReadTransform(components[index]);
            var child = children[index];
            if (!TryGetOffset(components[index], transform, result, position, child, out var offset))
            {
                return null;
            }

            var (a, b, c, d) = transform;
            for (var point = 0; point + 1 < child.Length; point += WordSize)
            {
                result[position] = (a * child[point]) + (c * child[point + 1]) + offset.X;
                result[position + 1] = (b * child[point]) + (d * child[point + 1]) + offset.Y;
                position += WordSize;
            }
        }

        return result;
    }

    /// <summary>Describes a component of a composite glyph.</summary>
    /// <param name="Flags">The component flags.</param>
    /// <param name="Glyph">The index of the component glyph.</param>
    /// <param name="First">The first argument, the x offset for an offset component.</param>
    /// <param name="Second">The second argument, the y offset for an offset component.</param>
    /// <param name="Transform">The bytes of the transform.</param>
    /// <param name="OffsetX">The exact x offset of the component, zero when the arguments are point numbers.</param>
    /// <param name="OffsetY">The exact y offset of the component, zero when the arguments are point numbers.</param>
    private readonly record struct Component(ushort Flags, ushort Glyph, int First, int Second, byte[] Transform, double OffsetX, double OffsetY);
}
