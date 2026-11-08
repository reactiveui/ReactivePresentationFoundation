// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Runtime.InteropServices;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace RPF.Media.Tests;

/// <summary>Checks byte-aligned raw bitmap formats against WPF.</summary>
public sealed class BitmapSourceRawFormatsTests
{
    /// <summary>Checks that native bytes survive padded creation, cropping and cloning.</summary>
    /// <param name="name">The WPF format name.</param>
    /// <param name="pixelBytes">The number of bytes per pixel.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments("Bgr24", 3)]
    [Arguments("Rgb24", 3)]
    [Arguments("Bgr32", 4)]
    [Arguments("Pbgra32", 4)]
    [Arguments("Gray8", 1)]
    public async Task NativePixelsPreserveFormatAndBytes(string name, int pixelBytes)
    {
        const int Width = 2;
        const int Height = 2;
        const int Dpi = 96;
        const byte Marker = 0xA5;
        int rowBytes = Width * pixelBytes;
        int stride = rowBytes + 1;
        byte[] input = new byte[stride + rowBytes];
        for (int index = 0; index < input.Length; index++)
        {
            input[index] = (byte)(index + 1);
        }

        var original = (byte[])input.Clone();
        var format = Parse(name);
        var bitmap = BitmapSource.Create(Width, Height, Dpi, Dpi, format, null, input, stride);
        input[0] = 0;
        var clone = bitmap.Clone();
        byte[] output = new byte[(pixelBytes * Height) + 1];
        Array.Fill(output, Marker);
        clone.CopyPixels(new(1, 0, 1, Height), output, pixelBytes, 1);
        byte[] expected = new byte[output.Length];
        expected[0] = Marker;
        Array.Copy(original, pixelBytes, expected, 1, pixelBytes);
        Array.Copy(original, stride + pixelBytes, expected, 1 + pixelBytes, pixelBytes);
        await Assert.That(clone.Format).IsEqualTo(format);
        await Assert.That(clone.Palette).IsNull();
        await Assert.That(output.SequenceEqual(expected)).IsTrue();
    }

    /// <summary>Checks the unmanaged creation and copy overloads for each format.</summary>
    /// <param name="name">The WPF format name.</param>
    /// <param name="pixelBytes">The number of bytes per pixel.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments("Bgr24", 3)]
    [Arguments("Rgb24", 3)]
    [Arguments("Bgr32", 4)]
    [Arguments("Pbgra32", 4)]
    [Arguments("Gray8", 1)]
    public async Task UnmanagedBuffersPreserveNativeBytes(string name, int pixelBytes)
    {
        const int Dpi = 96;
        const byte Sample = 37;
        byte[] input = new byte[pixelBytes];
        Array.Fill(input, Sample);
        IntPtr buffer = Marshal.AllocHGlobal(pixelBytes);
        try
        {
            Marshal.Copy(input, 0, buffer, pixelBytes);
            var bitmap = BitmapSource.Create(1, 1, Dpi, Dpi, Parse(name), null, buffer, pixelBytes, pixelBytes);
            Marshal.WriteByte(buffer, 0);
            bitmap.CopyPixels(System.Windows.Int32Rect.Empty, buffer, pixelBytes, pixelBytes);
            byte[] output = new byte[pixelBytes];
            Marshal.Copy(buffer, output, 0, pixelBytes);
            await Assert.That(output.SequenceEqual(input)).IsTrue();
        }
        finally
        {
            Marshal.FreeHGlobal(buffer);
        }
    }

    /// <summary>Maps fixture names to WPF pixel formats.</summary>
    /// <param name="name">The format name.</param>
    /// <returns>The WPF format.</returns>
    private static PixelFormat Parse(string name) => name switch
    {
        "Bgr24" => PixelFormats.Bgr24,
        "Rgb24" => PixelFormats.Rgb24,
        "Bgr32" => PixelFormats.Bgr32,
        "Pbgra32" => PixelFormats.Pbgra32,
        "Gray8" => PixelFormats.Gray8,
        _ => throw new ArgumentOutOfRangeException(nameof(name)),
    };
}
