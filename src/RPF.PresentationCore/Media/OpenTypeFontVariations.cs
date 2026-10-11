// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Buffers.Binary;

namespace System.Windows.Media;

/// <summary>Holds the axes and named instances of a variable font ('fvar') and the segment maps of its 'avar' table.</summary>
internal sealed class OpenTypeFontVariations
{
    /// <summary>The tag of the weight axis.</summary>
    internal const uint WeightAxis = 0x77676874;

    /// <summary>The tag of the width axis.</summary>
    internal const uint WidthAxis = 0x77647468;

    /// <summary>The tag of the slant axis.</summary>
    internal const uint SlantAxis = 0x736C6E74;

    /// <summary>The tag of the italic axis.</summary>
    internal const uint ItalicAxis = 0x6974616C;

    /// <summary>The value of the subfamily name identifier of an instance without a name.</summary>
    internal const ushort NoName = 0xFFFF;

    /// <summary>The fvar table tag.</summary>
    internal const uint FvarTag = 0x66766172;

    /// <summary>The avar table tag.</summary>
    internal const uint AvarTag = 0x61766172;

    /// <summary>The size of the fvar header.</summary>
    private const int HeaderSize = 16;

    /// <summary>The offset of the axes array offset in the fvar header.</summary>
    private const int AxesOffsetField = 4;

    /// <summary>The offset of the axis count in the fvar header.</summary>
    private const int AxisCountField = 8;

    /// <summary>The offset of the axis record size in the fvar header.</summary>
    private const int AxisSizeField = 10;

    /// <summary>The offset of the instance count in the fvar header.</summary>
    private const int InstanceCountField = 12;

    /// <summary>The offset of the instance record size in the fvar header.</summary>
    private const int InstanceSizeField = 14;

    /// <summary>The minimum size of an axis record: tag, three coordinates, flags and name.</summary>
    private const int MinimumAxisSize = 20;

    /// <summary>The offset of the minimum coordinate in an axis record.</summary>
    private const int AxisMinimumField = 4;

    /// <summary>The offset of the default coordinate in an axis record.</summary>
    private const int AxisDefaultField = 8;

    /// <summary>The offset of the maximum coordinate in an axis record.</summary>
    private const int AxisMaximumField = 12;

    /// <summary>The offset of the flags in an axis record.</summary>
    private const int AxisFlagsField = 16;

    /// <summary>The offset of the name identifier in an axis record.</summary>
    private const int AxisNameField = 18;

    /// <summary>The size of the fixed part of an instance record: name, flags.</summary>
    private const int InstanceFixedSize = 4;

    /// <summary>The offset of the coordinates in an instance record.</summary>
    private const int InstanceCoordinatesField = 4;

    /// <summary>The size of a 16.16 fixed-point number.</summary>
    private const int FixedSize = 4;

    /// <summary>The size of a 16-bit value.</summary>
    private const int WordSize = 2;

    /// <summary>The divisor of a 16.16 fixed-point number.</summary>
    private const double Fixed16Divisor = 65536.0;

    /// <summary>The divisor of a 2.14 fixed-point number.</summary>
    private const double Fixed14Divisor = 16384.0;

    /// <summary>The size of the avar header: version, reserved and axis count.</summary>
    private const int AvarHeaderSize = 8;

    /// <summary>The offset of the axis count in the avar header.</summary>
    private const int AvarAxisCountField = 6;

    /// <summary>The size of a pair of an avar segment map.</summary>
    private const int AvarPairSize = 4;

    /// <summary>The offset of the major version in the avar header.</summary>
    private const int AvarVersionField = 0;

    /// <summary>The major version of an avar table that has an item variation store.</summary>
    private const int AvarVersionTwo = 2;

    /// <summary>The size of the two offsets that version 2 of the avar table adds after the segment maps.</summary>
    private const int AvarVersionTwoTail = 8;

    /// <summary>The size of a 32-bit value.</summary>
    private const int DWordSize = 4;

