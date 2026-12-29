// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.IO;
using System.Reflection;
using System.Security.Cryptography;
using System.Windows.Media.Imaging;

namespace RPF.Media.Tests;

/// <summary>
/// Checks the managed JPEG XR decoder against the reference decoder of jxrlib. The fixtures in Fixtures/JpegXr were encoded from a synthetic pattern
/// with a tool built from the jxrlib C sources; the expected hashes are the SHA-256 of the pixels the jxrlib decoder writes for each file
/// (see Fixtures/JpegXr/PROVENANCE.txt).
/// </summary>
[NotInParallel]
public sealed class JpegXrDecoderTests
{
    /// <summary>The width of the larger fixtures.</summary>
    private const int LargeWidth = 70;

    /// <summary>The height of the larger fixtures.</summary>
    private const int LargeHeight = 52;

    /// <summary>The width of the pixel format fixtures.</summary>
    private const int SmallWidth = 21;

    /// <summary>The height of the pixel format fixtures.</summary>
    private const int SmallHeight = 18;

    /// <summary>The horizontal resolution the fixtures store.</summary>
    private const double ResolutionX = 96.0;

    /// <summary>The vertical resolution the fixtures store.</summary>
    private const double ResolutionY = 72.0;

    /// <summary>The part of a file that the truncation test keeps, as a divisor of its length.</summary>
    private const int TruncationDivisor = 2;

    /// <summary>The number of bits in a byte.</summary>
    private const int BitsPerByte = 8;

    /// <summary>The JPEG XR container format GUID.</summary>
    private static readonly Guid WmpContainer = new("57a37caa-367a-4540-916b-f183c5093a4b");

    /// <summary>The managed decoder writes the same bytes as the jxrlib reference decoder, for lossless and lossy files of every kind of codestream.</summary>
    /// <param name="name">The fixture name.</param>
    /// <param name="width">The expected width.</param>
    /// <param name="height">The expected height.</param>
    /// <param name="expected">The SHA-256 of the reference decode.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments("fmt0", 21, 18, "7203c9b88f08813691a120ab548442573730570f3fd7eed9d12f3a2a73be340b")]
    [Arguments("fmt1", 21, 18, "1a429863e36a02dc831dffab25da4e5dcbaeee1e27026b04cebed83e2251a125")]
    [Arguments("fmt2", 21, 18, "3bf7478ef55f3fec66279407fd7591af5ed48b1ed9158889cee571cf3491ffbd")]
    [Arguments("fmt3", 21, 18, "8f8d20a1ea0432e6d1cee4cfb9f48decfc824ded17414af68dc2552b73f1a59d")]
    [Arguments("fmt8", 21, 18, "8a216ec0484359e7ba1677318c07a6d46fad397a9ce73cbb5bfe4d4f1eae767c")]
    [Arguments("fmt16", 21, 18, "25d3fddfb120a5dea107d675087c73d1b9a948eab31dbcaedec55759f5bf9c14")]
    [Arguments("fmt17", 21, 18, "2a50e5af8306054d6b2e68e11d3d5b37851ed0630d65e3e9876f1a2c964abc1f")]
    [Arguments("fmt22", 21, 18, "b9192dd468e4d197cd48e785a9c4a9af38527e8605ef646cd3db63d02bbb28fc")]
    [Arguments("fmt30", 21, 18, "be63c7bf989eda7c2e8aad4a93eaec931124d4d208c124650433f4edfb1eb930")]
    [Arguments("fmt44", 21, 18, "ff57e3d7bce249abd173f13baa111b9482c4cc0acbf63ebb39766b342fccc849")]
    [Arguments("yuv420", 70, 52, "8a74f62e4accfd8aac2ecd8a6fbbd40aab3eef7c10e3f7e508c0423d9c0d554b")]
    [Arguments("hardtiles_ol2_420", 70, 52, "467f8da1141eefefc8a779636a7cdeceafecbf07386834f9b8de047196feb2f7")]
    [Arguments("lossy_bgr24", 70, 52, "49001d7cfa1fc97bb3d3f25313153281448dd8d41b2b2e37c757aef809e5f7a7")]
    [Arguments("overlap2", 70, 52, "f0ae152c93262732bedd6eef3e3f25c99479926fb443dac37c938ce2341f41f1")]
    [Arguments("alpha_planar_lossy", 70, 52, "7cc6535df8e662044c760fb1fd9ed84117771ae60f521ec178652ab1d4bb7bda")]
    [Arguments("tiles_bgr24", 70, 52, "cad797dfc400a87dd5ada72310ef7c5f8d009e787d131fbac767bc6f6705e825")]
    public async Task DecodeMatchesTheReferenceDecoder(string name, int width, int height, string expected)
    {
        var decoder = new JpegXrDecoder(Fixture(name));
        var pixels = new byte[decoder.NativeStride * decoder.Height];
        decoder.DecodeNative(pixels, 0, decoder.NativeStride);

        await Assert.That(decoder.Width).IsEqualTo(width);
        await Assert.That(decoder.Height).IsEqualTo(height);
        await Assert.That(Hash(pixels)).IsEqualTo(expected);
    }

