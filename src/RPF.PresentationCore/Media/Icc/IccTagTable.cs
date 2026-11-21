// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Buffers.Binary;

namespace System.Windows.Media;

/// <summary>A bounds-checked view of the header and tag table of an ICC profile.</summary>
internal sealed class IccTagTable
{
    /// <summary>The largest accepted profile, in bytes.</summary>
    private const int MaximumProfileBytes = 16 * 1024 * 1024;

    /// <summary>The largest accepted number of tags.</summary>
    private const uint MaximumTagCount = 4096;

    /// <summary>The size of the header.</summary>
    private const int HeaderSize = 128;

    /// <summary>The size of the header and the tag count.</summary>
    private const int TableOffset = 132;

    /// <summary>The size of a tag table entry.</summary>
    private const int EntrySize = 12;

    /// <summary>The smallest tag, which holds a type signature and four reserved bytes.</summary>
    private const int MinimumTagSize = 8;

    /// <summary>The number of values kept for every tag: signature, offset and size.</summary>
    private const int TagFields = 3;

    /// <summary>The offset of the offset field of a tag table entry.</summary>
    private const int OffsetField = 4;

    /// <summary>The offset of the size field of a tag table entry.</summary>
    private const int SizeField = 8;

    /// <summary>The offset of the version major number.</summary>
    private const int VersionOffset = 8;

    /// <summary>The ICC major version 2.</summary>
    private const int VersionTwo = 2;

    /// <summary>The ICC major version 4.</summary>
    private const int VersionFour = 4;

    /// <summary>The offset of the profile class.</summary>
    private const int ClassOffset = 12;

    /// <summary>The offset of the data colour space.</summary>
    private const int SpaceOffset = 16;

    /// <summary>The offset of the connection space.</summary>
    private const int PcsOffset = 20;

    /// <summary>The offset of the file signature.</summary>
    private const int SignatureOffset = 36;

    /// <summary>The file signature, acsp.</summary>
    private const uint FileSignature = 0x61637370;

    /// <summary>The scanner profile class.</summary>
    private const uint ScannerClass = 0x73636E72;

    /// <summary>The display profile class.</summary>
    private const uint DisplayClass = 0x6D6E7472;

    /// <summary>The printer profile class.</summary>
    private const uint PrinterClass = 0x70727472;

    /// <summary>The colour space conversion profile class.</summary>
    private const uint SpaceClass = 0x73706163;

    /// <summary>The XYZ signature.</summary>
    private const uint XyzSignature = 0x58595A20;

    /// <summary>The Lab signature.</summary>
    private const uint LabSignature = 0x4C616220;

    /// <summary>The GRAY signature.</summary>
    private const uint GraySignature = 0x47524159;

    /// <summary>The RGB signature.</summary>
    private const uint RgbSignature = 0x52474220;

    /// <summary>The CMYK signature.</summary>
    private const uint CmykSignature = 0x434D594B;

    /// <summary>The profile bytes up to the declared length.</summary>
    private readonly byte[] _data;

    /// <summary>The signature, offset and size of every tag.</summary>
    private readonly uint[] _tags;

    /// <summary>Initializes a new instance of the <see cref="IccTagTable"/> class.</summary>
    /// <param name="data">The profile bytes.</param>
    /// <param name="tags">The tag entries.</param>
    private IccTagTable(byte[] data, uint[] tags)
    {
        _data = data;
        _tags = tags;
        Space = ReadUInt32(data, SpaceOffset) switch
        {
            GraySignature => IccColorSpace.Gray,
            RgbSignature => IccColorSpace.Rgb,
            CmykSignature => IccColorSpace.Cmyk,
            _ => throw new NotSupportedException("Only GRAY, RGB and CMYK ICC profiles are supported."),
        };
        PcsIsLab = ReadUInt32(data, PcsOffset) switch
        {
            XyzSignature => false,
            LabSignature => true,
            _ => throw new NotSupportedException("Only XYZ and Lab connection spaces are supported."),
        };
    }

