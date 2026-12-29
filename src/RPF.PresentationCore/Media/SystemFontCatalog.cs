// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Collections.ObjectModel;
using System.Diagnostics.CodeAnalysis;
using System.Runtime.InteropServices;

namespace System.Windows.Media;

/// <summary>A collection of installed font families, read from font directories without loading whole font files.</summary>
internal sealed partial class SystemFontCatalog
{
    /// <summary>The name of the font directory below an XDG data directory or a user profile.</summary>
    private const string FontsFolder = "fonts";

    /// <summary>The extension of composite font files.</summary>
    private const string CompositeFontExtension = ".compositefont";

    /// <summary>Lowest weight eligible for bold simulation.</summary>
    private const int MinimumBoldSimulationWeight = 350;

    /// <summary>Highest weight eligible for bold simulation.</summary>
    private const int MaximumBoldSimulationWeight = 550;

    /// <summary>The lock for the lazily created collection of the platform font directories.</summary>
    private static readonly Lazy<SystemFontCatalog> Shared = new(CreateSystem, LazyThreadSafetyMode.ExecutionAndPublication);

    /// <summary>The font file extensions that are enumerated.</summary>
    private static readonly string[] FontExtensions = [".ttf", ".otf", ".ttc", ".otc"];

    /// <summary>The collection that replaces the platform collection while a test seam is active.</summary>
    private static volatile SystemFontCatalog? _replacement;

    /// <summary>The families ordered by name.</summary>
    private readonly SystemFontFamily[] _families;

    /// <summary>The families keyed by every localized family name.</summary>
    private readonly Dictionary<string, SystemFontFamily> _byName = [with(StringComparer.OrdinalIgnoreCase)];

    /// <summary>Whether the four system composite fonts belong to the collection.</summary>
    private readonly bool _includesComposites;

    /// <summary>The composite fonts read from <c>.compositefont</c> files, in file order.</summary>
    private readonly SystemCompositeFont[] _fileComposites;

    /// <summary>The families as WPF font family objects.</summary>
    private readonly Lazy<ReadOnlyCollection<FontFamily>> _familyList;

    /// <summary>The faces as WPF typeface objects.</summary>
    private readonly Lazy<ReadOnlyCollection<Typeface>> _typefaceList;

    /// <summary>Initializes a new instance of the <see cref="SystemFontCatalog"/> class.</summary>
    /// <param name="files">The font files in the order that decides which of two equal faces is kept.</param>
    /// <param name="includesComposites">Whether the four system composite fonts belong to the collection.</param>
    /// <param name="images">The bytes of the sources that are not files, keyed by the absolute location in <paramref name="files"/>, or null when every source is a file.</param>
    /// <param name="preserveSourceOrder">Whether explicit collections retain the first occurrence of each family.</param>
    /// <param name="installed">The native installed collection, when available.</param>
    private SystemFontCatalog(List<string> files, bool includesComposites, Dictionary<string, byte[]>? images = null, bool preserveSourceOrder = false, SystemFontFamily[]? installed = null)
    {
        _includesComposites = includesComposites;
        _fileComposites = ReadCompositeFiles(files, images, includesComposites);
        _families = installed ?? Build(files, images, preserveSourceOrder);
        foreach (var family in _families)
        {
            _ = _byName.TryAdd(family.Name, family);
        }

        foreach (var family in _families)
        {
            foreach (var (_, name) in family.Names)
            {
                _ = _byName.TryAdd(name, family);
            }
        }

        _familyList = new(CreateFamilyList, LazyThreadSafetyMode.ExecutionAndPublication);
        _typefaceList = new(CreateTypefaceList, LazyThreadSafetyMode.ExecutionAndPublication);
    }

    /// <summary>Gets the shared collection of the platform font directories, enumerated on first use.</summary>
    internal static SystemFontCatalog Instance => _replacement ?? Shared.Value;

    /// <summary>Gets the installed font families ordered by name, followed by the system composite fonts.</summary>
    internal ReadOnlyCollection<FontFamily> Families => _familyList.Value;

    /// <summary>Gets the installed typefaces ordered by family, stretch, weight and style, followed by the system composite typefaces.</summary>
    internal ReadOnlyCollection<Typeface> Typefaces => _typefaceList.Value;

    /// <summary>Gets the installed families ordered by name.</summary>
    internal SystemFontFamily[] PhysicalFamilies => _families;

    /// <summary>Gets the composite fonts read from <c>.compositefont</c> files.</summary>
    internal SystemCompositeFont[] FileComposites => _fileComposites;

