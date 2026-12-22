// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Buffers.Binary;
using System.Globalization;
using System.IO;
using System.Security.Cryptography;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace RPF.Media.Tests;

/// <summary>
/// Checks the managed JPEG XR encoder against the jxrlib reference encoder. Each expected hash is the SHA-256 of the file a tool built from the
/// jxrlib C sources writes for the same pattern and options, with the planar alpha byte count jxrlib miscounts corrected
/// (see the JpegXrReferenceEncodeV1 cohort in validation/COHORTS.md).
/// </summary>
[NotInParallel]
public sealed class JpegXrEncoderTests
{
    /// <summary>The bits of a byte.</summary>
    private const int BitsPerByte = 8;

    /// <summary>The width of the round-trip images.</summary>
    private const int Width = 37;

    /// <summary>The height of the round-trip images.</summary>
    private const int Height = 23;

    /// <summary>The horizontal resolution of the saved image.</summary>
    private const double SavedDpiX = 120;

    /// <summary>The vertical resolution of the saved image.</summary>
    private const double SavedDpiY = 72;

    /// <summary>The default resolution.</summary>
    private const double DefaultDpi = 96;

    /// <summary>The offset of the container magic number.</summary>
    private const int MagicOffset = 2;

    /// <summary>The offset of the first IFD entry of the container.</summary>
    private const int FirstEntry = 0x22;

    /// <summary>The size of an IFD entry.</summary>
    private const int EntrySize = 12;

    /// <summary>The offset of the value inside an IFD entry.</summary>
    private const int EntryValue = 8;

    /// <summary>An image quality above one.</summary>
    private const float TooHighQuality = 1.5F;

    /// <summary>An image quality below zero.</summary>
    private const float NegativeQuality = -0.1F;

    /// <summary>A subsampling level above the largest.</summary>
    private const byte TooHighSubsampling = 4;

    /// <summary>An overlap level above the largest.</summary>
    private const byte TooHighOverlap = 3;

    /// <summary>A tile slice count above the largest.</summary>
    private const short TooManySlices = 4097;

    /// <summary>An image data discard level above the largest.</summary>
    private const byte TooHighImageDiscard = 4;

    /// <summary>An alpha data discard level above the largest.</summary>
    private const byte TooHighAlphaDiscard = 5;

    /// <summary>The pattern step per byte column.</summary>
    private const int ColumnStep = 7;

    /// <summary>The pattern step per row.</summary>
    private const int RowStep = 13;

    /// <summary>The scale of the float pattern.</summary>
    private const float FloatScale = 256F;

