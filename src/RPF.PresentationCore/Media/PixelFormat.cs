// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v10.0.13, licensed by the .NET Foundation under the MIT license.
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Diagnostics.CodeAnalysis;

namespace System.Windows.Media;

#nullable disable annotations

/// <summary>Describes the storage of color channels in a pixel.</summary>
[TypeConverter(typeof(PixelFormatConverter))]
[Serializable]
public struct PixelFormat : IEquatable<PixelFormat>
{
    /// <summary>A named pixel storage constant.</summary>
    private const int ChannelValue6FDDC324 = 0x6fddc324;

    /// <summary>A named pixel storage constant.</summary>
    private const int ChannelValue4E03 = 0x4e03;

    /// <summary>A named pixel storage constant.</summary>
    private const int ChannelValue4BFE = 0x4bfe;

    /// <summary>A named pixel storage constant.</summary>
    private const int ChannelValueB1 = 0xb1;

    /// <summary>A named pixel storage constant.</summary>
    private const int ChannelValue85 = 0x85;

    /// <summary>A named pixel storage constant.</summary>
    private const int ChannelValue3D = 0x3d;

    /// <summary>A named pixel storage constant.</summary>
    private const int ChannelValue77 = 0x77;

    /// <summary>A named pixel storage constant.</summary>
    private const int ChannelValue76 = 0x76;

    /// <summary>A named pixel storage constant.</summary>
    private const int ChannelValue8D = 0x8d;

    /// <summary>A named pixel storage constant.</summary>
    private const int ChannelValueC9 = 0xc9;

    /// <summary>A pixel channel or storage bit width.</summary>
    private const int BitCount2 = 2;

    /// <summary>A pixel channel or storage bit width.</summary>
    private const int BitCount4 = 4;

    /// <summary>A pixel channel or storage bit width.</summary>
    private const int BitCount5 = 5;

    /// <summary>A pixel channel or storage bit width.</summary>
    private const int BitCount6 = 6;

    /// <summary>A pixel channel or storage bit width.</summary>
    private const int BitCount8 = 8;

    /// <summary>A pixel channel or storage bit width.</summary>
    private const int BitCount10 = 10;

    /// <summary>A pixel channel or storage bit width.</summary>
    private const int BitCount16 = 16;

    /// <summary>A pixel channel or storage bit width.</summary>
    private const int BitCount24 = 24;

    /// <summary>A pixel channel or storage bit width.</summary>
    private const int BitCount32 = 32;

    /// <summary>A pixel channel or storage bit width.</summary>
    private const int BitCount48 = 48;

    /// <summary>A pixel channel or storage bit width.</summary>
    private const int BitCount64 = 64;

    /// <summary>A pixel channel or storage bit width.</summary>
    private const int BitCount128 = 128;

    /// <summary>The built-in format table size.</summary>
    private const int FormatCount = 29;

    /// <summary>The rounding adjustment for whole-byte storage.</summary>
    private const int ByteRounding = 7;

    /// <summary>Stores immutable bit widths indexed by built-in identity.</summary>
    private static readonly int[] StorageBits = CreateStorageBits();

    /// <summary>Stores private immutable channel masks.</summary>
    private static readonly PixelFormatChannelMask[][] MaskTable = CreateMaskTable();

    /// <summary>The zero-based built-in WIC format identifier.</summary>
    private readonly PixelFormatId _format;

    /// <summary>The identity retained for value equality, including an uninitialized value.</summary>
    private readonly Guid _guidFormat;

    /// <summary>Initializes a new instance of the <see cref="PixelFormat"/> struct.</summary>
    /// <param name="format">The built-in WIC format identifier.</param>
    internal PixelFormat(PixelFormatId format)
    {
        _format = format;
        _guidFormat = new(
            ChannelValue6FDDC324,
            ChannelValue4E03,
            ChannelValue4BFE,
            ChannelValueB1,
            ChannelValue85,
            ChannelValue3D,
            ChannelValue77,
            ChannelValue76,
            ChannelValue8D,
            ChannelValueC9,
            (byte)format);
    }

