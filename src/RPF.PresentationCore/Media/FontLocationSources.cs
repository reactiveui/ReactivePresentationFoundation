// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationCore/MS/internal/FontCache/FontSourceCollection.cs and FontResourceCache.cs.

using System.Collections;
using System.Globalization;
using System.Reflection;
using System.Resources;
using System.Runtime.InteropServices;
using System.Windows.Navigation;
using System.Windows.Resources;
using ReflectionAssembly = System.Reflection.Assembly;

namespace System.Windows.Media;

/// <summary>Lists the font sources at a font location: the font and composite font files of a directory, the font resources of an application folder, or the one source a location names.</summary>
internal static class FontLocationSources
{
    /// <summary>The marker a first path segment of an application part carries when it names a referenced assembly.</summary>
    private const string ComponentSuffix = ";component";

    /// <summary>The extension of composite font files, which is the first of the supported extensions.</summary>
    private const string CompositeExtension = ".compositefont";

    /// <summary>The extensions WPF reads fonts from, without the composite font extension.</summary>
    private static readonly string[] FontExtensions = [".otf", ".ttc", ".ttf", ".tte"];

    /// <summary>Lists the font sources at a location, as WPF's font source collection does.</summary>
    /// <param name="location">The absolute font location; its query and fragment are not part of the location.</param>
    /// <returns>The sources in a stable order; empty when the location holds no font.</returns>
    /// <exception cref="DirectoryNotFoundException">The location is a directory of the file system that does not exist.</exception>
    internal static List<FontSourceEntry> Get(Uri location)
    {
        var source = WithoutQueryAndFragment(location);
        var isSingleFile = IsSupportedFontExtension(GetUriExtension(source), out var isComposite);
        if (isSingleFile || !FontFamilyIdentity.IsEnumerableBase(source))
        {
            return [new(source, isComposite)];
        }

        return source.IsFile ? GetDirectoryFiles(source) : GetApplicationEntries(source);
    }

    /// <summary>Removes the query and the fragment of a location.</summary>
    /// <param name="location">The absolute location.</param>
    /// <returns>The location without them, or the location itself when it has neither.</returns>
    internal static Uri WithoutQueryAndFragment(Uri location) => location.Query.Length == 0 && location.Fragment.Length == 0
        ? location
        : new(location.GetLeftPart(UriPartial.Path), UriKind.Absolute);

    /// <summary>Gets the extension of the path of a URI.</summary>
    /// <param name="uri">The URI.</param>
    /// <returns>The extension with its dot, or an empty string.</returns>
    internal static string GetUriExtension(Uri uri) => Path.GetExtension(uri.GetComponents(UriComponents.Path, UriFormat.Unescaped));

