// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf commit 4726a1a94599e1c2aa090f5326e2ca930f016c7d, DocumentReference.cs and BindUriHelper.cs.
// Licensed to the .NET Foundation under one or more agreements under the MIT license.
using System.IO.Packaging;
using System.Windows.Markup;
using System.Windows.Navigation;
using MS.Internal;

namespace System.Windows.Documents;

/// <summary>Loads registered fixed-document parts or restrictive loose file and HTTP XAML sources.</summary>
public sealed partial class DocumentReference
{
    /// <summary>The fixed-document part MIME type.</summary>
    private static readonly ContentType FixedDocumentMimeType = new("application/vnd.ms-package.xps-fixeddocument+xml");

    /// <summary>Preserves WPF's unsupported document stream exception.</summary>
    /// <returns>Never returns.</returns>
    [DoesNotReturn]
    [SuppressMessage("Design", "CA2201", Justification = "Pinned WPF DocumentReference._LoadDocument throws ApplicationException for unsupported stream MIME types.")]
    [SuppressMessage("Design", "SST2409", Justification = "Pinned WPF DocumentReference._LoadDocument throws ApplicationException for unsupported stream MIME types.")]
    private static FixedDocument? ThrowUnsupportedDocumentMimeType() => throw new ApplicationException("DocumentReference.Source references an unrecognized type of document stream.");

    /// <summary>Loads the root of an application resource, a loose file or an HTTP source.</summary>
    /// <param name="source">The absolute source URI.</param>
    /// <returns>The root object.</returns>
    private static object? LoadNonPackageSource(Uri source)
    {
        if (XpsApplicationResource.IsApplicationSource(source))
        {
            return XpsApplicationResource.Load(source, ThrowUnsupportedDocumentMimeType, isPageContent: false);
        }

        return source.IsFile
            ? XpsLooseFileMaterializer.Load(source, ThrowUnsupportedDocumentMimeType)
            : XpsHttpSourceMaterializer.Load(source, ThrowUnsupportedDocumentMimeType);
    }

    /// <summary>Resolves and validates a fixed document from the caller-owned registered package.</summary>
    /// <returns>The loaded document, or null when Source is unset.</returns>
    private FixedDocument? LoadDocument()
    {
        Uri? source = ResolveSourceUri();
        if (source is null)
        {
            return null;
        }

        Uri? parentUri = ((IUriContext)this).BaseUri;
        XpsLoadingContext.EnforcePackageRelativeUri(parentUri, source);
        if (XpsApplicationResource.IsApplicationSource(source) || source.IsFile || XpsHttpSourceMaterializer.IsHttpSource(source))
        {
            var loaded = LoadNonPackageSource(source) as FixedDocument;
            loaded!.DocumentReference = this;
            return loaded;
        }

        if (!source.Scheme.Equals(PackUriHelper.UriSchemePack, StringComparison.OrdinalIgnoreCase))
        {
            throw new NotSupportedException("DocumentReference.Source supports registered package-backed fixed-document parts, .xaml file sources and HTTP(S) XAML sources.");
        }

        Uri packageUri = PackUriHelper.GetPackageUri(source);
        Package package = PackageStore.GetPackage(packageUri) ?? throw new NotSupportedException("DocumentReference.Source requires an open package registered in PackageStore.");
        Uri partUri = PackUriHelper.GetPartUri(source) ?? throw new NotSupportedException("DocumentReference.Source requires a package part URI.");
        PackagePart part = package.GetPart(partUri);
        if (!FixedDocumentMimeType.AreTypeAndSubTypeEqual(new(part.ContentType)))
        {
            return ThrowUnsupportedDocumentMimeType();
        }

        var document = XpsFixedPageMaterializer.LoadDocument(package, packageUri, partUri, parentUri) as FixedDocument;
        document!.DocumentReference = this;
        return document;
    }

    /// <summary>Resolves the supported no-navigation-service source URI context.</summary>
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
