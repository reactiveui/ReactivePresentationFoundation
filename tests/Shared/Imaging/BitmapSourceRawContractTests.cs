// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace RPF.Media.Tests;

/// <summary>Checks WPF raw bitmap creation and pixel copying for BGRA32.</summary>
public sealed class BitmapSourceRawContractTests
{
    /// <summary>Two padded BGRA rows.</summary>
    private static readonly byte[] Input = [1, 2, 3, 4, 5, 6, 7, 8, 91, 92, 9, 10, 11, 12, 13, 14, 15, 16];

    /// <summary>The expected padded result of a rectangular copy.</summary>
    private static readonly byte[] ExpectedRegion = [71, 5, 6, 7, 8, 71, 71, 13, 14, 15, 16, 71];

    /// <summary>Creation snapshots padded rows and copying preserves untouched destination bytes.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task CreateAndCopyPaddedRows()
    {
        const int Width = 2;
        const int Height = 2;
        const int SourceStride = 10;
        const int DestinationStride = 6;
        const int DpiX = 120;
        const int DpiY = 144;
        byte[] input = (byte[])Input.Clone();
        var bitmap = BitmapSource.Create(Width, Height, DpiX, DpiY, PixelFormats.Bgra32, null, input, SourceStride);
        input[4] = 0;
        byte[] destination = [71, 71, 71, 71, 71, 71, 71, 71, 71, 71, 71, 71];
        bitmap.CopyPixels(new(1, 0, 1, Height), destination, DestinationStride, 1);
        await Assert.That(destination.SequenceEqual(ExpectedRegion)).IsTrue();
        await Assert.That(bitmap).IsTypeOf<CachedBitmap>();
        await Assert.That(bitmap.Format).IsEqualTo(PixelFormats.Bgra32);
        await Assert.That(bitmap.Palette).IsNull();
        await Assert.That(bitmap.DpiX).IsEqualTo(DpiX);
        await Assert.That(bitmap.DpiY).IsEqualTo(DpiY);
    }

    /// <summary>Offsets into primitive arrays count elements while stride counts bytes.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task CopyToUshortArrayUsesElementOffset()
    {
        const int Dpi = 96;
        const int Stride = 4;
        const ushort First = 0x0201;
        const ushort Second = 0x0403;
        byte[] input = [1, 2, 3, 4];
        var bitmap = BitmapSource.Create(1, 1, Dpi, Dpi, PixelFormats.Bgra32, null, input, Stride);
        ushort[] output = new ushort[3];
        bitmap.CopyPixels(output, Stride, 1);
        await Assert.That(output[0]).IsEqualTo((ushort)0);
        await Assert.That(output[1]).IsEqualTo(First);
        await Assert.That(output[2]).IsEqualTo(Second);
    }

    /// <summary>The pointer overloads preserve pixels and take a snapshot of the source.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task UnmanagedBuffersRoundTrip()
    {
        const int Dpi = 96;
        const int Stride = 4;
        byte[] input = [1, 2, 3, 4];
        IntPtr buffer = Marshal.AllocHGlobal(Stride);
        try
        {
            Marshal.Copy(input, 0, buffer, Stride);
            var bitmap = BitmapSource.Create(1, 1, Dpi, Dpi, PixelFormats.Bgra32, null, buffer, Stride, Stride);
            Marshal.WriteByte(buffer, 0);
            bitmap.CopyPixels(Int32Rect.Empty, buffer, Stride, Stride);
            byte[] output = new byte[Stride];
            Marshal.Copy(buffer, output, 0, Stride);
            await Assert.That(output.SequenceEqual(input)).IsTrue();
        }
        finally
        {
            Marshal.FreeHGlobal(buffer);
        }
    }

    /// <summary>A frozen raw cache can be cloned and read on another thread.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task FrozenRawBitmapClonesAcrossThreads()
    {
        const int Dpi = 96;
        const int Stride = 4;
        byte[] input = [1, 2, 3, 4];
        var bitmap = BitmapSource.Create(1, 1, Dpi, Dpi, PixelFormats.Bgra32, null, input, Stride);
        bitmap.Freeze();
        var output = await Task.Run(() =>
        {
            var clone = bitmap.Clone();
            byte[] result = new byte[Stride];
            clone.CopyPixels(result, Stride, 0);
            return result;
        });
        await Assert.That(output.SequenceEqual(input)).IsTrue();
    }

    /// <summary>WPF stores unusual resolution values supplied to raw creation.</summary>
    /// <param name="dpi">The horizontal resolution.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(0D)]
    [Arguments(-1D)]
    [Arguments(double.NaN)]
    public async Task CreationRetainsResolution(double dpi)
    {
        const int Stride = 4;
        const int DpiY = 96;
        byte[] input = [1, 2, 3, 4];
        var bitmap = BitmapSource.Create(1, 1, dpi, DpiY, PixelFormats.Bgra32, null, input, Stride);
        await Assert.That(BitConverter.DoubleToInt64Bits(bitmap.DpiX)).IsEqualTo(BitConverter.DoubleToInt64Bits(dpi));
    }