    /// <summary>Initializes a new instance of the <see cref="PixelFormat"/> struct from a built-in name.</summary>
    /// <param name="pixelFormatString">The exact, case-insensitive built-in name.</param>
    internal PixelFormat(string pixelFormatString)
    {
        ArgumentNullException.ThrowIfNull(pixelFormatString);
        if (string.Equals(pixelFormatString, "Extended", StringComparison.OrdinalIgnoreCase))
        {
            throw new ArgumentException("'Extended' is not a valid pixel format.", "format");
        }

        foreach (var format in BuiltInFormats)
        {
            PixelFormat candidate = new(format);
            if (string.Equals(candidate.ToString(), pixelFormatString, StringComparison.OrdinalIgnoreCase))
            {
                this = candidate;
                return;
            }
        }

        throw new ArgumentException($"'{pixelFormatString}' is not a valid pixel format.", nameof(pixelFormatString));
    }

    /// <summary>Gets the number of storage bits per pixel.</summary>
    [SuppressMessage("Style", "SST1460", Justification = "The WPF BitsPerPixel getter is not readonly in metadata.")]
    public int BitsPerPixel
    {
        get
        {
            var bits = StorageBits[(int)_format];
            return bits == 0 ? throw CreateComponentNotFoundException() : bits;
        }
    }

    /// <summary>Gets fresh read-only masks in pixel storage order.</summary>
    public readonly IList<PixelFormatChannelMask> Masks => new ReadOnlyCollection<PixelFormatChannelMask>(MaskTable[(int)_format] ?? throw CreateComponentNotFoundException());

    /// <summary>Gets the built-in format identifier used by the managed conversion code.</summary>
    internal readonly PixelFormatId Id => _format;

    /// <summary>Gets the supported built-in identifiers.</summary>
    private static ReadOnlySpan<PixelFormatId> BuiltInFormats => [PixelFormatId.Default, PixelFormatId.Indexed1, PixelFormatId.Indexed2, PixelFormatId.Indexed4, PixelFormatId.Indexed8,
        PixelFormatId.BlackWhite, PixelFormatId.Gray2, PixelFormatId.Gray4, PixelFormatId.Gray8, PixelFormatId.Bgr555, PixelFormatId.Bgr565, PixelFormatId.Gray16, PixelFormatId.Bgr24,
        PixelFormatId.Rgb24, PixelFormatId.Bgr32, PixelFormatId.Bgra32, PixelFormatId.Pbgra32, PixelFormatId.Gray32Float, PixelFormatId.Bgr101010, PixelFormatId.Rgb48,
        PixelFormatId.Rgba64, PixelFormatId.Prgba64, PixelFormatId.Rgba128Float, PixelFormatId.Prgba128Float, PixelFormatId.Rgb128Float, PixelFormatId.Cmyk32];

    /// <summary>Compares the native identities of two pixel formats.</summary>
    /// <param name="left">The first format.</param>
    /// <param name="right">The second format.</param>
    /// <returns>Whether the formats have equal identities.</returns>
    public static bool operator ==(PixelFormat left, PixelFormat right) => Equals(left, right);

    /// <summary>Compares the native identities of two pixel formats.</summary>
    /// <param name="left">The first format.</param>
    /// <param name="right">The second format.</param>
    /// <returns>Whether the formats have different identities.</returns>
    public static bool operator !=(PixelFormat left, PixelFormat right) => !Equals(left, right);

    /// <summary>Compares the native identities of two pixel formats.</summary>
    /// <param name="left">The first format.</param>
    /// <param name="right">The second format.</param>
    /// <returns>Whether the formats have equal identities.</returns>
    public static bool Equals(PixelFormat left, PixelFormat right) => left._guidFormat == right._guidFormat;

    /// <inheritdoc/>
    public override readonly bool Equals(object obj) => obj is PixelFormat pixelFormat && Equals(pixelFormat);

    /// <inheritdoc/>
    [SuppressMessage("Style", "SST1318", Justification = "WPF declares the equality parameter as pixelFormat.")]
    public readonly bool Equals(PixelFormat pixelFormat) => Equals(this, pixelFormat);

    /// <inheritdoc/>
    public override readonly int GetHashCode() => _guidFormat.GetHashCode();

