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

/// <summary>Materializes filesystem loose XAML with the caller's trusted reader policy and no XPS schema assumptions.</summary>
/// <remarks>
/// File URIs can access filesystem-supported UNC shares. BAML is unsupported.
/// Document sources retain restrictive loading; dictionary sources supply their reader policy.
/// </remarks>
internal static class XpsLooseFileMaterializer
{
    /// <summary>The local stream buffer used by the pinned runtime file-response implementation.</summary>
    private const int FileBufferSize = 8192;

    /// <summary>Loads a local .xaml file while retaining its original URI as the object base.</summary>
    /// <param name="source">The resolved absolute file URI.</param>
    /// <param name="unsupportedMimeType">The document or page loader's unsupported-stream failure, when supplied.</param>
    /// <param name="unsupportedBaml">The dictionary loader's external BAML rejection, when supplied.</param>
    /// <param name="isUnsafe">Whether the caller requires restrictive nodes and dictionary provenance.</param>
    /// <param name="requireDictionaryConverter">Whether dictionary converter registration is required.</param>
    /// <param name="isPageContent">Whether the serviced WPF PageContent XAML failure policy applies.</param>
    /// <returns>The root object produced by the selected writer.</returns>
    internal static object? Load(
        Uri source,
        Func<object?>? unsupportedMimeType = null,
        Func<object?>? unsupportedBaml = null,
        bool isUnsafe = true,
        bool requireDictionaryConverter = false,
        bool isPageContent = false)
    {
        Uri requestUri = new(source.GetLeftPart(UriPartial.Path));
        using Stream stream = OpenLocalFile(requestUri);
        if (requireDictionaryConverter && !ResourceDictionaryConverterState.IsInitialized)
        {
            return null;
        }

        string extension = Path.GetExtension(requestUri.LocalPath);
        if (extension.Equals(".baml", StringComparison.OrdinalIgnoreCase) && unsupportedBaml is null && XpsSourceStreamLoader.CanLoadBaml)
        {
            return XpsSourceStreamLoader.LoadBaml(stream, source, null);
        }

        if (!extension.Equals(".xaml", StringComparison.OrdinalIgnoreCase))
        {
            // Dictionary sources reject BAML here; a document or page loads it only when a root loader is installed.
            Func<object?>? unsupported = extension.Equals(".baml", StringComparison.OrdinalIgnoreCase) ? unsupportedBaml : unsupportedMimeType;
            if (unsupported is not null)
            {
                return unsupported();
            }

            throw new NotSupportedException("Loose document sources support only local .xaml files.");
        }

        return LoadStream(stream, source, isUnsafe, isPageContent);
    }

    /// <summary>Parses an owned-by-caller loose XAML stream using its original source URI.</summary>
    /// <param name="stream">The readable XAML stream.</param>
    /// <param name="source">The original source URI, including its query and fragment.</param>
    /// <param name="isUnsafe">Whether restrictive node loading is required.</param>
    /// <param name="isPageContent">Whether the serviced WPF PageContent XAML failure policy applies.</param>
    /// <returns>The parsed root object.</returns>
    [SuppressMessage("Design", "SST2401", Justification =
        "Serviced WPF PageContent returns null for an outer NullReferenceException from its restrictive XAML loader unless the compatibility switch opts out.")]
    internal static object? LoadStream(Stream stream, Uri source, bool isUnsafe = true, bool isPageContent = false)
    {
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
            RuntimeHelpers.RunClassConstructor(typeof(Application).TypeHandle);
            if (!isUnsafe)
            {
                return WpfXamlLoader.Load(nodes, source);
            }

            using NodeReader restricted = RestrictiveXamlNodeReader.Create(nodes);
            return WpfXamlLoader.Load(restricted, source, true);
        }
        catch (Exception exception) when (!PresentationXamlErrors.IsCritical(exception) && PresentationXamlErrors.ShouldRewrap(exception, source))
        {
            Markup.XamlParseException wrapped = PresentationXamlErrors.Wrap(exception, null!, source);
            wrapped.BaseUri ??= source;
            throw wrapped;
        }
        catch (Exception exception) when (isPageContent && exception is NullReferenceException && !NavigationTypeRestrictionSwitch.OptOutOfNavigationTypeRestrictiveXamlBlock)
        {
            // Serviced WPF guards only the PageContent XAML loader, after request and MIME selection.
            // Wrapped failures and the caller-owned response/stream disposal remain outside this policy.
            return null;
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
