// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Buffers.Binary;
using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using System.IO.Packaging;

namespace System.Windows.Media;

#nullable disable annotations

/// <summary>Provides font family enumeration.</summary>
/// <remarks>Enumeration currently supports a bounded subset of single-face TrueType and OpenType files.</remarks>
public static class Fonts
{
    /// <summary>The SFNT signature for a standalone TrueType font.</summary>
    private const uint TrueTypeSignature = 0x00010000;

    /// <summary>The SFNT signature for a standalone OpenType font with CFF outlines.</summary>
    private const uint CffSignature = 0x4f54544f;

    /// <summary>The signature for a TrueType or OpenType font collection.</summary>
    private const uint CollectionSignature = 0x74746366;

    /// <summary>The maximum decoded characters inspected in a font's naming records.</summary>
    private const int NameCharacterBudget = 1_000_000;

    /// <summary>The legacy family name identifier.</summary>
    private const ushort LegacyFamilyNameId = 1;

    /// <summary>The preferred family name identifier.</summary>
    private const ushort PreferredFamilyNameId = 16;

    /// <summary>The weight-width-slope family name identifier.</summary>
    private const ushort WwsFamilyNameId = 21;

    /// <summary>The diagnostic for names outside the supported subset.</summary>
    private const string AmbiguousFamilyName = "Only fonts with matching localized family names are currently supported.";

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
    /// <exception cref="NotSupportedException">The font location or its naming data is not yet supported.</exception>
    public static ICollection<FontFamily> GetFontFamilies(Uri baseUri, string location)
    {
        var (family, _) = ReadStandaloneLocation(baseUri, location);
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
    /// <exception cref="NotSupportedException">The font location or its naming data is not yet supported.</exception>
    public static ICollection<Typeface> GetTypefaces(Uri baseUri, string location)
    {
        var (family, face) = ReadStandaloneLocation(baseUri, location);
        return new StandaloneTypefaceCollection(family, face);
    }

    /// <summary>Resolves and reads a supported standalone font location.</summary>
    /// <param name="baseUri">An optional absolute base URI.</param>
    /// <param name="location">An optional absolute or relative location.</param>
    /// <returns>The family and face.</returns>
    [SuppressMessage("Performance", "PSH1409", Justification = "WPF provides a specific message when both the base URI and an absolute location are absent.")]
    private static (FontFamily Family, GlyphTypeface Face) ReadStandaloneLocation(Uri baseUri, string location)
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

        return ReadStandaloneFamily(fontLocation, baseUri, location);
    }

    /// <summary>Reads a single unambiguous standalone font family.</summary>
    /// <param name="fontLocation">The resolved location.</param>
    /// <param name="baseUri">The font family's base URI.</param>
    /// <param name="location">The location part of the family reference.</param>
    /// <returns>The family and face.</returns>
    private static (FontFamily Family, GlyphTypeface Face) ReadStandaloneFamily(Uri fontLocation, Uri baseUri, string location)
    {
        if (fontLocation.Fragment.Length != 0 || fontLocation.Query.Length != 0)
        {
            throw new NotSupportedException("Font locations with a query or fragment are not currently supported.");
        }

        var faceLocation = ResolveFontFaceLocation(fontLocation);
        if (faceLocation is null)
        {
            return (null, null);
        }

        var face = new GlyphTypeface(faceLocation);
        using var stream = face.GetFontStream();
        Span<byte> signature = stackalloc byte[sizeof(uint)];
        stream.ReadExactly(signature);
        if (!IsSupportedFontStream(stream, BinaryPrimitives.ReadUInt32BigEndian(signature)))
        {
            throw new NotSupportedException("Only single-face TrueType and OpenType font files are currently supported.");
        }

        var familyName = GetUnambiguousFamilyName(face);
        var escapedName = familyName.Replace("%", "%25", StringComparison.Ordinal).Replace("#", "%23", StringComparison.Ordinal);
        var source = $"{location}#{escapedName}".Replace(",", ",,", StringComparison.Ordinal);
        return (new(baseUri, source), face);
    }

