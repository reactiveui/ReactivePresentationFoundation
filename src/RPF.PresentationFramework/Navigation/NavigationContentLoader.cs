// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationFramework/MS/Internal/AppModel/MimeObjectFactory.cs and AppModelKnownContentFactory.cs.
using System.Collections;
using System.IO.Packaging;
using System.Net;
using System.Reflection;
using System.Resources;
using System.Windows.Controls;
using System.Windows.Markup;
using RPF.Presentation;

namespace System.Windows.Navigation;

/// <summary>Turns a resolved navigation destination into content: compiled roots, resource and content streams, XAML, compiled XAML and web documents.</summary>
internal static class NavigationContentLoader
{
    /// <summary>The content type of XAML.</summary>
    private const string XamlMime = "application/xaml+xml";

    /// <summary>The content type of compiled XAML.</summary>
    private const string BamlMime = "application/baml+xml";

    /// <summary>The content type of HTML.</summary>
    private const string HtmlMime = "text/html";

    /// <summary>The content type of the legacy HTML name.</summary>
    private const string HtmMime = "text/htm";

    /// <summary>The content type that WPF maps to a XAML converter for fixed documents, pages and sequences.</summary>
    private const string XpsMimePrefix = "application/vnd.ms-package.xps-";

    /// <summary>The suffix of resource streams that hold compiled XAML.</summary>
    private const string GResourcesSuffix = ".g.resources";

    /// <summary>The extension of compiled XAML.</summary>
    private const string BamlExtension = ".baml";

    /// <summary>Gets the content kind of a response content type.</summary>
    /// <param name="contentType">The content type header, possibly with parameters.</param>
    /// <returns>The kind that WPF's registered converters give the type.</returns>
    internal static NavigationContentKind ClassifyContentType(string? contentType)
    {
        var mime = contentType ?? string.Empty;
        var parameters = mime.IndexOf(';', StringComparison.Ordinal);
        mime = (parameters < 0 ? mime : mime[..parameters]).Trim();
        if (mime.Equals(BamlMime, StringComparison.OrdinalIgnoreCase))
        {
            return NavigationContentKind.Baml;
        }

        if (mime.Equals(XamlMime, StringComparison.OrdinalIgnoreCase) || mime.StartsWith(XpsMimePrefix, StringComparison.OrdinalIgnoreCase))
        {
            return NavigationContentKind.Xaml;
        }

        return mime.Equals(HtmlMime, StringComparison.OrdinalIgnoreCase) || mime.Equals(HtmMime, StringComparison.OrdinalIgnoreCase)
            ? NavigationContentKind.Html
            : NavigationContentKind.Unknown;
    }

    /// <summary>Gets the content kind of a file name.</summary>
    /// <param name="path">The file name or resource path.</param>
    /// <returns>The kind that the extension maps to.</returns>
    internal static NavigationContentKind ClassifyPath(string path) => Path.GetExtension(path).ToLowerInvariant() switch
    {
        ".xaml" => NavigationContentKind.Xaml,
        BamlExtension => NavigationContentKind.Baml,
        ".htm" or ".html" => NavigationContentKind.Html,
        _ => NavigationContentKind.Unknown,
    };

    /// <summary>Loads a destination that is read locally.</summary>
    /// <param name="target">The destination.</param>
    /// <param name="sandboxExternalContent">Whether XAML outside the application is shown in a browser instead of being parsed.</param>
    /// <param name="response">The response that carries the stream of the content, or null for a compiled root.</param>
    /// <param name="length">The length of the content stream in bytes, or 0 when unknown.</param>
    /// <returns>The content.</returns>
    internal static object LoadLocal(NavigationDestination target, bool sandboxExternalContent, out WebResponse? response, out long length)
    {
        response = null;
        length = 0;
        if (target.Kind == NavigationDestinationKind.Application && CompiledRoots.TryCreate(target.AssemblyName, target.Path, out var root))
        {
            return root!;
        }

        var stream = OpenLocalStream(target, out var localPath)
            ?? throw new FileNotFoundException($"The navigation destination '{target.Resolved}' was not found.", target.Path);
        var kind = ClassifyPath(target.Path);
        length = stream.CanSeek ? stream.Length : 0;
        response = PackWebResponse.FromStream(target.Resolved, KindToContentType(kind), stream);
        return Convert(stream, kind, target, localPath, sandboxExternalContent);
    }

    /// <summary>Converts the stream of a response into content.</summary>
    /// <param name="stream">The content stream, which the conversion closes when it is read to its end.</param>
    /// <param name="kind">The kind of the content.</param>
    /// <param name="target">The destination.</param>
    /// <param name="localPath">The local file that holds the content, or null.</param>
    /// <param name="sandboxExternalContent">Whether XAML outside the application is shown in a browser instead of being parsed.</param>
    /// <returns>The content.</returns>
    internal static object Convert(Stream stream, NavigationContentKind kind, NavigationDestination target, string? localPath, bool sandboxExternalContent)
    {
        var sandbox = sandboxExternalContent && kind == NavigationContentKind.Xaml && target.Kind != NavigationDestinationKind.Application;
        return sandbox || kind == NavigationContentKind.Html ? HostInBrowser(target, localPath) : kind switch
        {
            NavigationContentKind.Xaml => XamlReader.Load(stream, new ParserContext { BaseUri = target.Resolved }),
            NavigationContentKind.Baml => LoadBaml(stream, target),
            _ => throw new InvalidOperationException($"The content of '{target.Resolved}' cannot be converted to an object."),
        };
    }

