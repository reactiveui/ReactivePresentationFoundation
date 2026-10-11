// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Buffers.Binary;
using System.Globalization;

namespace RPF.Media.Tests;

/// <summary>Builds small ICC profiles in memory so that expected colour values can be computed exactly in the tests.</summary>
internal static class IccSyntheticProfile
{
    /// <summary>The GRAY data colour space.</summary>
    internal const uint Gray = 0x47524159;

    /// <summary>The RGB data colour space.</summary>
    internal const uint Rgb = 0x52474220;

    /// <summary>The CMYK data colour space.</summary>
    internal const uint Cmyk = 0x434D594B;

    /// <summary>The XYZ connection space.</summary>
    internal const uint Xyz = 0x58595A20;

    /// <summary>The Lab connection space.</summary>
    internal const uint Lab = 0x4C616220;

    /// <summary>The perceptual device to PCS tag.</summary>
    internal const uint A2B0 = 0x41324230;

    /// <summary>The relative colorimetric device to PCS tag.</summary>
    internal const uint A2B1 = 0x41324231;

    /// <summary>The perceptual PCS to device tag.</summary>
    internal const uint B2A0 = 0x42324130;

    /// <summary>The gray tone curve tag.</summary>
    internal const uint KTrc = 0x6B545243;

    /// <summary>The red tone curve tag.</summary>
    internal const uint RTrc = 0x72545243;

    /// <summary>The green tone curve tag.</summary>
    internal const uint GTrc = 0x67545243;

    /// <summary>The blue tone curve tag.</summary>
    internal const uint BTrc = 0x62545243;

    /// <summary>The red colorant tag.</summary>
    internal const uint RXyz = 0x7258595A;

    /// <summary>The green colorant tag.</summary>
    internal const uint GXyz = 0x6758595A;

    /// <summary>The blue colorant tag.</summary>
    internal const uint BXyz = 0x6258595A;

    /// <summary>The D50 white point X.</summary>
    internal const double WhiteX = 0.9642;

    /// <summary>The D50 white point Z.</summary>
    internal const double WhiteZ = 0.8249;

    /// <summary>The gamma of the standard profiles.</summary>
    private const double StandardGamma = 2.5;

    /// <summary>The sRGB D50 red colorant.</summary>
    private const string RedColorant = "0.4361 0.2225 0.0139";

    /// <summary>The sRGB D50 green colorant.</summary>
    private const string GreenColorant = "0.3851 0.7169 0.0971";

    /// <summary>The sRGB D50 blue colorant.</summary>
    private const string BlueColorant = "0.1431 0.0606 0.7141";

    /// <summary>The number of channels of the connection space.</summary>
    private const int Channels = 3;

    /// <summary>The major version 2.</summary>
    private const int VersionTwo = 2;

    /// <summary>The smallest grid.</summary>
    private const int TwoPoints = 2;

    /// <summary>The major version 4.</summary>
    private const int VersionFour = 4;

    /// <summary>The size of the header.</summary>
    private const int HeaderSize = 128;

    /// <summary>The size of a tag table entry.</summary>
    private const int EntrySize = 12;

    /// <summary>The size of a word and the alignment of tags.</summary>
    private const int Word = 4;

    /// <summary>The size of a sixteen-bit entry.</summary>
    private const int Half = 2;

    /// <summary>The header offset of the version.</summary>
    private const int VersionAt = 8;

    /// <summary>The minor version byte.</summary>
    private const byte MinorVersion = 0x20;

    /// <summary>The header offset of the class.</summary>
    private const int ClassAt = 12;

    /// <summary>The display profile class.</summary>
    private const uint DisplayClass = 0x6D6E7472;

    /// <summary>The header offset of the data colour space.</summary>
    private const int SpaceAt = 16;

    /// <summary>The header offset of the connection space.</summary>
    private const int PcsAt = 20;

    /// <summary>The header offset of the file signature.</summary>
    private const int SignatureAt = 36;

