// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.IO;
using System.IO.Packaging;
using System.Windows;
using System.Windows.Markup;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using RPF.Media.Tests;

[assembly: System.Windows.Resources.AssemblyAssociatedContentFile("rpf-app-image.bmp")]
[assembly: System.Windows.Resources.AssemblyAssociatedContentFile("rpf-app-profile.icc")]
[assembly: System.Windows.Resources.AssemblyAssociatedContentFile("rpf-component-image.bmp")]
[assembly: System.Windows.Resources.AssemblyAssociatedContentFile("rpf-component-profile.icc")]

namespace RPF.Wpf.Skia.Tests;

/// <summary>Compares the color-converted bitmap markup extension with WPF.</summary>
[NotInParallel]
#if WPF_ORACLE
[TUnit.Core.Executors.STAThreadExecutor]
#endif
public sealed class ColorConvertedBitmapExtensionContractTests
{
    /// <summary>An uncompressed two-pixel red bitmap.</summary>
    private const string Bmp = "Qk0+AAAAAAAAADYAAAAoAAAAAgAAAAEAAAABABgAAAAAAAgAAADEDgAAxA4AAAAAAAAAAAAAAAD/AAD/AAA=";

    /// <summary>The registered bitmap part name.</summary>
    private const string ImagePartPath = "/nested/image.bmp";

    /// <summary>The RGB profile fixture.</summary>
    private const string SrgbName = "sRGB-v2-nano.icc";

    /// <summary>Two opaque red BGRA pixels.</summary>
    private const string RedPixels = "0000FFFF0000FFFF";

    /// <summary>The application package URI.</summary>
    private const string ApplicationPackage = "application:///";

    /// <summary>The application page part.</summary>
    private const string ApplicationPage = "/page.xaml";

#if WPF_ORACLE
    /// <summary>Initializes a new instance of the <see cref="ColorConvertedBitmapExtensionContractTests"/> class.</summary>
    public ColorConvertedBitmapExtensionContractTests()
    {
        if (Application.Current is not null)
        {
            return;
        }

        _ = new Application();
    }
#endif

    /// <summary>Checks the constructor grammar and missing markup services.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ConstructorAndContextValidation()
    {
        const int NonString = 42;
        await Assert.That(static () => new ColorConvertedBitmapExtension(null!)).Throws<ArgumentNullException>();
        await Assert.That(static () => new ColorConvertedBitmapExtension(NonString)).Throws<InvalidCastException>();
        await Assert.That(static () => new ColorConvertedBitmapExtension("a b c d")).Throws<InvalidOperationException>();
        await Assert.That(static () => new ColorConvertedBitmapExtension().ProvideValue(null!)).Throws<InvalidOperationException>();
        await Assert.That(static () => new ColorConvertedBitmapExtension("a").ProvideValue(null!)).Throws<InvalidOperationException>();
        await Assert.That(static () => new ColorConvertedBitmapExtension("a\tb").ProvideValue(null!)).Throws<InvalidOperationException>();
        var valid = new ColorConvertedBitmapExtension("a b");
        await Assert.That(() => valid.ProvideValue(null!)).Throws<NullReferenceException>();
        await Assert.That(() => valid.ProvideValue(new UriServices(null, false))).Throws<InvalidOperationException>();
        await Assert.That(() => valid.ProvideValue(new UriServices(null, true))).Throws<ArgumentNullException>();
        await Assert.That(() => valid.ProvideValue(new UriServices(new Uri("relative", UriKind.Relative), true))).Throws<ArgumentOutOfRangeException>();
    }

    /// <summary>A missing URI service reports the runtime extension type as in WPF.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task MissingContextNamesRuntimeExtension()
    {
        var original = System.Globalization.CultureInfo.CurrentUICulture;
        try
        {
            System.Globalization.CultureInfo.CurrentUICulture = System.Globalization.CultureInfo.GetCultureInfo("en-US");
            var service = new UriServices(null, false);
            var standard = await Assert.That(() => new ColorConvertedBitmapExtension("a b").ProvideValue(service)).Throws<InvalidOperationException>();
            await Assert.That(standard!.Message).IsEqualTo("Markup extension 'ColorConvertedBitmapExtension' requires 'IUriContext' be implemented in the IServiceProvider for ProvideValue.");
            var derived = await Assert.That(() => new DerivedColorExtension().ProvideValue(service)).Throws<InvalidOperationException>();
            await Assert.That(derived!.Message).IsEqualTo("Markup extension 'DerivedColorExtension' requires 'IUriContext' be implemented in the IServiceProvider for ProvideValue.");
        }
        finally
        {
            System.Globalization.CultureInfo.CurrentUICulture = original;
        }
    }

