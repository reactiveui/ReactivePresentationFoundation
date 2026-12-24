// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.IO;
using System.Security.Cryptography;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace RPF.Media.Tests;

/// <summary>WPF 11 system sRGB samples and WIC layout-specific grid references.</summary>
public sealed class ColorConvertedBitmapLayoutTests
{
    /// <summary>Resolution of the test images.</summary>
    private const int Dpi = 96;

    /// <summary>One byte per B, G, R and alpha channel.</summary>
    private const int Channels = 4;

    /// <summary>Checks neutral samples against WPF including the low-end and midpoint rounding cases.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task SystemProfileAlphaSamples()
    {
        const int Width = 8;
        const int Stride = Width * Channels;
        var pixels = Convert.FromHexString("00000000010101FF0A0A0AFF3333338080808080C0C0C040FFFFFFFFFFFFFF01");
        var reference = Convert.FromHexString("00000000000000FF090909FF191A19804040408030303040FFFFFFFF01010101");
        var actual = Transform(pixels, Width, PixelFormats.Bgra32, PixelFormats.Pbgra32);
        for (var i = 0; i < Stride; i++)
        {
            var tolerance = OperatingSystem.IsWindows() || (i + 1) % Channels == 0 ? 0 : 1;
            await Assert.That(Math.Abs(actual[i] - reference[i])).IsLessThanOrEqualTo(tolerance);
        }
    }

    /// <summary>Checks each layout against its WPF output over all 4,913 colors.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task WindowsSystemProfilePreservesWicLayouts()
    {
        Skip.Unless(OperatingSystem.IsWindows() && Environment.GetEnvironmentVariable("RPF_WPF_ICC_GRID_REFERENCE") == "1", "Requires Windows WIC and the system sRGB reference profile.");
        const int Levels = 17;
        const int Step = 16;
        const int Width = Levels * Levels * Levels;
        const int BitsPerByte = 8;
        const int Red = 2;
        const int Alpha = 3;
        foreach (var format in new[] { PixelFormats.Bgr24, PixelFormats.Bgr32, PixelFormats.Bgra32 })
        {
            var size = format.BitsPerPixel / BitsPerByte;
            var pixels = new byte[Width * size];
            for (var i = 0; i < Width; i++)
            {
                pixels[i * size] = (byte)Math.Min(byte.MaxValue, i % Levels * Step);
                pixels[(i * size) + 1] = (byte)Math.Min(byte.MaxValue, i / Levels % Levels * Step);
                pixels[(i * size) + Red] = (byte)Math.Min(byte.MaxValue, i / (Levels * Levels) * Step);
                if (size == Channels)
                {
                    pixels[(i * size) + Alpha] = byte.MaxValue;
                }
            }

            foreach (var target in new[] { PixelFormats.Bgr24, PixelFormats.Bgr32, PixelFormats.Bgra32, PixelFormats.Pbgra32 })
            {
                var actual = Transform(pixels, Width, format, target);
                await VerifyGrid(format, target, actual);
            }
        }
    }

    /// <summary>Compares against the WPF runtime on the same runner or the recorded desktop digest.</summary>
    /// <param name="format">The source layout.</param>
    /// <param name="target">The destination layout.</param>
    /// <param name="pixels">The transformed scanline.</param>
    /// <returns>The asynchronous assertions.</returns>
    private static async Task VerifyGrid(PixelFormat format, PixelFormat target, byte[] pixels)
    {
        var digest = Convert.ToHexString(SHA256.HashData(pixels));
        if (Environment.GetEnvironmentVariable("RPF_WPF_LAYOUT_REFERENCE") is not { Length: > 0 } folder)
        {
            await Assert.That(digest).IsEqualTo(ReferenceHash(format, target));
            return;
        }

        var path = Path.Combine(folder, $"{format}-{target}.sha256");
#if WPF_ORACLE
        _ = Directory.CreateDirectory(folder);
        await File.WriteAllTextAsync(path, digest);
#else
        var reference = await File.ReadAllTextAsync(path);
        await Assert.That(digest).IsEqualTo(reference).Because($"{format} to {target} must match WPF on this runner");
#endif
    }

    /// <summary>Looks up the WPF digest for a pair of layouts.</summary>
    /// <param name="format">The input layout.</param>
    /// <param name="target">The output layout.</param>
    /// <returns>The recorded SHA-256 digest.</returns>
    private static string ReferenceHash(PixelFormat format, PixelFormat target)
    {
        const string Packed = "291F53B038E797BE441D443EF9BB2514E2841774BAF249378BB7416672D7E5B7";
        const string Padded = "9E1A029489709427C904AC9A2C471766CD874DB44CE8756B11C9C3D33DCF0D0C";
        const string ToPacked = "19502CC42DBBD8BBA7AB758326CAFE3BBA4F48CF6CDE5180272DDDD165CE2039";
        const string ToPadded = "7296D18304D67D69796C7F2C17D0162BEF5DDB8AF6422E0657B20EFC4346C60D";
        if (target == PixelFormats.Bgr24)
        {
            return format == target ? Packed : ToPacked;
        }

        return format == target ? Padded : ToPadded;
    }

    /// <summary>Transforms one tightly packed scanline.</summary>
    /// <param name="input">The pixel data.</param>
    /// <param name="width">The scanline length.</param>
    /// <param name="format">The input layout.</param>
    /// <param name="target">The output layout.</param>
    /// <returns>The transformed scanline.</returns>
    private static byte[] Transform(byte[] input, int width, PixelFormat format, PixelFormat target)
    {
        const int BitsPerByte = 8;
        var source = BitmapSource.Create(width, 1, Dpi, Dpi, format, null, input, input.Length);
        var bitmap = new ColorConvertedBitmap(source, new ColorContext(PixelFormats.Bgra32), new ColorContext(target), target);
        var actual = new byte[width * target.BitsPerPixel / BitsPerByte];
        bitmap.CopyPixels(actual, actual.Length, 0);
        return actual;
    }
}
