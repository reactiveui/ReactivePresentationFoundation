// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.IO;

namespace System.Windows.Media;

#nullable disable annotations

/// <summary>Describes the color profile that colors are expressed in. The standard profile is the system sRGB profile where available, and a generated sRGB profile elsewhere.</summary>
public class ColorContext
{
    /// <summary>The location of the standard profile on a platform that has no system directory.</summary>
    private const string FallbackProfileUri = "file:///C:/Windows/System32/spool/drivers/color/sRGB%20Color%20Space%20Profile.icm";

    /// <summary>The standard color profile, which a context created from a pixel format uses.</summary>
    private static readonly Uri StandardProfile = CreateStandardProfileUri();

    /// <summary>Stores the profile bytes of a context created from a URI, or null for the standard profile.</summary>
    private readonly byte[] _profile;

    /// <summary>Initializes a new instance of the <see cref="ColorContext"/> class from a profile URI, loading the profile.</summary>
    /// <param name="profileUri">The URI of the profile file, which must not be null.</param>
    public ColorContext(Uri profileUri)
    {
        ArgumentNullException.ThrowIfNull(profileUri);
        ProfileUri = profileUri;
        _profile = File.ReadAllBytes(profileUri.LocalPath);
    }

    /// <summary>Initializes a new instance of the <see cref="ColorContext"/> class for a pixel format, which uses the standard color profile.</summary>
    /// <param name="pixelFormat">The pixel format. The standard profile is used for every format.</param>
    public ColorContext(PixelFormat pixelFormat)
    {
        _ = pixelFormat;
        ProfileUri = StandardProfile;
    }

    /// <summary>Gets the URI of the color profile.</summary>
    public Uri ProfileUri { get; }

    /// <summary>Reports whether another object is a color context for the same profile.</summary>
    /// <param name="obj">The object to compare with.</param>
    /// <returns>Whether the profiles are the same.</returns>
    public override bool Equals(object obj) => obj is ColorContext other && ProfileUri == other.ProfileUri;

    /// <summary>Gets a hash code that agrees with <see cref="Equals(object)"/>.</summary>
    /// <returns>The hash code.</returns>
    public override int GetHashCode() => ProfileUri.GetHashCode();

    /// <summary>Opens the color profile for reading.</summary>
    /// <returns>A stream of the profile bytes.</returns>
    public Stream OpenProfileStream()
    {
        if (_profile is not null)
        {
            return new MemoryStream(_profile, writable: false);
        }

        var path = ProfileUri.LocalPath;
        return File.Exists(path)
            ? File.OpenRead(path)
            : new MemoryStream(StandardColorProfile.Build(), writable: false);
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
