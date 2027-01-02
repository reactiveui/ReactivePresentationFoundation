// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Buffers.Binary;
using System.IO;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace RPF.Wpf.Skia.Tests;

/// <summary>Checks ICO frame selection, native pixels and optional values against WPF 10.0.13.</summary>
[NotInParallel]
#if WPF_ORACLE
[TUnit.Core.Executors.STAThreadExecutor]
#endif
public sealed class IcoFrameContractTests
{
    /// <summary>Width and height of a small square fixture.</summary>
    private const int SmallDimension = 2;

    /// <summary>Width of the alpha fixture and height of the largest square.</summary>
    private const int LargeDimension = 3;

    /// <summary>Number of pixels in the small square fixture.</summary>
    private const int SmallSquarePixelCount = 4;

    /// <summary>Number of pixels in the large square fixture.</summary>
    private const int LargeSquarePixelCount = 9;

    /// <summary>Bytes between icon directory entries and payloads.</summary>
    private const int DirectoryGap = 7;

    /// <summary>Directory size used to test a mismatched payload size.</summary>
    private const int AdvertisedDimension = 16;

    /// <summary>Index depth of four bits per pixel.</summary>
    private const int Indexed4Depth = 4;

    /// <summary>Index depth of eight bits per pixel.</summary>
    private const int Indexed8Depth = 8;

    /// <summary>True-color depth without an alpha channel.</summary>
    private const int Bgr24Depth = 24;

    /// <summary>Depth of an uncompressed RGB555 DIB.</summary>
    private const int Rgb555Depth = 16;

    /// <summary>True-color depth with an alpha channel.</summary>
    private const int Bgra32Depth = 32;

    /// <summary>Payload selector for a 32-bit image whose alpha bytes are zero.</summary>
    private const int ZeroAlpha32Depth = -32;

    /// <summary>Number of bytes per BGRA pixel.</summary>
    private const int BytesPerPixel = 4;

    /// <summary>Offset of the blue channel within each pixel.</summary>
    private const int BlueChannelOffset = 2;

    /// <summary>Offset of the alpha channel within each pixel.</summary>
    private const int AlphaChannelOffset = 3;

    /// <summary>Hexadecimal character offset after the first pixel.</summary>
    private const int CroppedHexOffset = 8;

    /// <summary>Byte count for a 256-pixel monochrome mask.</summary>
    private const int WideMaskBytes = 32;

    /// <summary>Size of a BITMAPINFOHEADER in bytes.</summary>
    private const int DibHeaderSize = 40;

    /// <summary>ICO DIB height includes both image and mask.</summary>
    private const int CombinedBitmapHeightFactor = 2;

    /// <summary>Largest dimension represented by an ICO directory byte.</summary>
    private const int MaximumDirectoryDimension = 256;

    /// <summary>Resolution of the fixture images.</summary>
    private const double DefaultDpi = 96D;

    /// <summary>Bits in a byte.</summary>
    private const int BitsPerByte = 8;

    /// <summary>Offset used to round bit counts up to full bytes.</summary>
    private const int BitRoundingOffset = BitsPerByte - 1;

    /// <summary>Mask for the three meaningful bits in the one-bit fixture.</summary>
    private const byte Indexed1TrailingBitsMask = 224;

    /// <summary>Mask for the final meaningful nibble in the four-bit fixture.</summary>
    private const byte Indexed4TrailingBitsMask = 240;

    /// <summary>First palette entry's alpha channel.</summary>
    private const byte FirstPaletteAlpha = 99;

    /// <summary>First palette entry's red channel.</summary>
    private const byte FirstPaletteRed = 30;

    /// <summary>First palette entry's green channel.</summary>
    private const byte FirstPaletteGreen = 20;

    /// <summary>First palette entry's blue channel.</summary>
    private const byte FirstPaletteBlue = 10;

    /// <summary>Second palette entry's alpha channel.</summary>
    private const byte SecondPaletteAlpha = 77;

    /// <summary>Second palette entry's red channel.</summary>
    private const byte SecondPaletteRed = 60;

    /// <summary>Second palette entry's green channel.</summary>
    private const byte SecondPaletteGreen = 50;

    /// <summary>Second palette entry's blue channel.</summary>
    private const byte SecondPaletteBlue = 40;

    /// <summary>Encoded red one-pixel PNG.</summary>
    private const string RedPng = "iVBORw0KGgoAAAANSUhEUgAAAAEAAAABCAYAAAAfFcSJAAAAAXNSR0IArs4c6QAAAARnQU1BAACxjwv8YQUAAAAJcEhZcwAADsMA" +
        "AA7DAcdvqGQAAAANSURBVBhXY/jPwPAfAAUAAf+mXJtdAAAAAElFTkSuQmCC";

    /// <summary>Encoded green one-pixel PNG.</summary>
    private const string GreenPng = "iVBORw0KGgoAAAANSUhEUgAAAAEAAAABCAYAAAAfFcSJAAAAAXNSR0IArs4c6QAAAARnQU1BAACxjwv8YQUAAAAJcEhZcwAADsMA" +
        "AA7DAcdvqGQAAAANSURBVBhXY2D4z/AfAAQBAf9eLuGlAAAAAElFTkSuQmCC";

    /// <summary>Encoded blue two-pixel PNG.</summary>
    private const string BluePng = "iVBORw0KGgoAAAANSUhEUgAAAAIAAAABCAYAAAD0In+KAAAAAXNSR0IArs4c6QAAAARnQU1BAACxjwv8YQUAAAAJcEhZcwAADsMA" +
        "AA7DAcdvqGQAAAARSURBVBhXY2Rg+P+fgYGBAQALBwIA/nRFXgAAAABJRU5ErkJggg==";

    /// <summary>Encoded three-pixel PNG with varying alpha.</summary>
    private const string AlphaPng = "iVBORw0KGgoAAAANSUhEUgAAAAMAAAABCAYAAAAb4BS0AAAAAXNSR0IArs4c6QAAAARnQU1BAACxjwv8YQUAAAAJcEhZcwAADsMA" +
        "AA7DAcdvqGQAAAAVSURBVBhXY5QT4WKQk5NrkJOTqwcACUUB8X5Xh0UAAAAASUVORK5CYII=";

    /// <summary>Encoded red square PNG.</summary>
    private const string RedSquarePng = "iVBORw0KGgoAAAANSUhEUgAAAAIAAAACCAYAAABytg0kAAAAAXNSR0IArs4c6QAAAARnQU1BAACxjwv8YQUAAAAJcEhZcwAADsMA" +
        "AA7DAcdvqGQAAAAUSURBVBhXY/zPwPCfgYGBgYkBCgAfFwICHX6R9wAAAABJRU5ErkJggg==";