    /// <summary>The managed encoder writes the same bytes as the jxrlib encoder for every pixel format and option set.</summary>
    /// <param name="name">The case name.</param>
    /// <param name="format">The last byte of the WIC pixel format GUID.</param>
    /// <param name="width">The width.</param>
    /// <param name="height">The height.</param>
    /// <param name="options">The reference tool options.</param>
    /// <param name="expected">The SHA-256 of the reference file.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments("bgr24_lossless", 0x0C, 37, 23, "lossless=1", "c0d150e306c7c8f68d0307d7c5f6e4d58d9817d1eb4123c41ff2f1f1b62539cc")]
    [Arguments("rgb24_lossless", 0x0D, 37, 23, "lossless=1", "8727273d32c1034d3d4fbf93fd57698cf9728d08d25e47a47e43306b3527cf97")]
    [Arguments("bgr32_lossless", 0x0E, 37, 23, "lossless=1", "ff9624a1b68a654ec73056082553796546ceef0fef6d417ff6ee811505d9d69d")]
    [Arguments("bgra32_planar_lossless", 0x0F, 37, 23, "lossless=1", "a571f762a3ff64ab5a2085b6dff244cb2b4b6c1fcb65f1eacfaf4908313a4b4f")]
    [Arguments("bgra32_interleaved_lossless", 0x0F, 37, 23, "lossless=1 ia=1", "46144a3689440f65ad017168433a2a2054a2b4628fec35f9cc70dc9f106914e1")]
    [Arguments("pbgra32_lossless", 0x10, 37, 23, "lossless=1", "0926a81fd4cb5d10127a194ead2c82bf0281bd137c14cb50a2a41f3ee77b3920")]
    [Arguments("gray8_lossless", 0x08, 37, 23, "lossless=1", "4c3cef1cd0719cb367759431fd3a904ff66785e918996a9528d96633b12b0d6b")]
    [Arguments("gray16_lossless", 0x0B, 37, 23, "lossless=1", "509356773bbc189263fc3155615d11a42ca957f42046445846bf5d47594fe7a7")]
    [Arguments("gray32float_lossless", 0x11, 37, 23, "lossless=1", "e65b8018eebaa70ee309fc2cad5831eedfaeeb5277a22bb46b51c271a15afe1d")]
    [Arguments("blackwhite_lossless", 0x05, 37, 23, "lossless=1", "11b0d3cebe913b3545b747e4cf8590e2cf532180c0eeaae06fd63f39e89ce34e")]
    [Arguments("bgr555_lossless", 0x09, 37, 23, "lossless=1", "fc945178c3a6502739d29fbd6bfeb7c6754c8ac7783e4d32b487283b4e8f8ee2")]
    [Arguments("bgr565_lossless", 0x0A, 37, 23, "lossless=1", "5934baba0e41b8b4a171921c8d4637cbf672fffe642de0282a253ee9f44b6fe4")]
    [Arguments("bgr101010_lossless", 0x14, 37, 23, "lossless=1", "02e127a4ed38226fdd1f8a6943bcca473c21dd0532acd80b29aaa27edea8fa6d")]
    [Arguments("rgb48_lossless", 0x15, 37, 23, "lossless=1", "31fd98e789d571de2c7f363e503f3d9b888930a5708510f07ae5f5001b17db57")]
    [Arguments("rgba64_lossless", 0x16, 37, 23, "lossless=1", "38491478af6982662495ea7d1b683d5c1df0a1a376b759af2cc48912398e00aa")]
    [Arguments("prgba64_lossless", 0x17, 37, 23, "lossless=1", "b8ff54039d6f7818123ce414003fdefa9196b24be8bfe7aae7fa5708db019991")]
    [Arguments("rgba128float_lossless", 0x19, 37, 23, "lossless=1", "1d40db40b4fc03ae13e2f86845a7fd2632f7453b345ed2bd3c61b284b29fc436")]
    [Arguments("prgba128float_lossless", 0x1A, 37, 23, "lossless=1", "ac8d95c2b2eb14c9bf7fcf2cd8676f83c30b0a7ae9d14cb7e7b2bb36b1d51f5e")]
    [Arguments("rgb128float_lossless", 0x1B, 37, 23, "lossless=1", "427771c489f58515429b4c46ebdebb980f879d7e495d87ec2811f75ef9f52fa9")]
    [Arguments("cmyk32_lossless", 0x1C, 37, 23, "lossless=1", "3ef6d89c98d31dd624ccae3362719518d088c02f5d830ed690bee13f2e92dad1")]
    [Arguments("bgr24_default", 0x0C, 37, 23, "", "dbdc8663c82531f99f2207d0dccd25543e282ab135677973bc48f411d5a3fc44")]
    [Arguments("gray8_default", 0x08, 37, 23, "", "76ddfc8f6d695a4313565cfb3913bcbeb6801335c4bf4a1a80940af9edf25154")]
    [Arguments("rgba64_default", 0x16, 37, 23, "", "eff812fcad0c8117648c70b37dc929b95a3710f112e55f1dbdcbdf402b578b48")]
    [Arguments("gray32float_default", 0x11, 37, 23, "", "f25af5c74600bf311510df12632a98043a1a37417e02dc91b35cd68a2358f315")]
    [Arguments("blackwhite_q03", 0x05, 37, 23, "iq=0.3", "460c506bac89c998aae51042cc1c41c4d9f4f593928c04ac0adfa518c240680e")]
    [Arguments("bgr24_q03", 0x0C, 70, 52, "iq=0.3", "f151be83d5e93ef8046c693003a34d31c154bc88a013ac27a72be62fc486b67c")]
    [Arguments("bgr24_q06", 0x0C, 70, 52, "iq=0.6", "f926291b5c03ea14f29c96a70f8723bb77d0e1c5124d9b57c9da748d747d5805")]
    [Arguments("bgr24_q095", 0x0C, 70, 52, "iq=0.95", "dc2eecedb5803741a56b4d9d8a5619019dc1e6cb07825c5488f1d987c9f7f3bc")]
    [Arguments("bgr24_q1", 0x0C, 37, 23, "iq=1", "c0d150e306c7c8f68d0307d7c5f6e4d58d9817d1eb4123c41ff2f1f1b62539cc")]
    [Arguments("rgb48_q05", 0x15, 70, 52, "iq=0.5", "e7caed9f6be58cd647a3995928971b878a560daf29f1e251235d2af78e33acda")]
    [Arguments("bgr24_codec422_ol2", 0x0C, 70, 52, "codec=1 qp=20 sub=2 ol=2", "caecd30bdae056f50362ee9b87f4e3965d0c9d1d546e6f5506031f8558258d71")]
    [Arguments("bgr24_codec420_ol0", 0x0C, 70, 52, "codec=1 qp=30 sub=1 ol=0", "5fd1f817401440be9f219f5d9b3e8195b4e04b120c7d507d3c53892caffc6915")]
    [Arguments("bgr24_codec420_ol2", 0x0C, 70, 52, "codec=1 qp=30 sub=1 ol=2", "7674b9f9b486b2a98f351502cc076ed9561f584b051ffdfd723b33edc492adb9")]
    [Arguments("bgr24_codec_gray", 0x0C, 70, 52, "codec=1 qp=12 sub=0 ol=1", "382b1e0e1586e52f43428c7eb198f3ce3171e23e5451eb57dd6e022ebf4610d7")]
    [Arguments("bgr24_codec444_ol2", 0x0C, 70, 52, "codec=1 qp=40 sub=3 ol=2", "7ac192d31806184a52da584f999d614cabaa0fa9f7bca9b1d707d0e7f2b72941")]
    [Arguments("cmyk32_codec", 0x1C, 70, 52, "codec=1 qp=25 ol=2", "5a59145328e2b2c6b2889ecbd0bfb904f359f732bff56cc325748900ae615c58")]
    [Arguments("bgr24_tiles_spatial", 0x0C, 70, 52, "tv=2 th=1 freq=0", "d6026037540ee1411c45f41ee7fe7f600777c636dc9daf8b32e503b4b2b640b4")]
    [Arguments("bgr24_tiles_frequency", 0x0C, 70, 52, "tv=2 th=1 freq=1", "1d6bde4a21721efebaa5dac278188cfbd7aa775cf7a7dfc4fea3ec4e781a80ed")]
    [Arguments("bgr24_spatial", 0x0C, 70, 52, "freq=0", "5035f6ec3851a86e15a7adcc850b2a21118fc0aad2a6b32f47a8fd8876beb7f6")]
    [Arguments("bgr24_lossless_spatial", 0x0C, 70, 52, "lossless=1 freq=0", "1de77713a1711d3d554c7c626c3e5c175ce1f9085858d430d4d1371b7a6cb9ec")]
    [Arguments("bgr24_noflex", 0x0C, 70, 52, "ids=1", "524efbc7af198351bc7b5869f95be628b5a9735d0fc73f973bbf2c5c97baebdc")]
    [Arguments("bgr24_nohighpass", 0x0C, 70, 52, "ids=2", "5afb7c5580a1bcdea4bfb5e9a016adcaf4348d583943d4aea011da2311645c3d")]
    [Arguments("bgr24_dconly", 0x0C, 70, 52, "ids=3", "8439d101f9d833f3a7da02b9e8282c1c58e98fad374ddc602989f4ffa89ab4ac")]
    [Arguments("bgra32_planar_lossy", 0x0F, 70, 52, "iq=0.7 aq=30 ads=1", "54ad1aa3295449b8ad6f3c4d49bd6f21e7fba51b70e6521900d427f6be317c8f")]
    [Arguments("bgra32_interleaved_lossy", 0x0F, 70, 52, "iq=0.7 aq=30 ia=1", "4b2a78d65e02e63043956778c62c0a43a47b5a77b280aa4df5560b3d2ca33340")]
    [Arguments("rgba64_interleaved_lossy", 0x16, 70, 52, "codec=1 qp=40 aq=20 ia=1", "26db26a39a8d964ae98ee521e3a5c91a5f0c05b81bc740ae7b5549657215d547")]
    [Arguments("bgr24_orient5", 0x0C, 37, 23, "or=5 lossless=1", "9df6dfe2ad174bf4a057edb4ca5ff0545ae7eb117efbc80a77c5c82420ec3a9b")]
    [Arguments("bgr24_dpi", 0x0C, 37, 23, "lossless=1 dpix=300 dpiy=150", "59da387cd3945587134cf1637d1b31229284e6fb5e4ae0a795467ee0e08e7ecb")]
    [Arguments("bgr24_wide", 0x0C, 300, 40, "iq=0.4", "b2a6cee5637c5a05c1336f93152a8fc08efe6160972c99810b45401e08a934e3")]
    public async Task EncodeMatchesTheReferenceEncoder(string name, int format, int width, int height, string options, string expected)
    {
        var (pixels, stride) = Pattern(format, width, height);
        var file = JpegXrEncoder.Encode(pixels, stride, (width, height), format, Options(options));

        await Assert.That($"{name} {Hash(file)}").IsEqualTo($"{name} {expected}");
    }

