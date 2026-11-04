// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Buffers.Binary;
using System.Collections.Generic;

namespace System.Windows.Media;

/// <summary>
/// A managed ICC v2 RGB matrix/TRC transform to sRGB. The profile colorants are
/// D50 PCS XYZ columns; the fixed destination matrix includes Bradford D50 to
/// D65 adaptation. Sampled curves are linearly interpolated and calculations
/// use doubles, with the final normalized sRGB channels rounded to floats.
/// This is relative colorimetric conversion with clipping, not a full color
/// management system: LUT transforms, other rendering intents, black-point
/// compensation, and ICC v4 parametric curves are not supported.
/// For compatibility with WPF and existing v2 profiles, bytes 84–99 may contain
/// a v4-style profile ID even though they are reserved in the v2 specification.
/// Ignored tag payloads may overlap; consumed matrix and curve payloads may
/// share an exact range but must not otherwise overlap.
/// </summary>
internal sealed class IccMatrixProfile
{
    /// <summary>The maximum accepted profile size, in bytes.</summary>
    private const int MaximumProfileBytes = 16 * 1024 * 1024;

    /// <summary>The maximum accepted number of tag table entries.</summary>
    private const uint MaximumTagCount = 4096;

    /// <summary>The maximum number of samples in one tone curve.</summary>
    private const uint MaximumCurveSamples = 65_536;

    /// <summary>The size of the header and tag count field.</summary>
    private const int TagTableOffset = 132;

    /// <summary>The size of a tag table entry.</summary>
    private const int TagEntrySize = 12;

    /// <summary>The size of an ICC tag type header.</summary>
    private const int TagHeaderSize = 8;

    /// <summary>The start of reserved bytes after the tolerated profile-ID extension.</summary>
    private const int ReservedHeaderOffset = 100;

    /// <summary>The end of the ICC header.</summary>
    private const int HeaderSize = 128;

    /// <summary>The header illuminant's D50 X value in s15Fixed16 format.</summary>
    private const uint D50X = 0x0000F6D6;

    /// <summary>The header illuminant's D50 Y value in s15Fixed16 format.</summary>
    private const uint D50Y = 0x00010000;

    /// <summary>The header illuminant's D50 Z value in s15Fixed16 format.</summary>
    private const uint D50Z = 0x0000D32D;

    /// <summary>The RGB color space signature.</summary>
    private const uint RgbSignature = 0x52474220;

    /// <summary>The XYZ color space and tag type signature.</summary>
    private const uint XyzSignature = 0x58595A20;

    /// <summary>The curve tag type signature.</summary>
    private const uint CurveSignature = 0x63757276;

    /// <summary>The red colorant tag signature.</summary>
    private const uint RedXyz = 0x7258595A;

    /// <summary>The green colorant tag signature.</summary>
    private const uint GreenXyz = 0x6758595A;

    /// <summary>The blue colorant tag signature.</summary>
    private const uint BlueXyz = 0x6258595A;

    /// <summary>The red tone curve tag signature.</summary>
    private const uint RedTrc = 0x72545243;

    /// <summary>The green tone curve tag signature.</summary>
    private const uint GreenTrc = 0x67545243;

    /// <summary>The blue tone curve tag signature.</summary>
    private const uint BlueTrc = 0x62545243;

    /// <summary>The red colorant.</summary>
    private readonly Xyz _red;

    /// <summary>The green colorant.</summary>
    private readonly Xyz _green;

    /// <summary>The blue colorant.</summary>
    private readonly Xyz _blue;

    /// <summary>The red tone curve.</summary>
    private readonly Curve _redCurve;

    /// <summary>The green tone curve.</summary>
    private readonly Curve _greenCurve;

    /// <summary>The blue tone curve.</summary>
    private readonly Curve _blueCurve;

    /// <summary>Initializes a new instance of the <see cref="IccMatrixProfile"/> class.</summary>
    /// <param name="red">The red colorant.</param>
    /// <param name="green">The green colorant.</param>
    /// <param name="blue">The blue colorant.</param>
    /// <param name="redCurve">The red tone curve.</param>
    /// <param name="greenCurve">The green tone curve.</param>
    /// <param name="blueCurve">The blue tone curve.</param>
    private IccMatrixProfile(Xyz red, Xyz green, Xyz blue, Curve redCurve, Curve greenCurve, Curve blueCurve)
    {
        _red = red;
        _green = green;
        _blue = blue;
        _redCurve = redCurve;
        _greenCurve = greenCurve;
        _blueCurve = blueCurve;
    }