    /// <summary>The file signature.</summary>
    private const uint FileSignature = 0x61637370;

    /// <summary>The header offset of the illuminant.</summary>
    private const int IlluminantAt = 68;

    /// <summary>The D50 illuminant X as s15Fixed16.</summary>
    private const uint IlluminantX = 0x0000F6D6;

    /// <summary>The D50 illuminant Y as s15Fixed16.</summary>
    private const uint IlluminantY = 0x00010000;

    /// <summary>The D50 illuminant Z as s15Fixed16.</summary>
    private const uint IlluminantZ = 0x0000D32D;

    /// <summary>The offset of the first value of an XYZ tag, and of the count of a curve.</summary>
    private const int ValueAt = 8;

    /// <summary>The offset of the samples of a curve and of the parameters of a parametric curve.</summary>
    private const int SamplesAt = 12;

    /// <summary>The size of the s15Fixed16 scale.</summary>
    private const double FixedScale = 65_536;

    /// <summary>The largest sixteen-bit value.</summary>
    private const double Sixteen = 65_535;

    /// <summary>The largest eight-bit value.</summary>
    private const double Eight = 255;

    /// <summary>The curve type signature.</summary>
    private const uint CurveType = 0x63757276;

    /// <summary>The parametric curve type signature.</summary>
    private const uint ParametricType = 0x70617261;

    /// <summary>The lut8 type signature.</summary>
    private const uint Lut8Type = 0x6D667431;

    /// <summary>The lut16 type signature.</summary>
    private const uint Lut16Type = 0x6D667432;

    /// <summary>The lutAToB type signature.</summary>
    private const uint AToBType = 0x6D414220;

    /// <summary>The lutBToA type signature.</summary>
    private const uint BToAType = 0x6D424120;

    /// <summary>The size of the fixed part of a gamma curve tag.</summary>
    private const int GammaTagSize = 14;

    /// <summary>The u8Fixed8 scale.</summary>
    private const double GammaScale = 256;

    /// <summary>The offset of the channel counts of a lookup tag.</summary>
    private const int ChannelsAt = 8;

    /// <summary>The offset of the grid size of a lut8 or lut16 tag.</summary>
    private const int GridAt = 10;

    /// <summary>The offset of the matrix of a lut8 or lut16 tag.</summary>
    private const int MatrixAt = 12;

    /// <summary>The number of matrix entries.</summary>
    private const int MatrixEntries = 9;

    /// <summary>The step between the diagonal entries of a 3x3 matrix.</summary>
    private const int DiagonalStep = 4;

    /// <summary>The size of the fixed part of a lut8 tag.</summary>
    private const int Lut8Header = 48;

    /// <summary>The size of the fixed part of a lut16 tag.</summary>
    private const int Lut16Header = 52;

    /// <summary>The offset of the input entry count of a lut16 tag.</summary>
    private const int Lut16EntriesAt = 48;

    /// <summary>The size of the fixed part of a lutAToB or lutBToA tag.</summary>
    private const int MultiProcessHeader = 32;

    /// <summary>The number of element offsets of a lutAToB or lutBToA tag.</summary>
    private const int ElementCount = 5;

    /// <summary>The size of the matrix element of a lutAToB or lutBToA tag.</summary>
    private const int MultiProcessMatrixSize = 48;

    /// <summary>The number of values in the matrix element of a lutAToB or lutBToA tag.</summary>
    private const int MultiProcessMatrixValues = 12;

    /// <summary>The size of the header of a lookup table element.</summary>
    private const int ClutHeader = 20;

    /// <summary>The offset of the precision of a lookup table element.</summary>
    private const int PrecisionAt = 16;

    /// <summary>The size of an XYZ tag.</summary>
    private const int XyzTagSize = 20;

    /// <summary>The size of the fixed part of a curve tag.</summary>
    private const int CurveHeader = 12;

