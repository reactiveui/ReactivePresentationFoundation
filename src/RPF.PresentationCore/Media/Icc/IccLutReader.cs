// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Buffers.Binary;
using System.Collections.Generic;

namespace System.Windows.Media;

/// <summary>Reads the lut8, lut16, lutAToB and lutBToA tag types into pipeline stages.</summary>
internal static class IccLutReader
{
    /// <summary>The lut8Type signature, mft1.</summary>
    private const uint Lut8 = 0x6D667431;

    /// <summary>The lut16Type signature, mft2.</summary>
    private const uint Lut16 = 0x6D667432;

    /// <summary>The lutAToBType signature, mAB.</summary>
    private const uint LutAToB = 0x6D414220;

    /// <summary>The lutBToAType signature, mBA.</summary>
    private const uint LutBToA = 0x6D424120;

    /// <summary>The number of connection space channels.</summary>
    private const int PcsChannels = 3;

    /// <summary>The offset of the input channel count.</summary>
    private const int InputsOffset = 8;

    /// <summary>The offset of the output channel count.</summary>
    private const int OutputsOffset = 9;

    /// <summary>The offset of the grid size of a lut8 or lut16 tag.</summary>
    private const int GridOffset = 10;

    /// <summary>The offset of the matrix of a lut8 or lut16 tag.</summary>
    private const int MatrixOffset = 12;

    /// <summary>The number of matrix entries.</summary>
    private const int MatrixEntries = 9;

    /// <summary>The size of the fixed part of a lut8 tag.</summary>
    private const int Lut8Header = 48;

    /// <summary>The size of the fixed part of a lut16 tag.</summary>
    private const int Lut16Header = 52;

    /// <summary>The number of entries of a lut8 curve.</summary>
    private const int Lut8Entries = 256;

    /// <summary>The largest number of entries of a lut16 curve.</summary>
    private const int MaximumLut16Entries = 4096;

    /// <summary>The largest accepted number of lookup table entries.</summary>
    private const long MaximumClutEntries = 16 * 1024 * 1024;

    /// <summary>The scale of an s15Fixed16 number.</summary>
    private const double FixedScale = 65_536;

    /// <summary>The bytes of a sixteen-bit entry.</summary>
    private const int WideWidth = 2;

    /// <summary>The bytes of an eight-bit entry.</summary>
    private const int NarrowWidth = 1;

    /// <summary>The size of an s15Fixed16 number and the padding boundary of the elements of a lutAToB or lutBToA tag.</summary>
    private const int Word = 4;

    /// <summary>The size of the fixed part of a lutAToB or lutBToA tag.</summary>
    private const int MultiProcessHeader = 32;

    /// <summary>The size of the header of a lookup table of a lutAToB or lutBToA tag.</summary>
    private const int ClutHeader = 20;

    /// <summary>The offset of the precision byte of a lookup table of a lutAToB or lutBToA tag.</summary>
    private const int PrecisionOffset = 16;

    /// <summary>The number of matrix values of a lutAToB or lutBToA tag, including the offsets.</summary>
    private const int MultiProcessMatrixValues = 12;

    /// <summary>The number of grid size bytes of a lookup table element.</summary>
    private const int GridBytes = 16;

    /// <summary>The expansion of an eight-bit value to sixteen bits.</summary>
    private const int Expand = 257;

    /// <summary>The message of a truncated lookup table.</summary>
    private const string TruncatedTable = "The ICC lookup table is truncated.";

    /// <summary>The message of an invalid lookup table grid.</summary>
    private const string InvalidGrid = "The ICC lookup table grid is invalid.";

    /// <summary>The message of an unsupported lookup tag.</summary>
    private const string UnsupportedTag = "The ICC lookup tag type is not supported.";

    /// <summary>The message of an element outside its tag.</summary>
    private const string OutsideTag = "An ICC lookup tag element lies outside the tag.";

    /// <summary>Reads a device-to-connection-space tag.</summary>
    /// <param name="tag">The tag payload.</param>
    /// <param name="channels">The number of device channels.</param>
    /// <param name="pcsIsLab">Whether the connection space is Lab.</param>
    /// <param name="stages">Receives the stages, ending with the conversion to XYZ.</param>
    internal static void ReadToPcs(ReadOnlySpan<byte> tag, int channels, bool pcsIsLab, List<IIccStage> stages)
    {
        CheckChannels(tag, channels, PcsChannels);
        uint type = BinaryPrimitives.ReadUInt32BigEndian(tag);
        if (type is Lut8 or Lut16)
        {
            ReadClassic(tag, type == Lut16, stages, forward: true);
        }
        else if (type == LutAToB)
        {
            ReadMultiProcess(tag, stages, forward: true);
        }
        else
        {
            throw new NotSupportedException(UnsupportedTag);
        }

        stages.Add(new IccPcsStage(Encoding(pcsIsLab, type == Lut16), toXyz: true));
    }