    /// <summary>A lossless file decodes to the pixels it was encoded from.</summary>
    /// <param name="format">The last byte of the WIC pixel format GUID.</param>
    /// <param name="interleaved">Whether the alpha channel is interleaved.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(0x05, false)]
    [Arguments(0x08, false)]
    [Arguments(0x09, false)]
    [Arguments(0x0A, false)]
    [Arguments(0x0B, false)]
    [Arguments(0x0C, false)]
    [Arguments(0x0D, false)]
    [Arguments(0x0F, false)]
    [Arguments(0x0F, true)]
    [Arguments(0x14, false)]
    [Arguments(0x15, false)]
    [Arguments(0x16, false)]
    [Arguments(0x16, true)]
    [Arguments(0x1C, false)]
    public async Task LosslessRoundTripsThroughTheDecoder(int format, bool interleaved)
    {
        var (pixels, stride) = Pattern(format, Width, Height);
        var file = JpegXrEncoder.Encode(pixels, stride, (Width, Height), format, new() { Lossless = true, InterleavedAlpha = interleaved });
        var decoder = new JpegXrDecoder(file);
        var decoded = new byte[decoder.NativeStride * decoder.Height];
        decoder.DecodeNative(decoded, 0, decoder.NativeStride);

        ClearUnusedBits(format, pixels, stride);
        ClearUnusedBits(format, decoded, stride);

        await Assert.That(decoder.NativeStride).IsEqualTo(stride);
        await Assert.That(Hash(decoded)).IsEqualTo(Hash(pixels));
    }

