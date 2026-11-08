// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace BitmapSourcePixelOracle;

/// <summary>Records raw bitmap behavior on the pinned WPF runtime.</summary>
public sealed class BitmapSourcePixelTests
{
    /// <summary>Expected padded destination including untouched bytes.</summary>
    private static readonly byte[] ExpectedRegion = [71, 5, 6, 7, 8, 71, 71, 13, 14, 15, 16, 71];

    /// <summary>Copying a region honors byte stride, byte offset and the original snapshot.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task CopyRegionWithPaddedRows()
    {
        const int Extent = 2;
        const int DpiX = 120;
        const int DpiY = 144;
        const int SourceStride = 10;
        const int DestinationStride = 6;
        const byte MutatedValue = 99;
        await Assert.That(RuntimeInformation.FrameworkDescription).IsEqualTo(".NET 10.0.13");
        byte[] input = [1, 2, 3, 4, 5, 6, 7, 8, 91, 92, 9, 10, 11, 12, 13, 14, 15, 16];
        var source = BitmapSource.Create(Extent, Extent, DpiX, DpiY, PixelFormats.Bgra32, null, input, SourceStride);
        input[4] = MutatedValue;
        byte[] output = [71, 71, 71, 71, 71, 71, 71, 71, 71, 71, 71, 71];
        source.CopyPixels(new(1, 0, 1, Extent), output, DestinationStride, 1);
        await Assert.That(output.SequenceEqual(ExpectedRegion)).IsTrue();
        await Assert.That(source.Format).IsEqualTo(PixelFormats.Bgra32);
        await Assert.That(source.DpiX).IsEqualTo(DpiX);
        await Assert.That(source.DpiY).IsEqualTo(DpiY);
    }

    /// <summary>Empty rectangles copy the complete image and clones retain the snapshot.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task EmptyRectangleAndClone()
    {
        const int Width = 2;
        const int Dpi = 96;
        const int Stride = 8;
        byte[] input = [1, 2, 3, 4, 5, 6, 7, 8];
        var source = BitmapSource.Create(Width, 1, Dpi, Dpi, PixelFormats.Bgra32, null, input, Stride);
        var clone = source.Clone();
        clone.Freeze();
        byte[] output = new byte[8];
        clone.CopyPixels(Int32Rect.Empty, output, Stride, 0);
        await Assert.That(output.SequenceEqual(input)).IsTrue();
        await Assert.That(clone.IsFrozen).IsTrue();
    }
}