    /// <summary>Returns the canonical built-in pixel format name.</summary>
    /// <returns>The format name.</returns>
    public override readonly string ToString() => _format switch
    {
        PixelFormatId.Default => "Default",
        PixelFormatId.Indexed1 => "Indexed1",
        PixelFormatId.Indexed2 => "Indexed2",
        PixelFormatId.Indexed4 => "Indexed4",
        PixelFormatId.Indexed8 => "Indexed8",
        PixelFormatId.BlackWhite => "BlackWhite",
        PixelFormatId.Gray2 => "Gray2",
        PixelFormatId.Gray4 => "Gray4",
        PixelFormatId.Gray8 => "Gray8",
        PixelFormatId.Bgr555 => "Bgr555",
        PixelFormatId.Bgr565 => "Bgr565",
        PixelFormatId.Gray16 => "Gray16",
        PixelFormatId.Bgr24 => "Bgr24",
        PixelFormatId.Rgb24 => "Rgb24",
        PixelFormatId.Bgr32 => "Bgr32",
        PixelFormatId.Bgra32 => "Bgra32",
        PixelFormatId.Pbgra32 => "Pbgra32",
        PixelFormatId.Gray32Float => "Gray32Float",
        PixelFormatId.Bgr101010 => "Bgr101010",
        PixelFormatId.Rgb48 => "Rgb48",
        PixelFormatId.Rgba64 => "Rgba64",
        PixelFormatId.Prgba64 => "Prgba64",
        PixelFormatId.Rgba128Float => "Rgba128Float",
        PixelFormatId.Prgba128Float => "Prgba128Float",
        PixelFormatId.Rgb128Float => "Rgb128Float",
        PixelFormatId.Cmyk32 => "Cmyk32",
        _ => "Extended",
    };

    /// <summary>Creates bit widths for built-in identities.</summary>
    /// <returns>The private bit-width table.</returns>
    private static int[] CreateStorageBits()
    {
        var bits = new int[FormatCount];
        bits[(int)PixelFormatId.Indexed1] = 1;
        bits[(int)PixelFormatId.Indexed2] = BitCount2;
        bits[(int)PixelFormatId.Indexed4] = BitCount4;
        bits[(int)PixelFormatId.Indexed8] = BitCount8;
        bits[(int)PixelFormatId.BlackWhite] = 1;
        bits[(int)PixelFormatId.Gray2] = BitCount2;
        bits[(int)PixelFormatId.Gray4] = BitCount4;
        bits[(int)PixelFormatId.Gray8] = BitCount8;
        bits[(int)PixelFormatId.Bgr555] = BitCount16;
        bits[(int)PixelFormatId.Bgr565] = BitCount16;
        bits[(int)PixelFormatId.Gray16] = BitCount16;
        bits[(int)PixelFormatId.Bgr24] = BitCount24;
        bits[(int)PixelFormatId.Rgb24] = BitCount24;
        bits[(int)PixelFormatId.Bgr32] = BitCount32;
        bits[(int)PixelFormatId.Bgra32] = BitCount32;
        bits[(int)PixelFormatId.Pbgra32] = BitCount32;
        bits[(int)PixelFormatId.Gray32Float] = BitCount32;
        bits[(int)PixelFormatId.Bgr101010] = BitCount32;
        bits[(int)PixelFormatId.Rgb48] = BitCount48;
        bits[(int)PixelFormatId.Rgba64] = BitCount64;
        bits[(int)PixelFormatId.Prgba64] = BitCount64;
        bits[(int)PixelFormatId.Rgba128Float] = BitCount128;
        bits[(int)PixelFormatId.Prgba128Float] = BitCount128;
        bits[(int)PixelFormatId.Rgb128Float] = BitCount128;
        bits[(int)PixelFormatId.Cmyk32] = BitCount32;
        return bits;
    }