    /// <summary>WmpBitmapEncoder.Save writes a lossless file that the public decoder reads back with the same pixels and resolution.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task SaveWritesALosslessFileThePublicDecoderReads()
    {
        var (pixels, stride) = Pattern(0x0F, Width, Height);
        var source = BitmapSource.Create(Width, Height, SavedDpiX, SavedDpiY, PixelFormats.Bgra32, null, pixels, stride);
        var encoder = new WmpBitmapEncoder { Lossless = true };
        encoder.Frames.Add(BitmapFrame.Create(source));
        await using var stream = new MemoryStream();
        encoder.Save(stream);
        var file = stream.ToArray();
        var frame = JpegXrDecoder.Decode(file);
        var decoded = new byte[stride * Height];
        frame.CopyPixels(decoded, stride, 0);

        await Assert.That(BinaryPrimitives.ReadUInt16LittleEndian(file.AsSpan(MagicOffset))).IsEqualTo((ushort)0x01BC);
        await Assert.That(frame.Format).IsEqualTo(PixelFormats.Bgra32);
        await Assert.That(frame.DpiX).IsEqualTo(SavedDpiX);
        await Assert.That(frame.DpiY).IsEqualTo(SavedDpiY);
        await Assert.That(Hash(decoded)).IsEqualTo(Hash(pixels));
    }

