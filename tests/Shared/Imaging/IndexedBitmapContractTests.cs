// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Runtime.InteropServices;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace RPF.Media.Tests;

/// <summary>Checks indexed raw bitmap semantics against WPF.</summary>
public sealed class IndexedBitmapContractTests
{
    /// <summary>Two bits per pixel.</summary>
    private const int TwoBits = 2;

    /// <summary>Four bits per pixel.</summary>
    private const int FourBits = 4;

    /// <summary>Eight bits per pixel.</summary>
    private const int EightBits = 8;

    /// <summary>Verifies palette ownership and aligned and unaligned packed pixel crops.</summary>
    /// <param name="bits">The index bit width.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(1)]
    [Arguments(2)]
    [Arguments(4)]
    [Arguments(8)]
    public async Task PaletteAndPackedCopy(int bits)
    {
        const int Width = 3;
        const int Height = 2;
        const int Dpi = 96;
        const int BitsPerByte = 8;
        const byte Marker = 0xA5;
        const byte Red = 12;
        const byte Green = 34;
        const byte Blue = 56;
        const byte SecondRed = 11;
        const byte SecondGreen = 22;
        const byte SecondBlue = 33;
        int rowBytes = ((Width * bits) + BitsPerByte - 1) / BitsPerByte;
        int stride = rowBytes + 1;
        byte[] input = new byte[stride + rowBytes];
        Array.Fill(input, Marker);
        SetIndex(input, 0, 0, bits, 0);
        SetIndex(input, 0, 1, bits, 1);
        SetIndex(input, 0, Width - 1, bits, 0);
        SetIndex(input, stride, 0, bits, 1);
        SetIndex(input, stride, 1, bits, 0);
        SetIndex(input, stride, Width - 1, bits, 1);
        var supplied = new BitmapPalette([Color.FromArgb(0, Red, Green, Blue), Color.FromArgb(byte.MaxValue, SecondRed, SecondGreen, SecondBlue)]);
        var bitmap = BitmapSource.Create(Width, Height, Dpi, Dpi, GetFormat(bits), supplied, input, stride);
        var palette = bitmap.Palette;
        await Assert.That(palette).IsNotNull();
        await Assert.That(ReferenceEquals(palette, supplied)).IsFalse();
        await Assert.That(ReferenceEquals(palette, bitmap.Palette)).IsTrue();
        await Assert.That(ReferenceEquals(palette, bitmap.Clone().Palette)).IsTrue();
        await Assert.That(palette!.Colors.SequenceEqual(supplied.Colors)).IsTrue();
        await Assert.That(bitmap.Format).IsEqualTo(GetFormat(bits));
        byte[] full = new byte[rowBytes * Height];
        bitmap.CopyPixels(full, rowBytes, 0);
        await Assert.That(full.AsSpan(0, rowBytes).SequenceEqual(input.AsSpan(0, rowBytes))).IsTrue();
        await Assert.That(full.AsSpan(rowBytes, rowBytes).SequenceEqual(input.AsSpan(stride, rowBytes))).IsTrue();
        byte[] aligned = [0, Marker];
        bitmap.CopyPixels(new(0, 0, 1, 1), aligned, 1, 0);
        await Assert.That(aligned[0]).IsEqualTo(input[0]);
        await Assert.That(aligned[1]).IsEqualTo(Marker);
        byte[] cropped = [0, Marker];
        bitmap.CopyPixels(new(1, 0, 1, 1), cropped, 1, 0);
        int mask = ((1 << bits) - 1) << (BitsPerByte - bits);
        await Assert.That(cropped[0] & mask).IsEqualTo(1 << (BitsPerByte - bits));
        await Assert.That(cropped[1]).IsEqualTo(Marker);
    }

    /// <summary>Creates and copies packed pixels through unmanaged buffers.</summary>
    /// <param name="bits">The index bit width.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(1)]
    [Arguments(2)]
    [Arguments(4)]
    [Arguments(8)]
    public async Task UnmanagedPackedPixels(int bits)
    {
        const int Width = 3;
        const int Dpi = 96;
        const int BitsPerByte = 8;
        const byte Marker = 0xA5;
        int length = ((Width * bits) + BitsPerByte - 1) / BitsPerByte;
        byte[] input = new byte[length];
        Array.Fill(input, Marker);
        var palette = new BitmapPalette([Colors.Black, Colors.White]);
        IntPtr buffer = Marshal.AllocHGlobal(length);
        try
        {
            Marshal.Copy(input, 0, buffer, length);
            var bitmap = BitmapSource.Create(Width, 1, Dpi, Dpi, GetFormat(bits), palette, buffer, length, length);
            Marshal.WriteByte(buffer, 0);
            bitmap.CopyPixels(System.Windows.Int32Rect.Empty, buffer, length, length);
            byte[] output = new byte[length];
            Marshal.Copy(buffer, output, 0, length);
            await Assert.That(output.SequenceEqual(input)).IsTrue();
        }
        finally
        {
            Marshal.FreeHGlobal(buffer);
        }
    }