    /// <summary>Encoded blue square PNG.</summary>
    private const string BlueSquarePng = "iVBORw0KGgoAAAANSUhEUgAAAAMAAAADCAYAAABWKLW/AAAAAXNSR0IArs4c6QAAAARnQU1BAACxjwv8YQUAAAAJcEhZcwAADsMA" +
        "AA7DAcdvqGQAAAAUSURBVBhXY2Rg+P+fAQqYYAwMDgBHVQIEcYk14AAAAABJRU5ErkJggg==";

    /// <summary>Expected straight-alpha pixel bytes.</summary>
    private const string StraightAlpha = "0A141E0028323C8046505AFF";

    /// <summary>Expected masked true-color pixel bytes.</summary>
    private const string MaskedColor = "0A141EFF0000000046505AFF";

    /// <summary>Expected masked indexed pixel bytes.</summary>
    private const string MaskedIndexed = "0A141EFF000000000A141EFF";

    /// <summary>Expected red pixel in BGRA order.</summary>
    private const string RedPixel = "0000FFFF";

    /// <summary>Expected green pixel in BGRA order.</summary>
    private const string GreenPixel = "00FF00FF";

    /// <summary>A mask selecting the middle pixel in a three-pixel row.</summary>
    private const string MiddleMask = "40000000";

    /// <summary>ICO exposes straight BGRA regardless of source depth or PreservePixelFormat.</summary>
    /// <param name="kind">The DIB depth, zero for PNG, or negative for an all-zero-alpha DIB.</param>
    /// <param name="preserve">Whether to preserve native formats.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(0, false)]
    [Arguments(0, true)]
    [Arguments(1, false)]
    [Arguments(1, true)]
    [Arguments(4, false)]
    [Arguments(4, true)]
    [Arguments(8, false)]
    [Arguments(8, true)]
    [Arguments(24, false)]
    [Arguments(24, true)]
    [Arguments(32, false)]
    [Arguments(32, true)]
    [Arguments(-32, false)]
    [Arguments(-32, true)]
    public async Task SourceDepthAlphaAndMaskMatchWpf(int kind, bool preserve)
    {
        ConfigureDecoder();
        byte[] bytes = Icon([Payload(kind)], [LargeDimension], [1], [(ushort)Math.Max(1, Math.Abs(kind))]);
        await using var stream = new MemoryStream(bytes);
        var options = preserve ? BitmapCreateOptions.PreservePixelFormat : BitmapCreateOptions.None;
        var decoder = BitmapDecoder.Create(stream, options, BitmapCacheOption.OnLoad);
        await Assert.That(decoder.Frames.Count).IsEqualTo(1);
        string expected = kind switch
        {
            0 or Bgra32Depth => StraightAlpha,
            Bgr24Depth or ZeroAlpha32Depth => MaskedColor,
            _ => MaskedIndexed,
        };
        await AssertFrame(decoder.Frames[0], LargeDimension, 1, expected);
        var clone = (BitmapFrame)decoder.Frames[0].Clone();
        await Assert.That(Pixels(clone)).IsEqualTo(expected);
        await Assert.That(clone.Format).IsEqualTo(PixelFormats.Bgra32);
        byte[] crop = new byte[8];
        decoder.Frames[0].CopyPixels(new(1, 0, SmallDimension, 1), crop, crop.Length, 0);
        await Assert.That(Convert.ToHexString(crop)).IsEqualTo(expected[CroppedHexOffset..]);
    }

    /// <summary>Different sizes sort ascending; equal-sized PNG entries appear in reverse directory order.</summary>
    /// <param name="reverse">Whether to reverse directory and payload order.</param>
    /// <param name="preserve">Whether to preserve native formats.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(false, false)]
    [Arguments(false, true)]
    [Arguments(true, false)]
    [Arguments(true, true)]
    public async Task EntryOrderAndFirstSelectionMatchWpf(bool reverse, bool preserve)
    {
        ConfigureDecoder();
        byte[][] payloads = [Convert.FromBase64String(RedPng), Convert.FromBase64String(BluePng), Convert.FromBase64String(GreenPng)];
        if (reverse)
        {
            Array.Reverse(payloads);
        }

        byte[] encoded = Icon(payloads, [1, SmallDimension, 1], [1, 1, 1], [Bgra32Depth, Bgra32Depth, Bgra32Depth], DirectoryGap);
        var options = preserve ? BitmapCreateOptions.PreservePixelFormat : BitmapCreateOptions.None;
        await using var stream = new MemoryStream(encoded);
        var decoder = BitmapDecoder.Create(stream, options, BitmapCacheOption.OnLoad);
        string first = reverse ? RedPixel : GreenPixel;
        string second = reverse ? GreenPixel : RedPixel;
        await Assert.That(decoder.Frames.Count).IsEqualTo(LargeDimension);
        await Assert.That(ReferenceEquals(decoder.Frames, decoder.Frames)).IsTrue();
        await AssertFrame(decoder.Frames[0], 1, 1, first);
        await AssertFrame(decoder.Frames[1], 1, 1, second);
        await AssertFrame(decoder.Frames[2], SmallDimension, 1, "FF0000FFFF0000FF");
        await Assert.That(ReferenceEquals(decoder.Frames[0].Decoder, decoder)).IsTrue();

        await using var frameStream = new MemoryStream(encoded);
        var frame = BitmapFrame.Create(frameStream, options, BitmapCacheOption.OnLoad);
        await AssertFrame(frame, 1, 1, first);
        await using var imageStream = new MemoryStream(encoded);
        var image = new BitmapImage();
        image.BeginInit();
        image.CacheOption = BitmapCacheOption.OnLoad;
        image.CreateOptions = options;
        image.StreamSource = imageStream;
        image.EndInit();
        await Assert.That(Pixels(image)).IsEqualTo(first);
        await Assert.That(image.PixelWidth).IsEqualTo(1);
        await Assert.That(image.PixelHeight).IsEqualTo(1);
        await Assert.That(image.Format).IsEqualTo(PixelFormats.Bgra32);
    }