    /// <summary>Replaces the platform collection with one read from other directories, so that tests do not depend on the installed fonts.</summary>
    /// <param name="directories">The directories to read recursively, or null to use the platform directories again.</param>
    internal static void UseDirectories(IReadOnlyList<string>? directories) =>
        _replacement = directories is null ? null : FromDirectories(directories, recurse: true, includesComposites: true);

    /// <summary>Reads the fonts of directories.</summary>
    /// <param name="directories">The directories.</param>
    /// <param name="recurse">Whether subdirectories are read.</param>
    /// <param name="includesComposites">Whether the four system composite fonts belong to the collection.</param>
    /// <returns>The collection.</returns>
    internal static SystemFontCatalog FromDirectories(IEnumerable<string> directories, bool recurse, bool includesComposites)
    {
        var files = new List<string>();
        var options = new EnumerationOptions { RecurseSubdirectories = recurse, IgnoreInaccessible = true };
        foreach (var directory in directories)
        {
            if (!Directory.Exists(directory))
            {
                continue;
            }

            var found = new List<string>();
            foreach (var path in Directory.EnumerateFiles(directory, "*", options))
            {
                if (IsFontFile(path) || IsCompositeFontFile(path))
                {
                    found.Add(path);
                }
            }

            found.Sort(StringComparer.Ordinal);
            files.AddRange(found);
        }

        return new(files, includesComposites);
    }

    /// <summary>Reads the fonts of a list of sources, which are files or other locations whose bytes are given.</summary>
    /// <param name="sources">The absolute locations of the sources in order, as file paths for files and as absolute URIs for the others.</param>
    /// <param name="images">The bytes of the sources that are not files, keyed by their entry in <paramref name="sources"/>.</param>
    /// <returns>The collection.</returns>
    internal static SystemFontCatalog FromSources(List<string> sources, Dictionary<string, byte[]> images) => new(sources, includesComposites: false, images, preserveSourceOrder: true);

    /// <summary>Gets the friendly name of a family at a location, as WPF writes it.</summary>
    /// <param name="familyName">The family name.</param>
    /// <param name="location">The location reference, or null for the platform fonts.</param>
    /// <returns>The friendly name, with commas doubled and the reserved characters of the family name escaped.</returns>
    internal static string CreateFriendlyName(string familyName, string? location)
    {
        var reference = familyName.Replace("%", "%25", StringComparison.Ordinal).Replace("#", "%23", StringComparison.Ordinal);
        if (!string.IsNullOrEmpty(location))
        {
            reference = $"{location}#{reference}";
        }

        return reference.Replace(",", ",,", StringComparison.Ordinal);
    }

    /// <summary>Selects the primary name of a face's family: the English name, otherwise the first name.</summary>
    /// <param name="names">The localized family names in locale order.</param>
    /// <returns>The primary name.</returns>
    internal static string GetPrimaryName((string LocaleName, string Text)[] names)
    {
        foreach (var (locale, text) in names)
        {
            if (string.Equals(locale, "en-us", StringComparison.Ordinal))
            {
                return text;
            }
        }

        return names[0].Text;
    }

    /// <summary>Checks whether the physical weight is eligible for a synthetic bold face.</summary>
    /// <param name="weight">The weight of the physical face.</param>
    /// <returns>Whether a bold variant can be added when absent.</returns>
    internal static bool SupportsBoldSimulation(FontWeight weight) =>
        weight.ToOpenTypeWeight() is >= MinimumBoldSimulationWeight and <= MaximumBoldSimulationWeight;

    /// <summary>Creates the typefaces of a family.</summary>
    /// <param name="family">The family.</param>
    /// <param name="fontFamily">The font family object the typefaces refer to.</param>
    /// <returns>The typefaces ordered by stretch, weight and style.</returns>
    internal static Typeface[] CreateTypefaces(SystemFontFamily family, FontFamily fontFamily)
    {
        if (family.InstalledStyles is { } styles)
        {
            return CreateInstalledTypefaces(styles, fontFamily);
        }

        var faces = family.Faces;
        var result = new Typeface[CountTypefaces(family)];
        var index = 0;
        for (var i = 0; i < faces.Length; i++)
        {
            var face = faces[i];
            result[index] = new(fontFamily, face.Style, face.Weight, face.Stretch);
            index++;
        }

        for (var i = 0; i < faces.Length; i++)
        {
            var face = faces[i];
            if (face.Style == FontStyles.Normal)
            {
                result[index] = new(fontFamily, FontStyles.Oblique, face.Weight, face.Stretch);
                index++;
            }
        }

        for (var i = 0; i < faces.Length; i++)
        {
            var face = faces[i];
            if (CanSimulateBold(family, i))
            {
                result[index] = new(fontFamily, face.Style, FontWeights.Bold, face.Stretch);
                index++;
            }
        }

        for (var i = 0; i < faces.Length; i++)
        {
            var face = faces[i];
            if (face.Style == FontStyles.Normal && CanSimulateBold(family, i))
            {
                result[index] = new(fontFamily, FontStyles.Oblique, FontWeights.Bold, face.Stretch);
                index++;
            }
        }

        return result;
    }

