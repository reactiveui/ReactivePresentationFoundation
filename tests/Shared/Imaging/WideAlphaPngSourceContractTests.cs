// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.IO;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace RPF.Wpf.Skia.Tests;

/// <summary>Checks native source pixels for sixteen-bit PNGs with alpha.</summary>
[NotInParallel]
#if WPF_ORACLE
[TUnit.Core.Executors.STAThreadExecutor]
#endif
public sealed class WideAlphaPngSourceContractTests
{
    /// <summary>Checks native premultiplied source pixels and clone/crop behavior.</summary>
    /// <param name="png">The encoded PNG.</param>
    /// <param name="expectedHex">The full WPF source bytes.</param>
    /// <param name="image">Whether to load through BitmapImage.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(
        "iVBORw0KGgoAAAANSUhEUgAAAAYAAAABEAYAAACtWQOzAAAAIElEQVR4nGMQMgmrmLWHgQFK/4fQjFB+PZTfAOX//w8ApnsTee4oyEgAAAAASUVORK5CYII=",
        "0000000000000000010000014D2B097F4D2B09809A5612FF",
        false)]
    [Arguments(
        "iVBORw0KGgoAAAANSUhEUgAAAAYAAAABEAYAAACtWQOzAAAAIElEQVR4nGMQMgmrmLWHgQFK/4fQjFB+PZTfAOX//w8ApnsTee4oyEgAAAAASUVORK5CYII=",
        "0000000000000000010000014D2B097F4D2B09809A5612FF",
        true)]
    [Arguments(
        "iVBORw0KGgoAAAANSUhEUgAAAAcAAAABEAQAAADokqAGAAAAJklEQVR42mMQMmFgMAlj+B9WwchQMav+/6w9DQx77v1nuPfh/38AjLANaliEPREAAAAASUVORK5CYII=",
        "0000000000000000000000013C3C3C7F4D4D4D80BCBCBCFFDEDEDEFF",
        false)]
    [Arguments(
        "iVBORw0KGgoAAAANSUhEUgAAABAAAAABEAAAAACigq3AAAAAAnRSTlOAAE0QVXMAAAAgSURBVHicBcGBAQAwDIIwvFz3eFkCEMp4GJI61u0UTz+MiA14f6b94wAAAABJRU5ErkJggg==",
        "000000FF000000FF000000FF000000FF000000FF000000FF010101FF010101FF7F7F7FFF00000000808080FF808080FFFEFEFEFFFFFFFFFFFFFFFFFFFFFFFFFF",
        true)]
    public async Task DefaultSourcePreservesNativePixels(string png, string expectedHex, bool image)
    {
        const int Channels = 4;
        const int CropX = 2;
        const int CropWidth = 3;
        byte[] encoded = Convert.FromBase64String(png);
        await using var stream = new MemoryStream(encoded);
#if !WPF_ORACLE
        ImageServices.Decoder = new SkiaImageDecoder();
#endif
        BitmapSource source;
        if (image)
        {
            var value = new BitmapImage();
            value.BeginInit();
            value.StreamSource = stream;
            value.CacheOption = BitmapCacheOption.OnLoad;
            value.EndInit();
            source = value;
        }
        else
        {
#if WPF_ORACLE
            source = new PngBitmapDecoder(stream, BitmapCreateOptions.None, BitmapCacheOption.OnLoad).Frames[0];
#else
            source = ImageServices.Decoder.Decode(encoded);
#endif
        }

        var clone = source.Clone();
        await Assert.That(source.Format).IsEqualTo(PixelFormats.Pbgra32);
        await Assert.That(clone.Format).IsEqualTo(PixelFormats.Pbgra32);
        await Assert.That(source.Palette).IsNull();
        byte[] expected = Convert.FromHexString(expectedHex);
        byte[] actual = new byte[expected.Length];
        clone.CopyPixels(actual, actual.Length, 0);
        await Assert.That(actual.SequenceEqual(expected)).IsTrue();
        byte[] crop = new byte[CropWidth * Channels];
        clone.CopyPixels(new(CropX, 0, CropWidth, 1), crop, crop.Length, 0);
        await Assert.That(crop.SequenceEqual(expected.AsSpan(CropX * Channels, crop.Length).ToArray())).IsTrue();
#if !WPF_ORACLE
        await Assert.That(source.GetEncodedBytes().SequenceEqual(encoded)).IsTrue();
#endif
    }

    /// <summary>Checks multirow native source crops and padded destination buffers.</summary>
    /// <param name="png">The encoded PNG.</param>
    /// <param name="expectedCrop">The expected WPF crop.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(
        "iVBORw0KGgoAAAANSUhEUgAAAAYAAAACEAYAAAArzXEdAAAAQElEQVR4nGMQMgmrmLWHgQFK/4fQjFB+PZTfAOX//8/AwAAi/v8HMxn+/xcyAUGIgtVnjY3r/4MgA5is/8/IAABcaSmpCWIipwAAAABJRU5ErkJggg==",
        "010000014D2B097F4D2B0980090909802211043300000000")]
    [Arguments(
        "iVBORw0KGgoAAAANSUhEUgAAAAYAAAACEAQAAACBxLmWAAAAMklEQVR4nB3BAREAIAwDsccCVoa/oaMWsFALaCp3JMggE3kgd+SNnAD55tqcW9UhncEDf0EZm6DSCSIAAAAASUVORK5CYII=",
        "010101014D4D4D7F4D4D4D80090909802222223300000000")]
    [Arguments(
        "iVBORw0KGgoAAAANSUhEUgAAAAYAAAACEAAAAAAOpi7BAAAAAnRSTlMAgJsrThgAAAAcSURBVHicBcGBAQAgDAIgvFy7fAFEzXMi6c26fTwrBoG6ZYWVAAAAAElFTkSuQmCC",
        "000000FF00000000000000FF7F7F7FFF808080FF808080FF")]
    public async Task DefaultSourceCopiesMultirowCrop(string png, string expectedCrop)
    {
        const int CropX = 2;
        const int CropWidth = 3;
        const int CropHeight = 2;
        const int Stride = 12;
        byte[] encoded = Convert.FromBase64String(png);
        await using var stream = new MemoryStream(encoded);
#if WPF_ORACLE
        BitmapSource source = new PngBitmapDecoder(stream, BitmapCreateOptions.None, BitmapCacheOption.OnLoad).Frames[0];
#else
        ImageServices.Decoder = new SkiaImageDecoder();
        BitmapSource source = ImageServices.Decoder.Decode(encoded);
#endif
        byte[] actual = new byte[Stride * CropHeight];
        source.CopyPixels(new(CropX, 0, CropWidth, CropHeight), actual, Stride, 0);
        await Assert.That(Convert.ToHexString(actual)).IsEqualTo(expectedCrop);
    }

    /// <summary>Checks the full-precision transparency key for a sixteen-bit RGB source.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task DefaultRgb16TransparencyKeyPreservesNativePixels()
    {
        const int Stride = 8;
        const string Png = "iVBORw0KGgoAAAANSUhEUgAAAAIAAAABEAIAAAAr0DSeAAAABnRSTlMSNFZ4mryJ5E7mAAAAE0lEQVR4nGMQMgmrmLVHyBREAgAazgTWDkmTfwAAAABJRU5ErkJggg==";
        byte[] encoded = Convert.FromBase64String(Png);
        await using var stream = new MemoryStream(encoded);
#if WPF_ORACLE
        BitmapSource source = new PngBitmapDecoder(stream, BitmapCreateOptions.None, BitmapCacheOption.OnLoad).Frames[0];
#else
        ImageServices.Decoder = new SkiaImageDecoder();
        BitmapSource source = ImageServices.Decoder.Decode(encoded);
#endif
        await Assert.That(source.Format).IsEqualTo(PixelFormats.Pbgra32);
        byte[] actual = new byte[Stride];
        source.CopyPixels(actual, Stride, 0);
        await Assert.That(Convert.ToHexString(actual)).IsEqualTo("000000009A5612FF");
    }
}