    /// <summary>All directory permutations of square PNG images sort from smallest to largest.</summary>
    /// <param name="a">The first source index.</param>
    /// <param name="b">The second source index.</param>
    /// <param name="c">The third source index.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(0, 1, 2)]
    [Arguments(0, 2, 1)]
    [Arguments(1, 0, 2)]
    [Arguments(1, 2, 0)]
    [Arguments(2, 0, 1)]
    [Arguments(2, 1, 0)]
    public async Task SquarePngPermutationOrderMatchesWpf(int a, int b, int c)
    {
        ConfigureDecoder();
        byte[][] images = [Convert.FromBase64String(RedPng), Convert.FromBase64String(RedSquarePng), Convert.FromBase64String(BlueSquarePng)];
        await using var stream = new MemoryStream(Icon([images[a], images[b], images[c]], [a + 1, b + 1, c + 1], [a + 1, b + 1, c + 1], [Bgra32Depth, Bgra32Depth, Bgra32Depth]));
        var frames = BitmapDecoder.Create(stream, BitmapCreateOptions.None, BitmapCacheOption.OnLoad).Frames;
        await Assert.That(frames.Count).IsEqualTo(LargeDimension);
        await AssertFrame(frames[0], 1, 1, RedPixel);
        await AssertFrame(frames[1], SmallDimension, SmallDimension, string.Concat(Enumerable.Repeat(RedPixel, SmallSquarePixelCount)));
        await AssertFrame(frames[2], LargeDimension, LargeDimension, string.Concat(Enumerable.Repeat("FF0000FF", LargeSquarePixelCount)));
    }

#if WPF_ORACLE
    /// <summary>DIB palettes become BGRA and sort ahead of the same-sized RGBA PNG.</summary>
    /// <param name="reverse">Whether to reverse the directory order.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task MixedPngAndDibEntriesRemainIndependent(bool reverse)
    {
        ConfigureDecoder();
        byte[][] payloads = [Payload(Indexed8Depth), Payload(0)];
        ushort[] depths = [8, 32];
        if (reverse)
        {
            Array.Reverse(payloads);
            Array.Reverse(depths);
        }

        await using var stream = new MemoryStream(Icon(payloads, [LargeDimension, LargeDimension], [1, 1], depths));
        var decoder = BitmapDecoder.Create(stream, BitmapCreateOptions.None, BitmapCacheOption.OnLoad);
        await Assert.That(decoder.Frames.Count).IsEqualTo(SmallDimension);
        await AssertFrame(decoder.Frames[0], LargeDimension, 1, MaskedIndexed);
        await AssertFrame(decoder.Frames[1], LargeDimension, 1, StraightAlpha);
    }
#endif

    /// <summary>ICO optional container values and frame metadata are absent.</summary>
    /// <param name="kind">The PNG or DIB source.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(0)]
    [Arguments(8)]
    [Arguments(32)]
    public async Task OptionalValuesAndFrameThumbnailsMatchWpf(int kind)
    {
        ConfigureDecoder();
        await using var stream = new MemoryStream(Icon([Payload(kind)], [LargeDimension], [1], [Bgra32Depth]));
        var decoder = BitmapDecoder.Create(stream, BitmapCreateOptions.None, BitmapCacheOption.OnLoad);
        await Assert.That(decoder.Palette).IsNull();
        await Assert.That(decoder.Metadata).IsNull();
        await Assert.That(decoder.ColorContexts).IsNull();
        await Assert.That(decoder.Preview).IsNull();
        await Assert.That(decoder.Thumbnail).IsNull();
        var frame = decoder.Frames[0];
        await Assert.That(frame.Metadata).IsNull();
        await Assert.That(frame.ColorContexts).IsNull();
    }

    /// <summary>WPF thumbnails preserve native DIB formats, palettes and masked source pixels.</summary>
    /// <param name="kind">The original payload depth, zero for PNG, or negative for zero-alpha DIB.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(0)]
    [Arguments(1)]
    [Arguments(4)]
    [Arguments(8)]
    [Arguments(24)]
    [Arguments(32)]
    [Arguments(-32)]
    public async Task NativeFrameThumbnailMatchesWpf(int kind)
    {
        ConfigureDecoder();
        await using var stream = new MemoryStream(Icon([Payload(kind)], [LargeDimension], [1], [Bgra32Depth]));
        var frame = BitmapDecoder.Create(stream, BitmapCreateOptions.None, BitmapCacheOption.OnLoad).Frames[0];
        var thumbnail = frame.Thumbnail;
        await Assert.That(thumbnail).IsNotNull();
        await Assert.That(ReferenceEquals(thumbnail, frame.Thumbnail)).IsTrue();
        await Assert.That(ReferenceEquals(thumbnail, frame)).IsFalse();
        PixelFormat format = kind switch
        {
            1 => PixelFormats.Indexed1,
            Indexed4Depth => PixelFormats.Indexed4,
            Indexed8Depth => PixelFormats.Indexed8,
            Bgr24Depth => PixelFormats.Bgr24,
            _ => PixelFormats.Bgra32,
        };
        string expected = kind switch
        {
            1 => "00",
            Indexed4Depth => "0000",
            Indexed8Depth => "000000",
            Bgr24Depth => "0A141E00000046505A",
            ZeroAlpha32Depth => MaskedColor,
            _ => StraightAlpha,
        };
        await Assert.That(thumbnail!.Format).IsEqualTo(format);
        await Assert.That(thumbnail.PixelWidth).IsEqualTo(LargeDimension);
        await Assert.That(thumbnail.PixelHeight).IsEqualTo(1);
        await Assert.That(thumbnail.DpiX).IsEqualTo(DefaultDpi);
        await Assert.That(thumbnail.DpiY).IsEqualTo(DefaultDpi);
        await Assert.That(thumbnail.IsFrozen).IsTrue();
        int stride = ((LargeDimension * format.BitsPerPixel) + BitRoundingOffset) / BitsPerByte;
        byte[] pixels = new byte[stride];
        thumbnail.CopyPixels(pixels, stride, 0);

        // WIC does not initialize unused trailing bits beyond the logical image width.
        if (kind == 1)
        {
            pixels[^1] &= Indexed1TrailingBitsMask;
        }
        else if (kind == Indexed4Depth)
        {
            pixels[^1] &= Indexed4TrailingBitsMask;
        }

        await Assert.That(Convert.ToHexString(pixels)).IsEqualTo(expected);
        await AssertThumbnailPalette(thumbnail, kind);
    }