    /// <summary>Creates the typefaces a composite font defines.</summary>
    /// <param name="composite">The composite font.</param>
    /// <param name="fontFamily">The font family object the typefaces refer to.</param>
    /// <returns>The typefaces in the order of the typeface definitions.</returns>
    internal static Typeface[] CreateTypefaces(SystemCompositeFont composite, FontFamily fontFamily)
    {
        var result = new Typeface[composite.Typefaces.Count];
        for (var i = 0; i < result.Length; i++)
        {
            var face = composite.Typefaces[i];
            result[i] = new(fontFamily, face.Style, face.Weight, face.Stretch);
        }

        return result;
    }

    /// <summary>Checks whether a path has the extension of a composite font file.</summary>
    /// <param name="path">The path.</param>
    /// <returns>Whether the extension is .compositefont, ignoring case.</returns>
    internal static bool IsCompositeFontFile(string path) => Path.GetExtension(path).Equals(CompositeFontExtension, StringComparison.OrdinalIgnoreCase);

    /// <summary>Finds the font file of an installed face of the first face index.</summary>
    /// <param name="family">The family name.</param>
    /// <param name="weight">The weight.</param>
    /// <param name="style">The style.</param>
    /// <param name="path">The path of the font file, when the face is installed.</param>
    /// <returns>Whether the face is installed.</returns>
    internal bool TryFindFile(string family, FontWeight weight, FontStyle style, [NotNullWhen(true)] out string? path)
    {
        path = null;
        if (!_byName.TryGetValue(family, out var found))
        {
            return false;
        }

        foreach (var face in found.Faces)
        {
            if (face.FaceIndex == 0 && face.Weight == weight && face.Style == style)
            {
                path = face.Path;
                return true;
            }
        }

        return false;
    }

    /// <summary>Creates the font family objects of the collection.</summary>
    /// <param name="baseUri">The base URI of the families, or null.</param>
    /// <param name="location">The location reference of the families, or null for the platform fonts.</param>
    /// <returns>The families ordered by name, followed by the system composite fonts when the collection includes them.</returns>
    internal FontFamily[] CreateFontFamilies(Uri? baseUri, string? location)
    {
        var result = new List<FontFamily>(_families.Length + _fileComposites.Length + SystemCompositeFont.All.Length);
        foreach (var family in _families)
        {
            result.Add(new(baseUri, CreateFriendlyName(family.Name, location)));
        }

        foreach (var composite in _fileComposites)
        {
            result.Add(new(baseUri, CreateFriendlyName(composite.Name, location)));
        }

        if (_includesComposites)
        {
            foreach (var composite in SystemCompositeFont.All)
            {
                result.Add(new(baseUri, CreateFriendlyName(composite.Name, location)));
            }
        }

        return [.. result];
    }

    /// <summary>Creates the typefaces of every family of the collection.</summary>
    /// <param name="baseUri">The base URI of the families, or null.</param>
    /// <param name="location">The location reference of the families, or null for the platform fonts.</param>
    /// <returns>The typefaces of the families in order.</returns>
    internal Typeface[] CreateAllTypefaces(Uri? baseUri, string? location)
    {
        var result = new List<Typeface>();
        var families = CreateFontFamilies(baseUri, location);
        for (var i = 0; i < _families.Length; i++)
        {
            result.AddRange(CreateTypefaces(_families[i], families[i]));
        }

        for (var i = 0; i < _fileComposites.Length; i++)
        {
            result.AddRange(CreateTypefaces(_fileComposites[i], families[_families.Length + i]));
        }

        return [.. result];
    }

