// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf commit 4726a1a94599e1c2aa090f5326e2ca930f016c7d, XPSS0ValidatingLoader.cs and PageContent.cs.
// Licensed to the .NET Foundation under one or more agreements under the MIT license.
using System.Globalization;
using System.IO;
using System.IO.Packaging;
using System.Runtime.CompilerServices;
using System.Text;
using System.Windows.Markup;
using System.Windows.Navigation;
using System.Xaml;
using System.Xml;
using MS.Internal;
using NodeReader = System.Xaml.XamlReader;

namespace System.Windows.Documents;

/// <summary>Materializes validated fixed payload parts from an explicitly supplied, registered package.</summary>
/// <remarks>
/// Registered package-backed PageContent and DocumentReference sources share this validation pipeline.
/// The caller owns the package and PackageStore registration for the lifetime of resource use.
/// Marked dictionaries use registered package source conversion with restrictive nodes; unknown types fail in the writer.
/// Resource declarations remain local to each strict load and package origin is restored on failures.
/// This managed implementation has not established Native AOT support.
/// </remarks>
internal static partial class XpsFixedPageMaterializer
{
    /// <summary>The namespace understood by the XML compatibility stage for resource keys.</summary>
    private const string ResourceKeyNamespace = "http://schemas.microsoft.com/xps/2005/06/resourcedictionary-key";

    /// <summary>The parsed WPF root-type diagnostic format.</summary>
    private static readonly CompositeFormat UnsupportedPageFormat = CompositeFormat.Parse(XpsValidationMessages.UnsupportedPageType);

    /// <summary>Loads one fixed-page part through validation and restrictive XAML object construction.</summary>
    /// <param name="package">The open package registered under packageUri.</param>
    /// <param name="packageUri">The absolute package location.</param>
    /// <param name="partUri">The fixed payload part location.</param>
    /// <param name="parentUri">The referring part's pack URI, or null for a top-level part.</param>
    /// <returns>The materialized fixed page, or null if no root object was produced.</returns>
    internal static FixedPage? Load(Package package, Uri packageUri, Uri partUri, Uri? parentUri)
    {
        object? result = LoadFixedPayload(package, packageUri, partUri, parentUri, "application/vnd.ms-package.xps-fixedpage+xml", true);
        return result is null or FixedPage ? (FixedPage?)result : ThrowUnsupportedPageType(result.GetType());
    }

    /// <summary>Loads one fixed-document part through the same restrictive validation pipeline.</summary>
    /// <param name="package">The registered open package.</param>
    /// <param name="packageUri">The package location.</param>
    /// <param name="partUri">The fixed-document part location.</param>
    /// <param name="parentUri">The referring part URI.</param>
    /// <returns>The root object, preserving DocumentReference's root-cast behavior.</returns>
    internal static object? LoadDocument(Package package, Uri packageUri, Uri partUri, Uri? parentUri) =>
        LoadFixedPayload(package, packageUri, partUri, parentUri, "application/vnd.ms-package.xps-fixeddocument+xml");

    /// <summary>Loads a fixed-document-sequence part without imposing a public packaging API's root-cast policy.</summary>
    /// <param name="package">The registered open package.</param>
    /// <param name="packageUri">The package location.</param>
    /// <param name="partUri">The fixed-document-sequence part location.</param>
    /// <param name="parentUri">The referring part URI.</param>
    /// <returns>The root object, as in the internal WPF validating loader.</returns>
    internal static object? LoadSequence(Package package, Uri packageUri, Uri partUri, Uri? parentUri) =>
        LoadFixedPayload(package, packageUri, partUri, parentUri, "application/vnd.ms-package.xps-fixeddocumentsequence+xml");

    /// <summary>Validates a supported fixed payload while preserving the active package origin.</summary>
    /// <param name="package">The registered open package.</param>
    /// <param name="packageUri">The package location.</param>
    /// <param name="partUri">The fixed payload location.</param>
    /// <param name="parentUri">The referring part URI.</param>
    /// <param name="contentType">The exact MIME type required by this internal entry point.</param>
    /// <param name="isPageContent">Whether the serviced WPF PageContent XAML failure policy applies.</param>
    /// <returns>The root object.</returns>
    private static object? LoadFixedPayload(Package package, Uri packageUri, Uri partUri, Uri? parentUri, string contentType, bool isPageContent = false)
    {
        ArgumentNullException.ThrowIfNull(package);
        Uri absolutePartUri = PackUriHelper.Create(packageUri, partUri);
        if (!ReferenceEquals(PackageStore.GetPackage(packageUri), package))
        {
            throw new ArgumentException("The supplied package must be registered under its package URI in PackageStore.", nameof(package));
        }

        if (parentUri is not null && !PackUriHelper.GetPackageUri(parentUri).Equals(packageUri))
        {
            throw new FileFormatException(XpsValidationMessages.OutsidePackage);
        }

        Uri? previousOrigin = XpsLoadingContext.ActivePackageUri;
        XpsLoadingContext.ActivePackageUri = packageUri;
        try
        {
            PackagePart part = package.GetPart(partUri);
            using Stream stream = part.GetStream(FileMode.Open, FileAccess.Read);
            return LoadValidatedPart(package, packageUri, partUri, absolutePartUri, part, stream, new(contentType, isPageContent));
        }
        finally
        {
            XpsLoadingContext.ActivePackageUri = previousOrigin;
        }
    }