    /// <summary>Reads a complete ICC profile and validates the tag table and supported transform.</summary>
    /// <param name="data">The profile bytes.</param>
    /// <returns>The parsed transform.</returns>
    /// <exception cref="FormatException">The profile is malformed.</exception>
    /// <exception cref="NotSupportedException">The profile uses an unsupported transform.</exception>
    internal static IccMatrixProfile Parse(ReadOnlySpan<byte> data)
    {
        data = ValidateHeader(data);
        ValidateTagTable(data);
        return new(
            ReadXyz(FindTag(data, RedXyz)),
            ReadXyz(FindTag(data, GreenXyz)),
            ReadXyz(FindTag(data, BlueXyz)),
            ReadCurve(FindTag(data, RedTrc)),
            ReadCurve(FindTag(data, GreenTrc)),
            ReadCurve(FindTag(data, BlueTrc)));
    }

    /// <summary>Converts normalized device RGB values to clipped, normalized sRGB values.</summary>
    /// <param name="r">The red channel.</param>
    /// <param name="g">The green channel.</param>
    /// <param name="b">The blue channel.</param>
    /// <returns>The converted sRGB channels.</returns>
    internal (float R, float G, float B) ConvertToSrgb(float r, float g, float b)
    {
        if (!float.IsFinite(r) || !float.IsFinite(g) || !float.IsFinite(b))
        {
            throw new ArgumentOutOfRangeException(nameof(r), "Color channels must be finite.");
        }

        const double rx = 3.1338561;
        const double ry = 1.6168667;
        const double rz = 0.4906146;
        const double gx = -0.9787684;
        const double gy = 1.9161415;
        const double gz = 0.0334540;
        const double bx = 0.0719453;
        const double by = 0.2289914;
        const double bz = 1.4052427;
        double red = _redCurve.Evaluate(Math.Clamp(r, 0, 1));
        double green = _greenCurve.Evaluate(Math.Clamp(g, 0, 1));
        double blue = _blueCurve.Evaluate(Math.Clamp(b, 0, 1));
        double x = (_red.X * red) + (_green.X * green) + (_blue.X * blue);
        double y = (_red.Y * red) + (_green.Y * green) + (_blue.Y * blue);
        double z = (_red.Z * red) + (_green.Z * green) + (_blue.Z * blue);
        return (
            EncodeSrgb((rx * x) - (ry * y) - (rz * z)),
            EncodeSrgb((gx * x) + (gy * y) + (gz * z)),
            EncodeSrgb((bx * x) - (by * y) + (bz * z)));
    }

    /// <summary>Validates the ICC header and returns its declared profile span.</summary>
    /// <param name="data">The supplied bytes.</param>
    /// <returns>The span covered by the declared profile size.</returns>
    private static ReadOnlySpan<byte> ValidateHeader(ReadOnlySpan<byte> data)
    {
        const int signatureOffset = 36;
        const int versionOffset = 8;
        const byte supportedVersion = 2;
        if (data.Length < TagTableOffset)
        {
            throw InvalidProfile();
        }

        uint length = ReadUInt32(data, 0);
        if (length is < TagTableOffset or > MaximumProfileBytes || length > data.Length || ReadUInt32(data, signatureOffset) != 0x61637370)
        {
            throw InvalidProfile();
        }

        data = data[..(int)length];
        if (data[versionOffset] != supportedVersion)
        {
            throw new NotSupportedException("Only ICC version 2 profiles are supported.");
        }

        ValidateHeaderFields(data);
        return data;
    }

    /// <summary>Validates supported color spaces and fixed header fields.</summary>
    /// <param name="data">The declared profile bytes.</param>
    private static void ValidateHeaderFields(ReadOnlySpan<byte> data)
    {
        const int classOffset = 12;
        const int colorSpaceOffset = 16;
        const int pcsOffset = 20;
        const int intentOffset = 64;
        const int maximumIntent = 3;
        uint profileClass = ReadUInt32(data, classOffset);
        if (!IsSupportedClass(profileClass))
        {
            throw new NotSupportedException("Only ICC input, display, output, and color-space profiles are supported.");
        }

        if (ReadUInt32(data, colorSpaceOffset) != RgbSignature || ReadUInt32(data, pcsOffset) != XyzSignature)
        {
            throw new NotSupportedException("Only RGB profiles with an XYZ connection space are supported.");
        }

        if (ReadUInt32(data, intentOffset) > maximumIntent || !HasD50Illuminant(data))
        {
            throw InvalidProfile();
        }

        for (int i = ReservedHeaderOffset; i < HeaderSize; i++)
        {
            if (data[i] != 0)
            {
                throw InvalidProfile();
            }
        }
    }

    /// <summary>Identifies a supported ICC profile class.</summary>
    /// <param name="profileClass">The profile class signature.</param>
    /// <returns>Whether the class can contain a supported transform.</returns>
    private static bool IsSupportedClass(uint profileClass) => profileClass is 0x73636E72 or 0x6D6E7472 or 0x70727472 or 0x73706163;

