// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Buffers.Binary;
using System.IO;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace RPF.Wpf.Skia.Tests;

/// <summary>Compares TIFF Deflate compression identifiers against WPF.</summary>
[NotInParallel]
public sealed class TiffDeflateContractTests
{
    /// <summary>Checks the decoded grayscale pixels for both Deflate identifiers.</summary>
    /// <param name="legacy">Whether to use the legacy compression identifier.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task DeflateIdentifiersDecode(bool legacy)
    {
        const int CompressionValueOffset = 54;
        const ushort LegacyDeflate = 32_946;
        const int Side = 2;
        const int Stride = 8;
        byte[] encoded = Convert.FromHexString(
            "49492A00080000000900" +
            "000104000100000002000000" +
            "010104000100000002000000" +
            "020103000100000008000000" +
            "030103000100000008000000" +
            "060103000100000001000000" +
            "11010400010000007A000000" +
            "150103000100000001000000" +
            "160104000100000002000000" +
            "17010400010000000C000000" +
            "00000000789C637068F80F0002C301C0");
        if (legacy)
        {
            BinaryPrimitives.WriteUInt16LittleEndian(encoded.AsSpan(CompressionValueOffset), LegacyDeflate);
        }

        await using var stream = new MemoryStream(encoded);
#if WPF_ORACLE
        BitmapSource source = new TiffBitmapDecoder(stream, BitmapCreateOptions.None, BitmapCacheOption.OnLoad).Frames[0];
#else
        BitmapSource source = new SkiaImageDecoder().Decode(encoded);
#endif
        var converted = new FormatConvertedBitmap(source, PixelFormats.Bgra32, null, 0);
        byte[] actual = new byte[Stride * Side];
        converted.CopyPixels(actual, Stride, 0);
        await Assert.That(source.PixelWidth).IsEqualTo(Side);
        await Assert.That(source.PixelHeight).IsEqualTo(Side);
        await Assert.That(actual.SequenceEqual(Convert.FromHexString("000000FF404040FF808080FFFFFFFFFF"))).IsTrue();
    }
}
