// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Buffers.Binary;

namespace System.Windows.Media;

/// <summary>Composes the subfamily name of a location of a variable font from its <c>STAT</c> table, for instances that have no name of their own.</summary>
/// <remarks>
/// The axis values that match the location are chosen (a multi-axis value first, then a value per axis), those that are elidable are left out,
/// the rest are ordered by the ordering of their axes, and the name of the elided fallback stands for an empty result, as the OpenType specification describes for the use of
/// <c>STAT</c> in naming. DirectWrite's own rule is not documented and was not compared.
/// </remarks>
internal static class OpenTypeStatNames
{
    /// <summary>The tag of the style attributes table.</summary>
    internal const uint StatTag = 0x53544154;

    /// <summary>The bit of the axis value flags that marks a name that is left out of composed names.</summary>
    private const int ElidableFlag = 0x0002;

    /// <summary>The size of the header up to the offset of the axis value offsets.</summary>
    private const int HeaderSize = 18;

    /// <summary>The size of the header of version 1.1 and later.</summary>
    private const int HeaderSizeWithFallback = 20;

    /// <summary>The offset of the size of a design axis record in the header.</summary>
    private const int AxisSizeField = 4;

    /// <summary>The offset of the number of design axes in the header.</summary>
    private const int AxisCountField = 6;

    /// <summary>The offset of the offset of the design axes in the header.</summary>
    private const int AxesOffsetField = 8;

    /// <summary>The offset of the number of axis values in the header.</summary>
    private const int ValueCountField = 12;

    /// <summary>The offset of the offset of the axis value offsets in the header.</summary>
    private const int ValueOffsetsField = 14;

    /// <summary>The offset of the name identifier of the elided fallback name in the header.</summary>
    private const int FallbackField = 18;

    /// <summary>The offset of the version-minor field in the header.</summary>
    private const int MinorVersionField = 2;

    /// <summary>The smallest size of a design axis record.</summary>
    private const int MinimumAxisSize = 8;

    /// <summary>The size of a 16-bit field.</summary>
    private const int WordSize = 2;

    /// <summary>The size of a 32-bit field.</summary>
    private const int DWordSize = 4;

    /// <summary>The offset of the axis index in a format 1, 2 or 3 axis value.</summary>
    private const int ValueAxisField = 2;

    /// <summary>The offset of the flags in an axis value.</summary>
    private const int ValueFlagsField = 4;

    /// <summary>The offset of the name identifier in an axis value.</summary>
    private const int ValueNameField = 6;

    /// <summary>The offset of the value in a format 1, 2 or 3 axis value, and of the first record of a format 4 axis value.</summary>
    private const int ValueField = 8;

    /// <summary>The offset of the lower bound of the range in a format 2 axis value.</summary>
    private const int RangeMinimumField = 12;

    /// <summary>The offset of the upper bound of the range in a format 2 axis value.</summary>
    private const int RangeMaximumField = 16;

    /// <summary>The size of a format 1 axis value.</summary>
    private const int FormatOneSize = 12;

    /// <summary>The size of a format 2 axis value.</summary>
    private const int FormatTwoSize = 20;

    /// <summary>The size of a format 3 axis value.</summary>
    private const int FormatThreeSize = 16;

    /// <summary>The size of the fixed part of a format 4 axis value.</summary>
    private const int FormatFourSize = 8;

    /// <summary>The size of an axis value record of a format 4 axis value.</summary>
    private const int FormatFourRecordSize = 6;

    /// <summary>The axis value format that names one value.</summary>
    private const int FormatSingle = 1;

    /// <summary>The axis value format that names a range of values.</summary>
    private const int FormatRange = 2;

    /// <summary>The axis value format that names a value with a linked value.</summary>
    private const int FormatLinked = 3;

    /// <summary>The axis value format that names a location on several axes.</summary>
    private const int FormatMulti = 4;

    /// <summary>The divisor of a 16.16 fixed-point number.</summary>
    private const double Fixed16Divisor = 65536.0;

    /// <summary>The largest difference of two coordinates that are the same.</summary>
    private const double Tolerance = 1e-6;

    /// <summary>The number of passes over the axis values: multi-axis values first, then the others.</summary>
    private const int PassCount = 2;

    /// <summary>The number of bits the ordering is shifted by in a sort key, above the position of the value.</summary>
    private const int OrderShift = 32;

    /// <summary>The name identifier that stands for no name.</summary>
    private const ushort NoName = 0xFFFF;

