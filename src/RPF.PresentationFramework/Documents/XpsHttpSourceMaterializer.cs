// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.IO;
using System.Net;
using MS.Internal;

namespace System.Windows.Documents;

/// <summary>Opens HTTP sources and loads loose document XAML through the shared restrictive parser.</summary>
/// <remarks>
/// Responses are streamed while the owning response remains alive. Requests carry the user agent, cookies and default
/// credentials that <see cref="XpsWebRequestHelper"/> prepares.
/// </remarks>
internal static class XpsHttpSourceMaterializer
{
    /// <summary>The generic plain-text media type.</summary>
    private static readonly ContentType PlainTextMimeType = new("text/plain");

    /// <summary>The generic binary media type.</summary>
    private static readonly ContentType BinaryMimeType = new("application/octet-stream");

    /// <summary>The loader that a response selects.</summary>
    private enum SourceKind
    {
        /// <summary>No loader handles the response.</summary>
        Unsupported,

        /// <summary>The XAML loader handles the response.</summary>
        Xaml,

        /// <summary>The compiled markup loader handles the response.</summary>
        Baml,
    }

    /// <summary>Determines whether the URI uses the supported HTTP transports.</summary>
    /// <param name="source">The resolved source URI.</param>
    /// <returns>Whether HTTP or HTTPS is used.</returns>
    internal static bool IsHttpSource(Uri source) =>
        source.Scheme.Equals(Uri.UriSchemeHttp, StringComparison.OrdinalIgnoreCase) ||
        source.Scheme.Equals(Uri.UriSchemeHttps, StringComparison.OrdinalIgnoreCase);

    /// <summary>Fetches and parses a loose source while retaining the original base URI.</summary>
    /// <param name="source">The original absolute source URI.</param>
    /// <param name="unsupportedMimeType">The caller's WPF unsupported-stream failure.</param>
    /// <param name="isPageContent">Whether the serviced WPF PageContent XAML failure policy applies.</param>
    /// <returns>The parsed root object.</returns>
    internal static object? Load(Uri source, Func<object?> unsupportedMimeType, bool isPageContent = false)
    {
        using WebResponse response = OpenResponse(source);
        SourceKind kind = Classify(new(response.ContentType), Path.GetExtension(response.ResponseUri.AbsolutePath));
        if (kind == SourceKind.Unsupported)
        {
            return unsupportedMimeType();
        }

        using Stream stream = response.GetResponseStream();
        return kind == SourceKind.Baml ? XpsSourceStreamLoader.LoadBaml(stream, source, null) : XpsLooseFileMaterializer.LoadStream(stream, source, isPageContent: isPageContent);
    }

    /// <summary>Opens an owned response while preserving WPF's concrete HTTP protocol failures.</summary>
    /// <param name="source">The original absolute HTTP or HTTPS source URI.</param>
    /// <returns>The response that the caller must dispose after consuming its stream.</returns>
    internal static WebResponse OpenResponse(Uri source) => XpsWebRequestHelper.GetResponse(XpsWebRequestHelper.CreateRequest(source));

    /// <summary>Selects the loader for a response as WPF does: by its content type, and by the extension of the final URI when the type is missing or generic.</summary>
    /// <param name="contentType">The content type of the response.</param>
    /// <param name="extension">The extension of the final response URI.</param>
    /// <returns>The kind of loader.</returns>
    private static SourceKind Classify(ContentType contentType, string extension)
    {
        bool isEmpty = contentType.OriginalString.Length == 0;
        bool useExtension = isEmpty ||
            PlainTextMimeType.AreTypeAndSubTypeEqual(contentType, true) ||
            BinaryMimeType.AreTypeAndSubTypeEqual(contentType, true);

        // WPF maps the extension to a type only for a missing type, or for the generic types when the extension is .xaml; .baml needs the missing type.
        if (XpsSourceStreamLoader.CanLoadBaml &&
            (XpsSourceStreamLoader.IsBamlMimeType(contentType) || (isEmpty && extension.Equals(".baml", StringComparison.OrdinalIgnoreCase))))
        {
            return SourceKind.Baml;
        }

        return XpsSourceStreamLoader.IsXamlMimeType(contentType) || (useExtension && extension.Equals(".xaml", StringComparison.OrdinalIgnoreCase))
            ? SourceKind.Xaml
            : SourceKind.Unsupported;
    }
}
