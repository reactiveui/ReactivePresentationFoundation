// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationFramework/MS/Internal/AppModel/ResourceContainer.cs and ResourcePart.cs.
using System.Globalization;
using System.IO;
using System.IO.Packaging;
using System.Reflection;
using System.Resources;
using System.Windows.Media;
using System.Windows.Navigation;
using MS.Internal;

namespace System.Windows.Documents;

/// <summary>Opens and loads the resources that a <c>pack://application:,,,/Assembly;component/Path</c> source names.</summary>
internal static class XpsApplicationResource
{
    /// <summary>The extension of compiled markup.</summary>
    private const string BamlExtension = ".baml";

    /// <summary>The extension of loose XAML.</summary>
    private const string XamlExtension = ".xaml";

    /// <summary>The marker that ends the assembly segment of a component resource path.</summary>
    private const string ComponentSuffix = ";component";

    /// <summary>The authority of application pack URIs.</summary>
    private const string ApplicationPackage = "application:///";

    /// <summary>The content type of compiled markup.</summary>
    private const string BamlContentType = "application/baml+xml";

    /// <summary>The content type of loose XAML.</summary>
    private const string XamlContentType = "application/xaml+xml";

    /// <summary>The content type of a resource that has no known type.</summary>
    private const string OctetContentType = "application/octet-stream";

    /// <summary>Checks whether a source names a resource of the application.</summary>
    /// <param name="source">The absolute source URI.</param>
    /// <returns>Whether the source is a pack URI of the application package.</returns>
    internal static bool IsApplicationSource(Uri source) =>
        source.IsAbsoluteUri && string.Equals(source.Scheme, PackUriHelper.UriSchemePack, StringComparison.OrdinalIgnoreCase)
        && string.Equals(PackUriHelper.GetPackageUri(source).GetComponents(UriComponents.AbsoluteUri, UriFormat.UriEscaped), ApplicationPackage, StringComparison.OrdinalIgnoreCase);

    /// <summary>Opens an application resource and loads its root with the loader that its content type selects.</summary>
    /// <param name="source">The pack URI of the resource.</param>
    /// <param name="unsupportedMimeType">The caller's failure for a resource that no loader handles.</param>
    /// <param name="isPageContent">Whether the PageContent XAML failure policy applies.</param>
    /// <returns>The root object.</returns>
    /// <exception cref="IOException">The resource does not exist.</exception>
    internal static object? Load(Uri source, Func<object?> unsupportedMimeType, bool isPageContent)
    {
        var resource = Open(source);
        using (resource.Stream)
        {
            return XpsSourceStreamLoader.Load(resource.Stream, resource.ContentType, source, resource.Assembly, unsupportedMimeType, isPageContent);
        }
    }

    /// <summary>Opens an application resource. A request for a XAML resource finds its compiled form first, and a request for a compiled form fails, as in WPF.</summary>
    /// <param name="source">The pack URI of the resource.</param>
    /// <returns>The stream, its content type and the assembly that holds it.</returns>
    /// <exception cref="IOException">The resource does not exist.</exception>
    internal static OpenedResource Open(Uri source)
    {
        var part = PackUriHelper.GetPartUri(source) ?? throw new IOException($"Cannot locate resource '{source}'.");
        var path = Uri.UnescapeDataString(part.OriginalString);
        var assembly = BaseUriHelper.ResourceAssembly;
        var name = path.TrimStart('/');
        var slash = name.IndexOf('/', StringComparison.Ordinal);
        if (slash > 0 && name.AsSpan(0, slash).EndsWith(ComponentSuffix, StringComparison.OrdinalIgnoreCase))
        {
            assembly = ApplicationComponentAssembly.Resolve(name[..slash]);
            name = name[(slash + 1)..];
        }

        if (assembly is null)
        {
            throw new IOException("The application has no entry assembly, so its resources cannot be located.");
        }

        name = name.ToLowerInvariant();
        var extension = Path.GetExtension(name);
        if (extension.Equals(BamlExtension, StringComparison.Ordinal))
        {
            throw new IOException($"Cannot locate resource '{name}'.");
        }

        if (extension.Equals(XamlExtension, StringComparison.Ordinal))
        {
            var compiled = Path.ChangeExtension(name, BamlExtension);
            if (OpenResource(assembly, compiled) is { } baml)
            {
                return new(baml, new(BamlContentType), assembly);
            }
        }

        var stream = OpenResource(assembly, name) ?? throw new IOException($"Cannot locate resource '{name}'.");
        return new(stream, new(GetContentType(extension)), assembly);
    }

    /// <summary>Maps the extension of a resource to the content type that WPF assigns it.</summary>
    /// <param name="extension">The lower case extension with its dot.</param>
    /// <returns>The content type text.</returns>
    private static string GetContentType(string extension) => extension switch
    {
        XamlExtension => XamlContentType,
        BamlExtension => BamlContentType,
        _ => OctetContentType,
    };

    /// <summary>Opens a stream from the generated resource set of an assembly.</summary>
    /// <param name="assembly">The assembly that holds the resource.</param>
    /// <param name="name">The lower case resource name.</param>
    /// <returns>The stream, or null when the resource set or the resource does not exist.</returns>
    private static UnmanagedMemoryStream? OpenResource(Assembly assembly, string name)
    {
        var assemblyName = assembly.GetName().Name;
        return TryOpen(assembly, $"{assemblyName}.g", name, CultureInfo.CurrentUICulture)
            ?? TryOpen(assembly, $"{assemblyName}.unlocalizable.g", name, CultureInfo.InvariantCulture);
    }

    /// <summary>Opens a named stream from one resource set.</summary>
    /// <param name="assembly">The assembly that holds the set.</param>
    /// <param name="baseName">The base name of the resource set.</param>
    /// <param name="name">The lower case resource name.</param>
    /// <param name="culture">The culture to look the resource up for.</param>
    /// <returns>The stream, or null when the set or the resource is missing.</returns>
    private static UnmanagedMemoryStream? TryOpen(Assembly assembly, string baseName, string name, CultureInfo culture)
    {
        try
        {
            return new ResourceManager(baseName, assembly).GetStream(name, culture);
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

    /// <summary>An opened application resource.</summary>
    /// <param name="Stream">The readable stream.</param>
    /// <param name="ContentType">The content type of the resource.</param>
    /// <param name="Assembly">The assembly that holds the resource.</param>
    internal readonly record struct OpenedResource(Stream Stream, ContentType ContentType, Assembly Assembly);
}