    /// <summary>Gets the content type that describes a content kind.</summary>
    /// <param name="kind">The kind.</param>
    /// <returns>The content type.</returns>
    private static string KindToContentType(NavigationContentKind kind) => kind switch
    {
        NavigationContentKind.Xaml => XamlMime,
        NavigationContentKind.Baml => BamlMime,
        NavigationContentKind.Html => HtmlMime,
        _ => "application/octet-stream",
    };

    /// <summary>Creates a web browser that shows the destination.</summary>
    /// <param name="target">The destination.</param>
    /// <param name="localPath">The local file that holds the content, or null.</param>
    /// <returns>The browser.</returns>
    private static WebBrowser HostInBrowser(NavigationDestination target, string? localPath)
    {
        var address = target.Kind switch
        {
            NavigationDestinationKind.Web or NavigationDestinationKind.File => target.Resolved,
            _ when localPath is not null => new Uri(localPath),
            _ => throw new NotSupportedException($"'{target.Resolved}' is inside the application resources and cannot be shown in a web browser."),
        };
        var browser = new WebBrowser();
        browser.Navigate(address);
        return browser;
    }

    /// <summary>Creates the root of a compiled XAML resource.</summary>
    /// <param name="stream">The compiled XAML stream.</param>
    /// <param name="target">The destination.</param>
    /// <returns>The root.</returns>
    private static object LoadBaml(Stream stream, NavigationDestination target)
    {
        if (target.Kind != NavigationDestinationKind.Application)
        {
            throw new InvalidOperationException("Compiled XAML is only supported inside the application resources.");
        }

        var loader = PresentationRuntime.ComponentLoader as ICompiledRootLoader
            ?? throw new NotSupportedException("Compiled XAML needs a root loader: set PresentationRuntime.ComponentLoader to RPF.Baml.BamlComponentLoader.");
        if (!RPF.RuntimeTypeRegistry.ReflectionFallbackEnabled)
        {
            throw CompiledMarkupSupport.ReflectionRequired("Navigating to compiled XAML");
        }

        using (stream)
        {
            return loader.LoadRoot(stream, target.Resolved, FindAssembly(target.AssemblyName));
        }
    }

    /// <summary>Opens the stream of a destination that is read locally.</summary>
    /// <param name="target">The destination.</param>
    /// <param name="localPath">The file that was opened, or null for an embedded resource.</param>
    /// <returns>The stream, or null when the destination does not exist.</returns>
    private static Stream? OpenLocalStream(NavigationDestination target, out string? localPath)
    {
        localPath = null;
        if (target.Kind == NavigationDestinationKind.File)
        {
            localPath = target.Path;
            return File.Exists(localPath) ? File.OpenRead(localPath) : null;
        }

        if (target.Kind == NavigationDestinationKind.Application && OpenEmbedded(target) is { } embedded)
        {
            return embedded;
        }

        if (target.Kind is not (NavigationDestinationKind.Application or NavigationDestinationKind.SiteOfOrigin))
        {
            throw new NotSupportedException($"Navigation to '{target.Resolved}' is not supported.");
        }

        localPath = System.IO.Path.GetFullPath(System.IO.Path.Combine(AppContext.BaseDirectory, target.Path));
        return File.Exists(localPath) ? File.OpenRead(localPath) : null;
    }

    /// <summary>Opens an embedded resource of the assembly of an application destination.</summary>
    /// <param name="target">The destination.</param>
    /// <returns>The stream, or null when the assembly holds no such resource.</returns>
    private static Stream? OpenEmbedded(NavigationDestination target)
    {
        var assembly = FindAssembly(target.AssemblyName);
        if (assembly is null)
        {
            return null;
        }

        var compiled = ClassifyPath(target.Path) == NavigationContentKind.Xaml
            ? System.IO.Path.ChangeExtension(target.Path, BamlExtension).ToLowerInvariant()
            : target.Path.ToLowerInvariant();
        foreach (var resource in assembly.GetManifestResourceNames())
        {
            if (resource.EndsWith(GResourcesSuffix, StringComparison.Ordinal) && ReadGResource(assembly, resource, compiled) is { } stream)
            {
                return stream;
            }
        }

        return assembly.GetManifestResourceStream(target.Path);
    }

    /// <summary>Reads a stream from a <c>.g.resources</c> resource.</summary>
    /// <param name="assembly">The assembly.</param>
    /// <param name="resource">The name of the resource.</param>
    /// <param name="key">The lower-case resource key.</param>
    /// <returns>The stream, or null when the resource has no such key.</returns>
    private static MemoryStream? ReadGResource(Assembly assembly, string resource, string key)
    {
        using var source = assembly.GetManifestResourceStream(resource);
        if (source is null)
        {
            return null;
        }

        using var reader = new ResourceReader(source);
        foreach (DictionaryEntry entry in reader)
        {
            if (entry.Key is string name && string.Equals(name, key, StringComparison.OrdinalIgnoreCase) && entry.Value is Stream data)
            {
                MemoryStream copy = new();
                data.CopyTo(copy);
                copy.Position = 0;
                return copy;
            }
        }

        return null;
    }

    /// <summary>Finds the assembly that a destination names.</summary>
    /// <param name="assemblyName">The simple assembly name, or null for the resource assembly.</param>
    /// <returns>The assembly, or null when it is not loaded.</returns>
    private static Assembly? FindAssembly(string? assemblyName)
    {
        if (assemblyName is null)
        {
            return BaseUriHelper.ResourceAssembly;
        }

        foreach (var assembly in AppDomain.CurrentDomain.GetAssemblies())
        {
            if (string.Equals(assembly.GetName().Name, assemblyName, StringComparison.OrdinalIgnoreCase))
            {
                return assembly;
            }
        }

        return null;
    }
}