    /// <summary>Markup diagnostics use the active WPF user-interface resource culture.</summary>
    /// <param name="culture">The requested user-interface culture.</param>
    /// <param name="missingImage">The expected missing-image diagnostic.</param>
    /// <param name="missingProfile">The expected missing-profile diagnostic.</param>
    /// <param name="syntax">The expected invalid-syntax diagnostic.</param>
    /// <param name="missingContext">The expected missing-service diagnostic for a derived extension.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(
        "fr-CA",
        "L'image source du balisage ProfileImage n'est pas spécifiée.",
        "Le profil source du balisage ProfileImage n'est pas spécifié.",
        "La syntaxe du balisage ProfileImage n'est pas correcte.",
        "L'extension de balisage 'DerivedColorExtension' nécessite l'implémentation de 'IUriContext' dans le IServiceProvider de ProvideValue.")]
    [Arguments(
        "cs-CZ",
        "Zdrojové zobrazení pro označení ProfileImage není specifikováno.",
        "Zdrojový profil pro označení ProfileImage není specifikován.",
        "Syntax označení ProfileImage není správná.",
        "Rozšíření značek DerivedColorExtension vyžaduje, aby se v rozhraní IServiceProvider pro metodu ProvideValue implementovalo IUriContext.")]
    [Arguments(
        "sv-SE",
        "The source image for the ProfileImage markup is not specified.",
        "The source profile for the ProfileImage markup is not specified.",
        "The syntax for the ProfileImage markup is not correct.",
        "Markup extension 'DerivedColorExtension' requires 'IUriContext' be implemented in the IServiceProvider for ProvideValue.")]
    public async Task LocalizedDiagnosticsFollowCulture(string culture, string missingImage, string missingProfile, string syntax, string missingContext)
    {
        var original = System.Globalization.CultureInfo.CurrentUICulture;
        try
        {
            System.Globalization.CultureInfo.CurrentUICulture = System.Globalization.CultureInfo.GetCultureInfo(culture);
            var imageError = await Assert.That(static () => new ColorConvertedBitmapExtension().ProvideValue(null!)).Throws<InvalidOperationException>();
            await Assert.That(imageError!.Message).IsEqualTo(missingImage);
            var profileError = await Assert.That(static () => new ColorConvertedBitmapExtension("a").ProvideValue(null!)).Throws<InvalidOperationException>();
            await Assert.That(profileError!.Message).IsEqualTo(missingProfile);
            var syntaxError = await Assert.That(static () => new ColorConvertedBitmapExtension("a b c d")).Throws<InvalidOperationException>();
            await Assert.That(syntaxError!.Message).IsEqualTo(syntax);
            var contextError = await Assert.That(static () => new DerivedColorExtension().ProvideValue(new UriServices(null, false))).Throws<InvalidOperationException>();
            await Assert.That(contextError!.Message).IsEqualTo(missingContext);
        }
        finally
        {
            System.Globalization.CultureInfo.CurrentUICulture = original;
        }
    }

    /// <summary>Resolves relative image and profile URIs and returns Bgra32 pixels.</summary>
    /// <param name="explicitDestination">Whether to supply the destination profile.</param>
    /// <param name="absolute">Whether to supply absolute file URIs.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(false, false)]
    [Arguments(true, false)]
    [Arguments(true, true)]
    public async Task RelativeFilesProduceColorConvertedBitmap(bool explicitDestination, bool absolute)
    {
        const int Width = 2;
        const int Stride = 8;
        const string ImageName = "image.bmp";
        const string SourceName = SrgbName;
        const string DestinationName = "AdobeCompat-v2.icc";
        string directory = Path.Combine(Path.GetTempPath(), $"rpf-color-extension-{Guid.NewGuid():N}");
        _ = Directory.CreateDirectory(directory);
        string imagePath = Path.Combine(directory, ImageName);
        string sourcePath = Path.Combine(directory, SourceName);
        string destinationPath = Path.Combine(directory, DestinationName);
        try
        {
            await File.WriteAllBytesAsync(imagePath, Convert.FromBase64String(Bmp));
            await File.WriteAllBytesAsync(sourcePath, await File.ReadAllBytesAsync(Path.Combine(AppContext.BaseDirectory, SourceName)));
            await File.WriteAllBytesAsync(destinationPath, await File.ReadAllBytesAsync(Path.Combine(AppContext.BaseDirectory, DestinationName)));
#if !WPF_ORACLE
            ImageServices.Decoder = new SkiaImageDecoder();
#endif
            string imageToken = absolute ? new Uri(imagePath).AbsoluteUri : ImageName;
            string sourceToken = absolute ? new Uri(sourcePath).AbsoluteUri : SourceName;
            string destinationToken = absolute ? new Uri(destinationPath).AbsoluteUri : DestinationName;
            string markup = explicitDestination ? $"  {imageToken}   {sourceToken}  {destinationToken} " : $"  {imageToken}   {sourceToken} ";
            var extension = new ColorConvertedBitmapExtension(markup);
            var service = new UriServices(new Uri(directory + Path.DirectorySeparatorChar), true);
            object value = extension.ProvideValue(service);
            await Assert.That(service.ReadCount).IsEqualTo(1);
            await Assert.That(value is ColorConvertedBitmap).IsTrue();
            var bitmap = (ColorConvertedBitmap)value;
            await Assert.That(bitmap.Format).IsEqualTo(PixelFormats.Bgra32);
            await Assert.That(bitmap.PixelWidth).IsEqualTo(Width);
            await Assert.That(bitmap.Source.Format).IsEqualTo(PixelFormats.Bgra32);
            await Assert.That(bitmap.SourceColorContext.ProfileUri).IsEqualTo(new(sourcePath));
            byte[] sourcePixels = new byte[Stride];
            bitmap.Source.CopyPixels(sourcePixels, Stride, 0);
            byte[] expected = [0, 0, 255, 255, 0, 0, 255, 255];
            await Assert.That(sourcePixels.SequenceEqual(expected)).IsTrue();
            if (explicitDestination)
            {
                await CheckConvertedPixels(bitmap);
            }

            await Assert.That(bitmap.Source is FormatConvertedBitmap).IsTrue();
            var formatConverted = (FormatConvertedBitmap)bitmap.Source;
            await Assert.That(formatConverted.Source is BitmapFrame).IsTrue();
            var sourceFrame = (BitmapFrame)formatConverted.Source;
            await Assert.That(sourceFrame.Decoder).IsNotNull();
            await Assert.That(ReferenceEquals(sourceFrame.Decoder!.Frames[0], sourceFrame)).IsTrue();
            if (explicitDestination && !absolute)
            {
                await CheckXaml(service.BaseUri);
            }
        }
        finally
        {
            Cleanup(directory, imagePath, sourcePath, destinationPath);
        }
    }

    /// <summary>Loads image and profile parts from a registered package.</summary>
    /// <param name="absolute">Whether markup uses absolute pack URIs.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task RegisteredPackagePartsProduceConvertedBitmap(bool absolute)
    {
        const int Width = 2;
        const int Stride = 8;
        var packageUri = new Uri($"http://example.test/{Guid.NewGuid():N}.zip");
        await using var storage = CreatePackageBytes();
        using var package = Package.Open(storage, FileMode.Open, FileAccess.Read);
        PackageStore.AddPackage(packageUri, package);
        try
        {
#if !WPF_ORACLE
            ImageServices.Decoder = new SkiaImageDecoder();
#endif
            Uri image = PackUriHelper.Create(packageUri, new(ImagePartPath, UriKind.Relative));
            Uri profile = PackUriHelper.Create(packageUri, new("/nested/profile.icc", UriKind.Relative));
            Uri page = PackUriHelper.Create(packageUri, new("/nested/page.xaml", UriKind.Relative));
            var service = new UriServices(new Uri(page, "."), true);
            string imageToken = absolute ? image.AbsoluteUri : "image.bmp";
            string profileToken = absolute ? profile.AbsoluteUri : "profile.icc";
            var extension = new ColorConvertedBitmapExtension($"{imageToken} {profileToken} {profileToken}");
            object result = extension.ProvideValue(service);
            await Assert.That(result is ColorConvertedBitmap).IsTrue();
            var bitmap = (ColorConvertedBitmap)result;
            await Assert.That(bitmap.PixelWidth).IsEqualTo(Width);
            await Assert.That(bitmap.SourceColorContext.ProfileUri).IsEqualTo(profile);
            await Assert.That(package.PartExists(new(ImagePartPath, UriKind.Relative))).IsTrue();
            byte[] pixels = new byte[Stride];
            bitmap.Source.CopyPixels(pixels, Stride, 0);
            await Assert.That(Convert.ToHexString(pixels)).IsEqualTo(RedPixels);
            if (!absolute)
            {
                await CheckPackageXaml(service.BaseUri);
            }
        }
        finally
        {
            PackageStore.RemovePackage(packageUri);
        }
    }

    /// <summary>Decodes a registered package part through the public frame decoder.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task BitmapDecoderReadsRegisteredPackagePart()
    {
        const int Width = 2;
        const int Stride = 8;
        var packageUri = new Uri($"http://example.test/{Guid.NewGuid():N}.zip");
        await using var storage = CreatePackageBytes();
        using var package = Package.Open(storage, FileMode.Open, FileAccess.Read);
        PackageStore.AddPackage(packageUri, package);
        try
        {
#if !WPF_ORACLE
            ImageServices.Decoder = new SkiaImageDecoder();
#endif
            Uri image = PackUriHelper.Create(packageUri, new(ImagePartPath, UriKind.Relative));
            var decoder = BitmapDecoder.Create(image, BitmapCreateOptions.IgnoreColorProfile | BitmapCreateOptions.IgnoreImageCache, BitmapCacheOption.None);
            var frame = decoder.Frames[0];
            var converted = new FormatConvertedBitmap(frame, PixelFormats.Bgra32, null, 0);
            byte[] pixels = new byte[Stride];
            converted.CopyPixels(pixels, Stride, 0);
            await Assert.That(ReferenceEquals(frame.Decoder, decoder)).IsTrue();
            await Assert.That(frame.IsFrozen).IsTrue();
            await Assert.That(frame.PixelWidth).IsEqualTo(Width);
            await Assert.That(Convert.ToHexString(pixels)).IsEqualTo(RedPixels);
        }
        finally
        {
            PackageStore.RemovePackage(packageUri);
        }
    }

    /// <summary>Reports a missing package image or profile as WPF does.</summary>
    /// <param name="missingImage">Whether the missing part is the image.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task RegisteredPackageMissingPartIsRejected(bool missingImage)
    {
        var packageUri = new Uri($"http://example.test/{Guid.NewGuid():N}.zip");
        await using var storage = CreatePackageBytes();
        using var package = Package.Open(storage, FileMode.Open, FileAccess.Read);
        PackageStore.AddPackage(packageUri, package);
        try
        {
#if !WPF_ORACLE
            ImageServices.Decoder = new SkiaImageDecoder();
#endif
            Uri page = PackUriHelper.Create(packageUri, new("/nested/page.xaml", UriKind.Relative));
            var service = new UriServices(new Uri(page, "."), true);
            string image = missingImage ? "missing.bmp" : "image.bmp";
            string profile = missingImage ? "profile.icc" : "missing.icc";
            var extension = new ColorConvertedBitmapExtension($"{image} {profile} profile.icc");
            await Assert.That(() => extension.ProvideValue(service)).Throws<InvalidOperationException>();
        }
        finally
        {
            PackageStore.RemovePackage(packageUri);
        }
    }

    /// <summary>Rejects an untrusted source or destination profile before loading an image.</summary>
    /// <param name="destination">Whether to supply a valid local source profile first.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task UntrustedHttpsProfileStopsConversion(bool destination)
    {
        using var certificate = BitmapTestTls.Untrusted();
        var accepted = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        await using var server = new HttpColorContextContractTests.ProfileServer([], clientAccepted: accepted.SetResult, certificate: certificate, expectRejection: true);
        var uri = server.UriFor("rejected.icc");
        var local = new Uri(Path.Combine(AppContext.BaseDirectory, SrgbName));
        var profiles = destination ? $"{local.AbsoluteUri} {uri.AbsoluteUri}" : uri.AbsoluteUri;
        var extension = new ColorConvertedBitmapExtension($"unused.bmp {profiles}");
        var service = new UriServices(new Uri(AppContext.BaseDirectory), true);
        var error = await Assert.That(() => extension.ProvideValue(service)).ThrowsExactly<FileNotFoundException>();
        await Assert.That(error!.FileName).IsEqualTo(uri.AbsolutePath);
        await Assert.That(accepted.Task.IsCompletedSuccessfully).IsTrue();
        await Assert.That(server.RequestCount).IsZero();
    }

    /// <summary>Loads HTTP or HTTPS profiles while keeping the image source local.</summary>
    /// <param name="https">Whether the test server uses TLS.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task HttpProfilesProduceConvertedBitmap(bool https)
    {
        const int Stride = 8;
        const int ProfileRequests = 2;
        using var certificate = BitmapTestTls.Load(https);
        byte[] profile = await File.ReadAllBytesAsync(Path.Combine(AppContext.BaseDirectory, SrgbName));
        await using var server = new HttpColorContextContractTests.ProfileServer(profile, certificate: certificate);
        string imagePath = Path.Combine(Path.GetTempPath(), $"rpf-http-color-{Guid.NewGuid():N}.bmp");
        await File.WriteAllBytesAsync(imagePath, Convert.FromBase64String(Bmp));
        try
        {
#if !WPF_ORACLE
            ImageServices.Decoder = new SkiaImageDecoder();
#endif
            Uri profileUri = server.UriFor("profile");
            var extension = new ColorConvertedBitmapExtension($"{new Uri(imagePath).AbsoluteUri} {profileUri.AbsoluteUri} {profileUri.AbsoluteUri}");
            var service = new UriServices(new Uri(Path.GetTempPath()), true);
            var bitmap = (ColorConvertedBitmap)extension.ProvideValue(service);
            byte[] pixels = new byte[Stride];
            bitmap.Source.CopyPixels(pixels, Stride, 0);
            await Assert.That(Convert.ToHexString(pixels)).IsEqualTo(RedPixels);
            bitmap.CopyPixels(pixels, Stride, 0);
            await Assert.That(Convert.ToHexString(pixels)).IsEqualTo(RedPixels);
            await Assert.That(bitmap.SourceColorContext.ProfileUri).IsEqualTo(profileUri);
            await Assert.That(server.RequestCount).IsEqualTo(ProfileRequests);
        }
        finally
        {
            try
            {
                File.Delete(imagePath);
            }
            catch (IOException)
            {
                // WPF may retain the no-cache image stream until finalization.
            }
        }
    }

    /// <summary>Loads attributed application content through pack URIs.</summary>
    /// <param name="component">Whether the entry assembly is named explicitly.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task ApplicationContentProducesConvertedBitmap(bool component)
    {
        const int Stride = 8;
        string imageName = component ? "rpf-component-image.bmp" : "rpf-app-image.bmp";
        string profileName = component ? "rpf-component-profile.icc" : "rpf-app-profile.icc";
        string imagePath = Path.Combine(AppContext.BaseDirectory, imageName);
        string profilePath = Path.Combine(AppContext.BaseDirectory, profileName);
        await File.WriteAllBytesAsync(imagePath, Convert.FromBase64String(Bmp));
        await File.WriteAllBytesAsync(profilePath, await File.ReadAllBytesAsync(Path.Combine(AppContext.BaseDirectory, SrgbName)));
        try
        {
#if !WPF_ORACLE
            ImageServices.Decoder = new SkiaImageDecoder();
#endif
            Uri page = PackUriHelper.Create(new(ApplicationPackage), new(ApplicationPage, UriKind.Relative));
            var service = new UriServices(new Uri(page, "."), true);
            string prefix = component ? $"/{System.Reflection.Assembly.GetEntryAssembly()!.GetName().Name};component/" : string.Empty;
            var extension = new ColorConvertedBitmapExtension($"{prefix}{imageName} {prefix}{profileName} {prefix}{profileName}");
            var bitmap = (ColorConvertedBitmap)extension.ProvideValue(service);
            byte[] pixels = new byte[Stride];
            bitmap.Source.CopyPixels(pixels, Stride, 0);
            await Assert.That(Convert.ToHexString(pixels)).IsEqualTo(RedPixels);
            await Assert.That(() => new ColorConvertedBitmapExtension($"absent.bmp {profileName} {profileName}").ProvideValue(service)).Throws<IOException>();
        }
        finally
        {
            try
            {
                File.Delete(imagePath);
                File.Delete(profilePath);
            }
            catch (IOException)
            {
                // WPF may retain the no-cache image stream until finalization.
            }
        }
    }

    /// <summary>Loads generated application resources with case-insensitive pack paths.</summary>
    /// <param name="upperCase">Whether the markup uses upper-case names.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task ApplicationResourcesProduceConvertedBitmap(bool upperCase)
    {
        const int Stride = 8;
#if !WPF_ORACLE
        ImageServices.Decoder = new SkiaImageDecoder();
#endif
        Uri page = PackUriHelper.Create(new(ApplicationPackage), new(ApplicationPage, UriKind.Relative));
        var service = new UriServices(new Uri(page, "."), true);
        string image = upperCase ? "RPF-GENERATED-IMAGE.BMP" : "rpf-generated-image.bmp";
        string profile = upperCase ? "RPF-GENERATED-PROFILE.ICC" : "rpf-generated-profile.icc";
        var extension = new ColorConvertedBitmapExtension($"{image} {profile} {profile}");
        var bitmap = (ColorConvertedBitmap)extension.ProvideValue(service);
        byte[] pixels = new byte[Stride];
        bitmap.Source.CopyPixels(pixels, Stride, 0);
        await Assert.That(Convert.ToHexString(pixels)).IsEqualTo(RedPixels);
        await Assert.That(bitmap.SourceColorContext.ProfileUri).IsEqualTo(new(service.BaseUri, profile));
        var decoder = BitmapDecoder.Create(new Uri(service.BaseUri, image), BitmapCreateOptions.IgnoreColorProfile | BitmapCreateOptions.IgnoreImageCache, BitmapCacheOption.None);
        var frame = decoder.Frames[0];
        var converted = new FormatConvertedBitmap(frame, PixelFormats.Bgra32, null, 0);
        converted.CopyPixels(pixels, Stride, 0);
        await Assert.That(ReferenceEquals(frame.Decoder, decoder)).IsTrue();
        await Assert.That(Convert.ToHexString(pixels)).IsEqualTo(RedPixels);
    }

    /// <summary>Loads generated resources addressed through the entry assembly component URI.</summary>
    /// <param name="upperCase">Whether the component and resource names use upper case.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task EntryAssemblyComponentResourcesProduceConvertedBitmap(bool upperCase)
    {
        const int Stride = 8;
#if !WPF_ORACLE
        ImageServices.Decoder = new SkiaImageDecoder();
#endif
        string assembly = System.Reflection.Assembly.GetEntryAssembly()!.GetName().Name!;
        string image = $"/{assembly};component/rpf-generated-image.bmp";
        string profile = $"/{assembly};component/rpf-generated-profile.icc";
        if (upperCase)
        {
            image = image.ToUpperInvariant();
            profile = profile.ToUpperInvariant();
        }

        var package = new Uri(ApplicationPackage);
        var imageUri = PackUriHelper.Create(package, new(image, UriKind.Relative));
        var profileUri = PackUriHelper.Create(package, new(profile, UriKind.Relative));
        var page = PackUriHelper.Create(package, new(ApplicationPage, UriKind.Relative));
        var extension = new ColorConvertedBitmapExtension($"{imageUri.AbsoluteUri} {profileUri.AbsoluteUri} {profileUri.AbsoluteUri}");
        var bitmap = (ColorConvertedBitmap)extension.ProvideValue(new UriServices(new Uri(page, "."), true));
        byte[] pixels = new byte[Stride];
        bitmap.Source.CopyPixels(pixels, Stride, 0);
        await Assert.That(Convert.ToHexString(pixels)).IsEqualTo(RedPixels);
        await Assert.That(bitmap.SourceColorContext.ProfileUri).IsEqualTo(profileUri);
        var missingUri = PackUriHelper.Create(package, new($"/{assembly};component/absent.bmp", UriKind.Relative));
        var missing = new ColorConvertedBitmapExtension($"{missingUri.AbsoluteUri} {profileUri.AbsoluteUri} {profileUri.AbsoluteUri}");
        var services = new UriServices(new Uri(page, "."), true);
        await Assert.That(() => missing.ProvideValue(services)).Throws<IOException>();
    }

    /// <summary>Falls back to the format-converted image for a CMYK/RGB mismatch.</summary>
    /// <param name="cmykSource">Whether the CMYK profile is the source profile.</param>
    /// <param name="cmykDestination">Whether the CMYK profile is the destination profile.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(true, false)]
    [Arguments(false, true)]
    [Arguments(true, true)]
    public async Task MismatchedCmykProfileFallsBack(bool cmykSource, bool cmykDestination)
    {
        const int Stride = 8;
        string imagePath = Path.Combine(Path.GetTempPath(), $"rpf-color-extension-{Guid.NewGuid():N}.bmp");
        await File.WriteAllBytesAsync(imagePath, Convert.FromBase64String(Bmp));
        try
        {
#if !WPF_ORACLE
            ImageServices.Decoder = new SkiaImageDecoder();
#endif
            string rgb = new Uri(Path.Combine(AppContext.BaseDirectory, SrgbName)).AbsoluteUri;
            string cmyk = new Uri(Path.Combine(AppContext.BaseDirectory, "CGATS001Compat-synthetic-bidirectional.icc")).AbsoluteUri;
            string markup = $"{new Uri(imagePath).AbsoluteUri} {(cmykSource ? cmyk : rgb)} {(cmykDestination ? cmyk : rgb)}";
            var extension = new ColorConvertedBitmapExtension(markup);
            var service = new UriServices(new Uri(Path.GetTempPath()), true);
            object result = extension.ProvideValue(service);
            await Assert.That(result is FormatConvertedBitmap).IsTrue();
            var bitmap = (FormatConvertedBitmap)result;
            await Assert.That(bitmap.Source is BitmapFrame).IsTrue();
            byte[] actual = new byte[Stride];
            bitmap.CopyPixels(actual, Stride, 0);
            byte[] expected = [0, 0, 255, 255, 0, 0, 255, 255];
            await Assert.That(actual.SequenceEqual(expected)).IsTrue();
        }
        finally
        {
            try
            {
                File.Delete(imagePath);
            }
            catch (IOException)
            {
                // WPF's no-cache decoder may retain the temporary image until finalization.
            }
        }
    }

    /// <summary>Builds an image and profile package for the shared WPF reference cases.</summary>
    /// <returns>A readable stream containing the package.</returns>
    private static MemoryStream CreatePackageBytes()
    {
        using var output = new MemoryStream();
        using (var package = Package.Open(output, FileMode.Create, FileAccess.ReadWrite))
        {
            var image = package.CreatePart(new(ImagePartPath, UriKind.Relative), "image/bmp");
            using (var stream = image.GetStream(FileMode.Create, FileAccess.Write))
            {
                stream.Write(Convert.FromBase64String(Bmp));
            }

            var profile = package.CreatePart(new("/nested/profile.icc", UriKind.Relative), "application/octet-stream");
            using var profileStream = profile.GetStream(FileMode.Create, FileAccess.Write);
            profileStream.Write(File.ReadAllBytes(Path.Combine(AppContext.BaseDirectory, SrgbName)));
        }

        return new(output.ToArray());
    }

    /// <summary>Loads relative registered package parts through the XAML reader.</summary>
    /// <param name="baseUri">The package directory URI.</param>
    /// <returns>The asynchronous assertions.</returns>
    private static async Task CheckPackageXaml(Uri baseUri)
    {
        const string Xaml = "<Image xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation' " +
            "Source='{ColorConvertedBitmap image.bmp profile.icc profile.icc}' />";
        var image = (System.Windows.Controls.Image)XamlReader.Parse(Xaml, new ParserContext { BaseUri = baseUri });
        await Assert.That(image.Source is ColorConvertedBitmap).IsTrue();
    }

    /// <summary>Checks the converted red channel against the WPF reference.</summary>
    /// <param name="bitmap">The converted bitmap.</param>
    /// <returns>The asynchronous assertions.</returns>
    private static async Task CheckConvertedPixels(ColorConvertedBitmap bitmap)
    {
        const int Stride = 8;
        const int RedOffset = 2;
        const int WpfRed = 219;
#if !WPF_ORACLE
        const int PortableTolerance = 3;
#endif
        byte[] converted = new byte[Stride];
        bitmap.CopyPixels(converted, Stride, 0);
#if WPF_ORACLE
        const int Tolerance = 0;
        await Assert.That(Math.Abs(converted[RedOffset] - WpfRed)).IsLessThanOrEqualTo(Tolerance);
#else
        int tolerance = OperatingSystem.IsWindows() ? 0 : PortableTolerance;
        await Assert.That(Math.Abs(converted[RedOffset] - WpfRed)).IsLessThanOrEqualTo(tolerance);
#endif
        await Assert.That(converted[0]).IsEqualTo((byte)0);
    }

    /// <summary>Loads the extension through the WPF XAML reader.</summary>
    /// <param name="baseUri">The fixture directory.</param>
    /// <returns>The asynchronous assertions.</returns>
    private static async Task CheckXaml(Uri baseUri)
    {
        const string Xaml = "<Image xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation' " +
            "Source='{ColorConvertedBitmap image.bmp sRGB-v2-nano.icc AdobeCompat-v2.icc}' />";
        var context = new ParserContext { BaseUri = baseUri };
        var image = (System.Windows.Controls.Image)XamlReader.Parse(Xaml, context);
        await Assert.That(image.Source is ColorConvertedBitmap).IsTrue();
    }

    /// <summary>Removes the fixture unless the WPF decoder still holds it open.</summary>
    /// <param name="directory">The temporary directory.</param>
    /// <param name="imagePath">The image file.</param>
    /// <param name="sourcePath">The source profile.</param>
    /// <param name="destinationPath">The destination profile.</param>
    private static void Cleanup(string directory, string imagePath, string sourcePath, string destinationPath)
    {
#if WPF_ORACLE
        try
        {
            DeleteFixture(directory, imagePath, sourcePath, destinationPath);
        }
        catch (IOException)
        {
            // WPF's no-cache decoder may retain the temporary image until finalization.
        }
#else
        DeleteFixture(directory, imagePath, sourcePath, destinationPath);
#endif
    }

    /// <summary>Deletes the temporary fixture files and their directory.</summary>
    /// <param name="directory">The temporary directory.</param>
    /// <param name="imagePath">The image file.</param>
    /// <param name="sourcePath">The source profile.</param>
    /// <param name="destinationPath">The destination profile.</param>
    private static void DeleteFixture(string directory, string imagePath, string sourcePath, string destinationPath)
    {
        File.Delete(imagePath);
        File.Delete(sourcePath);
        File.Delete(destinationPath);
        Directory.Delete(directory);
    }

    /// <summary>Provides a distinct runtime extension name for diagnostic checks.</summary>
    private sealed class DerivedColorExtension() : ColorConvertedBitmapExtension("a b");

    /// <summary>Supplies the requested markup URI service.</summary>
    /// <param name="baseUri">The base URI.</param>
    /// <param name="provideContext">Whether to expose the service.</param>
    private sealed class UriServices(Uri? baseUri, bool provideContext) : IServiceProvider, IUriContext
    {
        /// <summary>Gets the number of times the base URI was read.</summary>
        public int ReadCount { get; private set; }

        /// <inheritdoc/>
        public Uri BaseUri
        {
            get
            {
                ReadCount++;
                return field;
            }

            set => field = value;
        } = baseUri!;

        /// <inheritdoc/>
        public object? GetService(Type serviceType) => provideContext && serviceType == typeof(IUriContext) ? this : null;
    }
}