    /// <summary>Checks whether an extension is one WPF reads fonts from.</summary>
    /// <param name="extension">The extension with its dot, compared without regard to case.</param>
    /// <param name="isComposite">Whether the extension is that of composite font files.</param>
    /// <returns>Whether WPF reads files with the extension.</returns>
    internal static bool IsSupportedFontExtension(string extension, out bool isComposite)
    {
        isComposite = string.Equals(extension, CompositeExtension, StringComparison.OrdinalIgnoreCase);
        if (isComposite)
        {
            return true;
        }

        for (var i = 0; i < FontExtensions.Length; i++)
        {
            if (string.Equals(extension, FontExtensions[i], StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>Gets the key under which a source is read: the path of a file, or the absolute URI of any other source.</summary>
    /// <param name="source">The source.</param>
    /// <returns>The key.</returns>
    internal static string GetKey(FontSourceEntry source) => source.Uri.IsFile ? source.Uri.LocalPath : source.Uri.AbsoluteUri;

    /// <summary>Reads the bytes of a font source that is not a file: a part of a package, an application resource or a web resource.</summary>
    /// <param name="source">The absolute, fragment-free location.</param>
    /// <returns>The bytes.</returns>
    internal static byte[] ReadBytes(Uri source)
    {
        using var stream = new OpenTypeFontSource(source, Array.MaxLength).OpenRead();
        return OpenTypeFontSource.ReadBoundedBytes(stream, Array.MaxLength);
    }

    /// <summary>Reads the sources of a location into a collection of fonts.</summary>
    /// <param name="sources">The sources.</param>
    /// <returns>The collection; a source whose bytes cannot be read, or that is not a font, contributes no font.</returns>
    internal static SystemFontCatalog CreateCatalog(List<FontSourceEntry> sources)
    {
        var keys = new List<string>(sources.Count);
        var images = new Dictionary<string, byte[]>(StringComparer.Ordinal);
        for (var i = 0; i < sources.Count; i++)
        {
            var source = sources[i];
            var key = GetKey(source);
            if (!source.Uri.IsFile)
            {
                if (!TryReadBytes(source.Uri, out var bytes))
                {
                    continue;
                }

                images[key] = bytes;
            }

            keys.Add(key);
        }

        return SystemFontCatalog.FromSources(keys, images);
    }

    /// <summary>Lists the supported files of a directory of the file system, or the file a location names.</summary>
    /// <param name="location">The absolute file location.</param>
    /// <returns>The supported files in ordinal order.</returns>
    private static List<FontSourceEntry> GetDirectoryFiles(Uri location)
    {
        var localPath = location.LocalPath;
        var files = Path.EndsInDirectorySeparator(localPath) ? Directory.GetFiles(localPath) : [localPath];
        Array.Sort(files, StringComparer.Ordinal);
        var result = new List<FontSourceEntry>(files.Length);
        for (var i = 0; i < files.Length; i++)
        {
            if (IsSupportedFontExtension(Path.GetExtension(files[i]), out var isComposite))
            {
                result.Add(new(new(files[i], UriKind.Absolute), isComposite));
            }
        }

        return result;
    }

    /// <summary>Lists the fonts of a folder of an application: the content files and the generated resources of one assembly.</summary>
    /// <param name="location">The absolute pack URI of the application package.</param>
    /// <returns>The sources of the folder; empty when the assembly has no resources there.</returns>
    private static List<FontSourceEntry> GetApplicationEntries(Uri location)
    {
        var path = location.GetComponents(UriComponents.Path, UriFormat.UriEscaped);
        var assembly = GetAssembly(path, out var partName);
        var result = new List<FontSourceEntry>();
        if (assembly is null)
        {
            return result;
        }

        var map = BuildFolderMap(assembly);
        if (map.TryGetValue(partName, out var names))
        {
            for (var i = 0; i < names.Count; i++)
            {
                _ = IsSupportedFontExtension(Path.GetExtension(names[i]), out var isComposite);
                result.Add(new(new(location, names[i]), isComposite));
            }
        }

        return result;
    }

    /// <summary>Finds the assembly an application part belongs to and the part name within it.</summary>
    /// <param name="path">The escaped path of the part without its leading slash.</param>
    /// <param name="partName">The part name: the path after the component segment, or the whole path.</param>
    /// <returns>The referenced assembly when the first segment ends with the component marker, otherwise the resource assembly of the application; null when there is none.</returns>
    private static ReflectionAssembly? GetAssembly(string path, out string partName)
    {
        partName = path;
        var end = path.IndexOf('/');
        if (end <= 0 || !path.AsSpan(0, end).EndsWith(ComponentSuffix, StringComparison.OrdinalIgnoreCase))
        {
            return BaseUriHelper.ResourceAssembly;
        }

        partName = path[(end + 1)..];
        return ApplicationComponentAssembly.Resolve(path[..end]);
    }

    /// <summary>Maps each folder of an assembly's content files and resources to the font file names directly in it.</summary>
    /// <param name="assembly">The assembly.</param>
    /// <returns>The map, keyed by the folder path with a trailing slash, or by an empty string for the root.</returns>
    private static Dictionary<string, List<string>> BuildFolderMap(ReflectionAssembly assembly)
    {
        var map = new Dictionary<string, List<string>>(StringComparer.OrdinalIgnoreCase);
        foreach (var attribute in assembly.GetCustomAttributes<AssemblyAssociatedContentFileAttribute>())
        {
            AddToFolderMap(map, attribute.RelativeContentFilePath);
        }

        var assemblyName = assembly.GetName().Name;
        if (assemblyName is null)
        {
            return map;
        }

        var neutral = assembly.GetCustomAttribute<NeutralResourcesLanguageAttribute>() is { } attributeValue
            ? CultureInfo.GetCultureInfo(attributeValue.CultureName)
            : CultureInfo.InvariantCulture;
        AddResourceNames(map, assembly, $"{assemblyName}.g", neutral);
        AddResourceNames(map, assembly, $"{assemblyName}.unlocalizable.g", CultureInfo.InvariantCulture);
        return map;
    }

    /// <summary>Adds the names of a resource set to a folder map.</summary>
    /// <param name="map">The folder map.</param>
    /// <param name="assembly">The assembly.</param>
    /// <param name="baseName">The base name of the resource set.</param>
    /// <param name="culture">The culture of the set that holds every resource name.</param>
    private static void AddResourceNames(Dictionary<string, List<string>> map, ReflectionAssembly assembly, string baseName, CultureInfo culture)
    {
        try
        {
            using var set = new ResourceManager(baseName, assembly).GetResourceSet(culture, createIfNotExists: true, tryParents: false);
            if (set is null)
            {
                return;
            }

            IDictionaryEnumerator enumerator = set.GetEnumerator();
            while (enumerator.MoveNext())
            {
                if (enumerator.Key is string name)
                {
                    AddToFolderMap(map, name);
                }
            }
        }
        catch (MissingManifestResourceException)
        {
            // The assembly has no resources of this kind.
        }
        catch (MissingSatelliteAssemblyException)
        {
            // The neutral resources are in a satellite assembly that is not deployed.
        }
    }

    /// <summary>Adds a font resource to the list of its folder.</summary>
    /// <param name="map">The folder map.</param>
    /// <param name="resourceFullName">The resource path with forward slashes.</param>
    private static void AddToFolderMap(Dictionary<string, List<string>> map, string resourceFullName)
    {
        var lastSlash = resourceFullName.LastIndexOf('/');
        var folder = lastSlash < 0 ? string.Empty : resourceFullName[..(lastSlash + 1)];
        var fileName = resourceFullName[(lastSlash + 1)..];
        if (!IsSupportedFontExtension(Path.GetExtension(fileName), out _))
        {
            return;
        }

        ref var names = ref CollectionsMarshal.GetValueRefOrAddDefault(map, folder, out _);
        names ??= [with(1)];

        for (var i = 0; i < names.Count; i++)
        {
            if (string.Equals(names[i], fileName, StringComparison.OrdinalIgnoreCase))
            {
                return;
            }
        }

        names.Add(fileName);
    }

    /// <summary>Reads the bytes of a font source that is not a file, treating a source that cannot be read as not present.</summary>
    /// <param name="source">The absolute location.</param>
    /// <param name="bytes">The bytes when they could be read.</param>
    /// <returns>Whether the bytes could be read.</returns>
    private static bool TryReadBytes(Uri source, out byte[] bytes)
    {
        try
        {
            bytes = ReadBytes(source);
            return true;
        }
        catch (Exception ex) when (ex is IOException or InvalidDataException or InvalidOperationException or NotSupportedException or FileFormatException)
        {
            bytes = [];
            return false;
        }
    }

    /// <summary>A font source: its absolute location and whether it is a composite font.</summary>
    /// <param name="Uri">The absolute location without query and fragment.</param>
    /// <param name="IsComposite">Whether the source is a composite font file.</param>
    internal readonly record struct FontSourceEntry(Uri Uri, bool IsComposite);
}
