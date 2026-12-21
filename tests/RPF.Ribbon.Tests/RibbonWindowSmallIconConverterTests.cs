// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Collections.ObjectModel;
using System.Globalization;
using System.Reflection;
using System.Windows.Controls.Ribbon.Primitives;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace RPF.Ribbon.Tests;

/// <summary>Tests the converter that picks the small icon of a window using the host desktop depth.</summary>
[NotInParallel]
public sealed class RibbonWindowSmallIconConverterTests
{
    /// <summary>The side of the small icon, which is the portable system setting.</summary>
    private const int SmallSide = 16;

    /// <summary>The side of a bigger icon.</summary>
    private const int MediumSide = 32;

    /// <summary>The side of the biggest icon.</summary>
    private const int LargeSide = 48;

    /// <summary>The side of an icon that is smaller than the small icon.</summary>
    private const int TinySide = 8;

    /// <summary>The side of an icon between the small and the medium icon.</summary>
    private const int BetweenSide = 24;

    /// <summary>Half the side of the tiny icon, which is the margin around it when it is centered in the small icon.</summary>
    private const int HalfTiny = 4;

    /// <summary>The factor that weighs a difference in color depth.</summary>
    private const int BitDepthWeight = 2;

    /// <summary>The number of bits of a byte.</summary>
    private const int BitsPerByte = 8;

    /// <summary>The name of the method that finds the best matching frame.</summary>
    private const string BestMatch = "GetBestMatch";

    /// <summary>The name of the method that weighs a distance.</summary>
    private const string WeightedAbsName = "WeightedAbs";

    /// <summary>The name of the method that finds the rectangle an image is drawn in.</summary>
    private const string DrawingDimensions = "GetDrawingDimensions";

    /// <summary>The resolution of the test images.</summary>
    private const double Dpi = 96;

    /// <summary>The number of bytes of a pixel of a 32 bit image.</summary>
    private const int BytesPerPixel = 4;

    /// <summary>The color depth of a desktop with 16 bit colors.</summary>
    private const int SixteenBitDepth = 16;

    /// <summary>The color depth of a desktop with true colors.</summary>
    private const int TrueColorDepth = 32;

    /// <summary>The distance between a number that is five smaller than wanted and the wanted number, when smaller numbers are punished.</summary>
    private const int PunishedDistance = 10;

    /// <summary>The distance between numbers that differ by five.</summary>
    private const int Distance = 5;

    /// <summary>The wanted number of the distance tests.</summary>
    private const int Wanted = 10;

    /// <summary>The number of frames of a multi-frame image.</summary>
    private const int FrameCount = 3;

    /// <summary>The signature of a PNG container.</summary>
    private static readonly byte[] PngSignature = [0x89, 0x50, 0x4E, 0x47];

    /// <summary>The signature of a TIFF container.</summary>
    private static readonly byte[] TiffSignature = [0x49, 0x49, 0x2A, 0];

    /// <summary>The signature of an icon container.</summary>
    private static readonly byte[] IconSignature = [0, 0, 1, 0];

    /// <summary>The rasterizer that was registered before the test.</summary>
    private IVisualRasterizer? _previousRasterizer;

    /// <summary>Registers the decoder and the rasterizer of the fake rendering host.</summary>
    [Before(Test)]
    public void BeforeTest()
    {
        _previousRasterizer = ImageServices.VisualRasterizer;
        ImageServices.Decoder = new FakeFrameDecoder();
        ImageServices.VisualRasterizer = new FakeRasterizer();
    }

    /// <summary>Restores the rasterizer that was registered before the test.</summary>
    [After(Test)]
    public void AfterTest() => ImageServices.VisualRasterizer = _previousRasterizer;

    /// <summary>Verifies a value that is no image source gives no image.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task ValueThatIsNoImageGivesNull()
    {
        var converter = new RibbonWindowSmallIconConverter();

        await Assert.That(converter.Convert(null!, typeof(ImageSource), null!, CultureInfo.InvariantCulture)).IsNull();
        await Assert.That(converter.Convert("icon", typeof(ImageSource), null!, CultureInfo.InvariantCulture)).IsNull();
    }

    /// <summary>Verifies the exact reverse conversion exception exposed by WPF.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task ConvertBackThrowsNotImplementedException()
    {
        var converter = new RibbonWindowSmallIconConverter();

        await Assert.That(() => converter.ConvertBack(null!, typeof(ImageSource), null!, CultureInfo.InvariantCulture)).ThrowsExactly<NotImplementedException>();
    }

