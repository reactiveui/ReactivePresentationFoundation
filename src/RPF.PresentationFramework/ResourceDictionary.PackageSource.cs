// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf commit 4726a1a94599e1c2aa090f5326e2ca930f016c7d, ResourceDictionary.cs.
// Licensed to the .NET Foundation under one or more agreements under the MIT license.
using System.IO;
using System.IO.Packaging;
using System.Windows.Documents;
using System.Windows.Markup;
using System.Windows.Navigation;
using System.Xaml;
using System.Xml;
using MS.Internal;

namespace System.Windows;

/// <summary>Loads package and local file dictionaries created by a restrictive XAML writer.</summary>
/// <remarks>
/// Source conversion uses generic restrictive XAML rather than XPS schema validation. Active source cycles
/// are rejected explicitly instead of reproducing WPF's process-terminating recursion on read-only packages.
/// </remarks>
public partial class ResourceDictionary
{
    /// <summary>The XPS dictionary media type.</summary>
    private static readonly ContentType DictionaryMimeType = new("application/vnd.ms-package.xps-resourcedictionary+xml");

    /// <summary>The generic XAML media type accepted by WPF's dictionary converter.</summary>
    private static readonly ContentType XamlMimeType = new("application/xaml+xml");

    /// <summary>The fixed payload media types routed through WPF's generic XAML converter.</summary>
    private static readonly ContentType[] FixedPayloadMimeTypes =
    [
        new("application/vnd.ms-package.xps-fixedpage+xml"),
        new("application/vnd.ms-package.xps-fixeddocument+xml"),
        new("application/vnd.ms-package.xps-fixeddocumentsequence+xml"),
    ];

    /// <summary>Loads generic XAML through the restrictive reader without XPS schema preprocessing.</summary>
    /// <param name="part">The caller-owned package part.</param>
    /// <param name="source">The resolved pack URI.</param>
    /// <returns>The materialized root object.</returns>
    private static object? LoadRestrictiveSource(PackagePart part, Uri source)
    {
        try
        {
            using Stream stream = part.GetStream(FileMode.Open, FileAccess.Read);
            using XmlReader xml = XmlReader.Create(stream);
            XamlXmlReaderSettings settings = new()
            {
                BaseUri = source,
                ProvideLineInfo = true,
                IgnoreUidsOnPropertyElements = true,
            };
            using XamlXmlReader nodes = new(xml, Markup.XamlReader.GetWpfSchemaContext(), settings);
            using System.Xaml.XamlReader restricted = RestrictiveXamlNodeReader.Create(nodes);
            return WpfXamlLoader.Load(restricted, source, true);
        }
        catch (Exception exception) when (!PresentationXamlErrors.IsCritical(exception) && PresentationXamlErrors.ShouldRewrap(exception, source))
        {
            Markup.XamlParseException wrapped = PresentationXamlErrors.Wrap(exception, null!, source);
            wrapped.BaseUri ??= source;
            throw wrapped;
        }
    }

    /// <summary>Checks the MIME types whose WPF converters produce XAML objects.</summary>
    /// <param name="contentType">The package part's declared content type.</param>
    /// <returns>Whether a supported generic XAML converter applies.</returns>
    private static bool HasXamlSourceConverter(string contentType)
    {
        ContentType actual = new(contentType);
        if (DictionaryMimeType.AreTypeAndSubTypeEqual(actual, true) || XamlMimeType.AreTypeAndSubTypeEqual(actual, true))
        {
            return true;
        }

        foreach (ContentType type in FixedPayloadMimeTypes)
        {
            if (type.AreTypeAndSubTypeEqual(actual, true))
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>Preserves WPF's eager mutation ordering before resolving a restrictive source.</summary>
    /// <param name="source">The nonempty URI already recorded by the Source setter.</param>
    private void LoadPackageSource(Uri source)
    {
        Clear();
        Uri baseUri = _baseUri ?? BaseUriHelper.BaseUri;
        if (!baseUri.IsAbsoluteUri)
        {
            baseUri = new(BaseUriHelper.BaseUri, baseUri);
        }

        Uri resolved = source.IsAbsoluteUri ? source : new(baseUri, source);
        XpsLoadingContext.EnforcePackageRelativeUri(_baseUri, resolved);
        using SourceChainLease chain = EnterSourceChain(resolved);
        object? result;
        if (resolved.IsFile)
        {
            result = XpsLooseFileMaterializer.Load(
                resolved,
                static () => null,
                static () => throw new InvalidOperationException("Navigation to BAML outside of the application is not supported."));
        }
        else
        {
            if (!resolved.Scheme.Equals(PackUriHelper.UriSchemePack, StringComparison.OrdinalIgnoreCase))
            {
                throw new NotSupportedException("Restrictive dictionary sources support only local .xaml files and registered package-backed XAML parts.");
            }

            Uri packageUri = PackUriHelper.GetPackageUri(resolved);
            Package package = PackageStore.GetPackage(packageUri) ?? throw new NotSupportedException("Restrictive dictionary sources require an open package registered in PackageStore.");
            Uri partUri = PackUriHelper.GetPartUri(resolved) ?? throw new NotSupportedException("Restrictive dictionary sources require a package part URI.");
            PackagePart part = package.GetPart(partUri);
            result = HasXamlSourceConverter(part.ContentType) ? LoadRestrictiveSource(part, resolved) : null;
        }

        if (result is not ResourceDictionary loaded)
        {
            throw new InvalidOperationException($"ResourceDictionary LoadFrom operation failed with URI '{source}'.");
        }

        AdoptPackageSource(loaded);
    }

    /// <summary>Adopts the generic XML dictionary's entries and merged scopes after successful loading.</summary>
    /// <param name="loaded">The loaded restrictive dictionary.</param>
    private void AdoptPackageSource(ResourceDictionary loaded)
    {
        SharedStorage sourceStorage;
        ResourceDictionaryCollection? sourceMerged;
        lock (loaded._gate)
        {
            sourceStorage = loaded._storage;
            sourceMerged = loaded._mergedDictionariesCreated ? loaded._mergedDictionaries : null;
        }

        sourceMerged?.PreserveSourceOwner();
        bool publish;
        lock (_gate)
        {
            Volatile.Write(ref _storage, sourceStorage);
            _mergedDictionaries = sourceMerged ?? new(_gate);
            _mergedDictionariesCreated = sourceMerged is not null;
            publish = _gate.RecordMutation();
        }

        PublishMutation(publish, this);
    }
}