    /// <summary>Checks the displayed result of the public encoder against Windows Desktop 11.0.0.</summary>
    /// <param name="name">The source format.</param>
    /// <param name="percent">The quality percentage, or minus one for the unmodified default.</param>
    /// <param name="expected">The digest of WPF's decoded pixels in the original format.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments("Bgr24", -1, "ba715d0618f52636cbb04af0af19ea0e2dfdfd89c42d60cc2db5245fa528c703")]
    [Arguments("Bgr24", 0, "735dab068c37843e445199f40e2c4e4e30b1ef8599aa0f74a49dfd2f9935743a")]
    [Arguments("Bgr24", 10, "c9e67f21e0ac51bef045ab32ba943a36d235cb85058d8e4444d664a2fb2a9e1f")]
    [Arguments("Bgr24", 100, "b8f71dec94168fb0c85741630b227bd5e493b99f7c9b36e2ffd064235412bdec")]
    [Arguments("Bgr24", 25, "1a5613d02df8792f8f85e1e827f8c87c1c7e4bf5ca592b99bacdb38563d800b6")]
    [Arguments("Bgr24", 40, "4a6ca4926292c206a911eb9206cf70ef0770629e6c1c552f9b70bcf32814ca33")]
    [Arguments("Bgr24", 50, "3131135d9f4116d72e253570ab550759f2cfb44ba8e30b83e841d530f898f57f")]
    [Arguments("Bgr24", 80, "6e5381530a5380e189c2e2b26557eb42bc440cd12c521b8981cea726e11e4eee")]
    [Arguments("Bgr24", 85, "9cc51ed041b2ed21192a953442290c333fc79c28d5fce9c90c80bce00dec6525")]
    [Arguments("Bgr24", 89, "c2baa72b319ceaa8dff398488d0a8d8525de825ed60c886aa1b464dde0190947")]
    [Arguments("Bgr24", 90, "ba715d0618f52636cbb04af0af19ea0e2dfdfd89c42d60cc2db5245fa528c703")]
    [Arguments("Bgr24", 91, "82930bf996a0165bd3b9be9363df3b124150e2c93aea2868ed9b6205e8d65dc8")]
    [Arguments("Bgr24", 95, "d7c1a679f41ff5c6141601ae9d2f7ac5760d3a7d5a2471973f23544e538e62db")]
    [Arguments("Bgr24", 99, "98904881646a7dc26a785e8fa34e4cfdbde02b3d277fdcb59cd30b43918159e7")]
    [Arguments("Bgr32", -1, "46ad8cf21da1c27423e07ffe27a699e1897117d0638f019593ea427defc507f9")]
    [Arguments("Bgra32", -1, "2d0797448dba23ef90d7f9550f2624c0b5a8df224dfc509800ca3a6e9e937f9a")]
    [Arguments("BlackWhite", -1, "b5ed67813135121295a46dece7411909b5656cac95ac3c079ae8b1e17744c678")]
    [Arguments("Cmyk32", -1, "a71acf5e6a5814d014cffe06d49fa9aa1b49c9695f797426db353560c4ff0e1c")]
    [Arguments("Gray16", -1, "229a13462ec2645db15852ffd8d6bb91f9a21e2e58935090f16db6041addcd7e")]
    [Arguments("Gray16", 0, "ce3f015e277d54bf40b2f06da81e2f628358c68b439760eabeeae21e5000105d")]
    [Arguments("Gray16", 100, "9e2be370a7060923a37f794925a4f7bd779971c685a615f0b7119a8e6af1b6bb")]
    [Arguments("Gray16", 50, "0a2af521a73710c2f7e369b993ece9680a38d0f2aad1d8f93296ec94ec2db955")]
    [Arguments("Gray16", 95, "4bad25efcac624b583919ff04b2113cc74af10122afbfb929eb737f191080f26")]
    [Arguments("Gray32Float", -1, "0897ebadafb85597c64c8588ac158bffbe319bc67b38caffa7d656d0e73db9c8")]
    [Arguments("Gray8", -1, "468f5bb2914196a600633f704d7889272efff5da1858c55b0956afb0eb0ea068")]
    [Arguments("Rgb24", -1, "08e67ecba69be81ede15e4ec0fdefa10799113e9979ac802f2f13b7148faec95")]
    [Arguments("Rgb48", -1, "258fe7359852d5a46403b3f1aee3cb16c783105dfd328e089d3d5f8907a5eff3")]
    [Arguments("Rgb48", 0, "40e12c3fc7c7af64b4465545881be5ef720974ad936abbb0efe04fb4a1d5a194")]
    [Arguments("Rgb48", 50, "be4b94f16d059c768d740ed4a76c4dbd9f7731ae85cae64f5c652165f38e17b0")]
    [Arguments("Rgb48", 99, "215681a35f7f305f227f5fc28cd625e3215d8a70fb6286fbefc44dfd355c5cc7")]
    [Arguments("Rgba64", -1, "67c828e5726cc3a5f3fdd3fff7081edd0a1dd1a6b2f84baea149200366b408d8")]
    [Arguments("Rgba64", 0, "e43717fb8e451bd6e88c03dfe6c8db2dfbbcf5d5444aae491710ff4b8ae9104f")]
    [Arguments("Rgba64", 50, "deedc96d9907e4981bfc0abfed925b5adc56571c69879b10fef361ad7dc15ce3")]
    [Arguments("Rgba64", 99, "69f906fc2f31a6b47a8a8dec40fad6f528d64e017d8d384cd8ea570f6d49a573")]
    public Task ImageQualityMatchesWindowsCodec(string name, int percent, string expected) => CheckImageQuality(name, percent, expected);