    /// <summary>The bitmap palette exposes byte-quantized colors when supplied scRGB values.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task PaletteColorsAreQuantizedFromScRgb()
    {
        const int Dpi = 96;
        const float Half = 0.5F;
        const float Quarter = 0.25F;
        const float ThreeQuarters = 0.75F;
        var original = Color.FromScRgb(Half, Quarter, Half, ThreeQuarters);
        var palette = new BitmapPalette([original]);
        var bitmap = BitmapSource.Create(1, 1, Dpi, Dpi, PixelFormats.Indexed8, palette, new byte[1], 1);
        var color = bitmap.Palette!.Colors[0];
        var expected = Color.FromArgb(original.A, original.R, original.G, original.B);
        await Assert.That(color).IsEqualTo(expected);
        await Assert.That(color.Equals(original)).IsFalse();
    }

    /// <summary>Frozen indexed bitmaps expose their cached palette when cloned on another thread.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task FrozenCloneSharesPaletteAcrossThreads()
    {
        const int Dpi = 96;
        const int PaletteCount = 2;
        var palette = new BitmapPalette([Colors.Black, Colors.White]);
        var bitmap = BitmapSource.Create(1, 1, Dpi, Dpi, PixelFormats.Indexed1, palette, new byte[1], 1);
        var cached = bitmap.Palette;
        bitmap.Freeze();
        var result = await Task.Run(() =>
        {
            var clone = bitmap.Clone();
            return ReferenceEquals(cached, clone.Palette) && clone.Palette!.Colors.Count == PaletteCount;
        });
        await Assert.That(result).IsTrue();
    }

    /// <summary>Unaligned crops repack pixels across native byte boundaries.</summary>
    /// <param name="bits">The index bit width.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(1)]
    [Arguments(2)]
    [Arguments(4)]
    [Arguments(8)]
    public async Task UnalignedCropRepackagesAcrossBytes(int bits)
    {
        const int Width = 10;
        const int CropWidth = 8;
        const int BitsPerByte = 8;
        const int Dpi = 96;
        int sourceStride = ((Width * bits) + BitsPerByte - 1) / BitsPerByte;
        int destinationStride = CropWidth * bits / BitsPerByte;
        byte[] source = new byte[sourceStride];
        byte[] expected = new byte[destinationStride];
        for (int x = 0; x < Width; x++)
        {
            SetIndex(source, 0, x, bits, x & 1);
        }

        for (int x = 0; x < CropWidth; x++)
        {
            SetIndex(expected, 0, x, bits, (x + 1) & 1);
        }

        var palette = new BitmapPalette([Colors.Black, Colors.White]);
        var bitmap = BitmapSource.Create(Width, 1, Dpi, Dpi, GetFormat(bits), palette, source, sourceStride);
        byte[] actual = new byte[destinationStride];
        bitmap.CopyPixels(new(1, 0, CropWidth, 1), actual, destinationStride, 0);
        await Assert.That(actual.SequenceEqual(expected)).IsTrue();
    }

    /// <summary>Maps an index bit width to its WPF pixel format.</summary>
    /// <param name="bits">The index bit width.</param>
    /// <returns>The pixel format.</returns>
    private static PixelFormat GetFormat(int bits) => bits switch
    {
        1 => PixelFormats.Indexed1,
        TwoBits => PixelFormats.Indexed2,
        FourBits => PixelFormats.Indexed4,
        EightBits => PixelFormats.Indexed8,
        _ => throw new ArgumentOutOfRangeException(nameof(bits)),
    };

    /// <summary>Writes an MSB-first indexed sample in a fixture.</summary>
    /// <param name="bytes">The fixture bytes.</param>
    /// <param name="row">The row byte offset.</param>
    /// <param name="x">The pixel column.</param>
    /// <param name="bits">The index bit width.</param>
    /// <param name="value">The palette index.</param>
    private static void SetIndex(byte[] bytes, int row, int x, int bits, int value)
    {
        const int BitsPerByte = 8;
        int bit = x * bits;
        int shift = BitsPerByte - bits - (bit % BitsPerByte);
        int index = row + (bit / BitsPerByte);
        int mask = ((1 << bits) - 1) << shift;
        bytes[index] = (byte)((bytes[index] & ~mask) | (value << shift));
    }
}
