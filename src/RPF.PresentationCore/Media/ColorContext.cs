// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Header equality follows dotnet/wpf v10.0.13, licensed to the .NET Foundation under the MIT license.
using System.Buffers.Binary;
using System.IO;
using System.IO.Packaging;
using MS.Internal;

namespace System.Windows.Media;

#nullable disable annotations

/// <summary>Describes the color profile that colors are expressed in.</summary>
public partial class ColorContext
{
    /// <summary>The location of the standard profile on a platform that has no system directory.</summary>
    private const string FallbackProfileUri = "file:///C:/Windows/System32/spool/drivers/color/sRGB%20Color%20Space%20Profile.icm";

    /// <summary>WPF limits a color context to less than 32 MiB.</summary>
    private const int MaximumProfileBytes = (32 * 1024 * 1024) - 2;

    /// <summary>The minimum ICC header size.</summary>
    private const int HeaderSize = 128;

    /// <summary>The bytes WPF uses from the ICC header when comparing contexts.</summary>
    private const int ComparedHeaderSize = 84;

    /// <summary>The position of the last two date components in the ICC header.</summary>
    private const int DateTimeHashOffset = 32;

    /// <summary>The ICC signature's position in the header.</summary>
    private const int SignatureOffset = 36;

    /// <summary>The ICC profile signature.</summary>
    private const uint ProfileSignature = 0x61637370;

    /// <summary>The standard color profile, which a context created from a pixel format uses.</summary>
    private static readonly Uri StandardProfile = CreateStandardProfileUri();

    /// <summary>The immutable snapshot of the source profile.</summary>
    private readonly byte[] _profile;

    /// <summary>Initializes a new instance of the <see cref="ColorContext"/> class from an absolute profile URI.</summary>
    /// <param name="profileUri">The absolute URI of the profile file.</param>
    public ColorContext(Uri profileUri)
    {
        ValidateProfileUri(profileUri);
        ProfileUri = profileUri;
        _profile = LoadProfile(profileUri);
        ValidateHeader(_profile);
    }

    /// <summary>Initializes a new instance of the <see cref="ColorContext"/> class for a pixel format.</summary>
    /// <param name="pixelFormat">The pixel format for which to select a standard profile.</param>
    public ColorContext(PixelFormat pixelFormat)
    {
        ValidatePixelFormat(pixelFormat);
        ProfileUri = StandardProfile;
        _profile = File.Exists(StandardProfile.LocalPath) ? LoadProfile(StandardProfile) : StandardColorProfile.Build();
        ValidateHeader(_profile);
    }

    /// <summary>Initializes a new instance of the <see cref="ColorContext"/> class for a profile embedded in an image; it has no profile URI.</summary>
    /// <param name="profile">The validated profile bytes.</param>
    internal ColorContext(byte[] profile) => _profile = profile;

    /// <summary>Gets the URI of the color profile.</summary>
    public Uri ProfileUri { get; }

    /// <summary>Compares the profile header fields used by WPF.</summary>
    /// <param name="context1">The first context.</param>
    /// <param name="context2">The second context.</param>
    /// <returns>Whether the profile headers match.</returns>
    public static bool operator ==(ColorContext context1, ColorContext context2) =>
        ReferenceEquals(context1, context2) ||
        (context1 is not null && context2 is not null && context1._profile.AsSpan(0, ComparedHeaderSize).SequenceEqual(context2._profile.AsSpan(0, ComparedHeaderSize)));

    /// <summary>Compares the profile header fields used by WPF.</summary>
    /// <param name="context1">The first context.</param>
    /// <param name="context2">The second context.</param>
    /// <returns>Whether the profile headers differ.</returns>
    public static bool operator !=(ColorContext context1, ColorContext context2) => !Equals(context1, context2);

    /// <summary>Reports whether another object has the same profile header.</summary>
    /// <param name="obj">The object to compare with.</param>
    /// <returns>Whether the headers are the same.</returns>
    public override bool Equals(object obj) => obj is ColorContext other && this == other;

    /// <summary>Gets the WPF hash code derived from the profile creation time.</summary>
    /// <returns>The hash code.</returns>
    public override int GetHashCode() => BinaryPrimitives.ReadInt32BigEndian(_profile.AsSpan(DateTimeHashOffset));