    /// <summary>
    /// The public decoder gives the reference pixels, whatever image host is registered. A file whose pixel format WPF has keeps it; a file in a
    /// format WPF lacks is converted: 32bpp RGB swaps red and blue into Bgr32, and RGBE becomes Rgb128Float with each mantissa scaled by two to the
    /// power of its exponent less 136 (the hashes of those two were computed from the reference decode by those definitions).
    /// </summary>
    /// <param name="name">The fixture name.</param>
    /// <param name="format">The expected pixel format name.</param>
    /// <param name="expected">The SHA-256 of the reference decode.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments("fmt0", "Bgr24", "7203c9b88f08813691a120ab548442573730570f3fd7eed9d12f3a2a73be340b")]
    [Arguments("fmt1", "BlackWhite", "1a429863e36a02dc831dffab25da4e5dcbaeee1e27026b04cebed83e2251a125")]
    [Arguments("fmt2", "Gray8", "3bf7478ef55f3fec66279407fd7591af5ed48b1ed9158889cee571cf3491ffbd")]
    [Arguments("fmt3", "Gray16", "8f8d20a1ea0432e6d1cee4cfb9f48decfc824ded17414af68dc2552b73f1a59d")]
    [Arguments("fmt8", "Gray32Float", "8a216ec0484359e7ba1677318c07a6d46fad397a9ce73cbb5bfe4d4f1eae767c")]
    [Arguments("fmt22", "Bgra32", "b9192dd468e4d197cd48e785a9c4a9af38527e8605ef646cd3db63d02bbb28fc")]
    [Arguments("fmt30", "Bgr565", "be63c7bf989eda7c2e8aad4a93eaec931124d4d208c124650433f4edfb1eb930")]
    [Arguments("alpha_planar_lossy", "Bgra32", "7cc6535df8e662044c760fb1fd9ed84117771ae60f521ec178652ab1d4bb7bda")]
    [Arguments("fmt44", "Bgr32", "80465b0ae62add47a86eb71d1117dd2d52550c92d67b5006fdecdc7a58cc123b")]
    [Arguments("fmt16", "Rgb128Float", "ae9b72c16c59b9a9e91a193768e3e36e858d2a36b63dec5ae37e5f7db44a1d5d")]
    public async Task PublicDecoderGivesTheReferencePixels(string name, string format, string expected)
    {
        var frame = DecodeFrame(name);

        await Assert.That(frame.Format.ToString()).IsEqualTo(format);
        await Assert.That(Hash(Pixels(frame))).IsEqualTo(expected);
    }

    /// <summary>The decoder created for a JPEG XR stream is a WmpBitmapDecoder with one frame, the resolution of the container and no global palette or thumbnail.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task CreateReturnsAWmpDecoderWithOneFrame()
    {
        Type? type = null;
        var frames = 0;
        Guid container = default;
        object? palette = null;
        object? thumbnail = null;
        BitmapSource? frame = null;
        BitmapMetadataTestImages.WithDecoder(Fixture("lossy_bgr24"), 1, decoder =>
        {
            type = decoder.GetType();
            frames = decoder.Frames.Count;
            container = decoder.CodecInfo.ContainerFormat;
            palette = decoder.Palette;
            thumbnail = decoder.Thumbnail;
            frame = decoder.Frames[0];
        });

        await Assert.That(type).IsEqualTo(typeof(WmpBitmapDecoder));
        await Assert.That(frames).IsEqualTo(1);
        await Assert.That(container).IsEqualTo(WmpContainer);
        await Assert.That(palette).IsNull();
        await Assert.That(thumbnail).IsNull();
        await Assert.That(frame!.PixelWidth).IsEqualTo(LargeWidth);
        await Assert.That(frame.PixelHeight).IsEqualTo(LargeHeight);
        await Assert.That(frame.DpiX).IsEqualTo(ResolutionX);
        await Assert.That(frame.DpiY).IsEqualTo(ResolutionY);
    }