    /// <summary>Composes XML validation with a restrictive node reader and the WPF object writer.</summary>
    /// <param name="package">The originating package.</param>
    /// <param name="packageUri">The registered package location.</param>
    /// <param name="partUri">The fixed-page part location.</param>
    /// <param name="absolutePartUri">The full pack URI used by object URI contexts.</param>
    /// <param name="part">The source package part.</param>
    /// <param name="stream">The caller-owned source stream.</param>
    /// <param name="options">The expected content type and PageContent failure policy.</param>
    /// <returns>The materialized root object.</returns>
    [SuppressMessage("Design", "SST2401", Justification =
        "Serviced WPF PageContent returns null for an outer NullReferenceException from its restrictive XAML loader unless the compatibility switch opts out.")]
    private static object? LoadValidatedPart(Package package, Uri packageUri, Uri partUri, Uri absolutePartUri, PackagePart part, Stream stream, LoadOptions options)
    {
        XmlReader? source = null;
        XmlReader? compatibility = null;
        XmlReader? schema = null;
        XmlReader? validated = null;
        object? result;
        try
        {
            XpsPartPolicy policy = XpsPartPolicy.Create(part.ContentType);
            ContentType expected = new(options.ContentType);
            if (!expected.AreTypeAndSubTypeEqual(new(part.ContentType)))
            {
                throw new FileFormatException(XpsValidationMessages.UnsupportedMimeType);
            }

            XpsFixedPayloadRelationshipValidator.Validate(package, packageUri, partUri, part.ContentType);
            XpsRequiredResourceSet? resources = policy.HasRequiredResources ? XpsRequiredResourceSet.Create(package, packageUri, partUri) : null;
            XpsUriReferenceValidator references = XpsUriReferenceValidator.Create(policy, resources);
            source = XpsXmlSourceReader.CreateSource(stream);
            compatibility = XmlCompatibilityReader.CreateCompatibleReader(source, [policy.RootNamespace, ResourceKeyNamespace]);
            schema = XmlReader.Create(compatibility, policy.CreateSchemaSettings());
            validated = XpsRootUriReader.Create(schema, policy, packageUri, partUri, references);
            result = MaterializeXml(validated, absolutePartUri);
        }
        catch (Exception exception) when (options.IsPageContent && exception is NullReferenceException && !NavigationTypeRestrictionSwitch.OptOutOfNavigationTypeRestrictiveXamlBlock)
        {
            // Serviced WPF guards only the PageContent validating loader; acquiring and disposing
            // its caller-owned package stream and validating the loaded root remain outside the guard.
            return null;
        }
        finally
        {
            // The source reader owns the package stream. Keep all reader disposal outside the guard,
            // preserving reverse-order cleanup even when an inner reader's Dispose throws.
            using XmlReader? sourceToDispose = source;
            using XmlReader? compatibilityToDispose = compatibility;
            using XmlReader? schemaToDispose = schema;
            using XmlReader? validatedToDispose = validated;
        }

        if (result is DependencyObject dependencyObject)
        {
            dependencyObject.SetValue(BaseUriHelper.BaseUriProperty, absolutePartUri);
        }

        return result;
    }

    /// <summary>Enters WPF's restrictive XAML loading boundary, including XML-to-node reader creation.</summary>
    /// <param name="validated">The composed validating XML reader.</param>
    /// <param name="absolutePartUri">The source pack URI for values and diagnostics.</param>
    /// <returns>The root object produced by the WPF writer.</returns>
    private static object? MaterializeXml(XmlReader validated, Uri absolutePartUri)
    {
        try
        {
            XamlXmlReaderSettings settings = new()
            {
                BaseUri = absolutePartUri,
                ProvideLineInfo = true,
                IgnoreUidsOnPropertyElements = true,
            };
            using XamlXmlReader nodes = new(validated, System.Windows.Markup.XamlReader.GetWpfSchemaContext(), settings);
            using NodeReader restricted = RestrictiveXamlNodeReader.Create(nodes);
            RuntimeHelpers.RunClassConstructor(typeof(Application).TypeHandle);
            return WpfXamlLoader.Load(restricted, absolutePartUri, true);
        }
        catch (Exception exception) when (!PresentationXamlErrors.IsCritical(exception) && PresentationXamlErrors.ShouldRewrap(exception, absolutePartUri))
        {
            System.Windows.Markup.XamlParseException wrapped = PresentationXamlErrors.Wrap(exception, null!, absolutePartUri);
            wrapped.BaseUri ??= absolutePartUri;
            throw wrapped;
        }
    }

    /// <summary>Preserves WPF PageContent's exact exception type for an unexpected loaded root.</summary>
    /// <param name="resultType">The unexpected root object's type.</param>
    /// <returns>Never returns.</returns>
    [DoesNotReturn]
    [SuppressMessage("Design", "CA2201", Justification = "Pinned WPF PageContent._LoadPageImpl throws ApplicationException for an unexpected root type.")]
    [SuppressMessage("Design", "SST2409", Justification = "Pinned WPF PageContent._LoadPageImpl throws ApplicationException for an unexpected root type.")]
    private static FixedPage? ThrowUnsupportedPageType(Type resultType) =>
        throw new ApplicationException(string.Format(CultureInfo.CurrentCulture, UnsupportedPageFormat, resultType));

    /// <summary>Specifies the content type and exception policy for a fixed-payload load.</summary>
    /// <param name="ContentType">The expected content type.</param>
    /// <param name="IsPageContent">Whether the PageContent exception policy applies.</param>
    private readonly record struct LoadOptions(string ContentType, bool IsPageContent);
}