    /// <summary>Verifies a frame of the right size, from a decoder that is not for icons, is returned as it is.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task FrameOfTheSmallSizeIsReturnedAsItIs()
    {
        var frame = Decode(PngSignature, SmallSide);
        var converted = new RibbonWindowSmallIconConverter().Convert(frame, typeof(ImageSource), null!, CultureInfo.InvariantCulture);

        await Assert.That(converted).IsSameReferenceAs(frame);
    }

    /// <summary>Verifies an image of another size is drawn at the small size, so that the system does not have to scale it.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task ImageOfAnotherSizeIsRenderedAtTheSmallSize()
    {
        var frame = Decode(PngSignature, MediumSide);
        var converted = new RibbonWindowSmallIconConverter().Convert(frame, typeof(ImageSource), null!, CultureInfo.InvariantCulture) as BitmapFrame;

        await Assert.That(converted).IsNotNull();
        await Assert.That(converted).IsNotSameReferenceAs(frame);
        await Assert.That((converted!.PixelWidth, converted.PixelHeight)).IsEqualTo((SmallSide, SmallSide));
    }

    /// <summary>Verifies a frame that has no decoder is drawn at the small size, and a vector image is drawn into a frame of that size.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task FrameWithoutDecoderAndVectorImageAreRenderedAtTheSmallSize()
    {
        var plain = BitmapFrame.Create(CreateBitmap(MediumSide, MediumSide, PixelFormats.Bgra32));
        var vector = new DrawingImage(new GeometryDrawing(Brushes.Red, null, new RectangleGeometry(new(0, 0, MediumSide, MediumSide))));
        var converter = new RibbonWindowSmallIconConverter();

        var fromFrame = converter.Convert(plain, typeof(ImageSource), null!, CultureInfo.InvariantCulture) as BitmapFrame;
        var fromVector = converter.Convert(vector, typeof(ImageSource), null!, CultureInfo.InvariantCulture) as BitmapFrame;

        await Assert.That(fromFrame).IsNotNull();
        await Assert.That((fromFrame!.PixelWidth, fromFrame.PixelHeight)).IsEqualTo((SmallSide, SmallSide));
        await Assert.That(fromVector).IsNotNull();
        await Assert.That((fromVector!.PixelWidth, fromVector.PixelHeight)).IsEqualTo((SmallSide, SmallSide));
    }

    /// <summary>Verifies the frame that is nearest to the wanted size is chosen: an exact one, then the nearest bigger one, then the nearest smaller one.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task BestMatchPrefersTheExactSizeThenTheBiggerOne()
    {
        var exact = Frames(MediumSide, SmallSide, LargeSide);
        var bigger = Frames(LargeSide, MediumSide);
        var smaller = Frames(TinySide, BetweenSide);
        var size = new Size(SmallSide, SmallSide);

        var fromExact = Call<BitmapFrame>(BestMatch, exact, size, TrueColorDepth);
        var fromBigger = Call<BitmapFrame>(BestMatch, bigger, size, TrueColorDepth);
        var fromSmaller = Call<BitmapFrame>(BestMatch, smaller, size, TrueColorDepth);

        await Assert.That(fromExact.PixelWidth).IsEqualTo(SmallSide);
        await Assert.That(fromBigger.PixelWidth).IsEqualTo(MediumSide);
        await Assert.That(fromSmaller.PixelWidth).IsEqualTo(BetweenSide);
    }

    /// <summary>Verifies of two frames that are equally near, the one with the higher color depth is chosen, and the first of two equal ones.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task BestMatchBreaksTiesByTheColorDepth()
    {
        var frames = new ReadOnlyCollection<BitmapFrame>(
        [
            BitmapFrame.Create(CreateBitmap(SmallSide, SmallSide, PixelFormats.Gray8)),
            BitmapFrame.Create(CreateBitmap(SmallSide, SmallSide, PixelFormats.Bgr24)),
        ]);
        var twins = Frames(SmallSide, SmallSide);
        var size = new Size(SmallSide, SmallSide);

        var chosen = Call<BitmapFrame>(BestMatch, frames, size, SixteenBitDepth);
        var first = Call<BitmapFrame>(BestMatch, twins, size, TrueColorDepth);

        await Assert.That(chosen).IsSameReferenceAs(frames[1]);
        await Assert.That(first).IsSameReferenceAs(twins[0]);
    }