    /// <summary>The largest weight.</summary>
    private const int MaximumWeight = 999;

    /// <summary>The style code of normal text.</summary>
    private const int NormalStyle = 0;

    /// <summary>The style code of oblique text.</summary>
    private const int ObliqueStyle = 1;

    /// <summary>The style code of italic text.</summary>
    private const int ItalicStyle = 2;

    /// <summary>The largest difference of two coordinates that counts as equal.</summary>
    private const double Tolerance = 1e-6;

    /// <summary>The width in percent of normal of the width class ultra-condensed.</summary>
    private const double UltraCondensedPercent = 50;

    /// <summary>The width in percent of normal of the width class extra-condensed.</summary>
    private const double ExtraCondensedPercent = 62.5;

    /// <summary>The width in percent of normal of the width class condensed.</summary>
    private const double CondensedPercent = 75;

    /// <summary>The width in percent of normal of the width class semi-condensed.</summary>
    private const double SemiCondensedPercent = 87.5;

    /// <summary>The width in percent of normal of the width class medium.</summary>
    private const double MediumPercent = 100;

    /// <summary>The width in percent of normal of the width class semi-expanded.</summary>
    private const double SemiExpandedPercent = 112.5;

    /// <summary>The width in percent of normal of the width class expanded.</summary>
    private const double ExpandedPercent = 125;

    /// <summary>The width in percent of normal of the width class extra-expanded.</summary>
    private const double ExtraExpandedPercent = 150;

    /// <summary>The width in percent of normal of the width class ultra-expanded.</summary>
    private const double UltraExpandedPercent = 200;

    /// <summary>The segment map of each axis, or null for an axis without a map.</summary>
    private readonly (double From, double To)[]?[] _segments;

    /// <summary>The item variation store of an avar table of version 2, or null.</summary>
    private readonly OpenTypeVariationStore? _avarStore;

    /// <summary>The delta set index map of the axes of an avar table of version 2, or null for the identity map.</summary>
    private readonly byte[]? _avarMap;

    /// <summary>Initializes a new instance of the <see cref="OpenTypeFontVariations"/> class.</summary>
    /// <param name="axes">The axes.</param>
    /// <param name="instances">The named instances.</param>
    /// <param name="segments">The segment map of each axis.</param>
    /// <param name="avarStore">The item variation store of a version 2 avar table, or null.</param>
    /// <param name="avarMap">The delta set index map of a version 2 avar table, or null.</param>
    private OpenTypeFontVariations(Axis[] axes, NamedInstance[] instances, (double From, double To)[]?[] segments, OpenTypeVariationStore? avarStore, byte[]? avarMap)
    {
        Axes = axes;
        Instances = instances;
        _segments = segments;
        _avarStore = avarStore;
        _avarMap = avarMap;
    }

    /// <summary>Gets the axes of the font.</summary>
    internal Axis[] Axes { get; }

    /// <summary>Gets the named instances of the font.</summary>
    internal NamedInstance[] Instances { get; }