    /// <summary>Reads a connection-space-to-device tag.</summary>
    /// <param name="tag">The tag payload.</param>
    /// <param name="channels">The number of device channels.</param>
    /// <param name="pcsIsLab">Whether the connection space is Lab.</param>
    /// <param name="stages">Receives the stages, starting with the conversion from XYZ and ending with a clamp.</param>
    internal static void ReadFromPcs(ReadOnlySpan<byte> tag, int channels, bool pcsIsLab, List<IIccStage> stages)
    {
        CheckChannels(tag, PcsChannels, channels);
        uint type = BinaryPrimitives.ReadUInt32BigEndian(tag);
        if (type is not (Lut8 or Lut16 or LutBToA))
        {
            throw new NotSupportedException(UnsupportedTag);
        }

        stages.Add(new IccPcsStage(Encoding(pcsIsLab, type == Lut16), toXyz: false));
        if (type == LutBToA)
        {
            ReadMultiProcess(tag, stages, forward: false);
        }
        else
        {
            ReadClassic(tag, type == Lut16, stages, forward: false);
        }

        stages.Add(new IccClampStage(channels));
    }

    /// <summary>Gets the normalized encoding of the connection space.</summary>
    /// <param name="pcsIsLab">Whether the connection space is Lab.</param>
    /// <param name="legacy">Whether the tag uses the legacy sixteen-bit Lab encoding.</param>
    /// <returns>The encoding.</returns>
    private static IccPcsEncoding Encoding(bool pcsIsLab, bool legacy)
    {
        if (!pcsIsLab)
        {
            return IccPcsEncoding.Xyz;
        }

        return legacy ? IccPcsEncoding.LabLegacy : IccPcsEncoding.LabV4;
    }

    /// <summary>Checks the channel counts of a lookup tag.</summary>
    /// <param name="tag">The tag payload.</param>
    /// <param name="inputs">The expected inputs.</param>
    /// <param name="outputs">The expected outputs.</param>
    private static void CheckChannels(ReadOnlySpan<byte> tag, int inputs, int outputs)
    {
        if (tag.Length >= MultiProcessHeader && tag[InputsOffset] == inputs && tag[OutputsOffset] == outputs)
        {
            return;
        }

        throw new FormatException("The ICC lookup table channel counts do not match the profile.");
    }

    /// <summary>Reads a lut8 or lut16 tag.</summary>
    /// <param name="tag">The tag payload.</param>
    /// <param name="wide">Whether the tag is lut16.</param>
    /// <param name="stages">Receives the stages.</param>
    /// <param name="forward">Whether the table maps device to connection space; otherwise the matrix applies first.</param>
    private static void ReadClassic(ReadOnlySpan<byte> tag, bool wide, List<IIccStage> stages, bool forward)
    {
        int header = wide ? Lut16Header : Lut8Header;
        if (tag.Length < header)
        {
            throw new FormatException(TruncatedTable);
        }

        int width = wide ? WideWidth : NarrowWidth;
        int inputs = tag[InputsOffset];
        int outputs = tag[OutputsOffset];
        int entries = EntryCount(tag, wide, Lut8Header);
        int outputEntries = EntryCount(tag, wide, Lut8Header + WideWidth);
        int[] grid = new int[inputs];
        Array.Fill(grid, tag[GridOffset]);
        long clutEntries = ClutEntries(grid, outputs);
        long inputBytes = (long)inputs * entries * width;
        long clutBytes = clutEntries * width;
        if (header + inputBytes + clutBytes + ((long)outputs * outputEntries * width) > tag.Length)
        {
            throw new FormatException(TruncatedTable);
        }

        var inputCurves = ReadClassicCurves(tag, header, inputs, entries, width);
        var table = ReadTable(tag, (int)(header + inputBytes), (int)clutEntries, width);
        var outputCurves = ReadClassicCurves(tag, (int)(header + inputBytes + clutBytes), outputs, outputEntries, width);
        if (!forward)
        {
            AddMatrix(tag, stages);
        }

        stages.Add(new IccCurveStage(inputCurves, inverse: false));
        stages.Add(new IccClutStage(grid, outputs, table));
        stages.Add(new IccCurveStage(outputCurves, inverse: false));
    }

    /// <summary>Reads the number of entries of the curves of a lut8 or lut16 tag.</summary>
    /// <param name="tag">The tag payload.</param>
    /// <param name="wide">Whether the tag is lut16.</param>
    /// <param name="offset">The offset of the count of a lut16 tag.</param>
    /// <returns>The entries of each curve.</returns>
    private static int EntryCount(ReadOnlySpan<byte> tag, bool wide, int offset)
    {
        int entries = wide ? BinaryPrimitives.ReadUInt16BigEndian(tag[offset..]) : Lut8Entries;
        if (entries is < WideWidth or > MaximumLut16Entries)
        {
            throw new FormatException("The ICC lookup table curves are invalid.");
        }

        return entries;
    }