    /// <summary>Verifies a multi-frame image is searched for the best frame, and the best frame is drawn at the small size when it is not of that size.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task MultiFrameImageGivesItsBestFrame()
    {
        var multi = Decode(TiffSignature, MediumSide, SmallSide, LargeSide);
        var other = Decode(TiffSignature, MediumSide, LargeSide);
        var converter = new RibbonWindowSmallIconConverter();

        var exact = converter.Convert(multi, typeof(ImageSource), null!, CultureInfo.InvariantCulture);
        var rendered = converter.Convert(other, typeof(ImageSource), null!, CultureInfo.InvariantCulture) as BitmapFrame;

        await Assert.That(multi.Decoder!.Frames.Count).IsEqualTo(FrameCount);
        await Assert.That(exact).IsSameReferenceAs(multi.Decoder.Frames[1]);
        await Assert.That(rendered).IsNotNull();
        await Assert.That((rendered!.PixelWidth, rendered.PixelHeight)).IsEqualTo((SmallSide, SmallSide));
    }

    /// <summary>Verifies the frames of an icon are left to the system: the best frame is returned as it is, whatever its size.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task FramesOfAnIconAreReturnedAsTheyAre()
    {
        var icon = Decode(IconSignature, MediumSide, SmallSide, LargeSide);
        var oversized = Decode(IconSignature, MediumSide, LargeSide);
        var converter = new RibbonWindowSmallIconConverter();

        var exact = converter.Convert(icon, typeof(ImageSource), null!, CultureInfo.InvariantCulture);
        var nearest = converter.Convert(oversized, typeof(ImageSource), null!, CultureInfo.InvariantCulture);

        await Assert.That(icon.Decoder).IsTypeOf<IconBitmapDecoder>();
        await Assert.That(exact).IsSameReferenceAs(icon.Decoder!.Frames[1]);
        await Assert.That(nearest).IsSameReferenceAs(oversized.Decoder!.Frames[0]);
    }

    /// <summary>Verifies the distance between two numbers: smaller numbers count twice when they are punished.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task WeightedAbsPunishesTheSmallerNumber()
    {
        var punished = Call<int>(WeightedAbsName, Wanted - Distance, Wanted, true);
        var plain = Call<int>(WeightedAbsName, Wanted - Distance, Wanted, false);
        var bigger = Call<int>(WeightedAbsName, Wanted + Distance, Wanted, true);

        await Assert.That(punished).IsEqualTo(PunishedDistance);
        await Assert.That(plain).IsEqualTo(Distance);
        await Assert.That(bigger).IsEqualTo(Distance);
    }

    /// <summary>Verifies an exact match scores zero, and a difference in size counts more than one in color depth.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task MatchImageScoresZeroForAnExactMatch()
    {
        var frame = BitmapFrame.Create(CreateBitmap(SmallSide, SmallSide, PixelFormats.Bgra32));
        var size = new Size(SmallSide, SmallSide);

        var exact = Call<int>("MatchImage", frame, size, TrueColorDepth, TrueColorDepth);
        var shallow = Call<int>("MatchImage", frame, size, SixteenBitDepth, TrueColorDepth);

        await Assert.That(exact).IsEqualTo(0);
        await Assert.That(shallow).IsEqualTo((TrueColorDepth - SixteenBitDepth) * BitDepthWeight);
    }

    /// <summary>Verifies a small image is centered, and a bigger one is scaled to fit with its aspect ratio kept.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task ImagesAreCenteredOrScaledToFit()
    {
        var size = new Size(SmallSide, SmallSide);
        var small = CreateBitmap(TinySide, TinySide, PixelFormats.Bgra32);
        var wide = CreateBitmap(MediumSide, SmallSide, PixelFormats.Bgra32);
        var tall = CreateBitmap(SmallSide, MediumSide, PixelFormats.Bgra32);
        var square = CreateBitmap(MediumSide, MediumSide, PixelFormats.Bgra32);

        var centered = Call<Rect>(DrawingDimensions, small, size);
        var fitWide = Call<Rect>(DrawingDimensions, wide, size);
        var fitTall = Call<Rect>(DrawingDimensions, tall, size);
        var fitSquare = Call<Rect>(DrawingDimensions, square, size);

        Rect expectedCentered = new(HalfTiny, HalfTiny, TinySide, TinySide);
        Rect expectedWide = new(0, HalfTiny, SmallSide, TinySide);
        Rect expectedTall = new(HalfTiny, 0, TinySide, SmallSide);
        Rect expectedSquare = new(0, 0, SmallSide, SmallSide);

        await Assert.That(centered).IsEqualTo(expectedCentered);
        await Assert.That(fitWide).IsEqualTo(expectedWide);
        await Assert.That(fitTall).IsEqualTo(expectedTall);
        await Assert.That(fitSquare).IsEqualTo(expectedSquare);
    }