    /// <summary>Parses a space separated list of numbers.</summary>
    /// <param name="text">The numbers.</param>
    /// <returns>The values.</returns>
    internal static float[] Floats(string text)
    {
        string[] parts = text.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        var values = new float[parts.Length];
        for (int i = 0; i < parts.Length; i++)
        {
            values[i] = float.Parse(parts[i], CultureInfo.InvariantCulture);
        }

        return values;
    }

    /// <summary>Parses a space separated list of numbers.</summary>
    /// <param name="text">The numbers.</param>
    /// <returns>The values.</returns>
    internal static double[] Doubles(string text) => Array.ConvertAll(Floats(text), static value => (double)value);

    /// <summary>Builds a profile.</summary>
    /// <param name="space">The data colour space.</param>
    /// <param name="pcs">The connection space.</param>
    /// <param name="major">The major version, 2 or 4.</param>
    /// <param name="tags">The tags.</param>
    /// <returns>The profile bytes.</returns>
    internal static byte[] Build(uint space, uint pcs, int major, params (uint Signature, byte[] Data)[] tags)
    {
        int tableEnd = HeaderSize + Word + (tags.Length * EntrySize);
        int size = tableEnd;
        foreach (var tag in tags)
        {
            size += Padded(tag.Data.Length);
        }

        var bytes = new byte[size];
        BinaryPrimitives.WriteUInt32BigEndian(bytes, (uint)size);
        bytes[VersionAt] = (byte)major;
        bytes[VersionAt + 1] = MinorVersion;
        BinaryPrimitives.WriteUInt32BigEndian(bytes.AsSpan(ClassAt), DisplayClass);
        BinaryPrimitives.WriteUInt32BigEndian(bytes.AsSpan(SpaceAt), space);
        BinaryPrimitives.WriteUInt32BigEndian(bytes.AsSpan(PcsAt), pcs);
        BinaryPrimitives.WriteUInt32BigEndian(bytes.AsSpan(SignatureAt), FileSignature);
        BinaryPrimitives.WriteUInt32BigEndian(bytes.AsSpan(IlluminantAt), IlluminantX);
        BinaryPrimitives.WriteUInt32BigEndian(bytes.AsSpan(IlluminantAt + Word), IlluminantY);
        BinaryPrimitives.WriteUInt32BigEndian(bytes.AsSpan(IlluminantAt + (Word * Half)), IlluminantZ);
        BinaryPrimitives.WriteUInt32BigEndian(bytes.AsSpan(HeaderSize), (uint)tags.Length);
        int offset = tableEnd;
        for (int i = 0; i < tags.Length; i++)
        {
            Span<byte> entry = bytes.AsSpan(HeaderSize + Word + (i * EntrySize), EntrySize);
            BinaryPrimitives.WriteUInt32BigEndian(entry, tags[i].Signature);
            BinaryPrimitives.WriteUInt32BigEndian(entry[Word..], (uint)offset);
            BinaryPrimitives.WriteUInt32BigEndian(entry[(Word * Half)..], (uint)tags[i].Data.Length);
            tags[i].Data.CopyTo(bytes, offset);
            offset += Padded(tags[i].Data.Length);
        }

        return bytes;
    }

    /// <summary>Builds an RGB matrix profile with the given colorants and one gamma for all channels.</summary>
    /// <param name="red">The XYZ of the red colorant.</param>
    /// <param name="green">The XYZ of the green colorant.</param>
    /// <param name="blue">The XYZ of the blue colorant.</param>
    /// <param name="gamma">The gamma.</param>
    /// <returns>The profile bytes.</returns>
    internal static byte[] RgbMatrix(float[] red, float[] green, float[] blue, double gamma) =>
        Build(Rgb, Xyz, VersionFour, (RXyz, XyzTag(red)), (GXyz, XyzTag(green)), (BXyz, XyzTag(blue)), (RTrc, GammaCurve(gamma)), (GTrc, GammaCurve(gamma)), (BTrc, GammaCurve(gamma)));

