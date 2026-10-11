// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationCore/System/Windows/Media/FontFamily.cs.
using System.Collections.Concurrent;
using System.Text;

namespace System.Windows.Media;

/// <summary>Resolves the references of a font family source to installed families, composite fonts and the null font.</summary>
internal static class SystemFontResolver
{
    /// <summary>The name of the family WPF uses when no listed family exists.</summary>
    private const string NullFontFamilyName = "ARIAL";

    /// <summary>The collections read from font locations, with the stamp of the files they were read from.</summary>
    private static readonly ConcurrentDictionary<string, (int Stamp, SystemFontCatalog Catalog)> Locations = new(StringComparer.Ordinal);

    /// <summary>Resolves the first family of a source that exists.</summary>
    /// <param name="source">The family source, such as "Arial, Segoe UI".</param>
    /// <param name="baseUri">The optional base URI for relative font locations.</param>
    /// <param name="style">The requested style, replaced by the style a face name in the source implies.</param>
    /// <param name="weight">The requested weight, replaced by the weight a face name in the source implies.</param>
    /// <param name="stretch">The requested stretch, replaced by the stretch a face name in the source implies.</param>
    /// <returns>The match, which is empty when no family of the source exists.</returns>
    internal static SystemFontMatch ResolveFirst(string source, Uri? baseUri, ref FontStyle style, ref FontWeight weight, ref FontStretch stretch)
    {
        foreach (var (location, fileName, familyName) in FontFamilyIdentity.GetReferences(source, baseUri))
        {
            var catalog = GetCatalog(location, fileName);
            if (catalog is null || familyName.Length == 0)
            {
                continue;
            }

            var match = catalog.LookupFamily(familyName, ref style, ref weight, ref stretch);
            if (match.IsFound)
            {
                return match;
            }
        }

        return default;
    }

    /// <summary>Resolves the family WPF substitutes when no listed family exists: Arial, or the Global User Interface composite font when Arial is not installed.</summary>
    /// <returns>The match, which is never empty.</returns>
    internal static SystemFontMatch ResolveNullFont()
    {
        var style = FontStyles.Normal;
        var weight = FontWeights.Normal;
        var stretch = FontStretches.Normal;
        var match = SystemFontCatalog.Instance.LookupFamily(NullFontFamilyName, ref style, ref weight, ref stretch);
        return match.IsFound ? match : new(null, SystemCompositeFont.All[0]);
    }

    /// <summary>Checks whether the explicit location of a single-location family can only be served by the strict single-font reader.</summary>
    /// <param name="location">The absolute font location.</param>
    /// <returns>Whether the location is a file with one face, or a directory with no font or one single-face font.</returns>
    internal static bool IsSingleFontLocation(Uri location)
    {
        List<FontLocationSources.FontSourceEntry> sources;
        try
        {
            sources = FontLocationSources.Get(location);
        }
        catch (DirectoryNotFoundException)
        {
            return true;
        }

        if (sources.Count != 1)
        {
            return sources.Count == 0;
        }

        var source = sources[0];
        if (source.IsComposite)
        {
            return false;
        }

        return source.Uri.IsFile
            ? !File.Exists(source.Uri.LocalPath) || SystemFontFaceReader.GetFaceCount(source.Uri.LocalPath) <= 1
            : !TryReadFaceCount(source.Uri, out var count) || count <= 1;
    }

    /// <summary>Gets the collection of the fonts at a location: the font files of a directory, a font file, or the fonts of an application folder or other source.</summary>
    /// <param name="location">The absolute font location, whose query and fragment are not part of it.</param>
    /// <returns>The collection; one read from files is reread when the files changed.</returns>
    /// <exception cref="DirectoryNotFoundException">The location is a directory that does not exist.</exception>
    internal static SystemFontCatalog GetLocationCatalog(Uri location)
    {
        var sources = FontLocationSources.Get(location);
        var key = new StringBuilder();
        var stamp = default(HashCode);
        for (var i = 0; i < sources.Count; i++)
        {
            if (!sources[i].Uri.IsFile)
            {
                return FontLocationSources.CreateCatalog(sources);
            }

            var path = sources[i].Uri.LocalPath;
            var info = new FileInfo(path);
            _ = key.Append(path).Append('\n');
            stamp.Add(path, StringComparer.Ordinal);
            stamp.Add(info.Exists ? info.Length : -1);
            stamp.Add(info.Exists ? info.LastWriteTimeUtc.Ticks : 0);
        }

        var cacheKey = key.ToString();
        var value = stamp.ToHashCode();
        if (Locations.TryGetValue(cacheKey, out var entry) && entry.Stamp == value)
        {
            return entry.Catalog;
        }

        var catalog = FontLocationSources.CreateCatalog(sources);
        Locations[cacheKey] = (value, catalog);
        return catalog;
    }

    /// <summary>Gets the collection of fonts a reference points to.</summary>
    /// <param name="location">The absolute font location of the reference, or null.</param>
    /// <param name="fileName">The font file in the default font folder, or null.</param>
    /// <returns>The collection, or null when the reference cannot be served.</returns>
    private static SystemFontCatalog? GetCatalog(Uri? location, string? fileName)
    {
        if (location is null && fileName is null)
        {
            return SystemFontCatalog.Instance;
        }

        if (location is not null)
        {
            try
            {
                return GetLocationCatalog(location);
            }
            catch (DirectoryNotFoundException)
            {
                return null;
            }
        }

        var fontFile = fileName is null ? null : Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Fonts), Uri.UnescapeDataString(fileName));
        return fontFile is not null && File.Exists(fontFile) ? GetLocationCatalog(new(fontFile, UriKind.Absolute)) : null;
    }

    /// <summary>Counts the faces of a font source that is not a file.</summary>
    /// <param name="source">The absolute location.</param>
    /// <param name="count">The number of faces when the source could be read.</param>
    /// <returns>Whether the source could be read.</returns>
    private static bool TryReadFaceCount(Uri source, out int count)
    {
        try
        {
            count = SystemFontFaceReader.GetFaceCount(FontLocationSources.ReadBytes(source));
            return true;
        }
        catch (Exception ex) when (ex is IOException or InvalidDataException or InvalidOperationException or NotSupportedException or FileFormatException)
        {
            count = 0;
            return false;
        }
    }
}