    /// <summary>Bitmap dimensions use overridden pixel dimensions and resolution.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task WidthAndHeightUseVirtualProperties()
    {
        var bitmap = new VirtualBitmap();
        await Assert.That(bitmap.Width).IsEqualTo(1D);
        await Assert.That(bitmap.Height).IsEqualTo(1D);
    }

    /// <summary>Checks representative WPF validation failures for raw copies.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task CopyRejectsInvalidArguments()
    {
        const int Width = 2;
        const int Height = 2;
        const int Dpi = 96;
        const int Stride = 8;
        const int BufferLength = 16;
        const int BeyondUshortOffset = 9;
        const int PixelBytes = 4;
        var bitmap = BitmapSource.Create(Width, Height, Dpi, Dpi, PixelFormats.Bgra32, null, new byte[16], Stride);
        await Assert.That(() => bitmap.CopyPixels(new byte[16], 0, 0)).Throws<ArgumentOutOfRangeException>();
        await Assert.That(() => bitmap.CopyPixels(new byte[15], Stride, 0)).Throws<ArgumentOutOfRangeException>();
        await Assert.That(() => bitmap.CopyPixels(new byte[BufferLength], Stride, BufferLength)).Throws<IndexOutOfRangeException>();
        await Assert.That(() => bitmap.CopyPixels(new ushort[8], Stride, BeyondUshortOffset)).Throws<OverflowException>();
        await Assert.That(() => bitmap.CopyPixels(new long[4], Stride, 0)).Throws<ArgumentException>();
        await Assert.That(() => bitmap.CopyPixels(new(-1, 0, 1, 1), new byte[4], PixelBytes, 0)).Throws<OverflowException>();
        await Assert.That(() => bitmap.CopyPixels(new(Width, 0, 1, 1), new byte[4], PixelBytes, 0)).Throws<ArgumentException>();
        await Assert.That(() => bitmap.CopyPixels(Int32Rect.Empty, IntPtr.Zero, BufferLength, Stride)).Throws<ArgumentNullException>();
    }

    /// <summary>Checks creation failures observed from the WPF bitmap factory.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task CreateRejectsInvalidArguments()
    {
        const int Dpi = 96;
        const int Width = 2;
        const int Stride = 8;
        const int ShortStride = 7;
        byte[] pixels = new byte[16];
        await Assert.That(() => BitmapSource.Create(Width, Width, Dpi, Dpi, PixelFormats.Bgra32, null, pixels, ShortStride)).Throws<ArgumentException>();
        await Assert.That(() => BitmapSource.Create(-1, 1, Dpi, Dpi, PixelFormats.Bgra32, null, pixels, Stride)).Throws<OverflowException>();
        await Assert.That(() => BitmapSource.Create(0, 1, Dpi, Dpi, PixelFormats.Bgra32, null, pixels, Stride)).Throws<ArgumentException>();
        await Assert.That(() => BitmapSource.Create(1, 1, Dpi, Dpi, PixelFormats.Default, null, pixels, Stride)).Throws<ArgumentException>();
        await Assert.That(() => BitmapSource.Create(1, 1, Dpi, Dpi, PixelFormats.Indexed8, null, pixels, Stride)).Throws<InvalidOperationException>();
        await Assert.That(static () => BitmapSource.Create(1, 1, Dpi, Dpi, PixelFormats.Bgra32, null, (Array)null!, Stride)).Throws<ArgumentNullException>();
        await Assert.That(static () => BitmapSource.Create(1, 1, Dpi, Dpi, PixelFormats.Bgra32, null, IntPtr.Zero, Stride, Stride)).Throws<ArgumentException>();
    }

    /// <summary>Supplies virtual dimensions without a native bitmap.</summary>
    private sealed class VirtualBitmap : BitmapSource
    {
        /// <summary>The virtual width in pixels.</summary>
        private const int WidthPixels = 2;

        /// <summary>The virtual horizontal resolution.</summary>
        private const int HorizontalDpi = 192;

        /// <summary>The virtual vertical resolution.</summary>
        private const int VerticalDpi = 96;

        /// <inheritdoc/>
        public override int PixelWidth => WidthPixels;

        /// <inheritdoc/>
        public override int PixelHeight => 1;

        /// <inheritdoc/>
        public override double DpiX => HorizontalDpi;

        /// <inheritdoc/>
        public override double DpiY => VerticalDpi;

        /// <inheritdoc/>
        protected override Freezable CreateInstanceCore() => new VirtualBitmap();
    }
}