    /// <summary>Checks WPF's indexed thumbnail lookup when a dark palette entry is close to black.</summary>
    /// <param name="depth">The indexed pixel depth.</param>
    /// <param name="blue">The first palette entry's blue channel.</param>
    /// <param name="expected">The first thumbnail byte, excluding unused trailing bits.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(1, 8, 224)]
    [Arguments(1, 16, 0)]
    [Arguments(4, 8, 17)]
    [Arguments(4, 16, 0)]
    [Arguments(8, 8, 1)]
    [Arguments(8, 16, 0)]
    public async Task IndexedThumbnailMapsDarkPaletteColors(int depth, byte blue, byte expected)
    {
        ConfigureDecoder();
        const int Alignment = 4;
        byte[] palette = [blue, 0, 0, 0, 0, 0, 0, 0];
        byte[] payload = Dib(LargeDimension, 1, (ushort)depth, new byte[Alignment], new byte[Alignment], palette);
        await using var stream = new MemoryStream(Icon([payload], [LargeDimension], [1], [(ushort)depth]));
        var frame = BitmapDecoder.Create(stream, BitmapCreateOptions.None, BitmapCacheOption.OnLoad).Frames[0];
        var thumbnail = frame.Thumbnail;
        await Assert.That(thumbnail).IsNotNull();
        int stride = ((LargeDimension * depth) + BitRoundingOffset) / BitsPerByte;
        byte[] pixels = new byte[stride];
        thumbnail!.CopyPixels(pixels, stride, 0);
        if (depth == 1)
        {
            pixels[0] &= Indexed1TrailingBitsMask;
        }

        await Assert.That(pixels[0]).IsEqualTo(expected);
        await Assert.That(thumbnail.Palette!.Colors[0].B).IsEqualTo(blue);
    }

    /// <summary>Masked black pixels use opaque palette lookup even when the palette has alpha.</summary>
    /// <param name="depth">The indexed pixel depth.</param>
    /// <param name="expected">The expected first byte of packed indices.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(1, 224)]
    [Arguments(4, 17)]
    [Arguments(8, 1)]
    public async Task IndexedThumbnailMapsMaskedBlackAsOpaque(int depth, byte expected)
    {
        ConfigureDecoder();
        const int Alignment = 4;
        byte[] palette = [0, 0, 0, 0, 0, 0, 0, byte.MaxValue];
        byte[] payload = Dib(LargeDimension, 1, (ushort)depth, new byte[Alignment], Convert.FromHexString(MiddleMask), palette);
        await using var stream = new MemoryStream(Icon([payload], [LargeDimension], [1], [(ushort)depth]));
        var frame = BitmapDecoder.Create(stream, BitmapCreateOptions.None, BitmapCacheOption.OnLoad).Frames[0];
        var thumbnail = frame.Thumbnail;
        await Assert.That(thumbnail).IsNotNull();
        int stride = ((LargeDimension * depth) + BitRoundingOffset) / BitsPerByte;
        byte[] pixels = new byte[stride];
        thumbnail!.CopyPixels(pixels, stride, 0);
        if (depth == 1)
        {
            pixels[0] &= Indexed1TrailingBitsMask;
        }

        await Assert.That(pixels[0]).IsEqualTo(expected);
    }

    /// <summary>Maps nonzero source indices through the palette rather than preserving their numeric value.</summary>
    /// <param name="depth">The indexed pixel depth.</param>
    /// <param name="row">The encoded indexed row.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(1, "E0000000")]
    [Arguments(4, "11100000")]
    [Arguments(8, "01010100")]
    public async Task IndexedThumbnailRemapsNonzeroSourceIndices(int depth, string row)
    {
        ConfigureDecoder();
        const int Alignment = 4;
        byte[] palette = [0, 0, 0, byte.MaxValue, 0, 0, 0, 0];
        byte[] payload = Dib(LargeDimension, 1, (ushort)depth, Convert.FromHexString(row), new byte[Alignment], palette);
        await using var stream = new MemoryStream(Icon([payload], [LargeDimension], [1], [(ushort)depth]));
        var thumbnail = BitmapDecoder.Create(stream, BitmapCreateOptions.None, BitmapCacheOption.OnLoad).Frames[0].Thumbnail;
        await Assert.That(thumbnail).IsNotNull();
        int stride = ((LargeDimension * depth) + BitRoundingOffset) / BitsPerByte;
        byte[] pixels = new byte[stride];
        thumbnail!.CopyPixels(pixels, stride, 0);
        if (depth == 1)
        {
            pixels[0] &= Indexed1TrailingBitsMask;
        }

        await Assert.That(pixels[0]).IsEqualTo((byte)0);
    }

    /// <summary>Converts RGB555 DIB pixels to BGRA frames and BGR565 thumbnails with the AND mask.</summary>
    /// <param name="width">The image width.</param>
    /// <param name="source">The padded DIB pixel row.</param>
    /// <param name="mask">The padded AND-mask row.</param>
    /// <param name="expectedFrame">The WPF frame bytes.</param>
    /// <param name="expectedThumbnail">The WPF thumbnail bytes.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(2, "007CE003", "00000000", "0000FFFF00FF00FF", "00F8E007")]
    [Arguments(2, "007CE003", MiddleMask, "0000FFFF00000000", "00F80000")]
    [Arguments(2, "007CE003", "80000000", "0000000000FF00FF", "0000E007")]
    [Arguments(2, "00026000", "00000000", "008400FF001800FF", "2004C000")]
    [Arguments(3, "1F00200000040000", "00000000", "FF0000FF000800FF000008FF", "1F0040000008")]
    [Arguments(3, "1F00200000040000", "20000000", "FF0000FF000800FF00000000", "1F0040000000")]
    [Arguments(3, "1F00200000040000", MiddleMask, "FF0000FF00000000000008FF", "1F0000000008")]
    [Arguments(3, "1F00200000040000", "80000000", "00000000000800FF000008FF", "000040000008")]
    public async Task Rgb555FrameAndThumbnailMatchWpf(int width, string source, string mask, string expectedFrame, string expectedThumbnail)
    {
        ConfigureDecoder();
        byte[] payload = Dib(width, 1, Rgb555Depth, Convert.FromHexString(source), Convert.FromHexString(mask), []);
        await using var stream = new MemoryStream(Icon([payload], [width], [1], [Rgb555Depth]));
        var frame = BitmapDecoder.Create(stream, BitmapCreateOptions.None, BitmapCacheOption.OnLoad).Frames[0];
        var thumbnail = frame.Thumbnail;
        await Assert.That(Pixels(frame)).IsEqualTo(expectedFrame);
        await Assert.That(thumbnail).IsNotNull();
        await Assert.That(thumbnail!.Format).IsEqualTo(PixelFormats.Bgr565);
        var pixels = new byte[width * sizeof(ushort)];
        thumbnail.CopyPixels(pixels, pixels.Length, 0);
        await Assert.That(Convert.ToHexString(pixels)).IsEqualTo(expectedThumbnail);
    }