    /// <summary>The WmpBitmapDecoder constructor decodes the stream it is given.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task WmpDecoderConstructorDecodesTheStream()
    {
        string? hash = null;
        BitmapMetadataTestImages.WithHost(1, () =>
        {
            using var stream = new MemoryStream(Fixture("fmt0"), false);
            hash = Hash(Pixels(new WmpBitmapDecoder(stream, BitmapCreateOptions.None, BitmapCacheOption.OnLoad).Frames[0]));
        });

        await Assert.That(hash).IsEqualTo("7203c9b88f08813691a120ab548442573730570f3fd7eed9d12f3a2a73be340b");
    }

    /// <summary>Compares the displayed pixels of a JPEG XR stream with Windows Desktop 11.0.0.</summary>
    /// <param name="name">The fixture name.</param>
    /// <param name="width">The expected width.</param>
    /// <param name="height">The expected height.</param>
    /// <param name="format">The pixel format selected by WPF.</param>
    /// <param name="expected">The SHA-256 of the pixels read through WPF BitmapImage.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments("alpha_planar_lossy", LargeWidth, LargeHeight, "Bgra32", "7cc6535df8e662044c760fb1fd9ed84117771ae60f521ec178652ab1d4bb7bda")]
    [Arguments("fmt0", SmallWidth, SmallHeight, "Bgr32", "326723aba13ee791dd1c756b446b099ef7885920293016a8a08b4246768de38a")]
    [Arguments("fmt1", SmallWidth, SmallHeight, "BlackWhite", "1a429863e36a02dc831dffab25da4e5dcbaeee1e27026b04cebed83e2251a125")]
    [Arguments("fmt2", SmallWidth, SmallHeight, "Gray8", "3bf7478ef55f3fec66279407fd7591af5ed48b1ed9158889cee571cf3491ffbd")]
    [Arguments("fmt22", SmallWidth, SmallHeight, "Bgra32", "b9192dd468e4d197cd48e785a9c4a9af38527e8605ef646cd3db63d02bbb28fc")]
    [Arguments("fmt3", SmallWidth, SmallHeight, "Bgr32", "7ea4e43157270fdf8fab084611bb741325c9b3f50e7c63cb0b48f3cfe9c3333d")]
    [Arguments("fmt8", SmallWidth, SmallHeight, "Bgr32", "e43cbab186179f292142aa4bb811c874e9eafd632c60bed26f58f5ff8e9442b1")]
    [Arguments("fmt16", SmallWidth, SmallHeight, "Bgr32", "07644c44e2aaed085eec88c2a737c667fbb18f72ec9fe74626e999f6bee243b9")]
    [Arguments("fmt30", SmallWidth, SmallHeight, "Bgr565", "be63c7bf989eda7c2e8aad4a93eaec931124d4d208c124650433f4edfb1eb930")]
    [Arguments("lossy_bgr24", LargeWidth, LargeHeight, "Bgr32", "55e8c4aff7e2509d2b045ad51f6fddaf925e6af5b467c4dceb75829747241af1")]
    [Arguments("overlap2", LargeWidth, LargeHeight, "Bgr32", "114d56ad1962b9352d76b6b365d2ec3f62c8fba724762f77b95f94c545701e97")]
    [Arguments("tiles_bgr24", LargeWidth, LargeHeight, "Bgr32", "1520e4d2e0bd5a56702df38553469250e6d7ff40816e3b94b312d90b24e37c7a")]
    [Arguments("yuv420", LargeWidth, LargeHeight, "Bgr32", "de5adae7f8492153dfc78ff32ee017ec0deb12b502e4d428b1abdada80a3a539")]
    [Arguments("hardtiles_ol2_420", LargeWidth, LargeHeight, "Bgr32", "09f0ed6e975da9cd031f611c1f4302a807caccaa3d1d6c300059c4baafe88239")]
    public async Task BitmapImageMatchesWpf(string name, int width, int height, string format, string expected)
    {
        var image = ReadDisplayImage(name);
        await Assert.That(image.PixelWidth).IsEqualTo(width);
        await Assert.That(image.PixelHeight).IsEqualTo(height);
        await Assert.That(image.DpiX).IsEqualTo(ResolutionX);
        await Assert.That(image.DpiY).IsEqualTo(ResolutionY);
        await Assert.That(image.Format.ToString()).IsEqualTo(format);
        await Assert.That(Hash(Pixels(image))).IsEqualTo(expected);
    }