    /// <summary>Lowpass prediction across brightness ranges matches the WPF 11 decoder.</summary>
    /// <param name="step">The increase in each component per column.</param>
    /// <param name="expected">The digest of pixels decoded by WPF.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(100, "e63ff966d702d42995ec1ae6233745bf6665a34d441e07a38daddc6708811106")]
    [Arguments(1300, "ac56a1e01d01b2c97fc4d8d37c74d683a8cc6bc425101b9332d8ebf15cc6f731")]
    public async Task AdaptiveQualityMatchesWindowsCodec(int step, string expected)
    {
        const int RampWidth = 48;
        const int Channels = 3;
        const int Stride = RampWidth * Channels * sizeof(ushort);
        var pixels = new byte[Stride * Height];
        for (var offset = 0; offset < pixels.Length; offset += sizeof(ushort))
        {
            var column = offset % Stride / (Channels * sizeof(ushort));
            System.Buffers.Binary.BinaryPrimitives.WriteUInt16LittleEndian(pixels.AsSpan(offset), (ushort)(column * step));
        }

        var source = BitmapSource.Create(RampWidth, Height, SavedDpiX, SavedDpiY, PixelFormats.Rgb48, null, pixels, Stride);
        var encoder = new WmpBitmapEncoder();
        encoder.Frames.Add(BitmapFrame.Create(source));
        await using var stream = new MemoryStream();
        encoder.Save(stream);
        stream.Position = 0;
        var decoder = new WmpBitmapDecoder(stream, BitmapCreateOptions.PreservePixelFormat, BitmapCacheOption.OnLoad);
        decoder.Frames[0].CopyPixels(pixels, Stride, 0);
        await Assert.That(Hash(pixels)).IsEqualTo(expected);
    }

    /// <summary>WmpBitmapEncoder stores a gray source in its own format and converts an indexed source to Bgra32.</summary>
    /// <param name="formatName">The source pixel format.</param>
    /// <param name="stored">The last byte of the stored pixel format GUID.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments("Gray8", 0x08)]
    [Arguments("Gray16", 0x0B)]
    [Arguments("Rgb48", 0x15)]
    [Arguments("Gray4", 0x08)]
    [Arguments("Indexed8", 0x0F)]
    public async Task SaveStoresTheSourceFormatOrItsClosestFormat(string formatName, int stored)
    {
        var format = formatName switch
        {
            "Gray8" => PixelFormats.Gray8,
            "Gray16" => PixelFormats.Gray16,
            "Rgb48" => PixelFormats.Rgb48,
            "Gray4" => PixelFormats.Gray4,
            _ => PixelFormats.Indexed8,
        };
        var stride = ((Width * format.BitsPerPixel) + BitsPerByte - 1) / BitsPerByte;
        var palette = format.BitsPerPixel <= BitsPerByte && formatName.StartsWith("Indexed", StringComparison.Ordinal) ? BitmapPalettes.Halftone256 : null;
        var source = BitmapSource.Create(Width, Height, DefaultDpi, DefaultDpi, format, palette, new byte[stride * Height], stride);
        var encoder = new WmpBitmapEncoder();
        encoder.Frames.Add(BitmapFrame.Create(source));
        await using var stream = new MemoryStream();
        encoder.Save(stream);
        var file = stream.ToArray();

        await Assert.That((int)file[23]).IsEqualTo(stored);
    }

    /// <summary>The rotation and flips go into the codestream and the container as the JPEG XR orientation.</summary>
    /// <param name="rotation">The rotation.</param>
    /// <param name="flipHorizontal">Whether the image is flipped horizontally.</param>
    /// <param name="flipVertical">Whether the image is flipped vertically.</param>
    /// <param name="expected">The orientation.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(Rotation.Rotate0, false, false, 0)]
    [Arguments(Rotation.Rotate90, false, false, 4)]
    [Arguments(Rotation.Rotate180, false, false, 3)]
    [Arguments(Rotation.Rotate270, false, false, 7)]
    [Arguments(Rotation.Rotate0, true, false, 2)]
    [Arguments(Rotation.Rotate0, false, true, 1)]
    public async Task SaveWritesTheOrientation(Rotation rotation, bool flipHorizontal, bool flipVertical, int expected)
    {
        var (pixels, stride) = Pattern(0x0C, Width, Height);
        var source = BitmapSource.Create(Width, Height, DefaultDpi, DefaultDpi, PixelFormats.Bgr24, null, pixels, stride);
        var encoder = new WmpBitmapEncoder { Rotation = rotation, FlipHorizontal = flipHorizontal, FlipVertical = flipVertical };
        encoder.Frames.Add(BitmapFrame.Create(source));
        await using var stream = new MemoryStream();
        encoder.Save(stream);
        var file = stream.ToArray();
        const int ifd = FirstEntry + EntrySize;

        await Assert.That(BinaryPrimitives.ReadUInt16LittleEndian(file.AsSpan(ifd))).IsEqualTo((ushort)0xBC02);
        await Assert.That(BinaryPrimitives.ReadInt32LittleEndian(file.AsSpan(ifd + EntryValue))).IsEqualTo(expected);
    }