    /// <summary>Counts physical and simulated faces before allocating the returned array.</summary>
    /// <param name="family">The physical family.</param>
    /// <returns>The exact face count.</returns>
    private static int CountTypefaces(SystemFontFamily family)
    {
        var faces = family.Faces;
        var count = faces.Length;
        for (var i = 0; i < faces.Length; i++)
        {
            var normal = faces[i].Style == FontStyles.Normal;
            if (normal)
            {
                count++;
            }

            if (CanSimulateBold(family, i))
            {
                count++;
                if (normal)
                {
                    count++;
                }
            }
        }

        return count;
    }

    /// <summary>Preserves the native order of physical and synthetic faces.</summary>
    /// <param name="styles">The styles in DirectWrite order.</param>
    /// <param name="fontFamily">The original family reference.</param>
    /// <returns>The public typefaces.</returns>
    private static Typeface[] CreateInstalledTypefaces(OpenTypeFontFaceTraits[] styles, FontFamily fontFamily)
    {
        var native = new Typeface[styles.Length];
        for (var i = 0; i < styles.Length; i++)
        {
            var traits = styles[i];
            native[i] = new(fontFamily, new(traits.Style), FontWeight.FromOpenTypeWeight(traits.Weight), FontStretch.FromOpenTypeStretch(traits.Stretch));
        }

        return native;
    }

    /// <summary>Checks whether the physical face can receive native bold simulation.</summary>
    /// <param name="family">The physical family.</param>
    /// <param name="index">The physical face index.</param>
    /// <returns>Whether bold simulation is available.</returns>
    private static bool CanSimulateBold(SystemFontFamily family, int index)
    {
        var face = family.Faces[index];
        if (!SupportsBoldSimulation(face.Weight))
        {
            return false;
        }

        for (var i = 0; i < family.Faces.Length; i++)
        {
            var other = family.Faces[i];
            if (other.Weight.ToOpenTypeWeight() > MaximumBoldSimulationWeight && other.Style == face.Style && other.Stretch == face.Stretch)
            {
                return false;
            }
        }

        return true;
    }

    /// <summary>Parses the composite font files among a list of files.</summary>
    /// <param name="files">The files.</param>
    /// <param name="images">The bytes of the sources that are not files, or null.</param>
    /// <param name="includesComposites">Whether built-in system composites take precedence over installed copies, and unreadable files are left out.</param>
    /// <returns>The composite fonts in file order.</returns>
    private static SystemCompositeFont[] ReadCompositeFiles(List<string> files, Dictionary<string, byte[]>? images, bool includesComposites)
    {
        var result = new List<SystemCompositeFont>();
        foreach (var file in files)
        {
            if (!IsCompositeFontFile(file))
            {
                continue;
            }

            try
            {
                using Stream stream = images is not null && images.TryGetValue(file, out var image) ? new MemoryStream(image, writable: false) : File.OpenRead(file);
                var info = CompositeFontParser.Load(stream, new(file, UriKind.Absolute));
                if (!includesComposites || SystemCompositeFont.Find(info.PrimaryName.Trim()) is null)
                {
                    result.Add(SystemCompositeFont.FromFile(info));
                }
            }
            catch (Exception ex) when (includesComposites && ex is IOException or UnauthorizedAccessException or FileFormatException)
            {
                // A composite font the platform directories hold that cannot be read does not make the other fonts unavailable.
            }
        }

        return [.. result];
    }

    /// <summary>Creates the collection of the platform font directories.</summary>
    /// <returns>The collection.</returns>
    private static SystemFontCatalog CreateSystem()
    {
        if (OperatingSystem.IsWindows() && DirectWriteFonts.TryRead() is { } installed)
        {
            var composites = new List<string>();
            var options = new EnumerationOptions { RecurseSubdirectories = true, IgnoreInaccessible = true };
            foreach (var root in GetRoots())
            {
                if (Directory.Exists(root))
                {
                    composites.AddRange(Directory.EnumerateFiles(root, "*.compositefont", options));
                }
            }

            composites.Sort(StringComparer.Ordinal);
            return new(composites, includesComposites: true, installed: installed);
        }

        return FromDirectories(GetRoots(), recurse: true, includesComposites: true);
    }

    /// <summary>Lists the directories that may contain installed fonts.</summary>
    /// <returns>The candidate directories.</returns>
    private static List<string> GetRoots()
    {
        var home = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
        var local = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
        var roots = new List<string>
        {
            Environment.GetFolderPath(Environment.SpecialFolder.Fonts),
            Path.Combine(local, "Microsoft", "Windows", "Fonts"),
            "/usr/share/fonts",
            "/usr/local/share/fonts",
            "/System/Library/Fonts",
            "/Library/Fonts",
            Path.Combine(home, ".fonts"),
            Path.Combine(home, ".local", "share", FontsFolder),
            Path.Combine(home, "Library", "Fonts"),
        };
        AddXdgRoots(roots);
        return roots;
    }