    /// <summary>The WPF four tap filter reconstructs every sample of the 4:2:0 fixture.</summary>
    /// <param name="name">The fixture.</param>
    /// <param name="expected">The native pixel hash.</param>
    /// <returns>The asynchronous assertion.</returns>
    [Test]
    [Arguments("yuv420", "1c8e878388defe6b817a2a6c4dd4006082791d6fa3a8876ae345a7d0f3aeec0a")]
    [Arguments("hardtiles_ol2_420", "e0cf63cf1b5f091d123312b426e1d834311301de80b6595d4c889ebff28b6df5")]
    public async Task Subsampled420MatchesWpfNativePixels(string name, string expected)
    {
        var image = BitmapSource.Decode(Fixture(name));
        await Assert.That(Hash(Pixels(image))).IsEqualTo(expected);
    }

    /// <summary>CMYK decoding retains native samples on request and displays an opaque WIC bitmap by default.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task CmykDisplayAndNativeSamples()
    {
        const string Name = "fmt17";
        const string Native = "2a50e5af8306054d6b2e68e11d3d5b37851ed0630d65e3e9876f1a2c964abc1f";
        const string Display = "fbc98b9fd30e6b749803e726627ff47a59449a7ecd5b1a923228815e125d71d5";
        await using var stream = new MemoryStream(Fixture(Name), false);
        var original = new WmpBitmapDecoder(stream, BitmapCreateOptions.PreservePixelFormat, BitmapCacheOption.OnLoad).Frames[0];
        var frame = DecodeFrame(Name);
        var image = ReadDisplayImage(Name);
        await Assert.That(original.Format).IsEqualTo(PixelFormats.Cmyk32);
        await Assert.That(Hash(Pixels(original))).IsEqualTo(Native);
        await Assert.That(Hash(Pixels(ReadDisplayImage(Name, BitmapCreateOptions.PreservePixelFormat)))).IsEqualTo(Native);
        await Assert.That(frame.Format).IsEqualTo(PixelFormats.Bgr32);
        await Assert.That(Hash(Pixels(frame))).IsEqualTo(Hash(Pixels(image)));
        if (OperatingSystem.IsWindows())
        {
            await Assert.That(Hash(Pixels(frame))).IsEqualTo(Display);
        }
    }

    /// <summary>Checks display dimensions and format for float, CMYK and subsampled sources.</summary>
    /// <param name="name">The fixture name.</param>
    /// <param name="width">The expected width.</param>
    /// <param name="height">The expected height.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments("fmt8", SmallWidth, SmallHeight)]
    [Arguments("fmt16", SmallWidth, SmallHeight)]
    [Arguments("fmt17", SmallWidth, SmallHeight)]
    [Arguments("yuv420", LargeWidth, LargeHeight)]
    [Arguments("hardtiles_ol2_420", LargeWidth, LargeHeight)]
    public async Task BitmapImageSelectsWpfDisplayFormat(string name, int width, int height)
    {
        var image = ReadDisplayImage(name);
        await Assert.That(image.PixelWidth).IsEqualTo(width);
        await Assert.That(image.PixelHeight).IsEqualTo(height);
        await Assert.That(image.DpiX).IsEqualTo(ResolutionX);
        await Assert.That(image.DpiY).IsEqualTo(ResolutionY);
        await Assert.That(image.Format).IsEqualTo(PixelFormats.Bgr32);
    }

