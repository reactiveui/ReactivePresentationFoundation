// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Buffers.Binary;

namespace System.Windows.Media;

/// <summary>Applies the control value variations ('cvar') of a TrueType variable font.</summary>
/// <remarks>
/// The 'cvar' table ("OpenType cvar — CVT Variations Table") holds tuple variations of the 'cvt ' table in the format of the 'gvar' table: each tuple has
/// an embedded peak, optionally an intermediate region, point numbers that are indices of control values and one delta for each of them. Control values
/// that a tuple does not list do not change; there is no interpolation.
/// </remarks>
internal sealed partial class OpenTypeGlyphVariations
{
    /// <summary>The size of the 'cvar' header: the version, the tuple count and the data offset.</summary>
    private const int ControlValueHeaderSize = 8;

    /// <summary>The offset of the tuple count in the 'cvar' header.</summary>
    private const int ControlValueTupleCountField = 4;

    /// <summary>The offset of the data offset in the 'cvar' header.</summary>
    private const int ControlValueDataField = 6;

    /// <summary>The major version of the 'cvar' table.</summary>
    private const int ControlValueMajorVersion = 1;

    /// <summary>Applies the 'cvar' table to the control values of an instance.</summary>
    /// <param name="cvar">The 'cvar' table.</param>
    /// <param name="axisCount">The number of axes of the font.</param>
    /// <param name="coordinates">The normalized coordinates of the instance.</param>
    /// <param name="cvt">The 'cvt ' table; each changed value is replaced by the varied value rounded to whole units, with halves away from zero.</param>
    /// <returns>Whether the 'cvar' table is well formed; a malformed table leaves every value as it is.</returns>
    internal static bool TryApplyControlValues(ReadOnlySpan<byte> cvar, int axisCount, ReadOnlySpan<double> coordinates, Span<byte> cvt)
    {
        if (cvar.Length < ControlValueHeaderSize || BinaryPrimitives.ReadUInt16BigEndian(cvar) != ControlValueMajorVersion)
        {
            return false;
        }

        var valueCount = cvt.Length / WordSize;
        var countField = BinaryPrimitives.ReadUInt16BigEndian(cvar[ControlValueTupleCountField..]);
        var dataOffset = BinaryPrimitives.ReadUInt16BigEndian(cvar[ControlValueDataField..]);
        if (dataOffset > cvar.Length)
        {
            return false;
        }

        var body = new PackedReader(cvar, dataOffset);
        int[]? sharedPoints = null;
        if ((countField & SharedPointNumbersFlag) != 0 && !TryReadPoints(ref body, valueCount, out sharedPoints))
        {
            return false;
        }

        var sums = new double[valueCount];
        var headers = new PackedReader(cvar, ControlValueHeaderSize);
        for (var tuple = 0; tuple < (countField & TupleCountMask); tuple++)
        {
            if (!TryAddControlValueTuple(ref headers, ref body, sharedPoints, axisCount, coordinates, sums))
            {
                return false;
            }
        }

        for (var index = 0; index < valueCount; index++)
        {
            if (sums[index] == 0)
            {
                continue;
            }

            var at = cvt[(index * WordSize)..];
            var value = BinaryPrimitives.ReadInt16BigEndian(at) + sums[index];
            BinaryPrimitives.WriteInt16BigEndian(at, (short)Math.Clamp(Math.Round(value, MidpointRounding.AwayFromZero), short.MinValue, short.MaxValue));
        }

        return true;
    }

    /// <summary>Adds the scaled deltas of one tuple of the 'cvar' table.</summary>
    /// <param name="headers">The reader of the tuple headers.</param>
    /// <param name="body">The reader of the serialized data of the tuples.</param>
    /// <param name="sharedPoints">The shared control value indices, or null for all values.</param>
    /// <param name="axisCount">The number of axes of the font.</param>
    /// <param name="coordinates">The normalized coordinates of the instance.</param>
    /// <param name="sums">The sum of the scaled deltas of each control value.</param>
    /// <returns>Whether the tuple is well formed.</returns>
    private static bool TryAddControlValueTuple(
        ref PackedReader headers,
        ref PackedReader body,
        int[]? sharedPoints,
        int axisCount,
        ReadOnlySpan<double> coordinates,
        double[] sums)
    {
        if (!TryReadControlValueHeader(ref headers, axisCount, out var size, out var index, out var region))
        {
            return false;
        }

        var start = body.Position;
        var points = sharedPoints;
        if ((index & PrivatePointsFlag) != 0 && !TryReadPoints(ref body, sums.Length, out points))
        {
            return false;
        }

        var deltas = new double[points?.Length ?? sums.Length];
        if (!TryReadDeltas(ref body, deltas))
        {
            return false;
        }

        body.Seek(start + size);
        AddScaledDeltas(region.GetScalar(coordinates), points, deltas, sums);
        return true;
    }

    /// <summary>Reads the header of one tuple of the 'cvar' table.</summary>
    /// <param name="headers">The reader of the tuple headers.</param>
    /// <param name="axisCount">The number of axes of the font.</param>
    /// <param name="size">The size of the serialized data of the tuple.</param>
    /// <param name="index">The tuple index field.</param>
    /// <param name="region">The region of the tuple.</param>
    /// <returns>Whether the header is well formed.</returns>
    private static bool TryReadControlValueHeader(ref PackedReader headers, int axisCount, out int size, out int index, out Region region)
    {
        region = default;
        index = 0;

        // The 'cvar' table has no shared tuples, so every tuple must embed its peak.
        return headers.TryReadValue(true, false, out size) && headers.TryReadValue(true, false, out index)
            && (index & EmbeddedPeakFlag) != 0 && TryReadRegion(ref headers, index, axisCount, [], out region);
    }

    /// <summary>Adds the deltas of a tuple, scaled by its scalar, to the sums of the control values.</summary>
    /// <param name="scalar">The scalar of the tuple at the instance.</param>
    /// <param name="points">The control value indices of the deltas, or null for all values.</param>
    /// <param name="deltas">The deltas.</param>
    /// <param name="sums">The sum of the scaled deltas of each control value.</param>
    private static void AddScaledDeltas(double scalar, int[]? points, double[] deltas, double[] sums)
    {
        if (scalar <= Epsilon)
        {
            return;
        }

        for (var delta = 0; delta < deltas.Length; delta++)
        {
            sums[points?[delta] ?? delta] += scalar * deltas[delta];
        }
    }
}
