// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics.CodeAnalysis;
using System.Globalization;

namespace System.Windows.Media;

#nullable disable annotations

/// <summary>Provides font family enumeration.</summary>
/// <remarks>
/// Enumeration reads every well formed TrueType and OpenType font at a location of the file system (a font file, a directory, a collection file or a composite font file),
/// of an application (a part, or a folder of content files and generated resources of the entry assembly or, through <c>;component</c>, of a referenced assembly),
/// of a package registered in the package store, and of a web address. The query and the fragment of a location are not part of it, as in WPF.
/// </remarks>
public static partial class Fonts
{
    /// <summary>Enumerates font families at an absolute location.</summary>
    /// <param name="location">An absolute font location.</param>
    /// <returns>The families found at the location.</returns>
    public static ICollection<FontFamily> GetFontFamilies(string location)
    {
        ArgumentNullException.ThrowIfNull(location);
        return GetFontFamilies(null, location);
    }

    /// <summary>Enumerates font families relative to a base URI.</summary>
    /// <param name="baseUri">The base URI.</param>
    /// <returns>The families found at the location.</returns>
    public static ICollection<FontFamily> GetFontFamilies(Uri baseUri)
    {
        ArgumentNullException.ThrowIfNull(baseUri);
        return GetFontFamilies(baseUri, null);
    }

    /// <summary>Enumerates font families relative to an optional base URI.</summary>
    /// <param name="baseUri">An optional absolute base URI.</param>
    /// <param name="location">An optional absolute or relative location.</param>
    /// <returns>The families found at the location.</returns>
    public static ICollection<FontFamily> GetFontFamilies(Uri baseUri, string location)
    {
        var fontLocation = ResolveFontLocation(baseUri, ref location);
        if (TryGetLocationCatalog(fontLocation, out var catalog))
        {
            return Array.AsReadOnly(catalog.CreateFontFamilies(baseUri, location));
        }

        var (family, _) = ReadStandaloneFamily(fontLocation, baseUri, location);
        return Array.AsReadOnly<FontFamily>(family is null ? [] : [family]);
    }

    /// <summary>Enumerates typefaces at an absolute location.</summary>
    /// <param name="location">An absolute font location.</param>
    /// <returns>The typefaces found at the location.</returns>
    public static ICollection<Typeface> GetTypefaces(string location)
    {
        ArgumentNullException.ThrowIfNull(location);
        return GetTypefaces(null, location);
    }

    /// <summary>Enumerates typefaces relative to a base URI.</summary>
    /// <param name="baseUri">The base URI.</param>
    /// <returns>The typefaces found at the location.</returns>
    public static ICollection<Typeface> GetTypefaces(Uri baseUri)
    {
        ArgumentNullException.ThrowIfNull(baseUri);
        return GetTypefaces(baseUri, null);
    }

    /// <summary>Enumerates typefaces relative to an optional base URI.</summary>
    /// <param name="baseUri">An optional absolute base URI.</param>
    /// <param name="location">An optional absolute or relative location.</param>
    /// <returns>The typefaces found at the location.</returns>
    public static ICollection<Typeface> GetTypefaces(Uri baseUri, string location)
    {
        var fontLocation = ResolveFontLocation(baseUri, ref location);
        if (TryGetLocationCatalog(fontLocation, out var catalog))
        {
            return Array.AsReadOnly(catalog.CreateAllTypefaces(baseUri, location));
        }

        var (family, face) = ReadStandaloneFamily(fontLocation, baseUri, location);
        return new StandaloneTypefaceCollection(family, face);
    }

    /// <summary>Resolves a supported physical family to its single font face.</summary>
    /// <param name="source">The family source.</param>
    /// <param name="baseUri">The optional base URI.</param>
    /// <returns>The resolved physical face.</returns>
    [SuppressMessage("Ordering", "SST1202", Justification = "The helper remains alongside the standalone font resolver it uses.")]
    internal static GlyphTypeface ResolvePhysicalFamilyFace(string source, Uri baseUri)
    {
        if (!FontFamilyIdentity.TryGetSingleLocation(source, baseUri, out var location, out _))
        {
            throw new InvalidOperationException("The family does not name a single explicit font location.");
        }

        return ReadStandaloneFamily(location!, null, location!.AbsoluteUri).Face;
    }

    /// <summary>Resolves the localized names of a supported single-face physical family.</summary>
    /// <param name="source">The family source.</param>
    /// <param name="baseUri">The optional base URI.</param>
    /// <returns>The localized family names.</returns>
    [SuppressMessage("Ordering", "SST1202", Justification = "The helper remains alongside the standalone font resolver it uses.")]
    internal static IDictionary<CultureInfo, string> ResolvePhysicalFamilyNames(string source, Uri baseUri) =>
        ResolvePhysicalFamilyFace(source, baseUri).FamilyNames!;

