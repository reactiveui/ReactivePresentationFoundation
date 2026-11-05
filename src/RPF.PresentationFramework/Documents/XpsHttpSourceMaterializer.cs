// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.IO;
using System.Net;
using MS.Internal;

namespace System.Windows.Documents;

/// <summary>Opens HTTP sources and loads loose document XAML through the shared restrictive parser.</summary>
/// <remarks>
/// Responses are streamed while the owning response remains alive. WPF's request cookies,
/// user agent and zone-based default credentials are not yet implemented.
/// </remarks>
internal static class XpsHttpSourceMaterializer
{
    /// <summary>The generic XAML media type.</summary>
    private static readonly ContentType XamlMimeType = new("application/xaml+xml");

    /// <summary>The generic plain-text media type.</summary>
    private static readonly ContentType PlainTextMimeType = new("text/plain");

    /// <summary>The generic binary media type.</summary>
    private static readonly ContentType BinaryMimeType = new("application/octet-stream");

    /// <summary>The fixed-payload media types WPF also routes to its XAML loader.</summary>
    private static readonly ContentType[] FixedPayloadMimeTypes =
    [
        new("application/vnd.ms-package.xps-fixedpage+xml"),
        new("application/vnd.ms-package.xps-fixeddocument+xml"),
        new("application/vnd.ms-package.xps-fixeddocumentsequence+xml"),
    ];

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
        ContentType contentType = new(response.ContentType);
        bool useExtension = contentType.OriginalString.Length == 0 ||
            PlainTextMimeType.AreTypeAndSubTypeEqual(contentType, true) ||
            BinaryMimeType.AreTypeAndSubTypeEqual(contentType, true);
        if (!HasXamlConverter(contentType) &&
            (!useExtension || !Path.GetExtension(response.ResponseUri.AbsolutePath).Equals(".xaml", StringComparison.OrdinalIgnoreCase)))
        {
            return unsupportedMimeType();
        }

        using Stream stream = response.GetResponseStream();
        return XpsLooseFileMaterializer.LoadStream(stream, source, isPageContent: isPageContent);
    }

    /// <summary>Opens an owned response while preserving WPF's concrete HTTP protocol failures.</summary>
    /// <param name="source">The original absolute HTTP or HTTPS source URI.</param>
    /// <returns>The response that the caller must dispose after consuming its stream.</returns>
    [SuppressMessage("Style", "SST1426", Justification = "SYSLIB0014 is a compiler diagnostic and cannot be suppressed by SuppressMessage; WPF requires the concrete HttpWebResponse.")]
    internal static WebResponse OpenResponse(Uri source)
    {
#pragma warning disable SYSLIB0014 // WPF requires WebRequest's concrete HttpWebResponse on protocol errors.
        WebRequest request = WebRequest.Create(source);
#pragma warning restore SYSLIB0014
        return request.GetResponse();
    }

    /// <summary>Checks WPF's exact XAML and fixed-payload media types without parameters.</summary>
    /// <param name="contentType">The response media type.</param>
    /// <returns>Whether the response selects the XAML loader.</returns>
    private static bool HasXamlConverter(ContentType contentType)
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
}