    /// <summary>Builds an XYZ tag.</summary>
    /// <param name="values">X, Y and Z.</param>
    /// <returns>The tag.</returns>
    internal static byte[] XyzTag(float[] values)
    {
        var data = new byte[XyzTagSize];
        BinaryPrimitives.WriteUInt32BigEndian(data, Xyz);
        for (int i = 0; i < values.Length; i++)
        {
            WriteFixed(data, ValueAt + (i * Word), values[i]);
        }

        return data;
    }

    /// <summary>Builds a curv tag with a single u8Fixed8 gamma.</summary>
    /// <param name="gamma">The gamma, a multiple of 1/256.</param>
    /// <returns>The tag.</returns>
    internal static byte[] GammaCurve(double gamma)
    {
        var data = new byte[GammaTagSize];
        BinaryPrimitives.WriteUInt32BigEndian(data, CurveType);
        BinaryPrimitives.WriteUInt32BigEndian(data.AsSpan(ValueAt), 1);
        BinaryPrimitives.WriteUInt16BigEndian(data.AsSpan(SamplesAt), (ushort)Math.Round(gamma * GammaScale));
        return data;
    }

    /// <summary>Builds a curv tag with a sample table.</summary>
    /// <param name="samples">The samples.</param>
    /// <returns>The tag.</returns>
    internal static byte[] SampledCurve(ushort[] samples)
    {
        var data = new byte[CurveHeader + (samples.Length * Half)];
        BinaryPrimitives.WriteUInt32BigEndian(data, CurveType);
        BinaryPrimitives.WriteUInt32BigEndian(data.AsSpan(ValueAt), (uint)samples.Length);
        for (int i = 0; i < samples.Length; i++)
        {
            BinaryPrimitives.WriteUInt16BigEndian(data.AsSpan(SamplesAt + (i * Half)), samples[i]);
        }

        return data;
    }

    /// <summary>Builds a para tag.</summary>
    /// <param name="function">The function number.</param>
    /// <param name="parameters">The parameters.</param>
    /// <returns>The tag.</returns>
    internal static byte[] ParametricCurve(int function, double[] parameters)
    {
        var data = new byte[CurveHeader + (parameters.Length * Word)];
        BinaryPrimitives.WriteUInt32BigEndian(data, ParametricType);
        BinaryPrimitives.WriteUInt16BigEndian(data.AsSpan(ValueAt), (ushort)function);
        for (int i = 0; i < parameters.Length; i++)
        {
            WriteFixed(data, SamplesAt + (i * Word), parameters[i]);
        }

        return data;
    }

    /// <summary>Builds a lut16 or lut8 tag with identity matrix.</summary>
    /// <param name="wide">Whether to build lut16.</param>
    /// <param name="inputs">The input channels.</param>
    /// <param name="outputs">The output channels.</param>
    /// <param name="grid">The grid points.</param>
    /// <param name="inputTable">The input curve samples of one channel, repeated for every channel.</param>
    /// <param name="clut">The table values, normalized to 0..1.</param>
    /// <param name="outputTable">The output curve samples of one channel, repeated for every channel.</param>
    /// <returns>The tag.</returns>
    internal static byte[] Lut(bool wide, int inputs, int outputs, int grid, double[] inputTable, double[] clut, double[] outputTable)
    {
        int width = wide ? Half : 1;
        int header = wide ? Lut16Header : Lut8Header;
        int size = header + (((inputs * inputTable.Length) + clut.Length + (outputs * outputTable.Length)) * width);
        var data = new byte[size];
        BinaryPrimitives.WriteUInt32BigEndian(data, wide ? Lut16Type : Lut8Type);
        data[ChannelsAt] = (byte)inputs;
        data[ChannelsAt + 1] = (byte)outputs;
        data[GridAt] = (byte)grid;
        for (int i = 0; i < MatrixEntries; i += DiagonalStep)
        {
            WriteFixed(data, MatrixAt + (i * Word), 1);
        }

        if (wide)
        {
            BinaryPrimitives.WriteUInt16BigEndian(data.AsSpan(Lut16EntriesAt), (ushort)inputTable.Length);
            BinaryPrimitives.WriteUInt16BigEndian(data.AsSpan(Lut16EntriesAt + Half), (ushort)outputTable.Length);
        }

        int position = header;
        for (int c = 0; c < inputs; c++)
        {
            position = WriteValues(data, position, inputTable, wide);
        }

        position = WriteValues(data, position, clut, wide);
        for (int c = 0; c < outputs; c++)
        {
            position = WriteValues(data, position, outputTable, wide);
        }

        return data;
    }

