// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationCore/System/Windows/Media/FontFamily.cs.
using System.Collections.Concurrent;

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
        if (!location.IsFile)
        {
            return true;
        }

        var path = location.LocalPath;
        return Path.EndsInDirectorySeparator(path)
            ? !Directory.Exists(path) || HasAtMostOneSingleFace(path)
            : !File.Exists(path) || (!SystemFontCatalog.IsCompositeFontFile(path) && SystemFontFaceReader.GetFaceCount(path) <= 1);
    }

    /// <summary>Gets the collection of a directory, without its subdirectories, or of a font file.</summary>
    /// <param name="path">The directory or file path.</param>
    /// <returns>The collection, reread when the files changed.</returns>
    internal static SystemFontCatalog? GetLocationCatalog(string path)
    {
        var isDirectory = Path.EndsInDirectorySeparator(path);
        if (isDirectory ? !Directory.Exists(path) : !File.Exists(path))
        {
            return null;
        }

        var stamp = GetStamp(path, isDirectory);
        if (Locations.TryGetValue(path, out var entry) && entry.Stamp == stamp)
        {
            return entry.Catalog;
        }

        var catalog = isDirectory ? SystemFontCatalog.FromDirectories([path], recurse: false, includesComposites: false) : SystemFontCatalog.FromFile(path);
        Locations[path] = (stamp, catalog);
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

        if (location is { IsFile: true })
        {
            return GetLocationCatalog(location.LocalPath);
        }

        var fontFile = fileName is null ? null : Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Fonts), Uri.UnescapeDataString(fileName));
        return fontFile is not null && File.Exists(fontFile) ? GetLocationCatalog(fontFile) : null;
    }

    /// <summary>Computes a value that changes when a font file or the files of a directory change.</summary>
    /// <param name="path">The directory or file path.</param>
    /// <param name="isDirectory">Whether the path is a directory.</param>
    /// <returns>The stamp.</returns>
    private static int GetStamp(string path, bool isDirectory)
    {
        var hash = default(HashCode);
        foreach (var file in isDirectory ? Directory.GetFiles(path) : new[] { path })
        {
            var info = new FileInfo(file);
            hash.Add(file, StringComparer.Ordinal);
            hash.Add(info.Length);
            hash.Add(info.LastWriteTimeUtc.Ticks);
        }

        return hash.ToHashCode();
    }

    /// <summary>Checks whether a directory holds at most one font file and that file has a single face.</summary>
    /// <param name="directory">The directory path.</param>
    /// <returns>Whether the strict single-font reader serves the directory.</returns>
    private static bool HasAtMostOneSingleFace(string directory)
    {
        string? only = null;
        foreach (var file in Directory.EnumerateFiles(directory))
        {
            if (!SystemFontCatalog.IsWpfFontFile(file))
            {
                continue;
            }

            if (only is not null || SystemFontCatalog.IsCompositeFontFile(file))
            {
                return false;
            }

            only = file;
        }

        return only is null || SystemFontFaceReader.GetFaceCount(only) <= 1;
    }
}