    /// <summary>Checks the required D50 profile connection space illuminant.</summary>
    /// <param name="data">The profile header.</param>
    /// <returns>Whether the illuminant matches D50.</returns>
    private static bool HasD50Illuminant(ReadOnlySpan<byte> data)
    {
        const int illuminantXOffset = 68;
        const int illuminantYOffset = 72;
        const int illuminantZOffset = 76;
        return ReadUInt32(data, illuminantXOffset) == D50X && ReadUInt32(data, illuminantYOffset) == D50Y && ReadUInt32(data, illuminantZOffset) == D50Z;
    }

    /// <summary>Validates tag entry bounds, signatures, and consumed payload ranges.</summary>
    /// <param name="data">The declared profile bytes.</param>
    private static void ValidateTagTable(ReadOnlySpan<byte> data)
    {
        const int offsetField = 4;
        const int sizeField = 8;
        const uint alignmentMask = 3;
        uint count = ReadUInt32(data, HeaderSize);
        if (count > MaximumTagCount || count > (uint)((data.Length - TagTableOffset) / TagEntrySize))
        {
            throw InvalidProfile();
        }

        int tableEnd = TagTableOffset + ((int)count * TagEntrySize);
        var signatures = new HashSet<uint>();
        var ranges = new List<(uint Offset, uint Size)>();
        for (int i = 0; i < count; i++)
        {
            int entry = TagTableOffset + (i * TagEntrySize);
            uint signature = ReadUInt32(data, entry);
            uint offset = ReadUInt32(data, entry + offsetField);
            uint size = ReadUInt32(data, entry + sizeField);
            if (!signatures.Add(signature) || offset < tableEnd || (offset & alignmentMask) != 0 ||
                size < TagHeaderSize || offset > data.Length || size > data.Length - offset)
            {
                throw InvalidProfile();
            }

            ValidateTagRange(signature, offset, size, ranges);
        }
    }

    /// <summary>Rejects lookup transforms and partial overlap of consumed tags.</summary>
    /// <param name="signature">The tag signature.</param>
    /// <param name="offset">The tag payload offset.</param>
    /// <param name="size">The tag payload size.</param>
    /// <param name="ranges">Previously accepted consumed payload ranges.</param>
    private static void ValidateTagRange(uint signature, uint offset, uint size, List<(uint Offset, uint Size)> ranges)
    {
        if (IsLookupTag(signature))
        {
            throw new NotSupportedException("ICC lookup-table transforms are not supported.");
        }

        if (!IsConsumedTag(signature))
        {
            return;
        }

        foreach (var range in ranges)
        {
            if ((offset != range.Offset || size != range.Size) && offset < range.Offset + range.Size && range.Offset < offset + size)
            {
                throw InvalidProfile();
            }
        }

        ranges.Add((offset, size));
    }

    /// <summary>Identifies a lookup-table transform tag.</summary>
    /// <param name="signature">The tag signature.</param>
    /// <returns>Whether the tag identifies a lookup transform.</returns>
    private static bool IsLookupTag(uint signature) => signature is 0x41324230 or 0x41324231 or 0x41324232 or 0x44324230 or 0x44324231 or 0x44324232 or 0x44324233;

    /// <summary>Identifies a tag consumed by the matrix transform.</summary>
    /// <param name="signature">The tag signature.</param>
    /// <returns>Whether the tag is consumed.</returns>
    private static bool IsConsumedTag(uint signature) => signature is RedXyz or GreenXyz or BlueXyz or RedTrc or GreenTrc or BlueTrc;

    /// <summary>Finds the payload of a required tag in a validated tag table.</summary>
    /// <param name="data">The declared profile bytes.</param>
    /// <param name="signature">The required tag signature.</param>
    /// <returns>The tag payload.</returns>
    private static ReadOnlySpan<byte> FindTag(ReadOnlySpan<byte> data, uint signature)
    {
        const int offsetField = 4;
        const int sizeField = 8;
        uint count = ReadUInt32(data, HeaderSize);
        for (int i = 0; i < count; i++)
        {
            int entry = TagTableOffset + (i * TagEntrySize);
            if (ReadUInt32(data, entry) == signature)
            {
                return data.Slice((int)ReadUInt32(data, entry + offsetField), (int)ReadUInt32(data, entry + sizeField));
            }
        }

        throw new NotSupportedException("The profile does not contain all RGB matrix and tone-curve tags.");
    }

    /// <summary>Clips and encodes a linear sRGB channel.</summary>
    /// <param name="value">The linear channel value.</param>
    /// <returns>The encoded channel.</returns>
    private static float EncodeSrgb(double value)
    {
        const double threshold = 0.0031308;
        const double slope = 12.92;
        const double scale = 1.055;
        const double exponent = 2.4;
        const double offset = 0.055;
        value = Math.Clamp(value, 0, 1);
        return (float)(value <= threshold ? slope * value : (scale * Math.Pow(value, 1.0 / exponent)) - offset);
    }