    /// <summary>Checks bottom-up RGB555 rows and independently positioned mask rows.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task Rgb555RowsAndMasksMatchWpf()
    {
        ConfigureDecoder();
        byte[] payload = Dib(SmallDimension, SmallDimension, Rgb555Depth, Convert.FromHexString("1F00E003007C0000"), Convert.FromHexString("4000000080000000"), []);
        await using var stream = new MemoryStream(Icon([payload], [SmallDimension], [SmallDimension], [Rgb555Depth]));
        var frame = BitmapDecoder.Create(stream, BitmapCreateOptions.None, BitmapCacheOption.OnLoad).Frames[0];
        var thumbnail = frame.Thumbnail;
        await Assert.That(Pixels(frame)).IsEqualTo("00000000000000FFFF0000FF00000000");
        await Assert.That(thumbnail).IsNotNull();
        byte[] pixels = new byte[SmallSquarePixelCount * sizeof(ushort)];
        thumbnail!.CopyPixels(pixels, SmallDimension * sizeof(ushort), 0);
        await Assert.That(Convert.ToHexString(pixels)).IsEqualTo("000000001F000000");
    }

    /// <summary>Checks all RGB555 channel values and both states of the unused high bit.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task Rgb555AllChannelsMatchWpf()
    {
        const int Values = 32;
        const int Channels = 3;
        const int HighBitCases = 2;
        const int ChannelBits = 5;
        const int RedShift = 11;
        const int HighBit = 15;
        const int MaskBytes = 24;
        const int Width = Values * Channels * HighBitCases;
        byte[] row = new byte[Width * sizeof(ushort)];
        byte[] expectedFrame = new byte[Width * BytesPerPixel];
        byte[] expectedThumbnail = new byte[row.Length];
        for (int high = 0; high < HighBitCases; high++)
        {
            for (int channel = 0; channel < Channels; channel++)
            {
                for (int value = 0; value < Values; value++)
                {
                    int pixel = (((high * Channels) + channel) * Values) + value;
                    ushort source = (ushort)((high << HighBit) | (value << (channel * ChannelBits)));
                    BinaryPrimitives.WriteUInt16LittleEndian(row.AsSpan(pixel * sizeof(ushort)), source);
                    expectedFrame[(pixel * BytesPerPixel) + channel] = (byte)((value << 3) | (value >> 2));
                    expectedFrame[(pixel * BytesPerPixel) + AlphaChannelOffset] = byte.MaxValue;
                    int expanded = channel == 1 ? (value << 1) | (value >> 4) : value;
                    int shift = channel switch { 0 => 0, 1 => ChannelBits, _ => RedShift };
                    BinaryPrimitives.WriteUInt16LittleEndian(expectedThumbnail.AsSpan(pixel * sizeof(ushort)), (ushort)(expanded << shift));
                }
            }
        }

        byte[] payload = Dib(Width, 1, Rgb555Depth, row, new byte[MaskBytes], []);
        await using var stream = new MemoryStream(Icon([payload], [Width], [1], [Rgb555Depth]));
        var frame = BitmapDecoder.Create(stream, BitmapCreateOptions.None, BitmapCacheOption.OnLoad).Frames[0];
        var thumbnail = frame.Thumbnail;
        await Assert.That(Pixels(frame)).IsEqualTo(Convert.ToHexString(expectedFrame));
        await Assert.That(thumbnail).IsNotNull();
        byte[] actualThumbnail = new byte[expectedThumbnail.Length];
        thumbnail!.CopyPixels(actualThumbnail, actualThumbnail.Length, 0);
        await Assert.That(Convert.ToHexString(actualThumbnail)).IsEqualTo(Convert.ToHexString(expectedThumbnail));
    }

    /// <summary>Equal-sized, equal-depth DIB entries use reverse directory order for up to three frames.</summary>
    /// <param name="depth">The encoded DIB depth.</param>
    /// <param name="reverse">Whether the directory is reversed.</param>
    /// <param name="count">The number of entries.</param>
    /// <param name="square">Whether the images are square instead of single-row.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(16, false, 2, false)]
    [Arguments(16, true, 2, false)]
    [Arguments(24, false, 2, false)]
    [Arguments(24, true, 2, false)]
    [Arguments(32, false, 2, false)]
    [Arguments(32, true, 2, false)]
    [Arguments(16, false, 3, false)]
    [Arguments(16, true, 3, false)]
    [Arguments(24, false, 3, false)]
    [Arguments(24, true, 3, false)]
    [Arguments(32, false, 3, false)]
    [Arguments(32, true, 3, false)]
    [Arguments(1, false, 2, false)]
    [Arguments(4, true, 2, false)]
    [Arguments(8, false, 2, false)]
    [Arguments(1, true, 3, false)]
    [Arguments(4, false, 3, false)]
    [Arguments(8, true, 3, false)]
    [Arguments(1, false, 3, true)]
    [Arguments(4, true, 3, true)]
    [Arguments(8, false, 3, true)]
    [Arguments(16, false, 3, true)]
    [Arguments(24, true, 3, true)]
    [Arguments(32, false, 3, true)]
    public async Task UniformDibEntriesMatchWpf(int depth, bool reverse, int count, bool square)
    {
        ConfigureDecoder();
        int width = square ? SmallDimension : LargeDimension;
        int height = square ? SmallDimension : 1;
        byte[][] allPayloads = [UniformDib(depth, 1, width, height), UniformDib(depth, SmallDimension, width, height), UniformDib(depth, LargeDimension, width, height)];
        byte[][] payloads = allPayloads[..count];
        if (reverse)
        {
            Array.Reverse(payloads);
        }

        int[] widths = new int[count];
        int[] heights = new int[count];
        ushort[] depths = new ushort[count];
        Array.Fill(widths, width);
        Array.Fill(heights, height);
        Array.Fill(depths, (ushort)depth);
        await using var stream = new MemoryStream(Icon(payloads, widths, heights, depths));
        var decoder = BitmapDecoder.Create(stream, BitmapCreateOptions.None, BitmapCacheOption.OnLoad);
        await Assert.That(decoder.Frames.Count).IsEqualTo(count);
        for (int i = 0; i < count; i++)
        {
            int marker = reverse ? i + 1 : count - i;
            var frame = decoder.Frames[i];
            await Assert.That(Pixels(frame)[..CroppedHexOffset]).IsEqualTo($"{marker * BitsPerByte:X2}0000FF");
            await AssertUniformThumbnail(frame.Thumbnail, width, height, depth, marker);
        }
    }