    /// <summary>WPF rejects the 32-bit RGB extended format when creating a BitmapImage.</summary>
    /// <param name="options">The creation options.</param>
    /// <returns>The asynchronous assertion.</returns>
    [Test]
    [Arguments(BitmapCreateOptions.None)]
    [Arguments(BitmapCreateOptions.PreservePixelFormat)]
    public async Task BitmapImageRejectsExtendedRgb(BitmapCreateOptions options)
    {
        Exception? failure = null;
        BitmapMetadataTestImages.WithHost(1, () =>
        {
            using var stream = new MemoryStream(Fixture("fmt44"), false);
            var image = new BitmapImage();
            image.BeginInit();
            image.CacheOption = BitmapCacheOption.OnLoad;
            image.CreateOptions = options;
            image.StreamSource = stream;
            try
            {
                image.EndInit();
            }
            catch (ArgumentException exception)
            {
                failure = exception;
            }
        });

        await Assert.That(failure?.GetType()).IsEqualTo(typeof(ArgumentException));
    }

    /// <summary>Preserving the float format bypasses display quantization.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task BitmapImagePreservesGrayFloatPixels()
    {
        var image = ReadDisplayImage("fmt8", BitmapCreateOptions.PreservePixelFormat);
        await Assert.That(image.Format).IsEqualTo(PixelFormats.Gray32Float);
        await Assert.That(Hash(Pixels(image))).IsEqualTo("8a216ec0484359e7ba1677318c07a6d46fad397a9ce73cbb5bfe4d4f1eae767c");
    }

    /// <summary>WIC clamps out-of-range float samples and maps NaN to black.</summary>
    /// <param name="value">The float sample.</param>
    /// <param name="expected">The native WIC display byte.</param>
    /// <returns>The asynchronous assertion.</returns>
    [Test]
    [Arguments(float.NaN, byte.MinValue)]
    [Arguments(float.NegativeInfinity, byte.MinValue)]
    [Arguments(float.PositiveInfinity, byte.MaxValue)]
    [Arguments(float.Epsilon, byte.MinValue)]
    [Arguments(0F, byte.MinValue)]
    [Arguments(1F, byte.MaxValue)]
    public async Task FloatDisplayClampsLikeWic(float value, byte expected) =>
        await Assert.That(JpegXrDisplayConversion.Encode(value)).IsEqualTo(expected);

    /// <summary>A truncated codestream raises <see cref="FileFormatException"/> from the decoder.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task TruncatedFileRaisesFileFormatException()
    {
        var bytes = Fixture("lossy_bgr24");
        var truncated = bytes.AsSpan(0, bytes.Length / TruncationDivisor).ToArray();
        Exception? failure = null;
        BitmapMetadataTestImages.WithHost(1, () =>
        {
            try
            {
                using var stream = new MemoryStream(truncated, false);
                _ = BitmapDecoder.Create(stream, BitmapCreateOptions.None, BitmapCacheOption.OnLoad).Frames[0].PixelWidth;
            }
            catch (FileFormatException caught)
            {
                failure = caught;
            }
        });

        await Assert.That(failure).IsNotNull();
    }

    /// <summary>The static <see cref="BitmapSource"/> decode entry recognizes JPEG XR data.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task BitmapSourceDecodeRecognizesJpegXr()
    {
        var hash = string.Empty;
        BitmapMetadataTestImages.WithHost(1, () => hash = Hash(Pixels(BitmapSource.Decode(Fixture("fmt2")))));

        await Assert.That(hash).IsEqualTo("3bf7478ef55f3fec66279407fd7591af5ed48b1ed9158889cee571cf3491ffbd");
    }

    /// <summary>BitmapDecoder.Create and the WmpBitmapDecoder constructor decode JPEG XR with the managed decoder when no frame decoder is registered.</summary>
    /// <param name="plainHost">Whether a decoder without frame support is registered instead of none.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task JpegXrDecodesWithoutAFrameDecoder(bool plainHost)
    {
        string? created = null;
        string? constructed = null;
        Type? type = null;
        WithoutFrameDecoder(plainHost, () =>
        {
            using var stream = new MemoryStream(Fixture("fmt0"), false);
            var decoder = BitmapDecoder.Create(stream, BitmapCreateOptions.None, BitmapCacheOption.OnLoad);
            type = decoder.GetType();
            created = Hash(Pixels(decoder.Frames[0]));
            using var second = new MemoryStream(Fixture("fmt0"), false);
            constructed = Hash(Pixels(new WmpBitmapDecoder(second, BitmapCreateOptions.None, BitmapCacheOption.OnLoad).Frames[0]));
        });

        await Assert.That(type).IsEqualTo(typeof(WmpBitmapDecoder));
        await Assert.That(created).IsEqualTo("7203c9b88f08813691a120ab548442573730570f3fd7eed9d12f3a2a73be340b");
        await Assert.That(constructed).IsEqualTo(created);
    }