    /// <summary>Builds a lutAToB or lutBToA tag.</summary>
    /// <param name="toPcs">Whether the tag is lutAToB.</param>
    /// <param name="inputs">The input channels.</param>
    /// <param name="outputs">The output channels.</param>
    /// <param name="elements">The B curve set, the matrix of twelve values, the M curve set, the lookup table and the A curve set; null entries are absent.</param>
    /// <returns>The tag.</returns>
    internal static byte[] MultiProcess(bool toPcs, int inputs, int outputs, byte[]?[] elements)
    {
        var body = new List<byte>(new byte[MultiProcessHeader]);
        var offsets = new uint[ElementCount];
        for (int i = 0; i < ElementCount; i++)
        {
            offsets[i] = AddElement(body, elements[i]);
        }

        byte[] data = [.. body];
        BinaryPrimitives.WriteUInt32BigEndian(data, toPcs ? AToBType : BToAType);
        data[ChannelsAt] = (byte)inputs;
        data[ChannelsAt + 1] = (byte)outputs;
        for (int i = 0; i < offsets.Length; i++)
        {
            BinaryPrimitives.WriteUInt32BigEndian(data.AsSpan(MatrixAt + (i * Word)), offsets[i]);
        }

        return data;
    }

    /// <summary>Concatenates curve tags with four-byte padding.</summary>
    /// <param name="curves">The curve tags.</param>
    /// <returns>The curve set.</returns>
    internal static byte[] CurveSet(params byte[][] curves)
    {
        var result = new List<byte>();
        foreach (byte[] curve in curves)
        {
            result.AddRange(curve);
            while (result.Count % Word != 0)
            {
                result.Add(0);
            }
        }

        return [.. result];
    }

    /// <summary>Encodes a matrix element of twelve values.</summary>
    /// <param name="values">The twelve values.</param>
    /// <returns>The element bytes.</returns>
    internal static byte[] MatrixElement(double[] values)
    {
        var data = new byte[MultiProcessMatrixSize];
        for (int i = 0; i < MultiProcessMatrixValues; i++)
        {
            WriteFixed(data, i * Word, values[i]);
        }

        return data;
    }

    /// <summary>Encodes a lookup table element with sixteen-bit entries.</summary>
    /// <param name="grid">The grid points.</param>
    /// <param name="values">The normalized values.</param>
    /// <returns>The element bytes.</returns>
    internal static byte[] ClutElement(int[] grid, double[] values)
    {
        var data = new byte[ClutHeader + (values.Length * Half)];
        for (int i = 0; i < grid.Length; i++)
        {
            data[i] = (byte)grid[i];
        }

        data[PrecisionAt] = Half;
        _ = WriteValues(data, ClutHeader, values, wide: true);
        return data;
    }

    /// <summary>Builds the identity lookup table of three channels.</summary>
    /// <param name="grid">The grid points.</param>
    /// <returns>The normalized table.</returns>
    internal static double[] IdentityClut(int grid)
    {
        var table = new double[grid * grid * grid * Channels];
        int index = 0;
        for (int a = 0; a < grid; a++)
        {
            for (int b = 0; b < grid; b++)
            {
                for (int c = 0; c < grid; c++)
                {
                    table[index] = a / (double)(grid - 1);
                    table[index + 1] = b / (double)(grid - 1);
                    table[index + Half] = c / (double)(grid - 1);
                    index += Channels;
                }
            }
        }

        return table;
    }