    /// <summary>Creates the supported physical typeface collection for a named family.</summary>
    /// <param name="family">The requested family.</param>
    /// <returns>The typefaces for the physical face.</returns>
    [SuppressMessage("Ordering", "SST1202", Justification = "The helper is kept with the physical-family resolver.")]
    internal static ICollection<Typeface> ResolvePhysicalTypefaces(FontFamily family) =>
        new StandaloneTypefaceCollection(new FontFamily(family.BaseUri, family.Source), ResolvePhysicalFamilyFace(family.Source, family.BaseUri));

    /// <summary>Checks whether the one font at an explicit location has a family of the requested name.</summary>
    /// <param name="location">The explicit font location.</param>
    /// <param name="familyName">The canonical family name of the reference.</param>
    /// <returns>Whether the font has a family of that name, or the font cannot be read, which its later use reports.</returns>
    [SuppressMessage("Ordering", "SST1202", Justification = "The helper is kept with the physical-family resolver.")]
    internal static bool SingleFontHasFamily(Uri location, string familyName)
    {
        GlyphTypeface face;
        try
        {
            face = ReadStandaloneFamily(location, null, location.AbsoluteUri).Face;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or InvalidDataException or FileFormatException or NotSupportedException)
        {
            return true;
        }

        var names = face?.FamilyNames;
        if (names is null)
        {
            return false;
        }

        foreach (var name in names.Values)
        {
            if (string.Equals(name, familyName, StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>Resolves a font location against an optional base URI.</summary>
    /// <param name="baseUri">An optional absolute base URI.</param>
    /// <param name="location">An optional absolute or relative location, replaced by its normalized form.</param>
    /// <returns>The absolute font location.</returns>
    [SuppressMessage("Performance", "PSH1409", Justification = "WPF provides a specific message when both the base URI and an absolute location are absent.")]
    private static Uri ResolveFontLocation(Uri baseUri, ref string location)
    {
        if (baseUri?.IsAbsoluteUri == false)
        {
            throw new ArgumentException("URI must be absolute.", nameof(baseUri));
        }

        Uri fontLocation;
        if (!string.IsNullOrEmpty(location) && Uri.TryCreate(location, UriKind.Absolute, out var absolute))
        {
            if (!absolute.IsFile)
            {
                throw new ArgumentException("An absolute URI in a font family name must have file:// scheme.", nameof(location));
            }

            fontLocation = absolute;
            location = absolute.GetComponents(UriComponents.AbsoluteUri, UriFormat.SafeUnescaped);
        }
        else
        {
            if (baseUri is null)
            {
                throw new ArgumentNullException(nameof(baseUri), "'baseUri' parameter cannot be null unless 'location' is an absolute URI.");
            }

            if (string.IsNullOrEmpty(location))
            {
                location = "./";
            }
            else if (FontFamilyIdentity.IsDefaultFontLocation(location))
            {
                location = $"./{location}";
            }

            fontLocation = new(baseUri, location);
        }

        return fontLocation;
    }

    /// <summary>Finds the collection of fonts at a location that holds several fonts or faces, or composite fonts.</summary>
    /// <param name="fontLocation">The absolute font location.</param>
    /// <param name="catalog">The collection, when the location is not served by the strict single-font reader.</param>
    /// <returns>Whether the location is served by a collection rather than the strict single-font reader.</returns>
    private static bool TryGetLocationCatalog(Uri fontLocation, [NotNullWhen(true)] out SystemFontCatalog catalog)
    {
        catalog = null;
        if (SystemFontResolver.IsSingleFontLocation(fontLocation))
        {
            return false;
        }

        catalog = SystemFontResolver.GetLocationCatalog(fontLocation);
        return true;
    }

    /// <summary>Reads a single unambiguous standalone font family.</summary>
    /// <param name="fontLocation">The resolved location.</param>
    /// <param name="baseUri">The font family's base URI.</param>
    /// <param name="location">The location part of the family reference.</param>
    /// <returns>The family and face.</returns>
    private static (FontFamily Family, GlyphTypeface Face) ReadStandaloneFamily(Uri fontLocation, Uri baseUri, string location)
    {
        var sources = FontLocationSources.Get(fontLocation);
        if (sources.Count == 0)
        {
            return (null, null);
        }

        if (sources.Count != 1 || sources[0].IsComposite)
        {
            throw new IOException("The fonts at the location changed while they were read.");
        }

        var face = new GlyphTypeface(sources[0].Uri);
        var familyName = GetFirstFamilyName(face);
        var escapedName = familyName.Replace("%", "%25", StringComparison.Ordinal).Replace("#", "%23", StringComparison.Ordinal);
        var source = $"{location}#{escapedName}".Replace(",", ",,", StringComparison.Ordinal);
        return (new(baseUri, source), face);
    }

    /// <summary>Reads the family name of a face as the first of its localized family names in DirectWrite order.</summary>
    /// <param name="face">The initialized font face.</param>
    /// <returns>The family name, which is the legacy family name when the face has no preferred family name.</returns>
    private static string GetFirstFamilyName(GlyphTypeface face)
    {
        var familyNames = face.FamilyNames;
        using var names = familyNames?.Values.GetEnumerator();
        return names?.MoveNext() == true ? names.Current : throw new FileFormatException(face.FontUri);
    }
}
