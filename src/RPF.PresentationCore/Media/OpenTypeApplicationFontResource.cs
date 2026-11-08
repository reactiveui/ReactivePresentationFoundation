// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using System.IO.Packaging;
using System.Reflection;
using System.Resources;
using System.Windows.Resources;
using ReflectionAssembly = System.Reflection.Assembly;

namespace System.Windows.Media;

/// <summary>Opens a bounded subset of entry-assembly application font resources.</summary>
internal static class OpenTypeApplicationFontResource
{
    /// <summary>Opens a simple content file or generated resource from the entry assembly.</summary>
    /// <param name="sourceUri">The application package part URI.</param>
    /// <returns>The caller-owned resource stream.</returns>
    internal static Stream Open(Uri sourceUri) => OpenCore(sourceUri, font: true);

    /// <summary>Opens a simple entry-assembly application image or color profile resource.</summary>
    /// <param name="sourceUri">The application package part URI.</param>
    /// <returns>The caller-owned resource stream.</returns>
    internal static Stream OpenImageOrProfile(Uri sourceUri) => OpenCore(sourceUri, font: false);

    /// <summary>Reports whether a pack URI addresses the application package.</summary>
    /// <param name="sourceUri">The pack URI.</param>
    /// <returns>Whether its package is the application package.</returns>
    internal static bool IsApplicationUri(Uri sourceUri) =>
        string.Equals(PackUriHelper.GetPackageUri(sourceUri).GetComponents(UriComponents.AbsoluteUri, UriFormat.UriEscaped), "application:///", StringComparison.OrdinalIgnoreCase);

    /// <summary>Opens a supported entry-assembly application resource.</summary>
    /// <param name="sourceUri">The application package part URI.</param>
    /// <param name="font">Whether to preserve font-specific missing-resource behavior.</param>
    /// <returns>The caller-owned resource stream.</returns>
    private static Stream OpenCore(Uri sourceUri, bool font)
    {
        var resourceName = GetResourceName(sourceUri);
        var assembly = ReflectionAssembly.GetEntryAssembly()
            ?? throw new FileNotFoundException("The application resource assembly is unavailable.", sourceUri.AbsoluteUri);
        var contentPath = FindContentFile(assembly, resourceName);
        if (contentPath is not null)
        {
            return File.OpenRead(Path.Combine(GetApplicationDirectory(assembly), contentPath));
        }

        var assemblyName = assembly.GetName().Name
            ?? throw new FileNotFoundException("The application resource assembly has no name.", sourceUri.AbsoluteUri);
        var stream = TryOpen(assembly, $"{assemblyName}.g", resourceName, CultureInfo.CurrentUICulture)
            ?? TryOpen(assembly, $"{assemblyName}.unlocalizable.g", resourceName, CultureInfo.InvariantCulture);
        if (stream is not null)
        {
            return stream;
        }

        if (font)
        {
            throw new FileNotFoundException("The application font resource was not found.", sourceUri.AbsoluteUri);
        }

        throw new IOException($"Cannot locate resource '{resourceName}'.");
    }

    /// <summary>Normalizes a supported entry-assembly application part name.</summary>
    /// <param name="sourceUri">The application package part URI.</param>
    /// <returns>The normalized resource name.</returns>
    private static string GetResourceName(Uri sourceUri)
    {
        var packageUri = PackUriHelper.GetPackageUri(sourceUri);
        if (!string.Equals(packageUri.GetComponents(UriComponents.AbsoluteUri, UriFormat.UriEscaped), "application:///", StringComparison.OrdinalIgnoreCase)
            || PackUriHelper.GetPartUri(sourceUri) is not { } part)
        {
            throw new FileNotFoundException("The font package is not registered in PackageStore.", sourceUri.AbsoluteUri);
        }

        var path = part.OriginalString;
        if (path.Length < 2 || path[0] != '/' || OpenTypeFontResourcePath.HasUnsupportedEscape(path) || path.Contains(';'))
        {
            throw new NotSupportedException("Only simple entry-assembly application font resources are currently supported.");
        }

        return path[1..].ToLowerInvariant();
    }

    /// <summary>Finds a content file, which takes precedence over generated resources in WPF.</summary>
    /// <param name="assembly">The entry assembly.</param>
    /// <param name="resourceName">The normalized resource path.</param>
    /// <returns>The matching content path, or null when the resource is not a content file.</returns>
    private static string? FindContentFile(ReflectionAssembly assembly, string resourceName)
    {
        foreach (var attribute in assembly.GetCustomAttributes<AssemblyAssociatedContentFileAttribute>())
        {
            if (string.Equals(attribute.RelativeContentFilePath, resourceName, StringComparison.OrdinalIgnoreCase))
            {
                return attribute.RelativeContentFilePath;
            }
        }

        return null;
    }

    /// <summary>Finds the directory containing the entry assembly or single-file executable.</summary>
    /// <param name="assembly">The entry assembly.</param>
    /// <returns>The application directory.</returns>
    [UnconditionalSuppressMessage(
        "SingleFile",
        "IL3000",
        Justification = "WPF resolves content beside the entry assembly; single-file builds use the application base directory when Location is empty.")]
    private static string GetApplicationDirectory(ReflectionAssembly assembly)
    {
        var location = assembly.Location;
        return string.IsNullOrEmpty(location) ? AppContext.BaseDirectory : Path.GetDirectoryName(location) ?? AppContext.BaseDirectory;
    }

    /// <summary>Attempts to open a named stream from one generated resource set.</summary>
    /// <param name="assembly">The entry assembly.</param>
    /// <param name="baseName">The resource manager base name.</param>
    /// <param name="resourceName">The normalized resource path.</param>
    /// <param name="culture">The requested resource culture.</param>
    /// <returns>The resource stream, or null when the resource set is missing.</returns>
    private static UnmanagedMemoryStream? TryOpen(ReflectionAssembly assembly, string baseName, string resourceName, CultureInfo culture)
    {
        try
        {
            return new ResourceManager(baseName, assembly).GetStream(resourceName, culture);
        }
        catch (MissingManifestResourceException)
        {
            return null;
        }
        catch (MissingSatelliteAssemblyException)
        {
            return null;
        }
    }
}