    /// <summary>Reads the 'fvar' table and the optional 'avar' table.</summary>
    /// <param name="fvar">The 'fvar' table.</param>
    /// <param name="avar">The 'avar' table, or an empty span.</param>
    /// <returns>The variations, or null when the 'fvar' table is malformed or has no axis.</returns>
    internal static OpenTypeFontVariations? TryRead(ReadOnlySpan<byte> fvar, ReadOnlySpan<byte> avar)
    {
        if (fvar.Length < HeaderSize)
        {
            return null;
        }

        var axesOffset = BinaryPrimitives.ReadUInt16BigEndian(fvar[AxesOffsetField..]);
        var axisCount = BinaryPrimitives.ReadUInt16BigEndian(fvar[AxisCountField..]);
        var axisSize = BinaryPrimitives.ReadUInt16BigEndian(fvar[AxisSizeField..]);
        var instanceCount = BinaryPrimitives.ReadUInt16BigEndian(fvar[InstanceCountField..]);
        var instanceSize = BinaryPrimitives.ReadUInt16BigEndian(fvar[InstanceSizeField..]);
        var instancesOffset = axesOffset + (axisSize * axisCount);
        var instancesEnd = instancesOffset + ((long)instanceSize * instanceCount);
        if (axisCount == 0 || axisSize < MinimumAxisSize || instanceSize < InstanceFixedSize + (FixedSize * axisCount) || instancesEnd > fvar.Length)
        {
            return null;
        }

        var axes = new Axis[axisCount];
        for (var index = 0; index < axes.Length; index++)
        {
            axes[index] = ReadAxis(fvar[(axesOffset + (axisSize * index))..]);
        }

        var instances = new NamedInstance[instanceCount];
        for (var index = 0; index < instances.Length; index++)
        {
            instances[index] = ReadInstance(fvar[(instancesOffset + (instanceSize * index))..], axisCount, instanceSize);
        }

        var segments = ReadSegments(avar, axisCount, out var segmentsEnd);
        var (store, map) = ReadVersionTwo(avar, axisCount, segmentsEnd);
        return new(axes, instances, segments, store, map);
    }

    /// <summary>Reads the axes and named instances from a font image that holds an fvar table, without the segment maps.</summary>
    /// <param name="image">The standalone font image.</param>
    /// <returns>The variations, or null when the image has no usable fvar table.</returns>
    internal static OpenTypeFontVariations? TryReadImage(byte[] image)
    {
        try
        {
            var tables = OpenTypeFontMetrics.ReadDirectory(image);
            return tables.TryGetValue(FvarTag, out var range) ? TryRead(image.AsSpan(range.Offset, range.Length), default) : null;
        }
        catch (InvalidDataException)
        {
            return null;
        }
    }

    /// <summary>Gets the width class whose percentage of normal width is nearest to a width.</summary>
    /// <param name="percent">The width in percent of normal.</param>
    /// <returns>The width class from one to nine.</returns>
    internal static int GetWidthClass(double percent)
    {
        ReadOnlySpan<double> classes =
        [
            UltraCondensedPercent,
            ExtraCondensedPercent,
            CondensedPercent,
            SemiCondensedPercent,
            MediumPercent,
            SemiExpandedPercent,
            ExpandedPercent,
            ExtraExpandedPercent,
            UltraExpandedPercent,
        ];
        var best = 0;
        for (var index = 1; index < classes.Length; index++)
        {
            best = Math.Abs(classes[index] - percent) < Math.Abs(classes[best] - percent) ? index : best;
        }

        return best + 1;
    }

    /// <summary>Converts coordinates in the units of the axes to normalized coordinates from minus one to one, applying the segment maps.</summary>
    /// <param name="coordinates">The coordinate of each axis in the units of the axis.</param>
    /// <returns>The normalized coordinates.</returns>
    internal double[] Normalize(ReadOnlySpan<double> coordinates)
    {
        var result = new double[Axes.Length];
        for (var index = 0; index < result.Length; index++)
        {
            var axis = Axes[index];
            var value = index < coordinates.Length ? Math.Clamp(coordinates[index], axis.Minimum, axis.Maximum) : axis.Default;
            var normalized = 0.0;
            if (value < axis.Default)
            {
                normalized = (value - axis.Default) / (axis.Default - axis.Minimum);
            }
            else if (value > axis.Default)
            {
                normalized = (value - axis.Default) / (axis.Maximum - axis.Default);
            }

            result[index] = _segments[index] is { } map ? MapSegment(map, normalized) : normalized;
        }

        return _avarStore is null ? result : ApplyVersionTwo(_avarStore, result);
    }

    /// <summary>Gets the default coordinate of each axis.</summary>
    /// <returns>The coordinates in the units of the axes.</returns>
    internal double[] GetDefaultCoordinates()
    {
        var result = new double[Axes.Length];
        for (var index = 0; index < result.Length; index++)
        {
            result[index] = Axes[index].Default;
        }

        return result;
    }