    /// <summary>Composes the name identifiers whose names, joined by spaces, name a location.</summary>
    /// <param name="stat">The <c>STAT</c> table.</param>
    /// <param name="variations">The axes of the font.</param>
    /// <param name="coordinates">The user coordinates of the location, one for each axis of the font.</param>
    /// <returns>The name identifiers in order; empty when the table is missing or malformed, or names nothing and has no fallback name.</returns>
    internal static ushort[] ComposeNameIds(ReadOnlySpan<byte> stat, OpenTypeFontVariations variations, double[] coordinates)
    {
        if (stat.Length < HeaderSize)
        {
            return [];
        }

        var axisSize = BinaryPrimitives.ReadUInt16BigEndian(stat[AxisSizeField..]);
        var axisCount = BinaryPrimitives.ReadUInt16BigEndian(stat[AxisCountField..]);
        var axesOffset = BinaryPrimitives.ReadUInt32BigEndian(stat[AxesOffsetField..]);
        var valueCount = BinaryPrimitives.ReadUInt16BigEndian(stat[ValueCountField..]);
        var valuesOffset = BinaryPrimitives.ReadUInt32BigEndian(stat[ValueOffsetsField..]);
        if (axisSize < MinimumAxisSize || axesOffset + ((long)axisSize * axisCount) > stat.Length || valuesOffset + ((long)WordSize * valueCount) > stat.Length)
        {
            return [];
        }

        var context = new Location(stat, variations, coordinates, axisCount, (int)axesOffset, axisSize);
        var chosen = new List<(ushort NameId, int Ordering)>();
        var covered = new bool[axisCount];
        for (var pass = 0; pass < PassCount; pass++)
        {
            for (var index = 0; index < valueCount; index++)
            {
                var offset = BinaryPrimitives.ReadUInt16BigEndian(stat[((int)valuesOffset + (WordSize * index))..]);
                var value = (int)valuesOffset + offset;
                if (value + WordSize <= stat.Length && (BinaryPrimitives.ReadUInt16BigEndian(stat[value..]) == FormatMulti) == (pass == 0))
                {
                    TryChoose(context, value, covered, chosen);
                }
            }
        }

        return chosen.Count != 0 ? Order(chosen) : GetFallback(stat);
    }

    /// <summary>Orders the chosen names by the ordering of their axes.</summary>
    /// <param name="chosen">The chosen name identifiers with their orderings.</param>
    /// <returns>The name identifiers.</returns>
    private static ushort[] Order(List<(ushort NameId, int Ordering)> chosen)
    {
        var sorted = chosen.ToArray();
        var keys = new long[sorted.Length];
        for (var i = 0; i < keys.Length; i++)
        {
            keys[i] = ((long)sorted[i].Ordering << OrderShift) | (uint)i;
        }

        Array.Sort(keys, sorted);
        var result = new ushort[sorted.Length];
        for (var i = 0; i < result.Length; i++)
        {
            result[i] = sorted[i].NameId;
        }

        return result;
    }

    /// <summary>Reads the name identifier of the fallback name of the table.</summary>
    /// <param name="stat">The <c>STAT</c> table.</param>
    /// <returns>The identifier, or nothing when the table has none.</returns>
    private static ushort[] GetFallback(ReadOnlySpan<byte> stat)
    {
        if (BinaryPrimitives.ReadUInt16BigEndian(stat[MinorVersionField..]) == 0 || stat.Length < HeaderSizeWithFallback)
        {
            return [];
        }

        var id = BinaryPrimitives.ReadUInt16BigEndian(stat[FallbackField..]);
        return id == NoName ? [] : [id];
    }

    /// <summary>Chooses an axis value when it matches the location and covers no axis that is covered already.</summary>
    /// <param name="location">The location and the table.</param>
    /// <param name="value">The offset of the axis value in the table.</param>
    /// <param name="covered">The axes that have a name already.</param>
    /// <param name="chosen">The chosen names.</param>
    private static void TryChoose(Location location, int value, bool[] covered, List<(ushort NameId, int Ordering)> chosen)
    {
        var stat = location.Table;
        var format = BinaryPrimitives.ReadUInt16BigEndian(stat[value..]);
        if (format == FormatMulti)
        {
            TryChooseMulti(location, value, covered, chosen);
            return;
        }

        if (!HasSize(format, stat.Length - value) || (format is not (FormatSingle or FormatRange or FormatLinked)))
        {
            return;
        }

        var axis = BinaryPrimitives.ReadUInt16BigEndian(stat[(value + ValueAxisField)..]);
        if (axis >= covered.Length || covered[axis] || !location.TryGetCoordinate(axis, out var coordinate) || !Matches(stat[value..], format, coordinate))
        {
            return;
        }

        covered[axis] = true;
        Add(location, stat[value..], [axis], chosen);
    }

    /// <summary>Chooses a multi-axis value when every record matches the location and no axis is covered already.</summary>
    /// <param name="location">The location and the table.</param>
    /// <param name="value">The offset of the axis value in the table.</param>
    /// <param name="covered">The axes that have a name already.</param>
    /// <param name="chosen">The chosen names.</param>
    private static void TryChooseMulti(Location location, int value, bool[] covered, List<(ushort NameId, int Ordering)> chosen)
    {
        var stat = location.Table;
        if (!HasSize(FormatMulti, stat.Length - value))
        {
            return;
        }

        var count = BinaryPrimitives.ReadUInt16BigEndian(stat[(value + ValueAxisField)..]);
        if (count == 0 || value + FormatFourSize + (FormatFourRecordSize * count) > stat.Length)
        {
            return;
        }

        var axes = new int[count];
        for (var i = 0; i < count; i++)
        {
            var record = stat[(value + FormatFourSize + (FormatFourRecordSize * i))..];
            var axis = BinaryPrimitives.ReadUInt16BigEndian(record);
            if (axis >= covered.Length || covered[axis] || !location.TryGetCoordinate(axis, out var coordinate)
                || Math.Abs((BinaryPrimitives.ReadInt32BigEndian(record[WordSize..]) / Fixed16Divisor) - coordinate) > Tolerance)
            {
                return;
            }

            axes[i] = axis;
        }

        for (var i = 0; i < count; i++)
        {
            covered[axes[i]] = true;
        }

        Add(location, stat[value..], axes, chosen);
    }

