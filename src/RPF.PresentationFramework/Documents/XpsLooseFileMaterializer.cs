// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf commit 4726a1a94599e1c2aa090f5326e2ca930f016c7d, XPSS0ValidatingLoader.cs and WpfWebRequestHelper.cs.
// File failure wrapping follows dotnet/runtime v10.0.13 FileWebRequest.cs and FileWebResponse.cs.
// Licensed to the .NET Foundation under one or more agreements under the MIT license.
using System.IO;
using System.Net;
using System.Runtime.CompilerServices;
using System.Windows.Markup;
using System.Xaml;
using System.Xml;
using NodeReader = System.Xaml.XamlReader;

namespace System.Windows.Documents;

/// <summary>Materializes filesystem loose XAML with restrictive node filtering and no XPS schema assumptions.</summary>
/// <remarks>
/// File URIs can access filesystem-supported UNC shares. HTTP, BAML and non-XAML file extensions
/// are unsupported. Dictionary sources retain restrictive loading.
/// </remarks>
internal static class XpsLooseFileMaterializer
{
    /// <summary>The local stream buffer used by the pinned runtime file-response implementation.</summary>
    private const int FileBufferSize = 8192;

    /// <summary>Loads a local .xaml file while retaining its original URI as the object base.</summary>
    /// <param name="source">The resolved absolute file URI.</param>
    /// <returns>The root object produced by the restrictive writer.</returns>
    internal static object? Load(Uri source)
    {
        Uri requestUri = new(source.GetLeftPart(UriPartial.Path));
        using Stream stream = OpenLocalFile(requestUri);
        if (!Path.GetExtension(requestUri.LocalPath).Equals(".xaml", StringComparison.OrdinalIgnoreCase))
        {
            throw new NotSupportedException("Loose document sources support only local .xaml files.");
        }

        try
        {
            ParserContext context = new() { BaseUri = source };
            using XmlReader xml = XmlReader.Create(stream, null, context);
            XamlXmlReaderSettings settings = new()
            {
                BaseUri = source,
                ProvideLineInfo = true,
                IgnoreUidsOnPropertyElements = true,
            };
            using XamlXmlReader nodes = new(xml, Markup.XamlReader.GetWpfSchemaContext(), settings);
            using NodeReader restricted = RestrictiveXamlNodeReader.Create(nodes);
            RuntimeHelpers.RunClassConstructor(typeof(Application).TypeHandle);
            return WpfXamlLoader.Load(restricted, source, true);
        }
        catch (Exception exception) when (!PresentationXamlErrors.IsCritical(exception) && PresentationXamlErrors.ShouldRewrap(exception, source))
        {
            Markup.XamlParseException wrapped = PresentationXamlErrors.Wrap(exception, null!, source);
            wrapped.BaseUri ??= source;
            throw wrapped;
        }
    }

    /// <summary>Preserves the runtime file web-response error chain without obsolete request APIs.</summary>
    /// <param name="source">The file URI stripped of genuine query and fragment components.</param>
    /// <returns>The owned read stream.</returns>
    private static FileStream OpenLocalFile(Uri source)
    {
        try
        {
            return new(source.LocalPath, FileMode.Open, FileAccess.Read, FileShare.Read, FileBufferSize, FileOptions.None);
        }
        catch (Exception exception)
        {
            WebException responseError = new(exception.Message, exception, WebExceptionStatus.ConnectFailure, null);
            throw new WebException(responseError.Message, responseError);
        }
    }
}
