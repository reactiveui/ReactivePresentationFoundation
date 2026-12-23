// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Security.Cryptography;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace RPF.Media.Tests;

/// <summary>Frozen native WPF 11 packed output for 256 mixed channel values.</summary>
public sealed class ImagingPackedNativeTests
{
    /// <summary>Checks all channel values and mixed alpha against native output.</summary>
    /// <param name="sixBitGreen">Whether green uses six bits.</param>
    /// <param name="expected">The native output digest.</param>
    /// <returns>The assertion.</returns>
    [Test]
    [Arguments(false, "2C25CC3C0BD1AE25FCB0C1E282D8B9AEFFE47739A74FF6EB6BE4A8821C90C907")]
    [Arguments(true, "A1B955059926597FD759345E95EBAA56028A14CA67066F4A4A02B60A54270F86")]
    public async Task MixedChannelsMatchNative(bool sixBitGreen, string expected)
    {
        const int AlphaMultiplier = 17;
        const int SourceBytes = 4;
        const int PackedBytes = 2;
        const int ChannelMaximum = 255;
        const int RedMultiplier = 73;
        const int Dpi = 96;
        const int AlphaOffset = 3;
        const int Width = 256;
        const int SourceStride = Width * SourceBytes;
        byte[] pixels = new byte[SourceStride];
        for (int i = 0; i < Width; i++)
        {
            pixels[i * SourceBytes] = (byte)i;
            pixels[(i * SourceBytes) + 1] = (byte)(ChannelMaximum - i);
            pixels[(i * SourceBytes) + PackedBytes] = (byte)(i * RedMultiplier);
            pixels[(i * SourceBytes) + AlphaOffset] = (byte)(i * AlphaMultiplier);
        }

        var source = BitmapSource.Create(Width, 1, Dpi, Dpi, PixelFormats.Bgra32, null, pixels, SourceStride);
        var converted = new FormatConvertedBitmap(source, sixBitGreen ? PixelFormats.Bgr565 : PixelFormats.Bgr555, null, 0);
        byte[] output = new byte[Width * PackedBytes];
        converted.CopyPixels(output, output.Length, 0);
        await Assert.That(Convert.ToHexString(SHA256.HashData(output))).IsEqualTo(expected);
    }
}
