// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.IO;
using System.IO.Packaging;
using System.Text;
using System.Xml;
using System.Xml.Schema;

namespace RPF.Presentation.Tests;

/// <summary>Composes XPS XML foundations without constructing any XAML objects.</summary>
public sealed class XpsXmlPipelineTests
{
    /// <summary>The fixed-page media type.</summary>
    private const string PageType = "application/vnd.ms-package.xps-fixedpage+xml";

    /// <summary>The fixed payload namespace.</summary>
    private const string FixedNamespace = "http://schemas.microsoft.com/xps/2005/06";

    /// <summary>The required-resource relationship type.</summary>
    private const string RequiredRelationship = "http://schemas.microsoft.com/xps/2005/06/required-resource";

    /// <summary>The shared internal factory method name.</summary>
    private const string CreateFactory = "Create";

    /// <summary>The fixed payload namespaces understood by this XML-only fixture.</summary>
    private static readonly string[] SupportedNamespaces = [FixedNamespace];

    /// <summary>The originating package location.</summary>
    private static readonly Uri PackageUri = new("file:///pipeline.xps");

    /// <summary>The nested fixed page part.</summary>
    private static readonly Uri PageUri = new("/Pages/page.fpage", UriKind.Relative);

    /// <summary>A resource declared by the fixture.</summary>
    private static readonly Uri FontUri = new("/Resources/font.odttf", UriKind.Relative);

    /// <summary>The production assembly containing the unwired XML foundations.</summary>
    private static readonly Assembly FrameworkAssembly = typeof(System.Windows.Markup.XamlReader).Assembly;

    /// <summary>Compatibility preprocessing precedes schema checks and URI accesses enforce resource declarations.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ComposedPipelineValidatesProcessedContentAndDeclaredFont()
    {
        using Package package = CreatePackage(true);
        const string markup = $"""
            <FixedPage xmlns="{FixedNamespace}" Width="100" Height="100" xml:lang="en-US"
                       xmlns:mc="http://schemas.openxmlformats.org/markup-compatibility/2006"
                       xmlns:u="urn:ignored" mc:Ignorable="u" mc:ProcessContent="u:wrapper">
              <u:wrapper><Glyphs FontUri="../Resources/font.odttf" FontRenderingEmSize="12" OriginX="0" OriginY="12"/></u:wrapper>
            </FixedPage>
            """;
        using XmlReader reader = CreatePipeline(package, markup);

        await Assert.That(ConsumeAttributes(reader)).IsEqualTo("FixedPage,Glyphs");
    }

    /// <summary>A matching package part does not authorize an undeclared font reference.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ComposedPipelineRejectsUndeclaredFontWhenValueIsRead()
    {
        using Package package = CreatePackage(false);
        const string markup = $"""
            <FixedPage xmlns="{FixedNamespace}" Width="100" Height="100" xml:lang="en-US">
              <Glyphs FontUri="../Resources/font.odttf" FontRenderingEmSize="12" OriginX="0" OriginY="12"/>
            </FixedPage>
            """;
        using XmlReader reader = CreatePipeline(package, markup);

        await Assert.That(() => ConsumeAttributes(reader)).Throws<FileFormatException>();
    }

    /// <summary>The root wrapper rejects unknown namespaces even when schema warnings are nonfatal.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ComposedPipelineRejectsUnsupportedRootNamespace()
    {
        using Package package = CreatePackage(true);
        using XmlReader reader = CreatePipeline(package, "<Unknown xmlns='urn:unknown'/>");

        await Assert.That(() => ConsumeAttributes(reader)).Throws<FileFormatException>();
    }

    /// <summary>The schema layer rejects malformed fixed-page dimensions before object construction.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ComposedPipelineRejectsSchemaInvalidDimensions()
    {
        using Package package = CreatePackage(true);
        using XmlReader reader = CreatePipeline(package, $"<FixedPage xmlns='{FixedNamespace}' Width='0' Height='1' xml:lang='en-US'/>");

        await Assert.That(() => ConsumeAttributes(reader)).Throws<XmlSchemaValidationException>();
    }

    /// <summary>Creates the page and an optional required-font relationship.</summary>
    /// <param name="declareFont">Whether to authorize the font through a relationship.</param>
    /// <returns>The owned package.</returns>
    private static Package CreatePackage(bool declareFont)
    {
        Package package = Package.Open(new MemoryStream(), FileMode.Create, FileAccess.ReadWrite);
        PackagePart page = package.CreatePart(PageUri, PageType);
        _ = package.CreatePart(FontUri, "application/vnd.ms-package.obfuscated-opentype");
        if (declareFont)
        {
            _ = page.CreateRelationship(FontUri, TargetMode.Internal, RequiredRelationship);
        }

        return package;
    }

    /// <summary>Composes the XML layers in WPF order with real relationship and resource policy.</summary>
    /// <param name="package">The originating package.</param>
    /// <param name="markup">The source XML bytes.</param>
    /// <returns>The owned root and URI-checking XML reader.</returns>
    private static XmlReader CreatePipeline(Package package, string markup)
    {
        _ = Invoke("System.Windows.Documents.XpsFixedPayloadRelationshipValidator", "Validate", package, PackageUri, PageUri, PageType);
        object policy = Invoke("System.Windows.Documents.XpsPartPolicy", CreateFactory, PageType)!;
        object resources = Invoke("System.Windows.Documents.XpsRequiredResourceSet", CreateFactory, package, PackageUri, PageUri)!;
        object references = Invoke("System.Windows.Documents.XpsUriReferenceValidator", CreateFactory, policy, resources)!;
        XmlReader source = (XmlReader)Invoke("System.Windows.Documents.XpsXmlSourceReader", "CreateSource", new MemoryStream(Encoding.UTF8.GetBytes(markup)))!;
        XmlReader compatibility = (XmlReader)Invoke("System.Windows.Markup.XmlCompatibilityReader", "CreateCompatibleReader", source, SupportedNamespaces)!;
        XmlReaderSettings settings = (XmlReaderSettings)policy.GetType().GetMethod("CreateSchemaSettings", BindingFlags.Instance | BindingFlags.NonPublic)!.Invoke(policy, null)!;
        XmlReader schema = XmlReader.Create(compatibility, settings);
        return (XmlReader)Invoke("System.Windows.Documents.XpsRootUriReader", CreateFactory, schema, policy, PackageUri, PageUri, references)!;
    }

    /// <summary>Reads all element attributes so the lazy URI validation layer is exercised.</summary>
    /// <param name="reader">The composed XML reader.</param>
    /// <returns>The visible element names.</returns>
    private static string ConsumeAttributes(XmlReader reader)
    {
        List<string> elements = [];
        while (reader.Read())
        {
            if (reader.NodeType != XmlNodeType.Element)
            {
                continue;
            }

            elements.Add(reader.LocalName);
            if (reader.MoveToFirstAttribute())
            {
                do
                {
                    _ = reader.Value;
                }
                while (reader.MoveToNextAttribute());
            }

            _ = reader.MoveToElement();
        }

        return string.Join(',', elements);
    }

    /// <summary>Invokes an internal static foundation method.</summary>
    /// <param name="typeName">The internal runtime type.</param>
    /// <param name="methodName">The method name.</param>
    /// <param name="arguments">The trusted method arguments.</param>
    /// <returns>The method result.</returns>
    private static object? Invoke(string typeName, string methodName, params object[] arguments) =>
        FrameworkAssembly.GetType(typeName, true)!.GetMethod(methodName, BindingFlags.Static | BindingFlags.NonPublic)!.Invoke(null, arguments);
}
