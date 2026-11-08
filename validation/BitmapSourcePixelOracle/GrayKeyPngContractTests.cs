// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.IO;
using System.Windows.Media;
using System.Windows.Media.Imaging;
#if !WPF_ORACLE
using RPF.Presentation;
#endif

namespace RPF.Wpf.Skia.Tests;

/// <summary>Compares grayscale PNG transparency keys with WPF's indexed source representation.</summary>
[NotInParallel]
#if WPF_ORACLE
[TUnit.Core.Executors.STAThreadExecutor]
#endif
public sealed class GrayKeyPngContractTests
{
    /// <summary>Preserves native samples and palette through same-format conversion.</summary>
    /// <param name="depth">The PNG sample size.</param>
    /// <param name="key">The transparent palette index.</param>
    /// <param name="png">The encoded grayscale PNG.</param>
    /// <param name="expectedBytes">The WPF packed source pixels.</param>
    /// <param name="image">Whether to load through BitmapImage.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(1, 0, "iVBORw0KGgoAAAANSUhEUgAAAAkAAAABAQAAAAAkubnQAAAAAnRSTlMAAHaTzTgAAAALSURBVHicY4hqAAABNwDbsTBKGgAAAABJRU5ErkJggg==", "5A80", false)]
    [Arguments(2, 2, "iVBORw0KGgoAAAANSUhEUgAAAAkAAAABAgAAAABjGcMAAAAAAnRSTlMAApidrBQAAAAMSURBVHicY5Ce7AAAAbsA7/S6bAYAAAAASUVORK5CYII=", "1B9340", true)]
    [Arguments(2, 0, "iVBORw0KGgoAAAANSUhEUgAAAAkAAAABAgAAAABjGcMAAAAAAnRSTlMABHH+CSEAAAAMSURBVHicY5Ce7AAAAbsA7/S6bAYAAAAASUVORK5CYII=", "1B9340", false)]
    [Arguments(4, 7, "iVBORw0KGgoAAAANSUhEUgAAAAkAAAABBAAAAADsWTagAAAAAnRSTlMAB+j3WJsAAAAOSURBVHicY2BU7/vsAAAEdwHqY7jDlgAAAABJRU5ErkJggg==", "01278EF340", false)]
    [Arguments(4, 9, "iVBORw0KGgoAAAANSUhEUgAAAAkAAAABBAAAAADsWTagAAAAAnRSTlMACQ9PdZwAAAAOSURBVHicY2BU7/vsAAAEdwHqY7jDlgAAAABJRU5ErkJggg==", "01278EF340", true)]
    [Arguments(8, 128, "iVBORw0KGgoAAAANSUhEUgAAAAQAAAABCAAAAADcV1ARAAAAAnRSTlMAgJsrThgAAAANSURBVHicY2BwaPgPAALEAcA4vmGRAAAAAElFTkSuQmCC", "004080FF", true)]
    public async Task SourceAndIdentityRetainIndexedPixels(int depth, int key, string png, string expectedBytes, bool image)
    {
        const int AlphaThreshold = 50;
        const int TwoBits = 2;
        const int FourBits = 4;
        BitmapSource source = LoadPng(png, image);
        PixelFormat format = depth switch { 1 => PixelFormats.Indexed1, TwoBits => PixelFormats.Indexed2, FourBits => PixelFormats.Indexed4, _ => PixelFormats.Indexed8 };
        await Assert.That(source.Format).IsEqualTo(format);
        int count = 1 << depth;
        var palette = source.Palette!;
        await Assert.That(palette.Colors.Count).IsEqualTo(count);
        for (int index = 0; index < count; index++)
        {
            byte gray = (byte)((index * byte.MaxValue) / (count - 1));
            Color color = index == key ? Color.FromArgb(0, 0, 0, 0) : Color.FromRgb(gray, gray, gray);
            await Assert.That(palette.Colors[index]).IsEqualTo(color);
        }

        byte[] expected = Convert.FromHexString(expectedBytes);
        byte[] actual = new byte[expected.Length];
        source.CopyPixels(actual, actual.Length, 0);
        await Assert.That(actual.SequenceEqual(expected)).IsTrue();
#if !WPF_ORACLE
        byte[] saved = source.GetEncodedBytes();
        await Assert.That(saved.SequenceEqual(Convert.FromBase64String(png))).IsTrue();
        saved[0] = 0;
        await Assert.That(source.GetEncodedBytes().SequenceEqual(Convert.FromBase64String(png))).IsTrue();
#endif
        var converted = new FormatConvertedBitmap(source, format, new BitmapPalette([Colors.Red]), AlphaThreshold);
        Array.Clear(actual);
        converted.CopyPixels(actual, actual.Length, 0);
        await Assert.That(actual.SequenceEqual(expected)).IsTrue();
        await Assert.That(converted.Palette!.Colors.SequenceEqual(palette.Colors)).IsTrue();
    }