    /// <summary>Opens the loaded color profile for reading.</summary>
    /// <returns>A stream over the profile snapshot.</returns>
    public Stream OpenProfileStream() => new MemoryStream(_profile, writable: false);

    /// <summary>Creates a context for a profile embedded in an image.</summary>
    /// <param name="profile">The profile bytes.</param>
    /// <returns>The context, or null when the profile is too large or has an invalid ICC header.</returns>
    internal static ColorContext TryCreateEmbedded(byte[] profile) => profile.Length <= MaximumProfileBytes && HasValidHeader(profile) ? new(profile) : null;

    /// <summary>Gets an independent copy of the profile snapshot.</summary>
    /// <returns>The profile bytes.</returns>
    internal byte[] GetProfileBytes() => (byte[])_profile.Clone();

    /// <summary>Checks that the profile URI is absolute and respects the current XPS package boundary.</summary>
    /// <param name="profileUri">The source location.</param>
    private static void ValidateProfileUri(Uri profileUri)
    {
        ArgumentNullException.ThrowIfNull(profileUri);
        if (!profileUri.IsAbsoluteUri)
        {
            throw new ArgumentException("The profile URI must be absolute.", nameof(profileUri));
        }

        var origin = XpsLoadingContext.ActivePackageUri;
        if (XpsLoadingContext.IsUriAllowedAgainstPackage(origin, profileUri))
        {
            return;
        }

        throw new FileFormatException("The profile URI references a resource outside the originating XPS package.");
    }

    /// <summary>Rejects formats for which WPF does not provide a standard color profile.</summary>
    /// <param name="pixelFormat">The requested format.</param>
    private static void ValidatePixelFormat(PixelFormat pixelFormat)
    {
        if (!IsScRgbPixelFormat(pixelFormat) && !IsGrayPixelFormat(pixelFormat) && pixelFormat != PixelFormats.Cmyk32)
        {
            return;
        }

        throw new NotSupportedException("A standard scRGB profile is not available for this pixel format.");
    }

    /// <summary>Determines whether the format uses scRGB channels.</summary>
    /// <param name="pixelFormat">The requested format.</param>
    /// <returns>Whether it uses scRGB channels.</returns>
    private static bool IsScRgbPixelFormat(PixelFormat pixelFormat) => pixelFormat == PixelFormats.Rgba64 || pixelFormat == PixelFormats.Prgba64 ||
        pixelFormat == PixelFormats.Rgba128Float || pixelFormat == PixelFormats.Prgba128Float;

    /// <summary>Determines whether the format uses grayscale channels.</summary>
    /// <param name="pixelFormat">The requested format.</param>
    /// <returns>Whether it uses grayscale channels.</returns>
    private static bool IsGrayPixelFormat(PixelFormat pixelFormat) => pixelFormat == PixelFormats.BlackWhite || pixelFormat == PixelFormats.Gray2 ||
        pixelFormat == PixelFormats.Gray4 || pixelFormat == PixelFormats.Gray8 || pixelFormat == PixelFormats.Gray32Float;

    /// <summary>Loads a bounded snapshot from a file, HTTP response or registered package part.</summary>
    /// <param name="uri">The absolute source URI.</param>
    /// <returns>The source bytes.</returns>
    private static byte[] LoadProfile(Uri uri)
    {
        if (uri.IsFile)
        {
            return LoadFileProfile(uri);
        }

        if (uri.Scheme is "http" or "https")
        {
            return LoadHttpProfile(uri);
        }

        if (string.Equals(uri.Scheme, Uri.UriSchemeFtp, StringComparison.OrdinalIgnoreCase))
        {
            return LoadFtpProfile(uri);
        }

        if (!string.Equals(uri.Scheme, PackUriHelper.UriSchemePack, StringComparison.OrdinalIgnoreCase))
        {
            throw new NotSupportedException("Color profiles support filesystem, FTP, HTTP and PackageStore-backed pack part URIs.");
        }

        return LoadPackProfile(uri);
    }

