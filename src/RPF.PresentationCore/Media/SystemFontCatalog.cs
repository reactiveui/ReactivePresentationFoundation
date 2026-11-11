// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Collections.ObjectModel;
using System.Globalization;

namespace System.Windows.Media;

/// <summary>Enumerates the TrueType and OpenType faces installed in the platform font directories.</summary>
internal sealed class SystemFontCatalog
{
    /// <summary>The lock for the lazily created shared catalog.</summary>
    private static readonly Lazy<SystemFontCatalog> Shared = new(Load, LazyThreadSafetyMode.ExecutionAndPublication);

    /// <summary>The font file extensions that are enumerated.</summary>
    private static readonly string[] FontExtensions = [".ttf", ".otf", ".ttc"];

    /// <summary>Initializes a new instance of the <see cref="SystemFontCatalog"/> class.</summary>
    /// <param name="families">The sorted family collection.</param>
    /// <param name="typefaces">The sorted typeface collection.</param>
    private SystemFontCatalog(ReadOnlyCollection<FontFamily> families, ReadOnlyCollection<Typeface> typefaces)
    {
        Families = families;
        Typefaces = typefaces;
    }

    /// <summary>Gets the shared catalog, enumerating the font directories on first use.</summary>
    internal static SystemFontCatalog Instance => Shared.Value;

    /// <summary>Gets the installed font families ordered by name.</summary>
    internal ReadOnlyCollection<FontFamily> Families { get; }

    /// <summary>Gets the installed typefaces ordered by family name, weight, style and stretch.</summary>
    internal ReadOnlyCollection<Typeface> Typefaces { get; }

    /// <summary>Enumerates the font directories.</summary>
    /// <returns>The catalog.</returns>
    private static SystemFontCatalog Load()
    {
        var families = new SortedDictionary<string, FontFamily>(StringComparer.OrdinalIgnoreCase);
        var typefaces = new SortedDictionary<string, Typeface>(StringComparer.OrdinalIgnoreCase);
        var options = new EnumerationOptions { RecurseSubdirectories = true, IgnoreInaccessible = true };
        foreach (var root in GetRoots())
        {
            if (!Directory.Exists(root))
            {
                continue;
            }

            foreach (var path in Directory.EnumerateFiles(root, "*", options))
            {
                Add(path, families, typefaces);
            }
        }

        return new([.. families.Values], [.. typefaces.Values]);
    }

    /// <summary>Lists the directories that may contain installed fonts.</summary>
    /// <returns>The candidate directories.</returns>
    private static string[] GetRoots()
    {
        var home = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
        var local = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
        return
        [
            Environment.GetFolderPath(Environment.SpecialFolder.Fonts),
            Path.Combine(local, "Microsoft", "Windows", "Fonts"),
            "/usr/share/fonts",
            "/usr/local/share/fonts",
            "/System/Library/Fonts",
            "/Library/Fonts",
            Path.Combine(home, ".fonts"),
            Path.Combine(home, ".local", "share", "fonts"),
            Path.Combine(home, "Library", "Fonts"),
        ];
    }

    /// <summary>Adds the family and typeface of one font file when it can be read.</summary>
    /// <param name="path">The file path.</param>
    /// <param name="families">The families found so far.</param>
    /// <param name="typefaces">The typefaces found so far.</param>
    private static void Add(string path, SortedDictionary<string, FontFamily> families, SortedDictionary<string, Typeface> typefaces)
    {
        if (Array.IndexOf(FontExtensions, Path.GetExtension(path).ToLowerInvariant()) < 0)
        {
            return;
        }

        try
        {
            var face = new GlyphTypeface(new Uri(path));
            var name = GetFamilyName(face);
            if (name is null)
            {
                return;
            }

            _ = families.TryAdd(name, new(name));
            var key = string.Create(CultureInfo.InvariantCulture, $"{name}|{face.Weight.ToOpenTypeWeight()}|{face.Style}|{face.Stretch.ToOpenTypeStretch()}");
            _ = typefaces.TryAdd(key, new(families[name], face.Style, face.Weight, face.Stretch));
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or NotSupportedException or InvalidDataException or ArgumentException or FormatException)
        {
            // Unreadable or unsupported fonts are not part of the catalog.
        }
    }

    /// <summary>Selects the family name WPF would report for a face.</summary>
    /// <param name="face">The face.</param>
    /// <returns>The English name when present, otherwise the first available name; null when the face has none.</returns>
    private static string? GetFamilyName(GlyphTypeface face)
    {
        var names = face.FamilyNames is { Count: > 0 } preferred ? preferred : face.Win32FamilyNames;
        if (names.TryGetValue(CultureInfo.GetCultureInfo("en-US"), out var english))
        {
            return english;
        }

        using var enumerator = names.Values.GetEnumerator();
        return enumerator.MoveNext() ? enumerator.Current : null;
    }
}