    /// <summary>Resolves a supported file or application package font part.</summary>
    /// <param name="fontLocation">The resolved font location.</param>
    /// <returns>The font face URI, or null when there is no font source.</returns>
    private static Uri ResolveFontFaceLocation(Uri fontLocation)
    {
        var faceLocation = fontLocation;
        if (!fontLocation.IsFile)
        {
            return ResolveApplicationFontFaceLocation(fontLocation);
        }

        var path = fontLocation.LocalPath;
        if (Path.EndsInDirectorySeparator(path))
        {
            path = FindSingleFontFile(path);
            if (path is null)
            {
                return null;
            }

            faceLocation = new(path, UriKind.Absolute);
        }
        else if (!IsWpfFontExtension(Path.GetExtension(path)))
        {
            return null;
        }

        if (!IsSupportedStandaloneExtension(Path.GetExtension(path)) || !File.Exists(path))
        {
            throw new NotSupportedException("Only existing single-face TrueType and OpenType font files are currently supported.");
        }

        return faceLocation;
    }

    /// <summary>Resolves a supported application package font part.</summary>
    /// <param name="fontLocation">The application package location.</param>
    /// <returns>The part URI, or null for a non-font file.</returns>
    private static Uri ResolveApplicationFontFaceLocation(Uri fontLocation)
    {
        if (!FontFamilyIdentity.IsEnumerableBase(fontLocation)
            || PackUriHelper.GetPartUri(fontLocation) is not { } partUri
            || partUri.OriginalString.EndsWith('/'))
        {
            throw new NotSupportedException("Only individual application package font parts are currently supported.");
        }

        var extension = Path.GetExtension(partUri.OriginalString);
        if (!IsWpfFontExtension(extension))
        {
            return null;
        }

        if (!IsSupportedStandaloneExtension(extension))
        {
            throw new NotSupportedException("Only supported single-face application package font parts are currently supported.");
        }

        return fontLocation;
    }

    /// <summary>Finds the only supported font file in a directory, if one exists.</summary>
    /// <param name="path">The directory path.</param>
    /// <returns>The font file path, or null when the directory contains no font sources.</returns>
    private static string FindSingleFontFile(string path)
    {
        string selected = null;
        foreach (var file in Directory.GetFiles(path))
        {
            var extension = Path.GetExtension(file);
            if (!IsWpfFontExtension(extension))
            {
                continue;
            }

            if (selected is not null || !IsSupportedStandaloneExtension(extension))
            {
                throw new NotSupportedException("Only directories with at most one single-face TrueType or OpenType font are currently supported.");
            }

            selected = file;
        }

        return selected;
    }

    /// <summary>Checks the extensions WPF includes in a font source directory.</summary>
    /// <param name="extension">The file extension.</param>
    /// <returns>Whether WPF treats it as a font source.</returns>
    private static bool IsWpfFontExtension(string extension) =>
        string.Equals(extension, ".ttf", StringComparison.OrdinalIgnoreCase)
        || string.Equals(extension, ".tte", StringComparison.OrdinalIgnoreCase)
        || string.Equals(extension, ".ttc", StringComparison.OrdinalIgnoreCase)
        || string.Equals(extension, ".otf", StringComparison.OrdinalIgnoreCase)
        || string.Equals(extension, ".compositefont", StringComparison.OrdinalIgnoreCase);

    /// <summary>Checks the extensions supported for standalone font enumeration.</summary>
    /// <param name="extension">The file extension.</param>
    /// <returns>Whether the extension is supported.</returns>
    private static bool IsSupportedStandaloneExtension(string extension) =>
        string.Equals(extension, ".ttf", StringComparison.OrdinalIgnoreCase)
        || string.Equals(extension, ".otf", StringComparison.OrdinalIgnoreCase)
        || string.Equals(extension, ".tte", StringComparison.OrdinalIgnoreCase)
        || string.Equals(extension, ".ttc", StringComparison.OrdinalIgnoreCase);

    /// <summary>Checks the signatures supported for standalone font enumeration.</summary>
    /// <param name="signature">The SFNT signature.</param>
    /// <returns>Whether the signature is supported.</returns>
    private static bool IsSupportedStandaloneSignature(uint signature) => signature is TrueTypeSignature or CffSignature;

    /// <summary>Checks a standalone font or a collection containing exactly one face.</summary>
    /// <param name="stream">The font stream, positioned after the signature.</param>
    /// <param name="signature">The SFNT signature.</param>
    /// <returns>Whether the container is in the supported subset.</returns>
    private static bool IsSupportedFontStream(Stream stream, uint signature)
    {
        const int headerWordCount = 2;
        if (signature != CollectionSignature)
        {
            return IsSupportedStandaloneSignature(signature);
        }

        Span<byte> header = stackalloc byte[headerWordCount * sizeof(uint)];
        stream.ReadExactly(header);
        return BinaryPrimitives.ReadUInt32BigEndian(header[sizeof(uint)..]) == 1;
    }