    /// <summary>Four equal PNG entries use WPF's non-reversed tie order.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task FourEqualPngEntriesHaveContextDependentOrder()
    {
        ConfigureDecoder();
        byte[] red = Convert.FromBase64String(RedPng);
        byte[] green = Convert.FromBase64String(GreenPng);
        byte[] encoded = Icon([red, green, red, green], [1, 1, 1, 1], [1, 1, 1, 1], [Bgra32Depth, Bgra32Depth, Bgra32Depth, Bgra32Depth]);
        await using var stream = new MemoryStream(encoded);
        var frames = BitmapDecoder.Create(stream, BitmapCreateOptions.None, BitmapCacheOption.OnLoad).Frames;
        await Assert.That(frames.Count).IsEqualTo(SmallSquarePixelCount);
        await Assert.That(Pixels(frames[0])).IsEqualTo(GreenPixel);
        await Assert.That(Pixels(frames[1])).IsEqualTo(RedPixel);
        await Assert.That(Pixels(frames[SmallDimension])).IsEqualTo(GreenPixel);
        await Assert.That(Pixels(frames[LargeDimension])).IsEqualTo(RedPixel);
    }

    /// <summary>Checks the WPF position of a distinct entry in larger uniform PNG groups.</summary>
    /// <param name="count">The number of PNG entries.</param>
    /// <param name="greenPosition">The zero-based position of the first directory entry.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(5, 0)]
    [Arguments(8, 5)]
    [Arguments(17, 0)]
    [Arguments(33, 32)]
    [Arguments(64, 21)]
    public async Task UniformPngTiePermutationMatchesWpf(int count, int greenPosition)
    {
        ConfigureDecoder();
        byte[] red = Convert.FromBase64String(RedPng);
        byte[] green = Convert.FromBase64String(GreenPng);
        byte[][] payloads = new byte[count][];
        int[] widths = new int[count];
        int[] heights = new int[count];
        ushort[] depths = new ushort[count];
        Array.Fill(payloads, red);
        payloads[0] = green;
        Array.Fill(widths, 1);
        Array.Fill(heights, 1);
        Array.Fill(depths, (ushort)Bgra32Depth);
        await using var stream = new MemoryStream(Icon(payloads, widths, heights, depths));
        var frames = BitmapDecoder.Create(stream, BitmapCreateOptions.None, BitmapCacheOption.OnLoad).Frames;
        await Assert.That(frames.Count).IsEqualTo(count);
        for (int i = 0; i < count; i++)
        {
            await Assert.That(Pixels(frames[i])).IsEqualTo(i == greenPosition ? GreenPixel : RedPixel);
        }
    }

    /// <summary>Four equal DIB entries use WPF's non-reversed tie order.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task FourEqualDibEntriesHaveContextDependentOrder()
    {
        ConfigureDecoder();
        const int Count = 4;
        byte[][] payloads =
        [
            UniformDib(Bgra32Depth, 1, LargeDimension, 1),
            UniformDib(Bgra32Depth, SmallDimension, LargeDimension, 1),
            UniformDib(Bgra32Depth, LargeDimension, LargeDimension, 1),
            UniformDib(Bgra32Depth, Count, LargeDimension, 1),
        ];
        int[] widths = new int[Count];
        int[] heights = new int[Count];
        ushort[] depths = new ushort[Count];
        Array.Fill(widths, LargeDimension);
        Array.Fill(heights, 1);
        Array.Fill(depths, (ushort)Bgra32Depth);
        await using var stream = new MemoryStream(Icon(payloads, widths, heights, depths));
        var frames = BitmapDecoder.Create(stream, BitmapCreateOptions.None, BitmapCacheOption.OnLoad).Frames;
        await Assert.That(frames.Count).IsEqualTo(Count);
        await Assert.That(Pixels(frames[0])[..CroppedHexOffset]).IsEqualTo("100000FF");
        await Assert.That(Pixels(frames[1])[..CroppedHexOffset]).IsEqualTo("080000FF");
        await Assert.That(Pixels(frames[SmallDimension])[..CroppedHexOffset]).IsEqualTo("200000FF");
        await Assert.That(Pixels(frames[LargeDimension])[..CroppedHexOffset]).IsEqualTo("180000FF");
    }

    /// <summary>Checks WPF's equal-key frame permutation for larger uniform DIB groups.</summary>
    /// <param name="count">The number of frames.</param>
    /// <param name="expectedOrder">One-based source frame indices in WPF order.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(5, "0102030405")]
    [Arguments(8, "0605080702010403")]
    [Arguments(16, "06050807020104030E0D100F0A090C0B")]
    public async Task UniformDibTiePermutationMatchesWpf(int count, string expectedOrder)
    {
        ConfigureDecoder();
        byte[][] payloads = new byte[count][];
        int[] widths = new int[count];
        int[] heights = new int[count];
        ushort[] depths = new ushort[count];
        for (int i = 0; i < count; i++)
        {
            payloads[i] = UniformDib(Bgra32Depth, i + 1, LargeDimension, 1);
        }

        Array.Fill(widths, LargeDimension);
        Array.Fill(heights, 1);
        Array.Fill(depths, (ushort)Bgra32Depth);
        await using var stream = new MemoryStream(Icon(payloads, widths, heights, depths));
        var frames = BitmapDecoder.Create(stream, BitmapCreateOptions.None, BitmapCacheOption.OnLoad).Frames;
        byte[] order = Convert.FromHexString(expectedOrder);
        await Assert.That(frames.Count).IsEqualTo(count);
        for (int i = 0; i < count; i++)
        {
            var frame = frames[i];
            await Assert.That(Pixels(frame)[..CroppedHexOffset]).IsEqualTo($"{order[i] * BitsPerByte:X2}0000FF");
            await AssertUniformThumbnail(frame.Thumbnail, LargeDimension, 1, Bgra32Depth, order[i]);
        }
    }

    /// <summary>Shares a decoded thumbnail across frame clones, including before first access.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ThumbnailIsSharedAcrossOrdinaryFrameClones()
    {
        ConfigureDecoder();
        await using var stream = new MemoryStream(Icon([Payload(Bgr24Depth)], [LargeDimension], [1], [Bgr24Depth]));
        var frame = BitmapDecoder.Create(stream, BitmapCreateOptions.None, BitmapCacheOption.OnLoad).Frames[0];
        var before = (BitmapFrame)frame.Clone();
        var first = before.Thumbnail;
        var original = frame.Thumbnail;
        var after = (BitmapFrame)frame.Clone();
        var current = (BitmapFrame)frame.CloneCurrentValue();
        await Assert.That(first).IsNotNull();
        await Assert.That(ReferenceEquals(first, original)).IsTrue();
        await Assert.That(ReferenceEquals(first, after.Thumbnail)).IsTrue();
        await Assert.That(ReferenceEquals(first, current.Thumbnail)).IsTrue();
    }

