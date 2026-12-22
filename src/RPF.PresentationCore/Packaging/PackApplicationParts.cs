// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Navigation;

namespace System.IO.Packaging;

/// <summary>Opens the parts that the application and site-of-origin packages of pack URIs hold.</summary>
internal static class PackApplicationParts
{
    /// <summary>The marker that separates an assembly name from a resource path in a part name.</summary>
    private const string ComponentMarker = ";component/";

    /// <summary>The content type of a part whose file extension is unknown.</summary>
    private const string DefaultContentType = "application/octet-stream";

    /// <summary>The package URI of the application package.</summary>
    private static readonly Uri ApplicationPackageUri = PackUriHelper.GetPackageUri(BaseUriHelper.PackAppBaseUri);

    /// <summary>The package URI of the site-of-origin package.</summary>
    private static readonly Uri SiteOfOriginPackageUri = PackUriHelper.GetPackageUri(BaseUriHelper.SiteOfOriginBaseUri);

    /// <summary>Identifies which preloaded package serves a request.</summary>
    internal enum Location
    {
        /// <summary>The resources of the resource assembly, then the content files beside the application.</summary>
        Application,

        /// <summary>The files beside the application.</summary>
        SiteOfOrigin,
    }

    /// <summary>Finds the preloaded package that a package URI names.</summary>
    /// <param name="packageUri">The package URI.</param>
    /// <returns>The location, or null when the URI names no preloaded package.</returns>
    internal static Location? Find(Uri packageUri)
    {
        if (packageUri == ApplicationPackageUri)
        {
            return Location.Application;
        }

        return packageUri == SiteOfOriginPackageUri ? Location.SiteOfOrigin : null;
    }

    /// <summary>Opens a part of a preloaded package.</summary>
    /// <param name="location">The preloaded package.</param>
    /// <param name="partName">The name of the part.</param>
    /// <param name="stream">Receives the stream of the part.</param>
    /// <param name="contentType">Receives the content type of the part.</param>
    /// <returns>Whether the part exists.</returns>
    internal static bool TryOpen(Location location, Uri partName, out Stream stream, out string contentType)
    {
        stream = Stream.Null;
        var path = RelativePath(partName);
        contentType = ContentTypeOf(path);
        if (path.Length == 0)
        {
            return false;
        }

        if (location == Location.Application && TryOpenResource(path, out stream))
        {
            return true;
        }

        return TryOpenContentFile(path, out stream, out _);
    }

    /// <summary>Opens a site-of-origin image or profile and reports the resolved filename on failure.</summary>
    /// <param name="partName">The package part beside the application.</param>
    /// <returns>The readable file stream.</returns>
    internal static Stream OpenSiteOfOrigin(Uri partName)
    {
        if (TryOpenContentFile(RelativePath(partName), out var stream, out var fullPath))
        {
            return stream;
        }

        throw new FileNotFoundException(null, fullPath);
    }

    /// <summary>Infers a content type from a file name.</summary>
    /// <param name="path">The file name or path.</param>
    /// <returns>The content type.</returns>
    internal static string ContentTypeOf(string path) => Path.GetExtension(path).ToLowerInvariant() switch
    {
        ".xaml" => "application/xaml+xml",
        ".xml" => "text/xml",
        ".txt" => "text/plain",
        ".png" => "image/png",
        ".jpg" or ".jpeg" => "image/jpeg",
        ".gif" => "image/gif",
        ".bmp" => "image/bmp",
        _ => DefaultContentType,
    };

    /// <summary>Converts a part name into a path relative to the application, without the assembly marker.</summary>
    /// <param name="partName">The part name.</param>
    /// <returns>The relative path without a leading slash.</returns>
    private static string RelativePath(Uri partName)
    {
        var path = Uri.UnescapeDataString(partName.OriginalString);
        var marker = path.IndexOf(ComponentMarker, StringComparison.OrdinalIgnoreCase);
        if (marker >= 0)
        {
            path = path[(marker + ComponentMarker.Length)..];
        }

        return path.TrimStart('/', '\\');
    }

    /// <summary>Opens a resource that is embedded in the resource assembly.</summary>
    /// <param name="path">The relative resource path.</param>
    /// <param name="stream">Receives the stream of the resource.</param>
    /// <returns>Whether the resource exists.</returns>
    private static bool TryOpenResource(string path, out Stream stream)
    {
        stream = Stream.Null;
        var assembly = BaseUriHelper.ResourceAssembly;
        if (assembly is null)
        {
            return false;
        }

        var dotted = path.Replace('/', '.');
        foreach (var name in assembly.GetManifestResourceNames())
        {
            if (string.Equals(name, path, StringComparison.OrdinalIgnoreCase)
                || string.Equals(name, dotted, StringComparison.OrdinalIgnoreCase)
                || name.EndsWith('.' + dotted, StringComparison.OrdinalIgnoreCase))
            {
                var resource = assembly.GetManifestResourceStream(name);
                if (resource is not null)
                {
                    stream = resource;
                    return true;
                }
            }
        }

        return false;
    }

    /// <summary>Opens a file beside the application.</summary>
    /// <param name="path">The relative file path.</param>
    /// <param name="stream">Receives the stream of the file.</param>
    /// <param name="full">Receives the resolved path even when the file is missing.</param>
    /// <returns>Whether the file exists below the application directory.</returns>
    private static bool TryOpenContentFile(string path, out Stream stream, out string full)
    {
        stream = Stream.Null;
        var root = Path.TrimEndingDirectorySeparator(Path.GetFullPath(AppContext.BaseDirectory)) + Path.DirectorySeparatorChar;
        full = Path.GetFullPath(Path.Combine(root, path));
        if (!full.StartsWith(root, StringComparison.Ordinal) || !File.Exists(full))
        {
            return false;
        }

        stream = File.OpenRead(full);
        return true;
    }
}