    /// <summary>Adds the font directories of the XDG data directories.</summary>
    /// <param name="roots">The directories so far.</param>
    private static void AddXdgRoots(List<string> roots)
    {
        if (OperatingSystem.IsWindows())
        {
            return;
        }

        if (Environment.GetEnvironmentVariable("XDG_DATA_HOME") is { Length: > 0 } dataHome)
        {
            roots.Add(Path.Combine(dataHome, FontsFolder));
        }

        if (Environment.GetEnvironmentVariable("XDG_DATA_DIRS") is not { Length: > 0 } dataDirs)
        {
            return;
        }

        foreach (var directory in dataDirs.Split(Path.PathSeparator, StringSplitOptions.RemoveEmptyEntries))
        {
            var fonts = Path.Combine(directory, FontsFolder);
            if (!roots.Contains(fonts))
            {
                roots.Add(fonts);
            }
        }
    }

    /// <summary>Checks whether a path has a font file extension.</summary>
    /// <param name="path">The path.</param>
    /// <returns>Whether the file is a TrueType or OpenType font or collection by extension.</returns>
    private static bool IsFontFile(string path) => Array.IndexOf(FontExtensions, Path.GetExtension(path).ToLowerInvariant()) >= 0;

    /// <summary>Reads the faces of the files and groups them into families.</summary>
    /// <param name="files">The font files.</param>
    /// <param name="images">The bytes of the sources that are not files, or null.</param>
    /// <param name="preserveSourceOrder">Whether to keep the first occurrence order of explicit families.</param>
    /// <returns>The sealed families in collection order.</returns>
    private static SystemFontFamily[] Build(List<string> files, Dictionary<string, byte[]>? images, bool preserveSourceOrder)
    {
        var faces = new List<SystemFontFace>();
        var seen = new HashSet<string>(StringComparer.Ordinal);
        foreach (var file in files)
        {
            if (!IsCompositeFontFile(file) && seen.Add(file))
            {
                if (images is not null && images.TryGetValue(file, out var image))
                {
                    SystemFontFaceReader.ReadBytes(image, file, faces);
                }
                else
                {
                    SystemFontFaceReader.ReadFile(file, faces);
                }
            }
        }

        var groups = new Dictionary<string, SystemFontFamily>(StringComparer.OrdinalIgnoreCase);
        foreach (var face in faces)
        {
            var name = GetPrimaryName(face.FamilyNames);
            ref var family = ref CollectionsMarshal.GetValueRefOrAddDefault(groups, name, out _);
            family ??= new(name);
            family.Add(face);
        }

        var result = new SystemFontFamily[groups.Count];
        groups.Values.CopyTo(result, 0);
        if (!preserveSourceOrder)
        {
            Array.Sort(result, CompareFamilies);
        }

        foreach (var family in result)
        {
            family.Seal(preserveDistinctSources: preserveSourceOrder);
        }

        return result;
    }

    /// <summary>Orders two families by name, ignoring case first.</summary>
    /// <param name="left">The first family.</param>
    /// <param name="right">The second family.</param>
    /// <returns>The comparison result.</returns>
    private static int CompareFamilies(SystemFontFamily left, SystemFontFamily right)
    {
        var order = StringComparer.OrdinalIgnoreCase.Compare(left.Name, right.Name);
        return order != 0 ? order : string.CompareOrdinal(left.Name, right.Name);
    }

    /// <summary>Creates the font family objects of the platform collection.</summary>
    /// <returns>The read-only list.</returns>
    private ReadOnlyCollection<FontFamily> CreateFamilyList() => Array.AsReadOnly(CreateFontFamilies(null, null));

    /// <summary>Creates the typeface objects of the collection.</summary>
    /// <returns>The read-only list.</returns>
    private ReadOnlyCollection<Typeface> CreateTypefaceList()
    {
        var result = new List<Typeface>();
        var families = CreateFontFamilies(null, null);
        for (var i = 0; i < _families.Length; i++)
        {
            result.AddRange(CreateTypefaces(_families[i], families[i]));
        }

        for (var i = _families.Length; i < families.Length; i++)
        {
            result.AddRange(families[i].GetTypefaces());
        }

        return result.AsReadOnly();
    }
}