    /// <summary>Allows frozen stream frames to lazily create a thumbnail from another thread.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task FrozenFrameThumbnailCanBeCreatedOnAnotherThread()
    {
        ConfigureDecoder();
        await using var stream = new MemoryStream(Icon([Payload(Bgr24Depth)], [LargeDimension], [1], [Bgr24Depth]));
        var frame = BitmapDecoder.Create(stream, BitmapCreateOptions.None, BitmapCacheOption.OnLoad).Frames[0];
        var result = await Task.Run(() => frame.Thumbnail);
        await Assert.That(result).IsNotNull();
        await Assert.That(result!.IsFrozen).IsTrue();
        await Assert.That(result.Format).IsEqualTo(PixelFormats.Bgr24);
        await Assert.That(ReferenceEquals(result, frame.Thumbnail)).IsTrue();
    }

    /// <summary>A single image uses its actual dimensions even if its directory advertises another size.</summary>
    /// <param name="png">Whether to use PNG instead of DIB.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task SingleEntryUsesPayloadDimensions(bool png)
    {
        ConfigureDecoder();
        await using var stream = new MemoryStream(Icon([Payload(png ? 0 : Bgra32Depth)], [AdvertisedDimension], [AdvertisedDimension], [Bgra32Depth]));
        var decoder = BitmapDecoder.Create(stream, BitmapCreateOptions.None, BitmapCacheOption.OnLoad);
        await AssertFrame(decoder.Frames[0], LargeDimension, 1, StraightAlpha);
    }

    /// <summary>DIB row padding, bottom-up orientation and masks are independently applied to every row.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task DibRowsAndMaskPaddingMatchWpf()
    {
        ConfigureDecoder();
        byte[] payload = Dib(SmallDimension, SmallDimension, Bgr24Depth, Convert.FromHexString("46505A646E78C9CA0A141E28323CCBCC"), Convert.FromHexString("8000000040000000"), []);
        await using var stream = new MemoryStream(Icon([payload], [SmallDimension], [SmallDimension], [Bgr24Depth]));
        var frame = BitmapDecoder.Create(stream, BitmapCreateOptions.None, BitmapCacheOption.OnLoad).Frames[0];
        await AssertFrame(frame, SmallDimension, SmallDimension, "0A141EFF0000000000000000646E78FF");
    }

    /// <summary>A directory dimension byte of zero represents 256 pixels.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ZeroDirectoryDimensionRepresents256Pixels()
    {
        ConfigureDecoder();
        const int Width = 256;
        byte[] pixels = new byte[Width * BytesPerPixel];
        for (int x = 0; x < Width; x++)
        {
            pixels[(x * BytesPerPixel) + BlueChannelOffset] = (byte)x;
            pixels[(x * BytesPerPixel) + AlphaChannelOffset] = byte.MaxValue;
        }

        byte[] payload = Dib(Width, 1, WideMaskBytes, pixels, new byte[32], []);
        await using var stream = new MemoryStream(Icon([payload], [Width], [1], [Bgra32Depth]));
        var frame = BitmapDecoder.Create(stream, BitmapCreateOptions.None, BitmapCacheOption.OnLoad).Frames[0];
        await AssertFrame(frame, Width, 1, Convert.ToHexString(pixels));
    }

    /// <summary>Checks native indexed palette entries or the lack of a true-color palette.</summary>
    /// <param name="thumbnail">The decoded thumbnail.</param>
    /// <param name="kind">The source depth.</param>
    /// <returns>The asynchronous assertions.</returns>
    private static async Task AssertThumbnailPalette(BitmapSource thumbnail, int kind)
    {
        if (kind is not (1 or Indexed4Depth or Indexed8Depth))
        {
            await Assert.That(thumbnail.Palette).IsNull();
            return;
        }

        await Assert.That(thumbnail.Palette!.Colors.Count).IsEqualTo(SmallDimension);
        await Assert.That(thumbnail.Palette.Colors[0]).IsEqualTo(Color.FromArgb(FirstPaletteAlpha, FirstPaletteRed, FirstPaletteGreen, FirstPaletteBlue));
        await Assert.That(thumbnail.Palette.Colors[1]).IsEqualTo(Color.FromArgb(SecondPaletteAlpha, SecondPaletteRed, SecondPaletteGreen, SecondPaletteBlue));
    }

    /// <summary>Configures the RPF image decoder when running outside WPF.</summary>
    private static void ConfigureDecoder()
    {
#if !WPF_ORACLE
        ImageServices.Decoder = new SkiaImageDecoder();
#else
        // WPF provides its own decoder.
#endif
    }

    /// <summary>Checks frame dimensions, format, resolution, and pixels.</summary>
    /// <param name="frame">The decoded frame.</param>
    /// <param name="width">Expected width.</param>
    /// <param name="height">Expected height.</param>
    /// <param name="expected">Expected pixel bytes in hexadecimal.</param>
    /// <returns>The asynchronous assertions.</returns>
    private static async Task AssertFrame(BitmapSource frame, int width, int height, string expected)
    {
        await Assert.That(frame.PixelWidth).IsEqualTo(width);
        await Assert.That(frame.PixelHeight).IsEqualTo(height);
        await Assert.That(frame.Format).IsEqualTo(PixelFormats.Bgra32);
        await Assert.That(frame.Palette).IsNull();
        await Assert.That(frame.DpiX).IsEqualTo(DefaultDpi);
        await Assert.That(frame.DpiY).IsEqualTo(DefaultDpi);
        await Assert.That(frame.IsFrozen).IsTrue();
        await Assert.That(Pixels(frame)).IsEqualTo(expected);
    }

    /// <summary>Returns the frame pixels as hexadecimal BGRA bytes.</summary>
    /// <param name="source">The source frame.</param>
    /// <returns>The encoded pixels.</returns>
    private static string Pixels(BitmapSource source)
    {
        int stride = source.PixelWidth * BytesPerPixel;
        byte[] pixels = new byte[stride * source.PixelHeight];
        source.CopyPixels(pixels, stride, 0);
        return Convert.ToHexString(pixels);
    }