    /// <summary>Reads a supported unambiguous family name.</summary>
    /// <param name="face">The initialized font face.</param>
    /// <returns>The family name.</returns>
    private static string GetUnambiguousFamilyName(GlyphTypeface face)
    {
        var legacyNames = face.Win32FamilyNames;
        var familyNames = face.FamilyNames;
        if (familyNames is null || !TryGetUniformName(legacyNames, out var legacyName)
            || !TryGetUniformName(familyNames, out var familyName)
            || !string.Equals(legacyName, familyName, StringComparison.Ordinal))
        {
            return GetLocalizedFamilyName(face, legacyNames, familyNames);
        }

        ValidateRawFamilyNames(face, familyName);
        return familyName;
    }

    /// <summary>Reads the first DirectWrite-ordered family name when supported localized names agree per locale.</summary>
    /// <param name="face">The initialized face.</param>
    /// <param name="legacyNames">The localized legacy family names.</param>
    /// <param name="familyNames">The localized preferred or fallback family names.</param>
    /// <returns>The first localized family name.</returns>
    private static string GetLocalizedFamilyName(GlyphTypeface face, IDictionary<CultureInfo, string> legacyNames, IDictionary<CultureInfo, string> familyNames)
    {
        if (familyNames is null || familyNames.Count == 0 || familyNames.Count != legacyNames.Count)
        {
            throw new NotSupportedException(AmbiguousFamilyName);
        }

        ValidateLocalizedFamilyNames(legacyNames, familyNames);
        ValidateRawLocalizedFamilyNames(face, familyNames);
        using var enumerator = familyNames.Values.GetEnumerator();
        if (!enumerator.MoveNext())
        {
            throw new NotSupportedException(AmbiguousFamilyName);
        }

        return enumerator.Current;
    }

    /// <summary>Checks that legacy and preferred names agree in every selected locale.</summary>
    /// <param name="legacyNames">The localized legacy family names.</param>
    /// <param name="familyNames">The localized preferred or fallback family names.</param>
    private static void ValidateLocalizedFamilyNames(IDictionary<CultureInfo, string> legacyNames, IDictionary<CultureInfo, string> familyNames)
    {
        foreach (var pair in familyNames)
        {
            if (!legacyNames.TryGetValue(pair.Key, out var legacyName) || !string.Equals(pair.Value, legacyName, StringComparison.Ordinal))
            {
                throw new NotSupportedException(AmbiguousFamilyName);
            }
        }
    }

    /// <summary>Checks all raw family records against the localized names.</summary>
    /// <param name="face">The initialized face.</param>
    /// <param name="familyNames">The localized preferred or fallback family names.</param>
    private static void ValidateRawLocalizedFamilyNames(GlyphTypeface face, IDictionary<CultureInfo, string> familyNames)
    {
        var wwsLocales = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var record in face.ReadRawNames(NameCharacterBudget).Records)
        {
            if (record.NameId is LegacyFamilyNameId or PreferredFamilyNameId or WwsFamilyNameId)
            {
                ValidateLocalizedFamilyRecord(record, familyNames);
                if (record.NameId == WwsFamilyNameId)
                {
                    AddWwsLocales(record, wwsLocales);
                }
            }
        }

        if (wwsLocales.Count == 0)
        {
            return;
        }