    /// <summary>Checks the host depth and its effect on equally sized frames, including the higher-depth tie break.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task DesktopDepthSelectsTheClosestFrame()
    {
        var depth = Call<int>("GetBitDepth");

        var frames = new ReadOnlyCollection<BitmapFrame>(
        [
            BitmapFrame.Create(CreateBitmap(SmallSide, SmallSide, PixelFormats.Gray8)),
            BitmapFrame.Create(CreateBitmap(SmallSide, SmallSide, PixelFormats.Bgr24)),
        ]);
        var selected = Call<BitmapFrame>(BestMatch, frames, new Size(SmallSide, SmallSide), depth);
        var cached = Call<int>("GetBitDepth");
        if (!OperatingSystem.IsWindows())
        {
            await Assert.That(depth).IsEqualTo(TrueColorDepth);
        }

        await Assert.That(depth).IsGreaterThan(0);
        await Assert.That(cached).IsEqualTo(depth);
        await Assert.That(selected).IsSameReferenceAs(depth < SixteenBitDepth ? frames[0] : frames[1]);
    }

    /// <summary>Calls an internal static method of the converter.</summary>
    /// <typeparam name="T">The type of the result.</typeparam>
    /// <param name="name">The name of the method.</param>
    /// <param name="arguments">The arguments.</param>
    /// <returns>The result.</returns>
    private static T Call<T>(string name, params object[] arguments) =>
        (T)typeof(RibbonWindowSmallIconConverter).GetMethod(name, BindingFlags.NonPublic | BindingFlags.Static)!.Invoke(null, arguments)!;

    /// <summary>Creates a bitmap of a size and a pixel format.</summary>
    /// <param name="width">The width.</param>
    /// <param name="height">The height.</param>
    /// <param name="format">The pixel format.</param>
    /// <returns>The bitmap.</returns>
    private static BitmapSource CreateBitmap(int width, int height, PixelFormat format)
    {
        var stride = ((width * format.BitsPerPixel) + BitsPerByte - 1) / BitsPerByte;
        return BitmapSource.Create(width, height, Dpi, Dpi, format, null, new byte[stride * height], stride);
    }

    /// <summary>Creates frames that are squares of the sides.</summary>
    /// <param name="sides">The sides of the frames.</param>
    /// <returns>The frames.</returns>
    private static ReadOnlyCollection<BitmapFrame> Frames(params int[] sides)
    {
        var frames = new List<BitmapFrame>();
        foreach (var side in sides)
        {
            frames.Add(BitmapFrame.Create(CreateBitmap(side, side, PixelFormats.Bgra32)));
        }

        return new(frames);
    }

    /// <summary>Decodes an image with the fake decoder, which gives a square frame for each side after the signature.</summary>
    /// <param name="signature">The signature of the container.</param>
    /// <param name="sides">The sides of the frames.</param>
    /// <returns>The first decoded frame, whose decoder has all frames.</returns>
    private static BitmapFrame Decode(byte[] signature, params int[] sides)
    {
        var bytes = new byte[signature.Length + sides.Length];
        signature.CopyTo(bytes, 0);
        for (var i = 0; i < sides.Length; i++)
        {
            bytes[signature.Length + i] = (byte)sides[i];
        }

        using var stream = new MemoryStream(bytes);
        return BitmapFrame.Create(stream, BitmapCreateOptions.None, BitmapCacheOption.OnLoad);
    }

    /// <summary>Decodes the bytes after the four byte signature as the sides of square frames, so that tests can have containers of any format and size.</summary>
    private sealed class FakeFrameDecoder : IImageFrameDecoder
    {
        /// <summary>The number of bytes of the signature of a container.</summary>
        private const int SignatureLength = 4;

        /// <inheritdoc/>
        public BitmapSource Decode(ReadOnlySpan<byte> encodedBytes) => DecodeFrames(encodedBytes, BitmapCreateOptions.None)[0];

        /// <inheritdoc/>
        public BitmapSource Decode(ReadOnlySpan<byte> encodedBytes, BitmapCreateOptions options) => DecodeFrames(encodedBytes, options)[0];

        /// <inheritdoc/>
        public IReadOnlyList<BitmapSource> DecodeFrames(ReadOnlySpan<byte> encodedBytes, BitmapCreateOptions options)
        {
            var frames = new List<BitmapSource>();
            foreach (var side in encodedBytes[SignatureLength..])
            {
                var bitmap = CreateBitmap(side, side, PixelFormats.Bgra32);
                bitmap.Freeze();
                frames.Add(bitmap);
            }

            return frames;
        }
    }

    /// <summary>Draws nothing, which is enough to render into a bitmap.</summary>
    private sealed class FakeRasterizer : IVisualRasterizer
    {
        /// <inheritdoc/>
        public void Rasterize(Visual visual, byte[] pixels, int pixelWidth, int pixelHeight, double dpiX, double dpiY)
        {
        }
    }
}
