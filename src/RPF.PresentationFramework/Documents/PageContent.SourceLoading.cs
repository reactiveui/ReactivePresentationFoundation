// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf commit 4726a1a94599e1c2aa090f5326e2ca930f016c7d, PageContent.cs and BindUriHelper.cs.
// Licensed to the .NET Foundation under one or more agreements under the MIT license.
using System.Collections;
using System.IO.Packaging;
using System.Text;
using System.Windows.Markup;
using System.Windows.Navigation;
using MS.Internal;

namespace System.Windows.Documents;

/// <summary>Loads registered fixed-page parts or restrictive loose file and HTTP XAML while preserving inline precedence.</summary>
public sealed partial class PageContent
{
    /// <summary>The supported fixed-page part media type.</summary>
    private static readonly ContentType FixedPageMimeType = new("application/vnd.ms-package.xps-fixedpage+xml");

    /// <summary>The parsed WPF unexpected-page-root diagnostic.</summary>
    private static readonly CompositeFormat UnsupportedPageFormat = CompositeFormat.Parse(XpsValidationMessages.UnsupportedPageType);

    /// <summary>Checks inline or weakly cached page ownership without loading a source.</summary>
    /// <param name="pageVisual">The candidate fixed-page visual.</param>
    /// <returns>Whether the page is the inline child or current weak cache target.</returns>
    internal bool IsOwnerOf(FixedPage pageVisual)
    {
        ArgumentNullException.ThrowIfNull(pageVisual);

        if (ReferenceEquals(_child, pageVisual))
        {
            return true;
        }

        if (_pageReference is null)
        {
            return false;
        }

        _ = _pageReference.TryGetTarget(out FixedPage? loaded);
        return ReferenceEquals(loaded, pageVisual);
    }

    /// <summary>Rejects transports for which no validated package source path exists.</summary>
    /// <param name = "source">The absolute source URI.</param>
    private static void EnsureSupportedTransport(Uri source)
    {
        if (source.IsAbsoluteUri && source.Scheme.Equals(PackUriHelper.UriSchemePack, StringComparison.OrdinalIgnoreCase))
        {
            return;
        }

        throw new NotSupportedException("PageContent.Source supports registered package-backed fixed-page parts, .xaml file sources and HTTP(S) XAML sources.");
    }

    /// <summary>Loads a registered fixed-page part after enforcing the caller's package context.</summary>
    /// <param name = "baseUri">The referring element's captured base URI.</param>
    /// <param name = "source">The resolved absolute source URI.</param>
    /// <returns>The validated fixed page.</returns>
    private static FixedPage? LoadExternalPage(Uri? baseUri, Uri source)
    {
        XpsLoadingContext.EnforcePackageRelativeUri(baseUri, source);
        if (XpsApplicationResource.IsApplicationSource(source) || source.IsFile || XpsHttpSourceMaterializer.IsHttpSource(source))
        {
            object? result = LoadNonPackageSource(source);
            return result is null or FixedPage ? (FixedPage?)result : ThrowUnsupportedPageType(result.GetType());
        }

        EnsureSupportedTransport(source);
        Uri packageUri = PackUriHelper.GetPackageUri(source);
        Package package = PackageStore.GetPackage(packageUri) ?? throw new NotSupportedException("PageContent.Source requires an open package registered in PackageStore.");
        Uri partUri = PackUriHelper.GetPartUri(source) ?? throw new NotSupportedException("PageContent.Source requires a package part URI.");
        PackagePart part = package.GetPart(partUri);
        return FixedPageMimeType.AreTypeAndSubTypeEqual(new(part.ContentType))
            ? XpsFixedPageMaterializer.Load(package, packageUri, partUri, baseUri)
            : ThrowUnsupportedPageMimeType();
    }

    /// <summary>Loads the root of an application resource, a loose file or an HTTP source.</summary>
    /// <param name="source">The absolute source URI.</param>
    /// <returns>The root object.</returns>
    private static object? LoadNonPackageSource(Uri source)
    {
        if (XpsApplicationResource.IsApplicationSource(source))
        {
            return XpsApplicationResource.Load(source, ThrowUnsupportedPageMimeType, isPageContent: true);
        }

        return source.IsFile
            ? XpsLooseFileMaterializer.Load(source, ThrowUnsupportedPageMimeType, isPageContent: true)
            : XpsHttpSourceMaterializer.Load(source, ThrowUnsupportedPageMimeType, isPageContent: true);
    }

    /// <summary>Preserves WPF's public PageContent unsupported-content-type exception.</summary>
    /// <returns>Never returns.</returns>
    [DoesNotReturn]
    [SuppressMessage("Design", "CA2201", Justification = "Pinned WPF PageContent._LoadPageImpl throws ApplicationException for unsupported stream MIME types.")]
    [SuppressMessage("Design", "SST2409", Justification = "Pinned WPF PageContent._LoadPageImpl throws ApplicationException for unsupported stream MIME types.")]
    private static FixedPage? ThrowUnsupportedPageMimeType() => throw new ApplicationException(XpsValidationMessages.UnsupportedPageMimeType);

    /// <summary>Preserves WPF's root-type exception outside the loose XAML parser boundary.</summary>
    /// <param name="resultType">The unexpected root type.</param>
    /// <returns>Never returns.</returns>
    [DoesNotReturn]
    [SuppressMessage("Design", "CA2201", Justification = "Pinned WPF PageContent._LoadPageImpl throws ApplicationException for an unexpected root type.")]
    [SuppressMessage("Design", "SST2409", Justification = "Pinned WPF PageContent._LoadPageImpl throws ApplicationException for an unexpected root type.")]
    private static FixedPage? ThrowUnsupportedPageType(Type resultType) =>
        throw new ApplicationException(string.Format(Globalization.CultureInfo.CurrentCulture, UnsupportedPageFormat, resultType));

    /// <summary>Returns the current weakly cached page without opening its source.</summary>
    /// <returns>The live cached page, or null.</returns>
    private FixedPage? GetLoadedPage() => _pageReference is { } reference && reference.TryGetTarget(out FixedPage? page) ? page : null;

    /// <summary>Exposes an inline child or live source-loaded page without triggering a load.</summary>
    /// <returns>The logical child enumerator.</returns>
    private IEnumerator GetLogicalChildren()
    {
        FixedPage? page = _child ?? GetLoadedPage();
        FixedPage[] children = page is null ? [] : [page];
        return children.GetEnumerator();
    }

    /// <summary>Loads the inline child or resolved package source and records its weak identity.</summary>
    /// <returns>The page, or null when no child or source exists.</returns>
    private FixedPage? LoadPage()
    {
        FixedPage? page = _child;
        if (page is null && ResolveSourceUri() is { } source)
        {
            page = LoadExternalPage(((IUriContext)this).BaseUri, source);
        }

        if (page is not null)
        {
            AddLogicalChild(page);
            _pageReference = new(page);
        }
        else
        {
            _pageReference = null;
        }

        return page;
    }

    /// <summary>Resolves a source through the currently implemented no-navigation URI context.</summary>
    /// <returns>The absolute source URI, or null when Source is unset.</returns>
    private Uri? ResolveSourceUri()
    {
        Uri? source = Source;
        if (source?.IsAbsoluteUri != false)
        {
            return source;
        }

        Uri? baseUri = source.OriginalString.StartsWith('#') ? null : ((IUriContext)this).BaseUri;
        if (baseUri is null)
        {
            return new(BaseUriHelper.BaseUri, source);
        }

        return new(baseUri.IsAbsoluteUri ? baseUri : new(BaseUriHelper.BaseUri, baseUri), source);
    }
}