    /// <summary>The option setters reject the values WPF rejects.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task InvalidOptionsThrow()
    {
        var encoder = new WmpBitmapEncoder();

        await Assert.That(() => encoder.ImageQualityLevel = TooHighQuality).Throws<ArgumentOutOfRangeException>();
        await Assert.That(() => encoder.ImageQualityLevel = NegativeQuality).Throws<ArgumentOutOfRangeException>();
        await Assert.That(() => encoder.QualityLevel = 0).Throws<ArgumentOutOfRangeException>();
        await Assert.That(() => encoder.SubsamplingLevel = TooHighSubsampling).Throws<ArgumentOutOfRangeException>();
        await Assert.That(() => encoder.OverlapLevel = TooHighOverlap).Throws<ArgumentOutOfRangeException>();
        await Assert.That(() => encoder.HorizontalTileSlices = TooManySlices).Throws<ArgumentOutOfRangeException>();
        await Assert.That(() => encoder.VerticalTileSlices = -1).Throws<ArgumentOutOfRangeException>();
        await Assert.That(() => encoder.ImageDataDiscardLevel = TooHighImageDiscard).Throws<ArgumentOutOfRangeException>();
        await Assert.That(() => encoder.AlphaDataDiscardLevel = TooHighAlphaDiscard).Throws<ArgumentOutOfRangeException>();
    }

    /// <summary>Save without frames throws as WPF does.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task SaveWithoutFramesThrows()
    {
        var encoder = new WmpBitmapEncoder();
        await using var stream = new MemoryStream();

        await Assert.That(() => encoder.Save(stream)).Throws<NotSupportedException>();
    }

    /// <summary>Returns the test pattern of a format, the same pattern the reference harness writes.</summary>
    /// <param name="format">The last byte of the WIC pixel format GUID.</param>
    /// <param name="width">The width.</param>
    /// <param name="height">The height.</param>
    /// <returns>The pixels and the stride.</returns>
    private static (byte[] Pixels, int Stride) Pattern(int format, int width, int height)
    {
        var native = JpegXrPixelFormats.Get(format);
        var stride = native.RowSize(width);
        var pixels = new byte[stride * height];
        var isFloat = native.BitDepth == JpegXrBitDepth.Bits32Float;
        for (var y = 0; y < height; y++)
        {
            var row = pixels.AsSpan(y * stride, stride);
            if (isFloat)
            {
                for (var j = 0; j < stride / sizeof(float); j++)
                {
                    BinaryPrimitives.WriteSingleLittleEndian(row[(j * sizeof(float))..], (((j * ColumnStep) + (y * RowStep)) & 0xFF) / FloatScale);
                }

                continue;
            }

            for (var j = 0; j < stride; j++)
            {
                row[j] = (byte)((j * ColumnStep) + (y * RowStep) + ((j * y) >> 2));
            }
        }

        return (pixels, stride);
    }

    /// <summary>Clears the bits a format does not store: the top bit of BGR555, the top two bits of BGR101010 and the padding bits after the last pixel of a black-and-white row.</summary>
    /// <param name="format">The format index.</param>
    /// <param name="pixels">The pixels.</param>
    /// <param name="stride">The stride.</param>
    private static void ClearUnusedBits(int format, byte[] pixels, int stride)
    {
        for (var y = 0; y < Height; y++)
        {
            var row = pixels.AsSpan(y * stride, stride);
            if (format == 0x05)
            {
                const byte mask = unchecked((byte)(0xFF << (BitsPerByte - (Width % BitsPerByte))));
                row[Width / BitsPerByte] &= mask;
            }
            else if (format == 0x09)
            {
                for (var x = 0; x < Width; x++)
                {
                    row[(x * sizeof(ushort)) + 1] &= 0x7F;
                }
            }
            else if (format == 0x14)
            {
                for (var x = 0; x < Width; x++)
                {
                    row[(x * sizeof(uint)) + sizeof(uint) - 1] &= 0x3F;
                }
            }
        }
    }