    /// <summary>Reads a single XYZ colorant tag.</summary>
    /// <param name="tag">The tag payload.</param>
    /// <returns>The decoded colorant.</returns>
    private static Xyz ReadXyz(ReadOnlySpan<byte> tag)
    {
        const int xyzTagSize = 20;
        const int reservedOffset = 4;
        const int firstComponentOffset = 8;
        const int secondComponentOffset = 12;
        const int thirdComponentOffset = 16;
        if (tag.Length != xyzTagSize || ReadUInt32(tag, 0) != XyzSignature || ReadUInt32(tag, reservedOffset) != 0)
        {
            throw InvalidProfile();
        }

        return new(ReadFixed(tag, firstComponentOffset), ReadFixed(tag, secondComponentOffset), ReadFixed(tag, thirdComponentOffset));
    }

    /// <summary>Reads an identity, gamma, or sampled tone curve.</summary>
    /// <param name="tag">The tag payload.</param>
    /// <returns>The decoded curve.</returns>
    private static Curve ReadCurve(ReadOnlySpan<byte> tag)
    {
        const int curveDataOffset = 12;
        const int reservedOffset = 4;
        const int countOffset = 8;
        const int sampleSize = 2;
        const double gammaScale = 256.0;
        if (tag.Length < curveDataOffset || ReadUInt32(tag, reservedOffset) != 0)
        {
            throw InvalidProfile();
        }

        if (ReadUInt32(tag, 0) != CurveSignature)
        {
            throw new NotSupportedException("Only ICC curveType tone curves are supported.");
        }

        uint count = ReadUInt32(tag, countOffset);
        if (count > MaximumCurveSamples || (long)tag.Length != curveDataOffset + ((long)sampleSize * count))
        {
            throw InvalidProfile();
        }

        if (count == 0)
        {
            return new(1, null);
        }

        if (count == 1)
        {
            double gamma = BinaryPrimitives.ReadUInt16BigEndian(tag[curveDataOffset..]) / gammaScale;
            return gamma > 0 ? new Curve(gamma, null) : throw InvalidProfile();
        }

        var samples = new ushort[(int)count];
        for (int i = 0; i < samples.Length; i++)
        {
            samples[i] = BinaryPrimitives.ReadUInt16BigEndian(tag[(curveDataOffset + (i * sampleSize))..]);
        }

        return new(0, samples);
    }

    /// <summary>Reads a big-endian unsigned 32-bit integer.</summary>
    /// <param name="data">The bytes to read.</param>
    /// <param name="offset">The byte offset.</param>
    /// <returns>The decoded value.</returns>
    private static uint ReadUInt32(ReadOnlySpan<byte> data, int offset) => BinaryPrimitives.ReadUInt32BigEndian(data[offset..]);

    /// <summary>Reads an ICC signed 16.16 fixed-point value.</summary>
    /// <param name="data">The bytes to read.</param>
    /// <param name="offset">The byte offset.</param>
    /// <returns>The decoded value.</returns>
    private static double ReadFixed(ReadOnlySpan<byte> data, int offset) => (double)BinaryPrimitives.ReadInt32BigEndian(data[offset..]) / MaximumCurveSamples;

    /// <summary>Creates the exception for malformed profile data.</summary>
    /// <returns>The format exception.</returns>
    private static FormatException InvalidProfile() => new("The ICC profile is malformed.");

    /// <summary>Represents an XYZ colorant.</summary>
    /// <param name="X">The X component.</param>
    /// <param name="Y">The Y component.</param>
    /// <param name="Z">The Z component.</param>
    private readonly record struct Xyz(double X, double Y, double Z);

    /// <summary>Represents an ICC identity, gamma, or sampled tone curve.</summary>
    /// <param name="gamma">The gamma exponent when no samples are present.</param>
    /// <param name="samples">The optional sampled curve.</param>
    private sealed class Curve(double gamma, ushort[]? samples)
    {
        /// <summary>Evaluates the curve at a normalized channel value.</summary>
        /// <param name="value">The normalized input.</param>
        /// <returns>The linearized channel value.</returns>
        internal double Evaluate(double value)
        {
            if (samples is null)
            {
                return Math.Pow(value, gamma);
            }

            double position = value * (samples.Length - 1);
            int lower = (int)position;
            int upper = Math.Min(lower + 1, samples.Length - 1);
            return (samples[lower] + ((samples[upper] - samples[lower]) * (position - lower))) / ushort.MaxValue;
        }
    }
}