    /// <summary>Counts the entries of a lookup table, rejecting invalid grids.</summary>
    /// <param name="grid">The grid points of each input channel.</param>
    /// <param name="outputs">The output channels.</param>
    /// <returns>The number of entries.</returns>
    private static long ClutEntries(int[] grid, int outputs)
    {
        long entries = outputs;
        foreach (int points in grid)
        {
            entries *= points;
            if (points < WideWidth || entries > MaximumClutEntries)
            {
                throw new FormatException(InvalidGrid);
            }
        }

        return entries;
    }

    /// <summary>Adds the matrix of a lut8 or lut16 tag unless it is the identity.</summary>
    /// <param name="tag">The tag payload.</param>
    /// <param name="stages">The stages.</param>
    private static void AddMatrix(ReadOnlySpan<byte> tag, List<IIccStage> stages)
    {
        const double Tolerance = 1e-6;
        const int DiagonalStep = 4;
        Span<double> matrix = stackalloc double[MatrixEntries];
        bool identity = true;
        for (int i = 0; i < matrix.Length; i++)
        {
            matrix[i] = BinaryPrimitives.ReadInt32BigEndian(tag[(MatrixOffset + (i * Word))..]) / FixedScale;
            double expected = i % DiagonalStep == 0 ? 1 : 0;
            identity &= Math.Abs(matrix[i] - expected) < Tolerance;
        }

        if (identity)
        {
            return;
        }

        stages.Add(new IccMatrixStage(matrix, stackalloc double[PcsChannels]));
    }

    /// <summary>Reads the curves of a lut8 or lut16 tag.</summary>
    /// <param name="tag">The tag payload.</param>
    /// <param name="start">The offset of the first entry.</param>
    /// <param name="channels">The number of curves.</param>
    /// <param name="entries">The entries of each curve.</param>
    /// <param name="width">The bytes of an entry.</param>
    /// <returns>The curves.</returns>
    private static IccCurve[] ReadClassicCurves(ReadOnlySpan<byte> tag, int start, int channels, int entries, int width)
    {
        var curves = new IccCurve[channels];
        for (int c = 0; c < channels; c++)
        {
            var samples = new ushort[entries];
            for (int i = 0; i < entries; i++)
            {
                int at = start + (((c * entries) + i) * width);
                samples[i] = width == WideWidth ? BinaryPrimitives.ReadUInt16BigEndian(tag[at..]) : (ushort)(tag[at] * Expand);
            }

            curves[c] = IccCurve.FromSamples(samples);
        }

        return curves;
    }

    /// <summary>Reads a lookup table into normalized floats.</summary>
    /// <param name="tag">The tag payload.</param>
    /// <param name="start">The offset of the first entry.</param>
    /// <param name="count">The number of entries.</param>
    /// <param name="width">The bytes of an entry.</param>
    /// <returns>The normalized table.</returns>
    private static float[] ReadTable(ReadOnlySpan<byte> tag, int start, int count, int width)
    {
        const float Sixteen = 65_535F;
        const float Eight = 255F;
        var table = new float[count];
        for (int i = 0; i < count; i++)
        {
            table[i] = width == WideWidth ? BinaryPrimitives.ReadUInt16BigEndian(tag[(start + (i * WideWidth))..]) / Sixteen : tag[start + i] / Eight;
        }

        return table;
    }

    /// <summary>Reads a lutAToB or lutBToA tag.</summary>
    /// <param name="tag">The tag payload.</param>
    /// <param name="stages">Receives the stages.</param>
    /// <param name="forward">Whether the tag is lutAToB.</param>
    private static void ReadMultiProcess(ReadOnlySpan<byte> tag, List<IIccStage> stages, bool forward)
    {
        const int B = 12;
        const int Matrix = 16;
        const int M = 20;
        const int Clut = 24;
        const int A = 28;
        int inputs = tag[InputsOffset];
        int outputs = tag[OutputsOffset];
        uint offsetB = BinaryPrimitives.ReadUInt32BigEndian(tag[B..]);
        uint offsetMatrix = BinaryPrimitives.ReadUInt32BigEndian(tag[Matrix..]);
        uint offsetM = BinaryPrimitives.ReadUInt32BigEndian(tag[M..]);
        uint offsetClut = BinaryPrimitives.ReadUInt32BigEndian(tag[Clut..]);
        uint offsetA = BinaryPrimitives.ReadUInt32BigEndian(tag[A..]);
        bool noClut = offsetClut == 0;
        if (offsetB == 0 || (noClut && (inputs != PcsChannels || outputs != PcsChannels)))
        {
            throw new FormatException("The ICC lookup tag lacks a required element.");
        }

        int deviceChannels = forward ? inputs : outputs;
        int pcsChannels = forward ? outputs : inputs;
        IIccStage? a = OptionalCurves(tag, offsetA, deviceChannels);
        IIccStage? m = OptionalCurves(tag, offsetM, pcsChannels);
        IIccStage b = Curves(ReadCurveSet(tag, offsetB, pcsChannels));
        IIccStage? matrix = offsetMatrix == 0 ? null : ReadMatrix(tag, offsetMatrix);
        IIccStage? clut = noClut ? null : ReadClut(tag, offsetClut, inputs, outputs);
        AddPresent(stages, forward ? [a, clut, m, matrix, b] : [b, matrix, m, clut, a]);
    }

