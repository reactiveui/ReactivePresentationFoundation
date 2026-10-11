// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.IO;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace RPF.Wpf.Skia.Tests;

/// <summary>Compares big-endian, multi-strip grayscale TIFF pixels with WPF.</summary>
[NotInParallel]
public sealed class TiffGrayscaleContractTests
{
    /// <summary>Checks both TIFF grayscale interpretations using two separate row strips.</summary>
    /// <param name="blackIsZero">Whether zero represents black.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task BigEndianGrayscaleStripsDecode(bool blackIsZero)
    {
        const int PhotometricLowByte = 67;
        const int Side = 2;
        const int Stride = 8;
        byte[] encoded = Convert.FromHexString(
            "4D4D002A000000080009" +
            "010000040000000100000002" +
            "010100040000000100000002" +
            "010200030000000100080000" +
            "010300030000000100010000" +
            "010600030000000100000000" +
            "01110004000000020000007A" +
            "011500030000000100010000" +
            "011600040000000100000001" +
            "011700040000000200000082" +
            "000000000000008A0000008C0000000200000002004080FF");
        encoded[PhotometricLowByte] = blackIsZero ? (byte)1 : (byte)0;
        await using var stream = new MemoryStream(encoded);
#if WPF_ORACLE
        BitmapSource source = new TiffBitmapDecoder(stream, BitmapCreateOptions.None, BitmapCacheOption.OnLoad).Frames[0];
#else
        BitmapSource source = new SkiaImageDecoder().Decode(encoded);
#endif
        var converted = new FormatConvertedBitmap(source, PixelFormats.Bgra32, null, 0);
        byte[] actual = new byte[Stride * Side];
        converted.CopyPixels(actual, Stride, 0);
        byte[] expected = Convert.FromHexString(blackIsZero
            ? "000000FF404040FF808080FFFFFFFFFF"
            : "FFFFFFFFBFBFBFFF7F7F7FFF000000FF");
        await Assert.That(source.PixelWidth).IsEqualTo(Side);
        await Assert.That(source.PixelHeight).IsEqualTo(Side);
        await Assert.That(actual.SequenceEqual(expected)).IsTrue();
    }
}