    /// <summary>Uses the indexed transparent-black palette entry for a different output format.</summary>
    /// <param name="threshold">The alpha threshold.</param>
    /// <param name="expectedBytes">The WPF packed output.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(0.0, "0102")]
    [Arguments(50.0, "0132")]
    public async Task ConvertingToIndexed4UsesSourcePalette(double threshold, string expectedBytes)
    {
        const string Png = "iVBORw0KGgoAAAANSUhEUgAAAAQAAAABCAAAAADcV1ARAAAAAnRSTlMAgJsrThgAAAANSURBVHicY2BwaPgPAALEAcA4vmGRAAAAAElFTkSuQmCC";
        const byte Gray = 64;
        var bitmap = new FormatConvertedBitmap(LoadPng(Png, false), PixelFormats.Indexed4, null!, threshold);
        Color[] expected = threshold > 0
            ? [Colors.Black, Color.FromRgb(Gray, Gray, Gray), Colors.White, Color.FromArgb(0, 0, 0, 0)]
            : [Colors.Black, Color.FromRgb(Gray, Gray, Gray), Colors.White];
        await Assert.That(bitmap.Palette!.Colors.SequenceEqual(expected)).IsTrue();
        byte[] actual = new byte[2];
        bitmap.CopyPixels(actual, actual.Length, 0);
        await Assert.That(Convert.ToHexString(actual)).IsEqualTo(expectedBytes);
    }

    /// <summary>Checks row alignment and non-byte-aligned crops for indexed PNGs.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task MultirowSourceAndIdentityCopyPackedRegions()
    {
        const int Stride = 2;
        const int Height = 3;
        const int CropWidth = 3;
        const int CropHeight = 2;
        const byte UsedBits = 0xFC;
        const byte FirstRow = 0x90;
        const byte SecondRow = 0xB0;
        const string Png = "iVBORw0KGgoAAAANSUhEUgAAAAUAAAADAgAAAAA07YKFAAAAAnRSTlMAApidrBQAAAARSURBVHicY5BmYHhygCHHAQAJbQJssilkPwAAAABJRU5ErkJggg==";
        var source = LoadPng(Png, true);
        var identity = new FormatConvertedBitmap(source, PixelFormats.Indexed2, null!, 0);
        byte[] full = new byte[Stride * Height];
        identity.CopyPixels(full, Stride, 0);
        await Assert.That(Convert.ToHexString(full)).IsEqualTo("1B00E4C06C40");
        byte[] crop = new byte[CropHeight];
        identity.CopyPixels(new(1, 1, CropWidth, CropHeight), crop, 1, 0);
        await Assert.That((byte)(crop[0] & UsedBits)).IsEqualTo(FirstRow);
        await Assert.That((byte)(crop[1] & UsedBits)).IsEqualTo(SecondRow);
    }

#if !WPF_ORACLE
    /// <summary>Checks that the RPF decoder host bridge owns its encoded and native snapshots.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task HostSnapshotOwnsEncodedBytesAndNativePixels()
    {
        const int Dpi = 96;
        const int Width = 2;
        byte[] pixels = [0x40];
        var source = BitmapSource.Create(Width, 1, Dpi, Dpi, PixelFormats.Indexed1, new([Colors.Black, Colors.White]), pixels, 1);
        byte[] encoded = [11, 22, 33];
        var snapshot = BitmapSourceHost.CreateEncodedSnapshot(encoded, source);
        encoded[0] = 0;
        pixels[0] = 0;
        await Assert.That(Convert.ToHexString(snapshot.GetEncodedBytes())).IsEqualTo("0B1621");
        await Assert.That(snapshot.Format).IsEqualTo(PixelFormats.Indexed1);
        byte[] actual = new byte[1];
        snapshot.CopyPixels(actual, 1, 0);
        await Assert.That(actual[0]).IsEqualTo((byte)0x40);
    }
#endif

    /// <summary>Loads a PNG through a decoder or BitmapImage.</summary>
    /// <param name="png">The encoded PNG.</param>
    /// <param name="image">Whether to use BitmapImage.</param>
    /// <returns>The initialized bitmap.</returns>
    private static BitmapSource LoadPng(string png, bool image)
    {
        byte[] encoded = Convert.FromBase64String(png);
        using var stream = new MemoryStream(encoded);
#if !WPF_ORACLE
        ImageServices.Decoder = new SkiaImageDecoder();
#endif
        if (image)
        {
            var bitmap = new BitmapImage();
            bitmap.BeginInit();
            bitmap.StreamSource = stream;
            bitmap.CacheOption = BitmapCacheOption.OnLoad;
            bitmap.EndInit();
            return bitmap;
        }

#if WPF_ORACLE
        return new PngBitmapDecoder(stream, BitmapCreateOptions.None, BitmapCacheOption.OnLoad).Frames[0];
#else
        return ImageServices.Decoder.Decode(encoded);
#endif
    }
}