        foreach (var culture in familyNames.Keys)
        {
            if (!wwsLocales.Contains(culture.Name))
            {
                throw new NotSupportedException(AmbiguousFamilyName);
            }
        }
    }

    /// <summary>Adds the locale and any DirectWrite alias represented by a WWS record.</summary>
    /// <param name="record">The validated WWS name record.</param>
    /// <param name="locales">The covered locale names.</param>
    private static void AddWwsLocales(in OpenTypeFontNames.NameRecord record, HashSet<string> locales)
    {
        const ushort macintoshPlatform = 1;
        if (record.PlatformId == macintoshPlatform)
        {
            _ = locales.Add("en-US");
            return;
        }

        if (!OpenTypeWindowsLocaleNames.TryGetName(record.LanguageId, out var locale))
        {
            throw new NotSupportedException(AmbiguousFamilyName);
        }

        _ = locales.Add(locale);
        var alias = OpenTypeWindowsLocaleAliases.GetAlias(record.LanguageId);
        if (alias is null)
        {
            return;
        }

        _ = locales.Add(alias);
    }

    /// <summary>Rejects localized family records outside the verified Windows-name subset.</summary>
    /// <param name="record">The raw name record.</param>
    /// <param name="familyNames">The selected localized family names.</param>
    private static void ValidateLocalizedFamilyRecord(in OpenTypeFontNames.NameRecord record, IDictionary<CultureInfo, string> familyNames)
    {
        if (IsSupportedLocalizedFamilyRecord(record, familyNames))
        {
            return;
        }

        throw new NotSupportedException(AmbiguousFamilyName);
    }

    /// <summary>Checks whether a localized record agrees with the selected names.</summary>
    /// <param name="record">The raw name record.</param>
    /// <param name="familyNames">The selected localized family names.</param>
    /// <returns>Whether the record is supported and agrees with the selected name.</returns>
    private static bool IsSupportedLocalizedFamilyRecord(in OpenTypeFontNames.NameRecord record, IDictionary<CultureInfo, string> familyNames)
    {
        const ushort macintoshPlatform = 1;
        return record.PlatformId == macintoshPlatform
            ? IsSupportedMacintoshFamilyRecord(record, familyNames)
            : IsSupportedWindowsFamilyRecord(record, familyNames);
    }

    /// <summary>Checks a Macintosh English family record.</summary>
    /// <param name="record">The raw name record.</param>
    /// <param name="familyNames">The selected localized family names.</param>
    /// <returns>Whether the record agrees with the English family name.</returns>
    private static bool IsSupportedMacintoshFamilyRecord(in OpenTypeFontNames.NameRecord record, IDictionary<CultureInfo, string> familyNames) =>
        record.EncodingId == 0 && record.LanguageId == 0 && record.HasValidLanguageReference
        && record.Text is not null && familyNames.TryGetValue(CultureInfo.GetCultureInfo("en-US"), out var englishName)
        && string.Equals(record.Text, englishName, StringComparison.Ordinal);

    /// <summary>Checks a Windows localized family record.</summary>
    /// <param name="record">The raw name record.</param>
    /// <param name="familyNames">The selected localized family names.</param>
    /// <returns>Whether the record agrees with its localized family name.</returns>
    private static bool IsSupportedWindowsFamilyRecord(in OpenTypeFontNames.NameRecord record, IDictionary<CultureInfo, string> familyNames)
    {
        const ushort windowsPlatform = 3;
        return record.PlatformId == windowsPlatform
            && IsSupportedWindowsNameEncoding(record.EncodingId)
            && record.HasValidLanguageReference && record.Text is not null
            && OpenTypeWindowsLocaleNames.TryGetName(record.LanguageId, out var locale)
            && familyNames.TryGetValue(CultureInfo.GetCultureInfo(locale), out var expected)
            && string.Equals(record.Text, expected, StringComparison.Ordinal);
    }

    /// <summary>Checks Windows name encodings supported by both raw and localized readers.</summary>
    /// <param name="encoding">The Windows name encoding identifier.</param>
    /// <returns>Whether the encoding is supported.</returns>
    private static bool IsSupportedWindowsNameEncoding(ushort encoding)
    {
        const ushort symbolEncoding = 0;
        const ushort unicodeBmpEncoding = 1;
        const ushort shiftJisEncoding = 2;
        const ushort unicodeFullEncoding = 10;
        return encoding is symbolEncoding or unicodeBmpEncoding or shiftJisEncoding or unicodeFullEncoding;
    }

    /// <summary>Rejects raw family records that cannot be proven to match the selected name.</summary>
    /// <param name="face">The initialized font face.</param>
    /// <param name="familyName">The selected family name.</param>
    private static void ValidateRawFamilyNames(GlyphTypeface face, string familyName)
    {
        foreach (var record in face.ReadRawNames(NameCharacterBudget).Records)
        {
            if (record.NameId is LegacyFamilyNameId or PreferredFamilyNameId or WwsFamilyNameId
                && (!record.HasValidLanguageReference || record.Text is null
                    || !string.Equals(familyName, record.Text, StringComparison.Ordinal)))
            {
                throw new NotSupportedException(AmbiguousFamilyName);
            }
        }
    }

    /// <summary>Reads a name when all localized entries contain the same text.</summary>
    /// <param name="names">The localized name dictionary.</param>
    /// <param name="name">The common name, if found.</param>
    /// <returns>Whether the dictionary contains a uniform name.</returns>
    private static bool TryGetUniformName(IDictionary<CultureInfo, string> names, out string name)
    {
        name = null;
        foreach (var candidate in names.Values)
        {
            if (name is null)
            {
                name = candidate;
            }
            else if (!string.Equals(name, candidate, StringComparison.Ordinal))
            {
                return false;
            }
        }

        return name is not null;
    }
}