    /// <summary>Builds the image payload for the requested source depth.</summary>
    /// <param name="kind">The payload selector.</param>
    /// <returns>The encoded payload.</returns>
    private static byte[] Payload(int kind)
    {
        if (kind == 0)
        {
            return Convert.FromBase64String(AlphaPng);
        }

        byte[] pixels = kind switch
        {
            1 => Convert.FromHexString(MiddleMask),
            Indexed4Depth => [1, 0, 0, 0],
            Indexed8Depth => [0, 1, 0, 0],
            Bgr24Depth => Convert.FromHexString("0A141E28323C46505A000000"),
            Bgra32Depth => Convert.FromHexString(StraightAlpha),
            _ => Convert.FromHexString("0A141E0028323C0046505A00"),
        };
        byte[] palette = kind is 1 or Indexed4Depth or Indexed8Depth ? Convert.FromHexString("0A141E6328323C4D") : [];
        return Dib(LargeDimension, 1, (ushort)Math.Abs(kind), pixels, Convert.FromHexString(MiddleMask), palette);
    }

    /// <summary>Checks the native pixel and palette of an ordered thumbnail.</summary>
    /// <param name="thumbnail">The decoded thumbnail.</param>
    /// <param name="width">The image width.</param>
    /// <param name="height">The image height.</param>
    /// <param name="depth">The source depth.</param>
    /// <param name="marker">The distinguishing marker.</param>
    /// <returns>The asynchronous assertions.</returns>
    private static async Task AssertUniformThumbnail(BitmapSource? thumbnail, int width, int height, int depth, int marker)
    {
        await Assert.That(thumbnail).IsNotNull();
        int stride = ((width * depth) + BitRoundingOffset) / BitsPerByte;
        byte[] pixels = new byte[stride * height];
        thumbnail!.CopyPixels(pixels, stride, 0);
        byte expected = (byte)(depth == Rgb555Depth ? marker : marker * BitsPerByte);
        if (depth < Rgb555Depth)
        {
            expected = 0;
            await Assert.That(thumbnail.Palette!.Colors[0].B).IsEqualTo((byte)(marker * BitsPerByte));
            if (depth == 1)
            {
                pixels[0] &= (byte)(byte.MaxValue << (BitsPerByte - width));
            }
        }

        await Assert.That(pixels[0]).IsEqualTo(expected);
    }

    /// <summary>Builds a DIB with a blue marker.</summary>
    /// <param name="depth">The source depth.</param>
    /// <param name="marker">The distinguishing marker.</param>
    /// <param name="width">The image width.</param>
    /// <param name="height">The image height.</param>
    /// <returns>The encoded DIB.</returns>
    private static byte[] UniformDib(int depth, int marker, int width, int height)
    {
        const int Alignment = 4;
        if (depth < Rgb555Depth)
        {
            int rowBytes = ((width * depth) + BitRoundingOffset) / BitsPerByte;
            int padded = (rowBytes + Alignment - 1) & ~(Alignment - 1);
            byte[] palette = [(byte)(marker * BitsPerByte), 0, 0, FirstPaletteAlpha, SecondPaletteBlue, SecondPaletteGreen, SecondPaletteRed, SecondPaletteAlpha];
            return Dib(width, height, (ushort)depth, new byte[padded * height], new byte[Alignment * height], palette);
        }

        int pixelBytes = depth / BitsPerByte;
        int rowLength = ((width * pixelBytes) + Alignment - 1) & ~(Alignment - 1);
        byte[] pixels = new byte[rowLength * height];
        for (int y = 0; y < height; y++)
        {
            for (int x = 0; x < width; x++)
            {
                int offset = (y * rowLength) + (x * pixelBytes);
                pixels[offset] = (byte)(depth == Rgb555Depth ? marker : marker * BitsPerByte);
                if (depth == Bgra32Depth)
                {
                    pixels[offset + AlphaChannelOffset] = byte.MaxValue;
                }
            }
        }

        return Dib(width, height, (ushort)depth, pixels, new byte[Alignment * height], []);
    }

    /// <summary>Builds a DIB with the given pixel, mask, and palette data.</summary>
    /// <param name="width">Image width.</param>
    /// <param name="height">Image height.</param>
    /// <param name="depth">Bits per pixel.</param>
    /// <param name="pixels">Pixel bytes.</param>
    /// <param name="mask">Mask bytes.</param>
    /// <param name="palette">Palette bytes.</param>
    /// <returns>The encoded DIB.</returns>
    private static byte[] Dib(int width, int height, ushort depth, byte[] pixels, byte[] mask, byte[] palette)
    {
        using var stream = new MemoryStream();
        using var writer = new BinaryWriter(stream);
        writer.Write(DibHeaderSize);
        writer.Write(width);
        writer.Write(height * CombinedBitmapHeightFactor);
        writer.Write((ushort)1);
        writer.Write(depth);
        writer.Write(0);
        writer.Write(pixels.Length);
        writer.Write(0);
        writer.Write(0);
        writer.Write(palette.Length / BytesPerPixel);
        writer.Write(0);
        writer.Write(palette);
        writer.Write(pixels);
        writer.Write(mask);
        return stream.ToArray();
    }

    /// <summary>Builds an ICO directory containing the supplied image payloads.</summary>
    /// <param name="payloads">Image payloads.</param>
    /// <param name="widths">Directory widths.</param>
    /// <param name="heights">Directory heights.</param>
    /// <param name="depths">Directory bit depths.</param>
    /// <param name="gap">Padding between payloads.</param>
    /// <returns>The encoded ICO file.</returns>
    private static byte[] Icon(byte[][] payloads, int[] widths, int[] heights, ushort[] depths, int gap = 0)
    {
        const int HeaderSize = 6;
        const int EntrySize = 16;
        using var stream = new MemoryStream();
        using var writer = new BinaryWriter(stream);
        writer.Write((ushort)0);
        writer.Write((ushort)1);
        writer.Write((ushort)payloads.Length);
        int offset = HeaderSize + (EntrySize * payloads.Length) + gap;
        for (int i = 0; i < payloads.Length; i++)
        {
            writer.Write((byte)(widths[i] == MaximumDirectoryDimension ? 0 : widths[i]));
            writer.Write((byte)(heights[i] == MaximumDirectoryDimension ? 0 : heights[i]));
            writer.Write((byte)0);
            writer.Write((byte)0);
            writer.Write((ushort)1);
            writer.Write(depths[i]);
            writer.Write(payloads[i].Length);
            writer.Write(offset);
            offset += payloads[i].Length + gap;
        }

        writer.Write(new byte[gap]);
        foreach (byte[] payload in payloads)
        {
            writer.Write(payload);
            writer.Write(new byte[gap]);
        }

        return stream.ToArray();
    }
}