    /// <summary>Finds an axis by its tag.</summary>
    /// <param name="tag">The axis tag.</param>
    /// <returns>The index of the axis, or minus one.</returns>
    internal int FindAxis(uint tag)
    {
        for (var index = 0; index < Axes.Length; index++)
        {
            if (Axes[index].Tag == tag)
            {
                return index;
            }
        }

        return -1;
    }

    /// <summary>Determines whether coordinates are the default coordinates of every axis.</summary>
    /// <param name="coordinates">The coordinates in the units of the axes.</param>
    /// <returns>Whether every coordinate equals the default of its axis.</returns>
    internal bool IsDefault(double[] coordinates)
    {
        for (var index = 0; index < Axes.Length; index++)
        {
            if (index < coordinates.Length && Math.Abs(coordinates[index] - Axes[index].Default) > Tolerance)
            {
                return false;
            }
        }

        return true;
    }

    /// <summary>Derives the weight, stretch and style of an instance from its weight, width, italic and slant coordinates.</summary>
    /// <param name="coordinates">The coordinates in the units of the axes.</param>
    /// <param name="defaults">The traits of the default instance, which stand for the axes the font lacks.</param>
    /// <returns>The traits.</returns>
    internal OpenTypeFontFaceTraits GetTraits(double[] coordinates, OpenTypeFontFaceTraits defaults)
    {
        var (weight, stretch, style) = defaults;
        var weightAxis = FindAxis(WeightAxis);
        var widthAxis = FindAxis(WidthAxis);
        if (weightAxis >= 0)
        {
            weight = Math.Clamp((int)Math.Round(coordinates[weightAxis], MidpointRounding.AwayFromZero), 1, MaximumWeight);
        }

        if (widthAxis >= 0)
        {
            stretch = GetWidthClass(coordinates[widthAxis]);
        }

        return new(weight, stretch, GetStyle(coordinates, style));
    }

    /// <summary>Maps a normalized coordinate through the piecewise linear segment map of an axis.</summary>
    /// <param name="map">The pairs of a coordinate and its mapped value, in ascending order.</param>
    /// <param name="value">The normalized coordinate.</param>
    /// <returns>The mapped coordinate.</returns>
    private static double MapSegment((double From, double To)[] map, double value)
    {
        if (map.Length == 0)
        {
            return value;
        }

        if (value <= map[0].From)
        {
            return value + (map[0].To - map[0].From);
        }

        for (var index = 1; index < map.Length; index++)
        {
            var (from, to) = map[index];
            if (value > from)
            {
                continue;
            }

            var (previousFrom, previousTo) = map[index - 1];
            return from - previousFrom < Tolerance ? to : previousTo + ((to - previousTo) * (value - previousFrom) / (from - previousFrom));
        }

        return value + (map[^1].To - map[^1].From);
    }

    /// <summary>Reads the item variation store and the delta set index map that version 2 of the avar table adds after the segment maps.</summary>
    /// <param name="avar">The table, or an empty span.</param>
    /// <param name="axisCount">The number of axes of the fvar table.</param>
    /// <param name="position">The position after the segment maps, or zero when the table has no usable maps.</param>
    /// <returns>The store and the map, which is null for the identity map; no store when the table is not of version 2 or the store is malformed.</returns>
    private static (OpenTypeVariationStore? Store, byte[]? Map) ReadVersionTwo(ReadOnlySpan<byte> avar, int axisCount, int position)
    {
        if (!HasVersionTwoTail(avar, position))
        {
            return default;
        }

        var mapOffset = BinaryPrimitives.ReadUInt32BigEndian(avar[position..]);
        var storeOffset = BinaryPrimitives.ReadUInt32BigEndian(avar[(position + DWordSize)..]);
        if (storeOffset == 0 || storeOffset >= avar.Length || mapOffset >= avar.Length)
        {
            return default;
        }

        var store = OpenTypeVariationStore.TryRead(avar[(int)storeOffset..]);
        return store is null || store.AxisCount != axisCount ? default : (store, mapOffset == 0 ? null : avar[(int)mapOffset..].ToArray());
    }

