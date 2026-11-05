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

/// <summary>Loads package and local file dictionaries with their originating reader policy.</summary>
/// <remarks>
/// Source conversion uses generic XAML rather than XPS schema validation. Active source cycles
/// are rejected explicitly instead of reproducing WPF's process-terminating recursion on read-only packages.
/// </remarks>
public partial class ResourceDictionary
{
    /// <summary>The XPS dictionary media type.</summary>
    private static readonly ContentType DictionaryMimeType = new("application/vnd.ms-package.xps-resourcedictionary+xml");

    /// <summary>The generic XAML media type accepted by WPF's dictionary converter.</summary>
    private static readonly ContentType XamlMimeType = new("application/xaml+xml");

    /// <summary>The BAML media type recognized by WPF's dictionary converter.</summary>
    private static readonly ContentType BamlMimeType = new("application/baml+xml");

    /// <summary>The unspecified text MIME type whose file extension supplies WPF's converter.</summary>
    private static readonly ContentType PlainTextMimeType = new("text/plain");

    /// <summary>The unspecified binary MIME type whose file extension supplies WPF's converter.</summary>
    private static readonly ContentType BinaryMimeType = new("application/octet-stream");

    /// <summary>The fixed payload media types routed through WPF's generic XAML converter.</summary>
    private static readonly ContentType[] FixedPayloadMimeTypes =
    [
        new("application/vnd.ms-package.xps-fixedpage+xml"),
        new("application/vnd.ms-package.xps-fixeddocument+xml"),
        new("application/vnd.ms-package.xps-fixeddocumentsequence+xml"),
    ];

    /// <summary>Loads generic XAML with the caller's reader policy without XPS schema preprocessing.</summary>
    /// <param name="part">The caller-owned package part.</param>
    /// <param name="source">The resolved pack URI.</param>
    /// <param name="isUnsafe">Whether restrictive nodes and dictionary provenance are required.</param>
    /// <returns>The materialized root object.</returns>
    private static object? LoadXamlSource(PackagePart part, Uri source, bool isUnsafe)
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
            if (!isUnsafe)
            {
                return WpfXamlLoader.Load(nodes, source);
            }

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

    /// <summary>Applies WPF's extension fallback for package responses with an undetermined MIME type.</summary>
    /// <param name="contentType">The package response's declared content type.</param>
    /// <param name="partUri">The package part whose extension supplies the fallback.</param>
    /// <returns>Whether an undetermined response identifies a loose XAML payload.</returns>
    private static bool HasXamlExtensionFallback(string contentType, Uri partUri)
    {
        ContentType actual = new(contentType);
        return (actual.AreTypeAndSubTypeEqual(PlainTextMimeType, true) ||
                actual.AreTypeAndSubTypeEqual(BinaryMimeType, true)) &&
            Path.GetExtension(partUri.OriginalString).Equals(".xaml", StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>Preserves WPF's eager mutation ordering before resolving a file or package source.</summary>
    /// <param name="source">The nonempty URI already recorded by the Source setter.</param>
    private void LoadPackageSource(Uri source)
    {
        Clear();
        Uri resolved = ResolveSourceUri(source);
        XpsLoadingContext.EnforcePackageRelativeUri(_baseUri, resolved);
        using SourceChainLease chain = EnterSourceChain(resolved);
        object? result = resolved.IsFile
            ? XpsLooseFileMaterializer.Load(
                resolved,
                static () => null,
                static () => throw new InvalidOperationException("Navigation to BAML outside of the application is not supported."),
                IsUnsafe,
                requireDictionaryConverter: true)
            : LoadRegisteredPackageSource(resolved);

        if (result is not ResourceDictionary loaded)
        {
            throw new InvalidOperationException($"ResourceDictionary LoadFrom operation failed with URI '{source}'.");
        }

        AdoptPackageSource(loaded);
    }

    /// <summary>Resolves URI-backed sources without changing the receiver's base URI.</summary>
    /// <param name="source">The source selected for loading.</param>
    /// <returns>The absolute source URI.</returns>
    private Uri ResolveSourceUri(Uri source)
    {
        Uri baseUri = _baseUri ?? BaseUriHelper.BaseUri;
        if (!baseUri.IsAbsoluteUri)
        {
            baseUri = new(BaseUriHelper.BaseUri, baseUri);
        }

        return source.IsAbsoluteUri ? source : new(baseUri, source);
    }

    /// <summary>Preserves compiled extension behavior while enforcing active XPS package boundaries.</summary>
    /// <param name="source">The exact URI registered by the caller.</param>
    private void EnforceCompiledSourceBoundary(Uri source)
    {
        if (!XpsLoadingContext.IsActive && !XpsLoadingContext.IsXpsPackageContext(_baseUri))
        {
            return;
        }

        XpsLoadingContext.EnforcePackageRelativeUri(_baseUri, ResolveSourceUri(source));
    }

    /// <summary>Converts a registered package response using its MIME type and the dictionary's reader policy.</summary>
    /// <param name="resolved">The absolute source URI after package-boundary enforcement.</param>
    /// <returns>The materialized root, or null when no XAML converter applies.</returns>
    private object? LoadRegisteredPackageSource(Uri resolved)
    {
        if (!resolved.Scheme.Equals(PackUriHelper.UriSchemePack, StringComparison.OrdinalIgnoreCase))
        {
            throw new NotSupportedException("Dictionary sources support only local .xaml files and registered package-backed XAML parts.");
        }

        Uri packageUri = PackUriHelper.GetPackageUri(resolved);
        Uri partUri = PackUriHelper.GetPartUri(resolved) ?? throw new NotSupportedException("Dictionary sources require a package part URI.");
        Package? package = PackageStore.GetPackage(packageUri);
        if (package is null && !IsUnsafe && packageUri.Scheme.Equals("application", StringComparison.OrdinalIgnoreCase))
        {
            throw new IOException($"Cannot locate resource '{partUri.OriginalString.TrimStart('/').ToLowerInvariant()}'.");
        }

        if (package is null)
        {
            throw new NotSupportedException("Dictionary sources require an open package registered in PackageStore.");
        }

        return LoadRegisteredPart(package.GetPart(partUri), resolved, partUri);
    }

    /// <summary>Selects conversion using the current converter registration state.</summary>
    /// <param name="part">The selected package part.</param>
    /// <param name="resolved">The absolute source URI.</param>
    /// <param name="partUri">The part URI used for extension fallback.</param>
    /// <returns>The materialized root, or null when no converter applies.</returns>
    private object? LoadRegisteredPart(PackagePart part, Uri resolved, Uri partUri)
    {
        if (!ResourceDictionaryConverterState.IsInitialized)
        {
            using Stream stream = part.GetStream(FileMode.Open, FileAccess.Read);
            return null;
        }

        if (BamlMimeType.AreTypeAndSubTypeEqual(new(part.ContentType), true) &&
            (IsUnsafe || !PackUriHelper.GetPackageUri(resolved).Scheme.Equals("application", StringComparison.OrdinalIgnoreCase)))
        {
            using Stream stream = part.GetStream(FileMode.Open, FileAccess.Read);
            throw new InvalidOperationException("Navigation to BAML outside of the application is not supported.");
        }

        return HasXamlSourceConverter(part.ContentType) || (!IsUnsafe && HasXamlExtensionFallback(part.ContentType, partUri))
            ? LoadXamlSource(part, resolved, IsUnsafe)
            : null;
    }

    /// <summary>Adopts the generic XML dictionary's entries and merged scopes after successful loading.</summary>
    /// <param name="loaded">The loaded dictionary.</param>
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
