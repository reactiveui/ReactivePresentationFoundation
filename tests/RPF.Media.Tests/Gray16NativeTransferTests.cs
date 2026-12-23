// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Security.Cryptography;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace RPF.Media.Tests;

/// <summary>Checks the WPF 11 transfer curve over all BGRA32 color triples.</summary>
public sealed class Gray16NativeTransferTests
{
    /// <summary>Each red plane varies green by row and blue by column. Alpha varies independently of luminance.</summary>
    /// <returns>The digest assertion.</returns>
    [Test]
    public async Task EveryRgbTripleMatchesNativeGray16()
    {
        const string Expected = "8C52D30DFA8A7AE11B46B7509BC8E460B66EA88BF1215F378B10E99AD858A9CE";
        const int Side = byte.MaxValue + 1;
        const int Dpi = 96;
        const int Channels = 4;
        const int RedOffset = 2;
        const int AlphaOffset = 3;
        using var digest = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
        var pixels = new byte[Side * Side * Channels];
        var gray = new byte[Side * Side * sizeof(ushort)];
        for (int red = 0; red < Side; red++)
        {
            for (int i = 0; i < Side * Side; i++)
            {
                int offset = i * Channels;
                pixels[offset] = (byte)(i % Side);
                pixels[offset + 1] = (byte)(i / Side);
                pixels[offset + RedOffset] = (byte)red;
                pixels[offset + AlphaOffset] = (byte)((i % Side) ^ red);
            }

            var source = BitmapSource.Create(Side, Side, Dpi, Dpi, PixelFormats.Bgra32, null, pixels, Side * Channels);
            var converted = new FormatConvertedBitmap(source, PixelFormats.Gray16, null, 0);
            converted.CopyPixels(gray, Side * sizeof(ushort), 0);
            digest.AppendData(gray);
        }

        await Assert.That(Convert.ToHexString(digest.GetHashAndReset())).IsEqualTo(Expected);
    }
}