    /// <summary>Checks that an avar table is of version 2 and has the two offsets after its segment maps.</summary>
    /// <param name="avar">The table.</param>
    /// <param name="position">The position after the segment maps, or zero.</param>
    /// <returns>Whether the offsets can be read.</returns>
    private static bool HasVersionTwoTail(ReadOnlySpan<byte> avar, int position) =>
        position != 0 && BinaryPrimitives.ReadUInt16BigEndian(avar[AvarVersionField..]) == AvarVersionTwo && position + AvarVersionTwoTail <= avar.Length;

    /// <summary>Reads an axis record.</summary>
    /// <param name="record">The bytes of the record.</param>
    /// <returns>The axis.</returns>
    private static Axis ReadAxis(ReadOnlySpan<byte> record) => new(
        BinaryPrimitives.ReadUInt32BigEndian(record),
        BinaryPrimitives.ReadInt32BigEndian(record[AxisMinimumField..]) / Fixed16Divisor,
        BinaryPrimitives.ReadInt32BigEndian(record[AxisDefaultField..]) / Fixed16Divisor,
        BinaryPrimitives.ReadInt32BigEndian(record[AxisMaximumField..]) / Fixed16Divisor,
        BinaryPrimitives.ReadUInt16BigEndian(record[AxisFlagsField..]),
        BinaryPrimitives.ReadUInt16BigEndian(record[AxisNameField..]));

    /// <summary>Reads an instance record.</summary>
    /// <param name="record">The bytes of the record.</param>
    /// <param name="axisCount">The number of axes.</param>
    /// <param name="recordSize">The size of the record.</param>
    /// <returns>The instance.</returns>
    private static NamedInstance ReadInstance(ReadOnlySpan<byte> record, int axisCount, int recordSize)
    {
        var coordinates = new double[axisCount];
        for (var index = 0; index < coordinates.Length; index++)
        {
            coordinates[index] = BinaryPrimitives.ReadInt32BigEndian(record[(InstanceCoordinatesField + (FixedSize * index))..]) / Fixed16Divisor;
        }

        var postScriptOffset = InstanceCoordinatesField + (FixedSize * axisCount);
        var postScript = recordSize >= postScriptOffset + WordSize ? BinaryPrimitives.ReadUInt16BigEndian(record[postScriptOffset..]) : NoName;
        return new(BinaryPrimitives.ReadUInt16BigEndian(record), coordinates, postScript);
    }

    /// <summary>Reads the segment maps of the 'avar' table.</summary>
    /// <param name="avar">The table, or an empty span.</param>
    /// <param name="axisCount">The number of axes of the 'fvar' table.</param>
    /// <param name="end">The position after the last segment map, or zero when the table has no usable maps.</param>
    /// <returns>The map of each axis, or null for an axis without a map; a malformed table yields no maps.</returns>
    private static (double From, double To)[]?[] ReadSegments(ReadOnlySpan<byte> avar, int axisCount, out int end)
    {
        end = 0;
        var maps = new (double From, double To)[]?[axisCount];
        if (avar.Length < AvarHeaderSize || BinaryPrimitives.ReadUInt16BigEndian(avar[AvarAxisCountField..]) != axisCount)
        {
            return maps;
        }

        var position = AvarHeaderSize;
        for (var axis = 0; axis < axisCount; axis++)
        {
            var map = ReadSegmentMap(avar, ref position);
            if (map is null)
            {
                return new (double From, double To)[]?[axisCount];
            }

            maps[axis] = map;
        }

        end = position;
        return maps;
    }

