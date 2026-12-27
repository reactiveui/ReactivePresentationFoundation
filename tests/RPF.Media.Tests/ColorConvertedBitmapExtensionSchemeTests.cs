// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Buffers.Binary;
using System.IO;
using System.IO.Packaging;
using System.Net;
using System.Reflection;
using System.Windows;
using System.Windows.Markup;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace RPF.Media.Tests;

/// <summary>
/// Tests the image and profile URI schemes of <see cref="ColorConvertedBitmapExtension"/> beyond files, resources and HTTP: the site of
/// origin (<c>pack://siteoforigin:,,,/</c>) and FTP, which WPF serves through its pack and FTP web requests.
/// </summary>
[NotInParallel]
#if WPF_ORACLE
[TUnit.Core.Executors.STAThreadExecutor]
#endif
public sealed class ColorConvertedBitmapExtensionSchemeTests
#if !WPF_ORACLE
    : IDisposable
#endif
{
    /// <summary>The scheme part of the site of origin package URI.</summary>
    private const string SiteOfOrigin = "siteoforigin://";

    /// <summary>An uncompressed two-pixel red bitmap.</summary>
    private const string Bmp = "Qk0+AAAAAAAAADYAAAAoAAAAAgAAAAEAAAABABgAAAAAAAgAAADEDgAAxA4AAAAAAAAAAAAAAAD/AAD/AAA=";

    /// <summary>The file name of the test bitmap.</summary>
    private const string RedBitmapName = "red.bmp";

    /// <summary>The width of the test bitmap.</summary>
    private const int Width = 2;

    /// <summary>The number of bytes of the Bgra32 pixels of the test bitmap.</summary>
    private const int PixelBytes = 8;

    /// <summary>The reply code of an FTP file that is not available.</summary>
    private const string FileUnavailable = "(550)";

#if WPF_ORACLE
    /// <summary>Initializes a new instance of the <see cref="ColorConvertedBitmapExtensionSchemeTests"/> class.</summary>
    public ColorConvertedBitmapExtensionSchemeTests()
    {
        _ = Application.Current ?? new Application();
    }
#else
    /// <summary>The registration of the host that decodes the uncompressed test bitmap, active during one test.</summary>
    private readonly DecoderRegistration _registration = new(new BmpHost());
#endif

    /// <summary>An image beside the application converts with profiles beside the application, as it does from files.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task SiteOfOriginImageAndProfilesMatchFiles()
    {
        var names = (Image: $"{Path.GetRandomFileName()}.bmp", Profile: $"{Path.GetRandomFileName()}.icc");
        var paths = (Image: Path.Combine(AppContext.BaseDirectory, names.Image), Profile: Path.Combine(AppContext.BaseDirectory, names.Profile));
        await File.WriteAllBytesAsync(paths.Image, Convert.FromBase64String(Bmp));
        await File.WriteAllBytesAsync(paths.Profile, await ReadProfileAsync());
        try
        {
            var site = (Image: SiteUri(names.Image), Profile: SiteUri(names.Profile));
            var fromSite = Run($"{site.Image.AbsoluteUri} {site.Profile.AbsoluteUri} {site.Profile.AbsoluteUri}");
            var fromFiles = Run($"{new Uri(paths.Image).AbsoluteUri} {new Uri(paths.Profile).AbsoluteUri} {new Uri(paths.Profile).AbsoluteUri}");

            await Assert.That(fromSite).IsTypeOf<ColorConvertedBitmap>();
            await Assert.That(Pixels(fromSite)).IsEquivalentTo(Pixels(fromFiles));
        }
        finally
        {
            DeleteFixture(paths.Image);
            DeleteFixture(paths.Profile);
        }
    }

    /// <summary>A relative image and profile resolve against a site-of-origin base URI.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task RelativeNamesResolveAgainstTheSiteOfOrigin()
    {
        var image = $"{Path.GetRandomFileName()}.bmp";
        var profile = $"{Path.GetRandomFileName()}.icc";
        await File.WriteAllBytesAsync(Path.Combine(AppContext.BaseDirectory, image), Convert.FromBase64String(Bmp));
        await File.WriteAllBytesAsync(Path.Combine(AppContext.BaseDirectory, profile), await ReadProfileAsync());
        try
        {
            var page = SiteUri("page.xaml");
            var extension = new ColorConvertedBitmapExtension($"{image} {profile}");
            var result = (BitmapSource)extension.ProvideValue(new UriServices(page));

            await Assert.That(result.PixelWidth).IsEqualTo(Width);
        }
        finally
        {
            DeleteFixture(Path.Combine(AppContext.BaseDirectory, image));
            DeleteFixture(Path.Combine(AppContext.BaseDirectory, profile));
        }
    }

    /// <summary>A decoder and a bitmap image read an image from the site of origin.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task DecoderAndBitmapImageReadTheSiteOfOrigin()
    {
        var name = $"{Path.GetRandomFileName()}.bmp";
        await File.WriteAllBytesAsync(Path.Combine(AppContext.BaseDirectory, name), Convert.FromBase64String(Bmp));
        try
        {
            var uri = SiteUri(name);
            var decoder = BitmapDecoder.Create(uri, BitmapCreateOptions.None, BitmapCacheOption.OnLoad);
            var image = new BitmapImage();
            image.BeginInit();
            image.UriSource = uri;
            image.CacheOption = BitmapCacheOption.OnLoad;
            image.EndInit();

            await Assert.That(decoder.Frames[0].PixelWidth).IsEqualTo(Width);
            await Assert.That(image.PixelWidth).IsEqualTo(Width);
        }
        finally
        {
            DeleteFixture(Path.Combine(AppContext.BaseDirectory, name));
        }
    }

    /// <summary>A missing site-of-origin image raises <see cref="FileNotFoundException"/> with the resolved local path.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task MissingSiteOfOriginImageRaisesFileNotFound()
    {
        var name = $"{Path.GetRandomFileName()}.bmp";
        var uri = SiteUri(name);
        var failure = await Assert.That(() => BitmapDecoder.Create(uri, BitmapCreateOptions.None, BitmapCacheOption.OnLoad)).Throws<FileNotFoundException>();
        await Assert.That(failure!.FileName).IsEqualTo(Path.Combine(AppContext.BaseDirectory, name));
    }

    /// <summary>Checks the missing source profile before the extension attempts to load the image.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task MissingSiteOfOriginProfileReportsTheLocalPath()
    {
        var name = $"{Path.GetRandomFileName()} profile.icc";
        var profile = SiteUri(Uri.EscapeDataString(name));
        var failure = await Assert.That(() => Run($"{SiteUri(RedBitmapName).AbsoluteUri} {profile.AbsoluteUri}")).ThrowsExactly<FileNotFoundException>();
        await Assert.That(failure!.FileName).IsEqualTo(Path.Combine(AppContext.BaseDirectory, name));
    }

    /// <summary>Checks the extension's handling of an FTP profile rejected by the server.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task MissingFtpProfileRaisesFileNotFound()
    {
        using var server = new FakeFtpServer(new());
        var failure = await Assert.That(() => Run($"{server.GetUri(RedBitmapName).AbsoluteUri} {server.GetUri("missing.icc").AbsoluteUri}")).ThrowsExactly<FileNotFoundException>();
        await Assert.That(failure!.FileName).IsEqualTo("/missing.icc");
        await Assert.That(server.Commands).Contains("RETR missing.icc");
    }

    /// <summary>Checks a refused connection while loading the source profile.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task UnreachableFtpProfileRaisesFileNotFound()
    {
        Uri profile;
        using (var server = new FakeFtpServer(new()))
        {
            profile = server.GetUri("absent.icc");
        }

        var failure = await Assert.That(() => new ColorContext(profile)).ThrowsExactly<FileNotFoundException>();
        await Assert.That(failure!.FileName).IsEqualTo(profile.AbsolutePath);
    }

    /// <summary>An image and profiles on an FTP server convert as they do from files.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task FtpImageAndProfilesMatchFiles()
    {
        var image = Convert.FromBase64String(Bmp);
        var profile = await ReadProfileAsync();
        using var server = new FakeFtpServer(new() { ["pictures/red.bmp"] = image, ["profiles/source.icc"] = profile });
        var path = Path.Combine(Path.GetTempPath(), Path.GetRandomFileName());
        _ = Directory.CreateDirectory(path);
        try
        {
            await File.WriteAllBytesAsync(Path.Combine(path, RedBitmapName), image);
            await File.WriteAllBytesAsync(Path.Combine(path, "source.icc"), profile);
            var remote = $"{server.GetUri("pictures/red.bmp").AbsoluteUri} {server.GetUri("profiles/source.icc").AbsoluteUri}";
            var local = $"{new Uri(Path.Combine(path, RedBitmapName)).AbsoluteUri} {new Uri(Path.Combine(path, "source.icc")).AbsoluteUri}";

            var fromFtp = Run(remote);

            await Assert.That(fromFtp).IsTypeOf<ColorConvertedBitmap>();
            await Assert.That(Pixels(fromFtp)).IsEquivalentTo(Pixels(Run(local)));
            await Assert.That(server.Commands).Contains("TYPE I");
            await Assert.That(server.Commands).Contains("RETR pictures/red.bmp");
            await Assert.That(server.Commands).Contains("USER anonymous");
            await Assert.That(server.Commands).Contains("PASS anonymous@");
        }
        finally
        {
            DeleteFixture(path);
        }
    }

    /// <summary>The decoder reads an FTP image, and the server that answers only the plain passive command is served as well.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task DecoderReadsFtpWithPlainPassiveMode()
    {
        using var server = new FakeFtpServer(new() { [RedBitmapName] = Convert.FromBase64String(Bmp) }, extendedPassive: false);
        var decoder = BitmapDecoder.Create(server.GetUri(RedBitmapName), BitmapCreateOptions.None, BitmapCacheOption.OnLoad);

        await Assert.That(decoder.Frames[0].PixelWidth).IsEqualTo(Width);
#if !WPF_ORACLE
        // RPF tries extended passive mode first. WPF uses PASV directly on IPv4.
        await Assert.That(server.Commands).Contains("EPSV");
#endif
        await Assert.That(server.Commands).Contains("PASV");
    }

    /// <summary>The user name and password of an FTP address are sent in the login.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task FtpLoginUsesTheCredentialsOfTheAddress()
    {
        using var server = new FakeFtpServer(new() { [RedBitmapName] = Convert.FromBase64String(Bmp) });
        var image = new BitmapImage();
        image.BeginInit();
        image.UriSource = server.GetUri(RedBitmapName, "reader:s%40cret");
        image.CacheOption = BitmapCacheOption.OnLoad;
        image.EndInit();

        await Assert.That(image.PixelWidth).IsEqualTo(Width);
        await Assert.That(server.Commands).Contains("USER reader");
        await Assert.That(server.Commands).Contains("PASS s@cret");
    }

    /// <summary>A file that the FTP server does not have raises the protocol error of <c>FtpWebRequest</c>.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task MissingFtpFileRaisesAProtocolError()
    {
        using var server = new FakeFtpServer(new());
        var failure = await Assert.That(() => BitmapDecoder.Create(server.GetUri("none.bmp"), BitmapCreateOptions.None, BitmapCacheOption.OnLoad))
            .ThrowsExactly<WebException>();
        await Assert.That(failure!.Status).IsEqualTo(WebExceptionStatus.ProtocolError);
        await Assert.That(failure.Message).Contains(FileUnavailable);
    }

    /// <summary>A server that cannot be reached raises a connect failure.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task UnreachableFtpServerRaisesAConnectFailure()
    {
        int port;
        using (var server = new FakeFtpServer(new()))
        {
            port = server.Port;
        }

        var uri = new Uri($"ftp://127.0.0.1:{port}/red.bmp");
        var failure = await Assert.That(() => BitmapDecoder.Create(uri, BitmapCreateOptions.None, BitmapCacheOption.OnLoad)).ThrowsExactly<WebException>();
        await Assert.That(failure!.Status).IsEqualTo(WebExceptionStatus.ConnectFailure);
    }

#if !WPF_ORACLE
    /// <summary>Restores the host that was registered before the test.</summary>
    public void Dispose() => _registration.Dispose();
#endif

    /// <summary>Removes a temporary image, profile or fixture directory.</summary>
    /// <param name="path">The path created by the test.</param>
    private static void DeleteFixture(string path)
    {
#if WPF_ORACLE
        try
        {
#endif
            if (Directory.Exists(path))
            {
                Directory.Delete(path, recursive: true);
            }
            else
            {
                File.Delete(path);
            }
#if WPF_ORACLE
        }
        catch (IOException)
        {
            // WIC can retain an on-demand source until its finalizer runs.
        }
#endif
    }

    /// <summary>Reads the shared sRGB fixture accepted by both color management engines.</summary>
    /// <returns>The profile bytes.</returns>
    private static Task<byte[]> ReadProfileAsync() => File.ReadAllBytesAsync(Path.Combine(AppContext.BaseDirectory, "sRGB-v2-nano.icc"));

    /// <summary>Creates the URI of a file beside the application.</summary>
    /// <param name="name">The file name.</param>
    /// <returns>The pack URI.</returns>
    private static Uri SiteUri(string name) => PackUriHelper.Create(new(SiteOfOrigin), new($"/{name}", UriKind.Relative));

    /// <summary>Runs the extension on its markup text.</summary>
    /// <param name="markup">The image and profile addresses.</param>
    /// <returns>The converted bitmap.</returns>
    private static BitmapSource Run(string markup) =>
        (BitmapSource)new ColorConvertedBitmapExtension(markup).ProvideValue(new UriServices(new(AppContext.BaseDirectory)));

    /// <summary>Reads the pixels of a bitmap as Bgra32.</summary>
    /// <param name="bitmap">The bitmap.</param>
    /// <returns>The pixel bytes.</returns>
    private static byte[] Pixels(BitmapSource bitmap)
    {
        var converted = new FormatConvertedBitmap(bitmap, PixelFormats.Bgra32, null, 0);
        var pixels = new byte[PixelBytes];
        converted.CopyPixels(pixels, PixelBytes, 0);
        return pixels;
    }

#if !WPF_ORACLE
    /// <summary>Restores the singleton even when no decoder had previously been registered.</summary>
    private sealed class DecoderRegistration : IDisposable
    {
        /// <summary>The field backing the public registration, which can initially be null.</summary>
        private static readonly FieldInfo DecoderField = typeof(ImageServices).GetField("_decoder", BindingFlags.Static | BindingFlags.NonPublic)!;

        /// <summary>The previous registration.</summary>
        private readonly object? _previous;

        /// <summary>Initializes a new instance of the <see cref="DecoderRegistration"/> class.</summary>
        /// <param name="decoder">The temporary host decoder.</param>
        internal DecoderRegistration(IImageDecoder decoder)
        {
            _previous = DecoderField.GetValue(null);
            ImageServices.Decoder = decoder;
        }

        /// <inheritdoc/>
        public void Dispose() => DecoderField.SetValue(null, _previous);
    }

    /// <summary>A host that decodes uncompressed bottom-up 24-bit bitmaps.</summary>
    private sealed class BmpHost : IImageFrameDecoder
    {
        /// <summary>The offset of the pixel data offset in the file header.</summary>
        private const int DataOffsetField = 10;

        /// <summary>The offset of the width in the info header.</summary>
        private const int WidthField = 18;

        /// <summary>The offset of the height in the info header.</summary>
        private const int HeightField = 22;

        /// <summary>The number of bytes of a 24-bit pixel.</summary>
        private const int PixelSize = 3;

        /// <summary>The padding alignment of a bitmap row.</summary>
        private const int RowAlignment = 4;

        /// <summary>The test image resolution.</summary>
        private const double Dpi = 96;

        /// <inheritdoc/>
        public BitmapSource Decode(ReadOnlySpan<byte> encodedBytes) => Read(encodedBytes);

        /// <inheritdoc/>
        public BitmapSource Decode(ReadOnlySpan<byte> encodedBytes, BitmapCreateOptions options) => Read(encodedBytes);

        /// <inheritdoc/>
        public IReadOnlyList<BitmapSource> DecodeFrames(ReadOnlySpan<byte> encodedBytes, BitmapCreateOptions options) => [Read(encodedBytes)];

        /// <summary>Reads the bitmap.</summary>
        /// <param name="bytes">The encoded file.</param>
        /// <returns>The frozen bitmap.</returns>
        private static BitmapSource Read(ReadOnlySpan<byte> bytes)
        {
            var offset = BinaryPrimitives.ReadInt32LittleEndian(bytes[DataOffsetField..]);
            var width = BinaryPrimitives.ReadInt32LittleEndian(bytes[WidthField..]);
            var height = BinaryPrimitives.ReadInt32LittleEndian(bytes[HeightField..]);
            var rowBytes = width * PixelSize;
            var padded = (rowBytes + RowAlignment - 1) / RowAlignment * RowAlignment;
            var pixels = new byte[rowBytes * height];
            for (var row = 0; row < height; row++)
            {
                bytes.Slice(offset + (row * padded), rowBytes).CopyTo(pixels.AsSpan((height - 1 - row) * rowBytes, rowBytes));
            }

            var result = BitmapSource.Create(width, height, Dpi, Dpi, PixelFormats.Bgr24, null, pixels, rowBytes);
            result.Freeze();
            return result;
        }
    }

#endif
    /// <summary>Supplies the base URI of the markup.</summary>
    /// <param name="baseUri">The base URI.</param>
    private sealed class UriServices(Uri baseUri) : IServiceProvider, IUriContext
    {
        /// <inheritdoc/>
        public Uri BaseUri { get; set; } = baseUri;

        /// <inheritdoc/>
        public object? GetService(Type serviceType) => serviceType == typeof(IUriContext) ? this : null;
    }
}