    /// <summary>Downloads and snapshots a profile from an FTP server.</summary>
    /// <param name="uri">The absolute FTP URI.</param>
    /// <returns>The source bytes.</returns>
    private static byte[] LoadFtpProfile(Uri uri)
    {
        using var download = MS.Internal.FtpDownload.Open(uri);
        return ReadStreamProfile(download);
    }

    /// <summary>Loads a profile from a pack URI: an application resource, the site of origin or a registered package part.</summary>
    /// <param name="uri">The absolute pack URI.</param>
    /// <returns>The source bytes.</returns>
    private static byte[] LoadPackProfile(Uri uri)
    {
        var packageUri = PackUriHelper.GetPackageUri(uri);
        var package = PackageStore.GetPackage(packageUri);
        if (package is null && OpenTypeApplicationFontResource.IsApplicationUri(uri))
        {
            using var resource = OpenTypeApplicationFontResource.OpenImageOrProfile(uri);
            return ReadStreamProfile(resource);
        }

        if (package is null && PackApplicationParts.Find(packageUri) == PackApplicationParts.Location.SiteOfOrigin)
        {
            return LoadSiteOfOriginProfile(uri);
        }

        if (package is null)
        {
            throw new FileNotFoundException("The color profile package is not registered in PackageStore.", uri.AbsoluteUri);
        }

        var partUri = PackUriHelper.GetPartUri(uri)
            ?? throw new FileNotFoundException("The color profile URI does not name a package part.", uri.AbsoluteUri);
        using var stream = package.GetPart(partUri).GetStream(FileMode.Open, FileAccess.Read);
        return ReadStreamProfile(stream);
    }

    /// <summary>Reads a profile from a file beside the application named by a <c>pack://siteoforigin:,,,/</c> URI.</summary>
    /// <param name="uri">The pack URI.</param>
    /// <returns>The source bytes.</returns>
    private static byte[] LoadSiteOfOriginProfile(Uri uri)
    {
        var partUri = PackUriHelper.GetPartUri(uri)
            ?? throw new FileNotFoundException("The color profile URI does not name a package part.", uri.AbsoluteUri);
        if (!PackApplicationParts.TryOpen(PackApplicationParts.Location.SiteOfOrigin, partUri, out var stream, out _))
        {
            throw new FileNotFoundException("The color profile was not found beside the application.", uri.AbsolutePath);
        }

        using (stream)
        {
            return ReadStreamProfile(stream);
        }
    }

    /// <summary>Reads a profile from a filesystem URI.</summary>
    /// <param name="uri">The file URI.</param>
    /// <returns>The source bytes.</returns>
    private static byte[] LoadFileProfile(Uri uri)
    {
        using var file = File.OpenRead(uri.LocalPath);
        return ReadStreamProfile(file);
    }

    /// <summary>Determines whether the profile has a basic ICC header.</summary>
    /// <param name="profile">The profile snapshot.</param>
    /// <returns>Whether the header is valid.</returns>
    private static bool HasValidHeader(byte[] profile) =>
        profile.Length >= HeaderSize && BinaryPrimitives.ReadUInt32BigEndian(profile.AsSpan(SignatureOffset)) == ProfileSignature &&
        BinaryPrimitives.ReadUInt32BigEndian(profile) >= HeaderSize && BinaryPrimitives.ReadUInt32BigEndian(profile) <= profile.Length;

    /// <summary>Checks the basic ICC header without requiring a particular color space or transform.</summary>
    /// <param name="profile">The profile snapshot.</param>
    private static void ValidateHeader(byte[] profile)
    {
        if (HasValidHeader(profile))
        {
            return;
        }

        throw new FileFormatException("The color profile has an invalid ICC header.");
    }

    /// <summary>Gets the URI of the standard profile, which is the system profile where a system directory exists.</summary>
    /// <returns>The URI.</returns>
    private static Uri CreateStandardProfileUri()
    {
        var system = Environment.GetFolderPath(Environment.SpecialFolder.System);
        return string.IsNullOrEmpty(system)
            ? new(FallbackProfileUri)
            : new(Path.Combine(system, "spool", "drivers", "color", "sRGB Color Space Profile.icm"));
    }
}

#nullable restore annotations