    /// <summary>Reads the segment map of one axis.</summary>
    /// <param name="avar">The table.</param>
    /// <param name="position">The position of the map; it is moved past the map.</param>
    /// <returns>The pairs of a coordinate and its mapped value, or null when the table is truncated.</returns>
    private static (double From, double To)[]? ReadSegmentMap(ReadOnlySpan<byte> avar, ref int position)
    {
        if (position + WordSize > avar.Length)
        {
            return null;
        }

        var pairs = BinaryPrimitives.ReadUInt16BigEndian(avar[position..]);
        position += WordSize;
        if (position + (pairs * AvarPairSize) > avar.Length)
        {
            return null;
        }

        var map = new (double From, double To)[pairs];
        for (var pair = 0; pair < map.Length; pair++)
        {
            var at = position + (AvarPairSize * pair);
            map[pair] = (BinaryPrimitives.ReadInt16BigEndian(avar[at..]) / Fixed14Divisor, BinaryPrimitives.ReadInt16BigEndian(avar[(at + WordSize)..]) / Fixed14Divisor);
        }

        position += pairs * AvarPairSize;
        return map;
    }

    /// <summary>Adds the changes of the item variation store of an avar table of version 2 to the normalized coordinates.</summary>
    /// <param name="store">The store.</param>
    /// <param name="coordinates">The normalized coordinates after the segment maps.</param>
    /// <returns>The coordinates after the store, limited to the range from minus one to one.</returns>
    private double[] ApplyVersionTwo(OpenTypeVariationStore store, double[] coordinates)
    {
        var scalars = store.GetRegionScalars(coordinates);
        var result = new double[coordinates.Length];
        for (var axis = 0; axis < result.Length; axis++)
        {
            var outer = 0;
            var inner = axis;
            var mapped = _avarMap is null || OpenTypeVariationStore.TryReadIndexMap(_avarMap, axis, out outer, out inner);
            var delta = mapped ? store.GetDelta(outer, inner, scalars) : 0;

            // The delta is in 2.14 units and is rounded to a whole unit before it is added, as the avar specification says.
            result[axis] = Math.Clamp(coordinates[axis] + (Math.Round(delta, MidpointRounding.AwayFromZero) / Fixed14Divisor), -1, 1);
        }

        return result;
    }

    /// <summary>Derives the style code of an instance from its italic and slant coordinates.</summary>
    /// <param name="coordinates">The coordinates in the units of the axes.</param>
    /// <param name="defaultStyle">The style of the default instance, which stands when the font has neither axis.</param>
    /// <returns>The style code.</returns>
    private int GetStyle(double[] coordinates, int defaultStyle)
    {
        var italicAxis = FindAxis(ItalicAxis);
        var slantAxis = FindAxis(SlantAxis);
        if (italicAxis < 0 && slantAxis < 0)
        {
            return defaultStyle;
        }

        if (italicAxis >= 0 && coordinates[italicAxis] >= 1)
        {
            return ItalicStyle;
        }

        return slantAxis >= 0 && Math.Abs(coordinates[slantAxis]) > Tolerance ? ObliqueStyle : NormalStyle;
    }

    /// <summary>Describes a variation axis.</summary>
    /// <param name="Tag">The four-byte tag of the axis.</param>
    /// <param name="Minimum">The smallest coordinate.</param>
    /// <param name="Default">The default coordinate.</param>
    /// <param name="Maximum">The largest coordinate.</param>
    /// <param name="Flags">The axis flags.</param>
    /// <param name="NameId">The name identifier of the axis name.</param>
    internal readonly record struct Axis(uint Tag, double Minimum, double Default, double Maximum, ushort Flags, ushort NameId);

    /// <summary>Describes a named instance.</summary>
    /// <param name="SubfamilyNameId">The name identifier of the subfamily name, or <see cref="NoName"/>.</param>
    /// <param name="Coordinates">The coordinate of each axis in the units of the axis.</param>
    /// <param name="PostScriptNameId">The name identifier of the PostScript name, or <see cref="NoName"/>.</param>
    internal readonly record struct NamedInstance(ushort SubfamilyNameId, double[] Coordinates, ushort PostScriptNameId);
}
