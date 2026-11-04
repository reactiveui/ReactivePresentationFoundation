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
/// External resource dictionary loading is explicitly unsupported; unknown types fail in the writer.
/// This managed implementation has not established Native AOT support.
/// </remarks>
internal static class XpsFixedPageMaterializer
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
        object? result = LoadFixedPayload(package, packageUri, partUri, parentUri, "application/vnd.ms-package.xps-fixedpage+xml");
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
    /// <returns>The root object.</returns>
    private static object? LoadFixedPayload(Package package, Uri packageUri, Uri partUri, Uri? parentUri, string contentType)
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
            XpsPartPolicy policy = XpsPartPolicy.Create(part.ContentType);
            ContentType expected = new(contentType);
            if (!expected.AreTypeAndSubTypeEqual(new(part.ContentType)))
            {
                throw new FileFormatException(XpsValidationMessages.UnsupportedMimeType);
            }

            XpsFixedPayloadRelationshipValidator.Validate(package, packageUri, partUri, part.ContentType);
            return LoadValidatedPart(package, packageUri, partUri, absolutePartUri, part, policy);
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
    /// <param name="policy">The fixed payload schema policy.</param>
    /// <returns>The materialized root object.</returns>
    private static object? LoadValidatedPart(Package package, Uri packageUri, Uri partUri, Uri absolutePartUri, PackagePart part, XpsPartPolicy policy)
    {
        XpsRequiredResourceSet? resources = policy.HasRequiredResources ? XpsRequiredResourceSet.Create(package, packageUri, partUri) : null;
        XpsUriReferenceValidator references = XpsUriReferenceValidator.Create(policy, resources);
        using Stream stream = part.GetStream(FileMode.Open, FileAccess.Read);
        using XmlReader source = XpsXmlSourceReader.CreateSource(stream);
        using XmlReader compatibility = XmlCompatibilityReader.CreateCompatibleReader(source, [policy.RootNamespace, ResourceKeyNamespace]);
        using XmlReader schema = XmlReader.Create(compatibility, policy.CreateSchemaSettings());
        using XmlReader validated = XpsRootUriReader.Create(schema, policy, packageUri, partUri, references);
        object? result = MaterializeXml(validated, absolutePartUri);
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
            using ResourceSourceGuard guarded = new(restricted);
            RuntimeHelpers.RunClassConstructor(typeof(Application).TypeHandle);
            return WpfXamlLoader.Load(guarded, absolutePartUri);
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

    /// <summary>Rejects Source assignments that would invoke the compiled dictionary source registry.</summary>
    /// <param name="reader">The owned restrictive node stream.</param>
    private sealed class ResourceSourceGuard(NodeReader reader) : NodeReader, IXamlLineInfo
    {
        /// <inheritdoc/>
        public override XamlNodeType NodeType => reader.NodeType;

        /// <inheritdoc/>
        public override bool IsEof => reader.IsEof;

        /// <inheritdoc/>
        public override NamespaceDeclaration Namespace => reader.Namespace;

        /// <inheritdoc/>
        public override XamlType Type => reader.Type;

        /// <inheritdoc/>
        public override object Value => reader.Value;

        /// <inheritdoc/>
        public override XamlMember Member => reader.Member;

        /// <inheritdoc/>
        public override XamlSchemaContext SchemaContext => reader.SchemaContext;

        /// <inheritdoc/>
        public bool HasLineInfo => (reader as IXamlLineInfo)?.HasLineInfo ?? false;

        /// <inheritdoc/>
        public int LineNumber => (reader as IXamlLineInfo)?.LineNumber ?? 0;

        /// <inheritdoc/>
        public int LinePosition => (reader as IXamlLineInfo)?.LinePosition ?? 0;

        /// <inheritdoc/>
        public override bool Read()
        {
            bool result = reader.Read();
            if (result && NodeType == XamlNodeType.StartMember && Member.Name == nameof(ResourceDictionary.Source) &&
                Member.DeclaringType?.UnderlyingType == typeof(ResourceDictionary))
            {
                throw new NotSupportedException("XPS resource dictionary Source loading is not implemented.");
            }

            return result;
        }

        /// <inheritdoc/>
        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                reader.Close();
            }

            base.Dispose(disposing);
        }
    }
}