    /// <summary>Adds the stages that are present.</summary>
    /// <param name="stages">The stages.</param>
    /// <param name="candidates">The optional stages in order.</param>
    private static void AddPresent(List<IIccStage> stages, IIccStage?[] candidates)
    {
        foreach (IIccStage? stage in candidates)
        {
            if (stage is not null)
            {
                stages.Add(stage);
            }
        }
    }

    /// <summary>Reads an optional curve set.</summary>
    /// <param name="tag">The tag payload.</param>
    /// <param name="offset">The element offset, or zero when absent.</param>
    /// <param name="count">The number of curves.</param>
    /// <returns>The stage, or null.</returns>
    private static IccCurveStage? OptionalCurves(ReadOnlySpan<byte> tag, uint offset, int count) => offset == 0 ? null : Curves(ReadCurveSet(tag, offset, count));

    /// <summary>Wraps curves in a stage.</summary>
    /// <param name="curves">The curves.</param>
    /// <returns>The stage.</returns>
    private static IccCurveStage Curves(IccCurve[] curves) => new(curves, inverse: false);

    /// <summary>Reads consecutive curves.</summary>
    /// <param name="tag">The tag payload.</param>
    /// <param name="offset">The offset of the first curve.</param>
    /// <param name="count">The number of curves.</param>
    /// <returns>The curves.</returns>
    private static IccCurve[] ReadCurveSet(ReadOnlySpan<byte> tag, uint offset, int count)
    {
        var curves = new IccCurve[count];
        long position = offset;
        for (int i = 0; i < count; i++)
        {
            if (position >= tag.Length)
            {
                throw new FormatException(OutsideTag);
            }

            curves[i] = IccCurve.Parse(tag[(int)position..], out int consumed);
            position += (consumed + (Word - 1)) / Word * Word;
        }

        return curves;
    }

    /// <summary>Reads the matrix element of a lutAToB or lutBToA tag.</summary>
    /// <param name="tag">The tag payload.</param>
    /// <param name="offset">The element offset.</param>
    /// <returns>The matrix stage.</returns>
    private static IccMatrixStage ReadMatrix(ReadOnlySpan<byte> tag, uint offset)
    {
        if (offset > tag.Length || tag.Length - offset < MultiProcessMatrixValues * Word)
        {
            throw new FormatException(OutsideTag);
        }

        Span<double> values = stackalloc double[MultiProcessMatrixValues];
        for (int i = 0; i < values.Length; i++)
        {
            values[i] = BinaryPrimitives.ReadInt32BigEndian(tag[((int)offset + (i * Word))..]) / FixedScale;
        }

        return new(values[..MatrixEntries], values[MatrixEntries..]);
    }

    /// <summary>Reads the lookup table element of a lutAToB or lutBToA tag.</summary>
    /// <param name="tag">The tag payload.</param>
    /// <param name="offset">The element offset.</param>
    /// <param name="inputs">The input channels.</param>
    /// <param name="outputs">The output channels.</param>
    /// <returns>The lookup table stage.</returns>
    private static IccClutStage ReadClut(ReadOnlySpan<byte> tag, uint offset, int inputs, int outputs)
    {
        if (offset > tag.Length || tag.Length - offset < ClutHeader)
        {
            throw new FormatException(OutsideTag);
        }

        ReadOnlySpan<byte> element = tag[(int)offset..];
        int width = element[PrecisionOffset];
        if (width is not (NarrowWidth or WideWidth))
        {
            throw new FormatException("The ICC lookup table precision is invalid.");
        }

        if (inputs > GridBytes)
        {
            throw new NotSupportedException(UnsupportedTag);
        }

        int[] grid = new int[inputs];
        for (int i = 0; i < inputs; i++)
        {
            grid[i] = element[i];
        }

        long entries = ClutEntries(grid, outputs);
        if (ClutHeader + (entries * width) > element.Length)
        {
            throw new FormatException(TruncatedTable);
        }

        return new(grid, outputs, ReadTable(element, ClutHeader, (int)entries, width));
    }
}