    /// <summary>Gets the data colour space.</summary>
    internal IccColorSpace Space { get; }

    /// <summary>Gets a value indicating whether the connection space is Lab rather than XYZ.</summary>
    internal bool PcsIsLab { get; }

    /// <summary>Validates the header and the tag table of a profile.</summary>
    /// <param name="data">The profile bytes.</param>
    /// <returns>The table.</returns>
    /// <exception cref="FormatException">The profile is malformed.</exception>
    /// <exception cref="NotSupportedException">The profile version, class or colour spaces are not supported.</exception>
    internal static IccTagTable Parse(byte[] data)
    {
        ArgumentNullException.ThrowIfNull(data);
        if (data.Length < TableOffset)
        {
            throw new FormatException("The ICC profile is truncated.");
        }

        uint length = ReadUInt32(data, 0);
        bool valid = length is >= TableOffset and <= MaximumProfileBytes && length <= data.Length && ReadUInt32(data, SignatureOffset) == FileSignature;
        if (!valid)
        {
            throw new FormatException("The ICC profile header is malformed.");
        }

        RequireSupportedVersionAndClass(data);
        return new(data, ReadTags(data, (int)length));
    }

    /// <summary>Gets the payload of a tag.</summary>
    /// <param name="signature">The tag signature.</param>
    /// <returns>The payload, or an empty span when the tag is absent.</returns>
    internal ReadOnlySpan<byte> Find(uint signature)
    {
        for (int i = 0; i < _tags.Length; i += TagFields)
        {
            if (_tags[i] == signature)
            {
                return _data.AsSpan((int)_tags[i + 1], (int)_tags[i + (TagFields - 1)]);
            }
        }

        return default;
    }

    /// <summary>Rejects profile versions and classes the module does not convert.</summary>
    /// <param name="data">The profile bytes.</param>
    private static void RequireSupportedVersionAndClass(byte[] data)
    {
        if (data[VersionOffset] is not (VersionTwo or VersionFour))
        {
            throw new NotSupportedException("Only ICC version 2 and 4 profiles are supported.");
        }

        if (ReadUInt32(data, ClassOffset) is ScannerClass or DisplayClass or PrinterClass or SpaceClass)
        {
            return;
        }

        throw new NotSupportedException("Only input, display, output and colour-space ICC profiles are supported.");
    }

    /// <summary>Reads and checks the tag entries.</summary>
    /// <param name="data">The profile bytes.</param>
    /// <param name="length">The declared profile length.</param>
    /// <returns>Signature, offset and size of every tag.</returns>
    private static uint[] ReadTags(byte[] data, int length)
    {
        uint count = ReadUInt32(data, HeaderSize);
        if (count > MaximumTagCount || count > (uint)((length - TableOffset) / EntrySize))
        {
            throw new FormatException("The ICC tag table does not fit in the profile.");
        }

        var tags = new uint[count * TagFields];
        for (int i = 0; i < count; i++)
        {
            int entry = TableOffset + (i * EntrySize);
            uint offset = ReadUInt32(data, entry + OffsetField);
            uint size = ReadUInt32(data, entry + SizeField);
            if (size < MinimumTagSize || offset > length || size > length - offset)
            {
                throw new FormatException("An ICC tag lies outside the profile.");
            }

            tags[i * TagFields] = ReadUInt32(data, entry);
            tags[(i * TagFields) + 1] = offset;
            tags[(i * TagFields) + (TagFields - 1)] = size;
        }

        return tags;
    }

    /// <summary>Reads a big-endian word.</summary>
    /// <param name="data">The bytes.</param>
    /// <param name="offset">The offset.</param>
    /// <returns>The value.</returns>
    private static uint ReadUInt32(byte[] data, int offset) => BinaryPrimitives.ReadUInt32BigEndian(data.AsSpan(offset));
}