    /// <summary>Parses the reference tool options.</summary>
    /// <param name="text">The options, as key=value pairs.</param>
    /// <returns>The encoder options.</returns>
    private static JpegXrEncoderOptions Options(string text)
    {
        var values = new Dictionary<string, string>(StringComparer.Ordinal);
        foreach (var pair in text.Split(' ', StringSplitOptions.RemoveEmptyEntries))
        {
            var parts = pair.Split('=');
            values[parts[0]] = parts[1];
        }

        return new()
        {
            ImageQualityLevel = float.Parse(Value(values, "iq", "0.9"), CultureInfo.InvariantCulture),
            Lossless = Int(values, "lossless", "0") != 0,
            UseCodecOptions = Int(values, "codec", "0") != 0,
            QualityLevel = (byte)Int(values, "qp", "10"),
            SubsamplingLevel = (byte)Int(values, "sub", "3"),
            OverlapLevel = (byte)Int(values, "ol", "1"),
            AlphaQualityLevel = (byte)Int(values, "aq", "1"),
            VerticalTileSlices = (short)Int(values, "tv", "0"),
            HorizontalTileSlices = (short)Int(values, "th", "0"),
            FrequencyOrder = Int(values, "freq", "1") != 0,
            ImageDataDiscardLevel = (byte)Int(values, "ids", "0"),
            AlphaDataDiscardLevel = (byte)Int(values, "ads", "0"),
            InterleavedAlpha = Int(values, "ia", "0") != 0,
            Orientation = Int(values, "or", "0"),
            DpiX = double.Parse(Value(values, "dpix", "96"), CultureInfo.InvariantCulture),
            DpiY = double.Parse(Value(values, "dpiy", "96"), CultureInfo.InvariantCulture),
        };
    }

    /// <summary>Returns an option value, or its default.</summary>
    /// <param name="values">The options.</param>
    /// <param name="key">The option.</param>
    /// <param name="fallback">The default.</param>
    /// <returns>The value.</returns>
    private static string Value(Dictionary<string, string> values, string key, string fallback) => values.TryGetValue(key, out var value) ? value : fallback;

    /// <summary>Returns an integer option value, or its default.</summary>
    /// <param name="values">The options.</param>
    /// <param name="key">The option.</param>
    /// <param name="fallback">The default.</param>
    /// <returns>The value.</returns>
    private static int Int(Dictionary<string, string> values, string key, string fallback) => int.Parse(Value(values, key, fallback), CultureInfo.InvariantCulture);

    /// <summary>Checks the displayed result of the public encoder against Windows Desktop 11.0.0.</summary>
    /// <param name="name">The source format.</param>
    /// <param name="percent">The quality percentage, or minus one for the unmodified default.</param>
    /// <param name="expected">The digest of WPF's decoded pixels in the original format.</param>
    /// <returns>The asynchronous assertions.</returns>
    private static async Task CheckImageQuality(string name, int percent, string expected)
    {
        const int Multiplier = 17;
        const int Period = 31;
        const int Step = 7;
        const float PercentScale = 100F;
        var format = name switch
        {
            "Bgr24" => PixelFormats.Bgr24,
            "Bgr32" => PixelFormats.Bgr32,
            "Bgra32" => PixelFormats.Bgra32,
            "Rgb24" => PixelFormats.Rgb24,
            "Gray8" => PixelFormats.Gray8,
            "Gray16" => PixelFormats.Gray16,
            "Gray32Float" => PixelFormats.Gray32Float,
            "BlackWhite" => PixelFormats.BlackWhite,
            "Cmyk32" => PixelFormats.Cmyk32,
            "Rgb48" => PixelFormats.Rgb48,
            "Rgba64" => PixelFormats.Rgba64,
            _ => throw new ArgumentOutOfRangeException(nameof(name)),
        };
        var stride = ((Width * format.BitsPerPixel) + BitsPerByte - 1) / BitsPerByte;
        var pixels = new byte[stride * Height];
        for (var index = 0; index < pixels.Length; index++)
        {
            pixels[index] = (byte)((index * Multiplier) + ((index / Period) * Step));
        }

        var source = BitmapSource.Create(Width, Height, SavedDpiX, SavedDpiY, format, null, pixels, stride);
        var encoder = new WmpBitmapEncoder();
        if (percent >= 0)
        {
            encoder.ImageQualityLevel = percent / PercentScale;
        }

        encoder.Frames.Add(BitmapFrame.Create(source));
        await using var stream = new MemoryStream();
        encoder.Save(stream);
        stream.Position = 0;
        var decoder = new WmpBitmapDecoder(stream, BitmapCreateOptions.PreservePixelFormat, BitmapCacheOption.OnLoad);
        var frame = decoder.Frames[0];
        var decoded = new byte[pixels.Length];
        frame.CopyPixels(decoded, stride, 0);

        await Assert.That(frame.Format).IsEqualTo(format);
        await Assert.That(Hash(decoded)).IsEqualTo(expected);
    }

    /// <summary>Returns the SHA-256 of bytes as lowercase hexadecimal.</summary>
    /// <param name="bytes">The bytes.</param>
    /// <returns>The hash.</returns>
    private static string Hash(ReadOnlySpan<byte> bytes) => Convert.ToHexStringLower(SHA256.HashData(bytes));
}