    /// <summary>Creates immutable prototype masks from documented channel widths.</summary>
    /// <returns>The private prototype table.</returns>
    private static PixelFormatChannelMask[][] CreateMaskTable()
    {
        var masks = new PixelFormatChannelMask[FormatCount][];
        masks[(int)PixelFormatId.Indexed1] = CreateChannels(1, 1);
        masks[(int)PixelFormatId.Indexed2] = CreateChannels(BitCount2, BitCount2);
        masks[(int)PixelFormatId.Indexed4] = CreateChannels(BitCount4, BitCount4);
        masks[(int)PixelFormatId.Indexed8] = CreateChannels(BitCount8, BitCount8);
        masks[(int)PixelFormatId.BlackWhite] = CreateChannels(1, 1);
        masks[(int)PixelFormatId.Gray2] = CreateChannels(BitCount2, BitCount2);
        masks[(int)PixelFormatId.Gray4] = CreateChannels(BitCount4, BitCount4);
        masks[(int)PixelFormatId.Gray8] = CreateChannels(BitCount8, BitCount8);
        masks[(int)PixelFormatId.Bgr555] = CreateChannels(BitCount16, BitCount5, BitCount5, BitCount5);
        masks[(int)PixelFormatId.Bgr565] = CreateChannels(BitCount16, BitCount5, BitCount6, BitCount5);
        masks[(int)PixelFormatId.Gray16] = CreateChannels(BitCount16, BitCount16);
        masks[(int)PixelFormatId.Bgr24] = CreateChannels(BitCount24, BitCount8, BitCount8, BitCount8);
        masks[(int)PixelFormatId.Rgb24] = CreateChannels(BitCount24, BitCount8, BitCount8, BitCount8);
        masks[(int)PixelFormatId.Bgr32] = CreateChannels(BitCount32, BitCount8, BitCount8, BitCount8);
        masks[(int)PixelFormatId.Bgra32] = CreateChannels(BitCount32, BitCount8, BitCount8, BitCount8, BitCount8);
        masks[(int)PixelFormatId.Pbgra32] = CreateChannels(BitCount32, BitCount8, BitCount8, BitCount8, BitCount8);
        masks[(int)PixelFormatId.Gray32Float] = CreateChannels(BitCount32, BitCount32);
        masks[(int)PixelFormatId.Bgr101010] = CreateChannels(BitCount32, BitCount10, BitCount10, BitCount10);
        masks[(int)PixelFormatId.Rgb48] = CreateChannels(BitCount48, BitCount16, BitCount16, BitCount16);
        masks[(int)PixelFormatId.Rgba64] = CreateChannels(BitCount64, BitCount16, BitCount16, BitCount16, BitCount16);
        masks[(int)PixelFormatId.Prgba64] = CreateChannels(BitCount64, BitCount16, BitCount16, BitCount16, BitCount16);
        masks[(int)PixelFormatId.Rgba128Float] = CreateChannels(BitCount128, BitCount32, BitCount32, BitCount32, BitCount32);
        masks[(int)PixelFormatId.Prgba128Float] = CreateChannels(BitCount128, BitCount32, BitCount32, BitCount32, BitCount32);
        masks[(int)PixelFormatId.Rgb128Float] = CreateChannels(BitCount128, BitCount32, BitCount32, BitCount32);
        masks[(int)PixelFormatId.Cmyk32] = CreateChannels(BitCount32, BitCount8, BitCount8, BitCount8, BitCount8);
        return masks;
    }

    /// <summary>Creates consecutive channel masks in pixel storage order.</summary>
    /// <param name="storageBits">The pixel storage width.</param>
    /// <param name="channelWidths">The significant bits per channel.</param>
    /// <returns>The immutable channel masks.</returns>
    private static PixelFormatChannelMask[] CreateChannels(int storageBits, params int[] channelWidths)
    {
        var masks = new PixelFormatChannelMask[channelWidths.Length];
        var offset = 0;
        for (var channel = 0; channel < channelWidths.Length; channel++)
        {
            var bytes = new byte[(storageBits + ByteRounding) / BitCount8];
            for (var bit = 0; bit < channelWidths[channel]; bit++)
            {
                var position = offset + bit;
                bytes[position / BitCount8] |= (byte)(1 << (position % BitCount8));
            }

            masks[channel] = new(bytes);
            offset += channelWidths[channel];
        }

        return masks;
    }

    /// <summary>Creates the WPF failure for unspecified pixel-format components.</summary>
    /// <returns>The unsupported-format exception.</returns>
    private static NotSupportedException CreateComponentNotFoundException() => new("No information was found about this pixel format.");
}
