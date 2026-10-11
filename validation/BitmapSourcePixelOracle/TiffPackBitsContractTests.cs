// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.IO;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace RPF.Wpf.Skia.Tests;

/// <summary>Compares PackBits TIFF decoding with the WPF codec.</summary>
[NotInParallel]
public sealed class TiffPackBitsContractTests
{
    /// <summary>A two-strip RGBA TIFF with PackBits literal runs.</summary>
    private static readonly byte[] Encoded = Convert.FromHexString(
        "49492A00080000000A00" +
        "000104000100000002000000" +
        "010104000100000002000000" +
        "020103000400000086000000" +
        "030103000100000005800000" +
        "060103000100000002000000" +
        "11010400020000008E000000" +
        "150103000100000004000000" +
        "160104000100000001000000" +
        "170104000200000096000000" +
        "520103000100000002000000" +
        "000000000800080008000800" +
        "9E000000A70000000900000009000000" +
        "07FF00008000FF00FF070000FF40402010FF");

    /// <summary>Decodes two rows in separate strips while retaining straight alpha.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task MultipleRgbaStripsDecode()
    {
        const int Side = 2;
        const int Stride = 8;
        await using var stream = new MemoryStream(Encoded);
#if WPF_ORACLE
        BitmapSource source = new TiffBitmapDecoder(stream, BitmapCreateOptions.None, BitmapCacheOption.OnLoad).Frames[0];
#else
        BitmapSource source = new SkiaImageDecoder().Decode(Encoded);
#endif
        var converted = new FormatConvertedBitmap(source, PixelFormats.Bgra32, null, 0);
        byte[] actual = new byte[Stride * Side];
        converted.CopyPixels(actual, Stride, 0);
        await Assert.That(source.PixelWidth).IsEqualTo(Side);
        await Assert.That(source.PixelHeight).IsEqualTo(Side);
        await Assert.That(actual.SequenceEqual(Convert.FromHexString("0000FF8000FF00FFFF000040102040FF"))).IsTrue();
    }

#if !WPF_ORACLE
    /// <summary>A truncated second compressed strip is rejected.</summary>
    /// <returns>The asynchronous assertion.</returns>
    [Test]
    public async Task TruncatedSecondStripIsRejected()
    {
        byte[] truncated = Encoded[..^1];
        await Assert.That(() => new SkiaImageDecoder().Decode(truncated)).Throws<FormatException>();
    }
#endif
}