    /// <summary>Builds the gray profile with gamma 2.5 used by the bitmap conversion tests.</summary>
    /// <returns>The profile bytes.</returns>
    internal static byte[] StandardGray() => Build(Gray, Xyz, VersionTwo, (KTrc, GammaCurve(StandardGamma)));

    /// <summary>Builds an RGB matrix profile with the sRGB D50 colorants and gamma 2.5.</summary>
    /// <returns>The profile bytes.</returns>
    internal static byte[] StandardMatrix() => RgbMatrix(Floats(RedColorant), Floats(GreenColorant), Floats(BlueColorant), StandardGamma);

    /// <summary>Builds an RGB lookup table profile whose table is the linear matrix of <see cref="StandardMatrix"/>.</summary>
    /// <returns>The profile bytes.</returns>
    internal static byte[] StandardLut()
    {
        const double XyzScale = 65_535.0 / 32_768.0;
        float[][] colorants = [Floats(RedColorant), Floats(GreenColorant), Floats(BlueColorant)];
        double[] table = new double[TwoPoints * TwoPoints * TwoPoints * Channels];
        for (int corner = 0; corner < table.Length / Channels; corner++)
        {
            for (int channel = 0; channel < Channels; channel++)
            {
                double value = 0;
                for (int input = 0; input < Channels; input++)
                {
                    value += ((corner >> (Channels - 1 - input)) & 1) * colorants[input][channel];
                }

                table[(corner * Channels) + channel] = value / XyzScale;
            }
        }

        double[] ramp = Doubles("0 1");
        return Build(Rgb, Xyz, VersionTwo, (A2B0, Lut(wide: true, Channels, Channels, TwoPoints, ramp, table, ramp)));
    }

    /// <summary>Rounds a length up to a multiple of four.</summary>
    /// <param name="length">The length.</param>
    /// <returns>The padded length.</returns>
    private static int Padded(int length) => (length + Word - 1) / Word * Word;

    /// <summary>Writes an s15Fixed16 number.</summary>
    /// <param name="data">The destination.</param>
    /// <param name="offset">The offset.</param>
    /// <param name="value">The value.</param>
    private static void WriteFixed(byte[] data, int offset, double value) => BinaryPrimitives.WriteInt32BigEndian(data.AsSpan(offset), (int)Math.Round(value * FixedScale));

    /// <summary>Appends an element at a four-byte boundary.</summary>
    /// <param name="body">The tag so far.</param>
    /// <param name="element">The element, or null.</param>
    /// <returns>The element offset, or zero.</returns>
    private static uint AddElement(List<byte> body, byte[]? element)
    {
        if (element is null)
        {
            return 0;
        }

        while (body.Count % Word != 0)
        {
            body.Add(0);
        }

        uint offset = (uint)body.Count;
        body.AddRange(element);
        return offset;
    }

    /// <summary>Writes normalized values as sixteen- or eight-bit entries.</summary>
    /// <param name="data">The destination.</param>
    /// <param name="position">The first offset.</param>
    /// <param name="values">The values.</param>
    /// <param name="wide">Whether entries are sixteen bit.</param>
    /// <returns>The offset after the last entry.</returns>
    private static int WriteValues(byte[] data, int position, double[] values, bool wide)
    {
        foreach (double value in values)
        {
            if (wide)
            {
                BinaryPrimitives.WriteUInt16BigEndian(data.AsSpan(position), (ushort)Math.Round(value * Sixteen));
                position += Half;
            }
            else
            {
                data[position] = (byte)Math.Round(value * Eight);
                position++;
            }
        }

        return position;
    }
}
