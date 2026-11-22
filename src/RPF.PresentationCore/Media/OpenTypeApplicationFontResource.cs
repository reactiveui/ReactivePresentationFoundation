// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using System.IO.Packaging;
using System.Reflection;
using System.Resources;
using System.Windows.Navigation;
using System.Windows.Resources;
using ReflectionAssembly = System.Reflection.Assembly;

namespace System.Windows.Media;

/// <summary>Opens a bounded subset of application resources.</summary>
internal static class OpenTypeApplicationFontResource
{
    /// <summary>Opens a simple content file or generated resource from the entry assembly.</summary>
    /// <param name="sourceUri">The application package part URI.</param>
    /// <returns>The caller-owned resource stream.</returns>
    internal static Stream Open(Uri sourceUri) => OpenCore(sourceUri, font: true);

    /// <summary>Opens a supported application image or color profile resource.</summary>
    /// <param name="sourceUri">The application package part URI.</param>
    /// <returns>The caller-owned resource stream.</returns>
    internal static Stream OpenImageOrProfile(Uri sourceUri) => OpenCore(sourceUri, font: false);

    /// <summary>Reports whether a pack URI addresses the application package.</summary>
    /// <param name="sourceUri">The pack URI.</param>
    /// <returns>Whether its package is the application package.</returns>
    internal static bool IsApplicationUri(Uri sourceUri) =>
        string.Equals(PackUriHelper.GetPackageUri(sourceUri).GetComponents(UriComponents.AbsoluteUri, UriFormat.UriEscaped), "application:///", StringComparison.OrdinalIgnoreCase);

    /// <summary>Opens a supported application resource.</summary>
    /// <param name="sourceUri">The application package part URI.</param>
    /// <param name="font">Whether to preserve font-specific missing-resource behavior.</param>
    /// <returns>The caller-owned resource stream.</returns>
    private static Stream OpenCore(Uri sourceUri, bool font)
    {
        var applicationAssembly = BaseUriHelper.ResourceAssembly;
        ReflectionAssembly? assembly = applicationAssembly;
        var resourceName = GetResourceName(sourceUri, ref assembly, font);
        if (assembly is null)
        {
            throw new FileNotFoundException("The application resource assembly is unavailable.", sourceUri.AbsoluteUri);
        }

        var contentPath = applicationAssembly is not null && IsApplicationAssembly(assembly, applicationAssembly) ? FindContentFile(assembly, resourceName) : null;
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

    /// <summary>Normalizes a supported application part name and resolves its assembly.</summary>
    /// <param name="sourceUri">The application package part URI.</param>
    /// <param name="assembly">The application assembly, replaced with the selected component assembly.</param>
    /// <param name="font">Whether font-specific URI restrictions apply.</param>
    /// <returns>The normalized resource name.</returns>
    private static string GetResourceName(Uri sourceUri, ref ReflectionAssembly? assembly, bool font)
    {
        var packageUri = PackUriHelper.GetPackageUri(sourceUri);
        if (!string.Equals(packageUri.GetComponents(UriComponents.AbsoluteUri, UriFormat.UriEscaped), "application:///", StringComparison.OrdinalIgnoreCase)
            || PackUriHelper.GetPartUri(sourceUri) is not { } part)
        {
            throw new FileNotFoundException("The font package is not registered in PackageStore.", sourceUri.AbsoluteUri);
        }

        var path = part.OriginalString;
        if (path.Length < 2 || path[0] != '/' || OpenTypeFontResourcePath.HasUnsupportedEscape(path, allowSemicolon: !font))
        {
            throw new NotSupportedException("Only simple entry-assembly application font resources are currently supported.");
        }

        if ((font && path.Contains(';')) || HasComponentPrefix(path))
        {
            path = GetComponentPath(path, ref assembly, font);
        }

        return path[1..].ToLowerInvariant();
    }

    /// <summary>Recognizes the component marker only in the first path segment.</summary>
    /// <param name="path">The escaped part path.</param>
    /// <returns>Whether the first segment names a component assembly.</returns>
    private static bool HasComponentPrefix(string path)
    {
        int slash = path.IndexOf('/', 1);
        return slash >= 0 && path.AsSpan(1, slash - 1).EndsWith(";component", StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>Strips a component prefix and selects its assembly for image and profile resources.</summary>
    /// <param name="path">The escaped application part path.</param>
    /// <param name="assembly">The selected assembly.</param>
    /// <param name="font">Whether font-specific URI restrictions apply.</param>
    /// <returns>The path within the component assembly.</returns>
    private static string GetComponentPath(string path, ref ReflectionAssembly? assembly, bool font)
    {
        const string Suffix = ";component";
        int slash = path.IndexOf('/', 1);
        if (font || slash < 0 || !path.AsSpan(1, slash - 1).EndsWith(Suffix, StringComparison.OrdinalIgnoreCase))
        {
            throw new NotSupportedException("The application component resource URI is not supported.");
        }

        assembly = ApplicationComponentAssembly.Resolve(path[1..slash]);
        return path[slash..];
    }

    /// <summary>Finds a content file, which takes precedence over generated resources in WPF.</summary>
    /// <param name="assembly">The application assembly.</param>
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

    /// <summary>Recognizes the application assembly when the same file was loaded in another context.</summary>
    /// <param name="assembly">The component assembly.</param>
    /// <param name="applicationAssembly">The application resource assembly.</param>
    /// <returns>Whether both refer to the application assembly file and identity.</returns>
    private static bool IsApplicationAssembly(ReflectionAssembly assembly, ReflectionAssembly applicationAssembly)
    {
        if (ReferenceEquals(assembly, applicationAssembly))
        {
            return true;
        }

        var location = GetAssemblyLocation(assembly);
        var entryLocation = GetAssemblyLocation(applicationAssembly);
        var comparison = OperatingSystem.IsWindows() ? StringComparison.OrdinalIgnoreCase : StringComparison.Ordinal;
        return location.Length != 0 && entryLocation.Length != 0 &&
            string.Equals(assembly.FullName, applicationAssembly.FullName, StringComparison.Ordinal) &&
            string.Equals(location, entryLocation, comparison);
    }

    /// <summary>Finds the directory containing the entry assembly or single-file executable.</summary>
    /// <param name="assembly">The entry assembly.</param>
    /// <returns>The application directory.</returns>
    private static string GetApplicationDirectory(ReflectionAssembly assembly)
    {
        var location = GetAssemblyLocation(assembly);
        return string.IsNullOrEmpty(location) ? AppContext.BaseDirectory : Path.GetDirectoryName(location) ?? AppContext.BaseDirectory;
    }

    /// <summary>Gets an assembly's physical path, if the deployment has one.</summary>
    /// <param name="assembly">The assembly to inspect.</param>
    /// <returns>The path, or an empty string in a single-file deployment.</returns>
    [UnconditionalSuppressMessage(
        "SingleFile",
        "IL3000",
        Justification = "WPF resolves content beside the entry assembly; single-file builds use the application base directory when Location is empty.")]
    private static string GetAssemblyLocation(ReflectionAssembly assembly) => assembly.Location;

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
