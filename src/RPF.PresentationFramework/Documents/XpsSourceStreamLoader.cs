// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationFramework/System/Windows/Documents/DocumentReference.cs and PageContent.cs.
using System.IO;
using System.Reflection;
using System.Windows.Markup;
using MS.Internal;
using RPF.Presentation;

namespace System.Windows.Documents;

/// <summary>Chooses the loader for an opened document or page stream by its content type, as <c>DocumentReference</c> and <c>PageContent</c> do in WPF.</summary>
internal static class XpsSourceStreamLoader
{
    /// <summary>The content type of compiled markup.</summary>
    private static readonly ContentType BamlMimeType = new("application/baml+xml");

    /// <summary>The content type of loose XAML.</summary>
    private static readonly ContentType XamlMimeType = new("application/xaml+xml");

    /// <summary>The fixed-payload content types that WPF routes to its XAML loader.</summary>
    private static readonly ContentType[] FixedPayloadMimeTypes =
    [
        new("application/vnd.ms-package.xps-fixedpage+xml"),
        new("application/vnd.ms-package.xps-fixeddocument+xml"),
        new("application/vnd.ms-package.xps-fixeddocumentsequence+xml"),
    ];

    /// <summary>Checks whether a content type selects the XAML loader: loose XAML and the three fixed payload types, compared without parameters.</summary>
    /// <param name="contentType">The content type of the stream.</param>
    /// <returns>Whether the XAML loader is selected.</returns>
    internal static bool IsXamlMimeType(ContentType contentType)
    {
        if (XamlMimeType.AreTypeAndSubTypeEqual(contentType))
        {
            return true;
        }

        foreach (var type in FixedPayloadMimeTypes)
        {
            if (type.AreTypeAndSubTypeEqual(contentType))
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>Checks whether a content type is the one of compiled markup.</summary>
    /// <param name="contentType">The content type of the stream.</param>
    /// <returns>Whether the stream holds BAML.</returns>
    private static bool IsBamlMimeType(ContentType contentType) => BamlMimeType.AreTypeAndSubTypeEqual(contentType);

    /// <summary>Loads the root object of a stream with the loader its content type selects.</summary>
    /// <param name="stream">The opened stream, which the caller closes.</param>
    /// <param name="contentType">The content type of the stream.</param>
    /// <param name="source">The absolute source URI, which is the base URI of the loaded root.</param>
    /// <param name="resourceAssembly">The assembly that holds a trusted application resource, or null to reject compiled markup.</param>
    /// <param name="unsupportedMimeType">The caller's failure for a content type that no loader handles.</param>
    /// <param name="isPageContent">Whether the PageContent XAML failure policy applies.</param>
    /// <returns>The root object.</returns>
    internal static object? Load(Stream stream, ContentType contentType, Uri source, Assembly? resourceAssembly, Func<object?> unsupportedMimeType, bool isPageContent)
    {
        if (IsXamlMimeType(contentType))
        {
            return XpsLooseFileMaterializer.LoadStream(stream, source, isPageContent: isPageContent);
        }

        if (!IsBamlMimeType(contentType) || resourceAssembly is null)
        {
            return unsupportedMimeType();
        }

        return LoadApplicationBaml(stream, source, resourceAssembly);
    }

    /// <summary>Loads compiled markup through the installed root loader, as <c>XamlReader.LoadBaml</c> does in WPF.</summary>
    /// <param name="stream">The compiled markup.</param>
    /// <param name="source">The absolute source URI, which becomes the base URI of the root.</param>
    /// <param name="resourceAssembly">The assembly that holds the trusted application resource.</param>
    /// <returns>The root object.</returns>
    private static object LoadApplicationBaml(Stream stream, Uri source, Assembly resourceAssembly)
    {
        var loader = PresentationRuntime.ComponentLoader as ICompiledRootLoader
            ?? throw new NotSupportedException("Compiled (BAML) document sources need a root loader: set PresentationRuntime.ComponentLoader to the BamlComponentLoader of RPF.Baml.");
        if (!RPF.RuntimeTypeRegistry.ReflectionFallbackEnabled)
        {
            throw CompiledMarkupSupport.ReflectionRequired("Loading a compiled (BAML) document source");
        }

        try
        {
            return loader.LoadRoot(stream, source, resourceAssembly);
        }
        catch (Exception exception) when (!PresentationXamlErrors.IsCritical(exception) && PresentationXamlErrors.ShouldRewrap(exception, source))
        {
            var wrapped = PresentationXamlErrors.Wrap(exception, null!, source);
            wrapped.BaseUri ??= source;
            throw wrapped;
        }
    }
}
