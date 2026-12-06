// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.IO;
using System.IO.Packaging;
using System.Net;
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
public sealed class ColorConvertedBitmapExtensionSchemeTests
{
    /// <summary>The scheme part of the site of origin package URI.</summary>
    private const string SiteOfOrigin = "siteoforigin://";

    /// <summary>An uncompressed two-pixel red bitmap.</summary>
    private const string Bmp = "Qk0+AAAAAAAAADYAAAAoAAAAAgAAAAEAAAABABgAAAAAAAgAAADEDgAAxA4AAAAAAAAAAAAAAAD/AAD/AAA=";

    /// <summary>The width of the test bitmap.</summary>
    private const int Width = 2;

    /// <summary>The number of bytes of the Bgra32 pixels of the test bitmap.</summary>
    private const int PixelBytes = 8;

    /// <summary>The reply code of an FTP file that is not available.</summary>
    private const string FileUnavailable = "(550)";

    /// <summary>An image beside the application converts with profiles beside the application, as it does from files.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task SiteOfOriginImageAndProfilesMatchFiles()
    {
        var names = (Image: $"{Path.GetRandomFileName()}.bmp", Profile: $"{Path.GetRandomFileName()}.icc");
        var paths = (Image: Path.Combine(AppContext.BaseDirectory, names.Image), Profile: Path.Combine(AppContext.BaseDirectory, names.Profile));
        await File.WriteAllBytesAsync(paths.Image, Convert.FromBase64String(Bmp));
        await File.WriteAllBytesAsync(paths.Profile, IccSyntheticProfile.StandardMatrix());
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
            File.Delete(paths.Image);
            File.Delete(paths.Profile);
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
        await File.WriteAllBytesAsync(Path.Combine(AppContext.BaseDirectory, profile), IccSyntheticProfile.StandardMatrix());
        try
        {
            var page = SiteUri("page.xaml");
            var extension = new ColorConvertedBitmapExtension($"{image} {profile}");
            var result = (BitmapSource)extension.ProvideValue(new UriServices(page));

            await Assert.That(result.PixelWidth).IsEqualTo(Width);
        }
        finally
        {
            File.Delete(Path.Combine(AppContext.BaseDirectory, image));
            File.Delete(Path.Combine(AppContext.BaseDirectory, profile));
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
            File.Delete(Path.Combine(AppContext.BaseDirectory, name));
        }
    }

    /// <summary>A missing site-of-origin image raises <see cref="FileNotFoundException"/> with the part path.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task MissingSiteOfOriginImageRaisesFileNotFound()
    {
        var name = $"{Path.GetRandomFileName()}.bmp";
        var uri = SiteUri(name);
        var failure = await Assert.That(() => BitmapDecoder.Create(uri, BitmapCreateOptions.None, BitmapCacheOption.OnLoad)).Throws<FileNotFoundException>();
        await Assert.That(failure!.FileName).IsEqualTo($"/{name}");
    }

    /// <summary>An image and profiles on an FTP server convert as they do from files.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task FtpImageAndProfilesMatchFiles()
    {
        var image = Convert.FromBase64String(Bmp);
        var profile = IccSyntheticProfile.StandardMatrix();
        using var server = new FakeFtpServer(new() { ["pictures/red.bmp"] = image, ["profiles/source.icc"] = profile });
        var path = Path.Combine(Path.GetTempPath(), Path.GetRandomFileName());
        _ = Directory.CreateDirectory(path);
        try
        {
            await File.WriteAllBytesAsync(Path.Combine(path, "red.bmp"), image);
            await File.WriteAllBytesAsync(Path.Combine(path, "source.icc"), profile);
            var remote = $"{server.GetUri("pictures/red.bmp").AbsoluteUri} {server.GetUri("profiles/source.icc").AbsoluteUri}";
            var local = $"{new Uri(Path.Combine(path, "red.bmp")).AbsoluteUri} {new Uri(Path.Combine(path, "source.icc")).AbsoluteUri}";

            var fromFtp = Run(remote);

            await Assert.That(fromFtp).IsTypeOf<ColorConvertedBitmap>();
            await Assert.That(Pixels(fromFtp)).IsEquivalentTo(Pixels(Run(local)));
            await Assert.That(server.Commands).Contains("TYPE I");
            await Assert.That(server.Commands).Contains("RETR pictures/red.bmp");
            await Assert.That(server.Commands).Contains("USER anonymous");
        }
        finally
        {
            Directory.Delete(path, recursive: true);
        }
    }

    /// <summary>The decoder reads an FTP image, and the server that answers only the plain passive command is served as well.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task DecoderReadsFtpWithPlainPassiveMode()
    {
        using var server = new FakeFtpServer(new() { ["red.bmp"] = Convert.FromBase64String(Bmp) }, extendedPassive: false);
        var decoder = BitmapDecoder.Create(server.GetUri("red.bmp"), BitmapCreateOptions.None, BitmapCacheOption.OnLoad);

        await Assert.That(decoder.Frames[0].PixelWidth).IsEqualTo(Width);
        await Assert.That(server.Commands).Contains("EPSV");
        await Assert.That(server.Commands).Contains("PASV");
    }

    /// <summary>The user name and password of an FTP address are sent in the login.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task FtpLoginUsesTheCredentialsOfTheAddress()
    {
        using var server = new FakeFtpServer(new() { ["red.bmp"] = Convert.FromBase64String(Bmp) });
        var image = new BitmapImage();
        image.BeginInit();
        image.UriSource = server.GetUri("red.bmp", "reader:s%40cret");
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