    /// <summary>Adds a chosen axis value unless its name is elidable.</summary>
    /// <param name="location">The location and the table.</param>
    /// <param name="value">The axis value.</param>
    /// <param name="axes">The design axes the value covers.</param>
    /// <param name="chosen">The chosen names.</param>
    private static void Add(Location location, ReadOnlySpan<byte> value, ReadOnlySpan<int> axes, List<(ushort NameId, int Ordering)> chosen)
    {
        if ((BinaryPrimitives.ReadUInt16BigEndian(value[ValueFlagsField..]) & ElidableFlag) != 0)
        {
            return;
        }

        var ordering = int.MaxValue;
        for (var i = 0; i < axes.Length; i++)
        {
            ordering = Math.Min(ordering, location.GetOrdering(axes[i]));
        }

        chosen.Add((BinaryPrimitives.ReadUInt16BigEndian(value[ValueNameField..]), ordering));
    }

    /// <summary>Checks whether the table holds a whole axis value of a format.</summary>
    /// <param name="format">The format.</param>
    /// <param name="available">The number of bytes from the start of the axis value to the end of the table.</param>
    /// <returns>Whether the bytes are enough.</returns>
    private static bool HasSize(int format, int available) => format switch
    {
        FormatSingle => available >= FormatOneSize,
        FormatRange => available >= FormatTwoSize,
        FormatLinked => available >= FormatThreeSize,
        FormatMulti => available >= FormatFourSize,
        _ => false,
    };

    /// <summary>Checks whether an axis value of format 1, 2 or 3 names a coordinate.</summary>
    /// <param name="value">The axis value.</param>
    /// <param name="format">The format.</param>
    /// <param name="coordinate">The coordinate on the axis.</param>
    /// <returns>Whether the value is the coordinate, or a range that contains it.</returns>
    private static bool Matches(ReadOnlySpan<byte> value, int format, double coordinate)
    {
        if (format == FormatRange)
        {
            var minimum = BinaryPrimitives.ReadInt32BigEndian(value[RangeMinimumField..]) / Fixed16Divisor;
            var maximum = BinaryPrimitives.ReadInt32BigEndian(value[RangeMaximumField..]) / Fixed16Divisor;
            return coordinate >= minimum - Tolerance && coordinate <= maximum + Tolerance;
        }

        return Math.Abs((BinaryPrimitives.ReadInt32BigEndian(value[ValueField..]) / Fixed16Divisor) - coordinate) <= Tolerance;
    }

    /// <summary>The table and the location that names are composed for.</summary>
    /// <param name="table">The <c>STAT</c> table.</param>
    /// <param name="variations">The axes of the font.</param>
    /// <param name="coordinates">The user coordinates of the location.</param>
    /// <param name="axisCount">The number of design axes of the table.</param>
    /// <param name="axesOffset">The offset of the design axis records.</param>
    /// <param name="axisSize">The size of a design axis record.</param>
    private readonly ref struct Location(ReadOnlySpan<byte> table, OpenTypeFontVariations variations, double[] coordinates, int axisCount, int axesOffset, int axisSize)
    {
        /// <summary>The offset of the axis ordering in a design axis record.</summary>
        private const int AxisOrderingField = 6;

        /// <summary>Gets the <c>STAT</c> table.</summary>
        internal ReadOnlySpan<byte> Table { get; } = table;

        /// <summary>Gets the user coordinate of the location on a design axis of the table.</summary>
        /// <param name="axis">The index of the design axis.</param>
        /// <param name="coordinate">The coordinate, when the font has the axis.</param>
        /// <returns>Whether the font has an axis with the tag of the design axis.</returns>
        internal bool TryGetCoordinate(int axis, out double coordinate)
        {
            coordinate = 0;
            if (axis >= axisCount)
            {
                return false;
            }

            var tag = BinaryPrimitives.ReadUInt32BigEndian(Table[(axesOffset + (axisSize * axis))..]);
            var index = variations.FindAxis(tag);
            if (index < 0 || index >= coordinates.Length)
            {
                return false;
            }

            coordinate = coordinates[index];
            return true;
        }

        /// <summary>Gets the ordering of a design axis.</summary>
        /// <param name="axis">The index of the design axis.</param>
        /// <returns>The ordering, which decides the position of the names of its values.</returns>
        internal int GetOrdering(int axis) => BinaryPrimitives.ReadUInt16BigEndian(Table[(axesOffset + (axisSize * axis) + AxisOrderingField)..]);
    }
}