    /// <summary>Other containers still need a registered frame decoder: none gives InvalidOperationException, a plain decoder NotSupportedException.</summary>
    /// <param name="plainHost">Whether a decoder without frame support is registered instead of none.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task OtherContainersStillNeedAFrameDecoder(bool plainHost)
    {
        byte[] png = [0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A, 0, 0, 0, 0];
        Exception? failure = null;
        WithoutFrameDecoder(plainHost, () =>
        {
            try
            {
                using var stream = new MemoryStream(png, false);
                _ = BitmapDecoder.Create(stream, BitmapCreateOptions.None, BitmapCacheOption.OnLoad);
            }
            catch (InvalidOperationException caught)
            {
                failure = caught;
            }
            catch (NotSupportedException caught)
            {
                failure = caught;
            }
        });

        await Assert.That(failure?.GetType()).IsEqualTo(plainHost ? typeof(NotSupportedException) : typeof(InvalidOperationException));
    }

    /// <summary>Reads a fixture.</summary>
    /// <param name="name">The fixture name without extension.</param>
    /// <returns>The file.</returns>
    internal static byte[] Fixture(string name) => File.ReadAllBytes(Path.Combine(AppContext.BaseDirectory, "Fixtures", "JpegXr", $"{name}.jxr"));

    /// <summary>Runs an action with no registered image decoder, or with a decoder that cannot decode containers.</summary>
    /// <param name="plainHost">Whether to register a decoder without frame support instead of none.</param>
    /// <param name="action">The action.</param>
    private static void WithoutFrameDecoder(bool plainHost, Action action)
    {
        var field = typeof(ImageServices).GetField("_decoder", BindingFlags.Static | BindingFlags.NonPublic)!;
        var previous = field.GetValue(null);
        field.SetValue(null, plainHost ? new PlainDecoder() : null);
        try
        {
            action();
        }
        finally
        {
            field.SetValue(null, previous);
        }
    }

    /// <summary>Decodes the first frame of a fixture through the public decoder.</summary>
    /// <param name="name">The fixture name.</param>
    /// <returns>The frame.</returns>
    private static BitmapSource DecodeFrame(string name)
    {
        BitmapSource? frame = null;
        BitmapMetadataTestImages.WithDecoder(Fixture(name), 1, decoder => frame = decoder.Frames[0]);
        return frame!;
    }

    /// <summary>Loads a fixture with the default WPF display conversion.</summary>
    /// <param name="name">The fixture name.</param>
    /// <param name="options">The creation options.</param>
    /// <returns>The fully cached image.</returns>
    private static BitmapImage ReadDisplayImage(string name, BitmapCreateOptions options = BitmapCreateOptions.None)
    {
        BitmapImage? image = null;
        BitmapMetadataTestImages.WithHost(1, () =>
        {
            using var stream = new MemoryStream(Fixture(name), false);
            image = new();
            image.BeginInit();
            image.CacheOption = BitmapCacheOption.OnLoad;
            image.CreateOptions = options;
            image.StreamSource = stream;
            image.EndInit();
        });

        return image!;
    }

    /// <summary>Copies the pixels of a bitmap with a tightly packed stride.</summary>
    /// <param name="source">The bitmap.</param>
    /// <returns>The pixels.</returns>
    private static byte[] Pixels(BitmapSource source)
    {
        var stride = ((source.PixelWidth * source.Format.BitsPerPixel) + BitsPerByte - 1) / BitsPerByte;
        var pixels = new byte[stride * source.PixelHeight];
        source.CopyPixels(pixels, stride, 0);
        return pixels;
    }

    /// <summary>Returns the lowercase hexadecimal SHA-256 of a buffer.</summary>
    /// <param name="data">The buffer.</param>
    /// <returns>The hash.</returns>
    private static string Hash(byte[] data) => Convert.ToHexStringLower(SHA256.HashData(data));

    /// <summary>A host decoder that decodes single images only.</summary>
    private sealed class PlainDecoder : IImageDecoder
    {
        /// <inheritdoc/>
        public BitmapSource Decode(ReadOnlySpan<byte> encodedBytes) => throw new NotSupportedException("The plain test decoder decodes nothing.");
    }
}
