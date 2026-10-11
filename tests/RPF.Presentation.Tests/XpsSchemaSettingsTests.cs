// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.IO;
using System.Security.Cryptography;
using System.Xml;
using System.Xml.Schema;

namespace RPF.Presentation.Tests;

/// <summary>Checks pinned XPS schema resources independently of document loading.</summary>
public sealed class XpsSchemaSettingsTests
{
    /// <summary>The fixed payload namespace.</summary>
    private const string FixedNamespace = "http://schemas.microsoft.com/xps/2005/06";

    /// <summary>The document structure namespace.</summary>
    private const string StructureNamespace = "http://schemas.microsoft.com/xps/2005/06/documentstructure";

    /// <summary>The fixed page media type.</summary>
    private const string PageType = "application/vnd.ms-package.xps-fixedpage+xml";

    /// <summary>The fixed document media type.</summary>
    private const string DocumentType = "application/vnd.ms-package.xps-fixeddocument+xml";

    /// <summary>The two fixed payload schemas plus System.Xml's built-in XML namespace schema.</summary>
    private const int FixedSchemaCount = 3;

    /// <summary>The schema factory's internal type.</summary>
    private static readonly Type FactoryType = typeof(System.Windows.Markup.XamlReader).Assembly.GetType("System.Windows.Documents.XpsSchemaSettings", true)!;

    /// <summary>Embedded schemas retain the exact pinned upstream byte arrays.</summary>
    /// <param name="name">The schema resource entry.</param>
    /// <param name="expectedHash">The SHA-256 of the pinned resource value.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments("s0schema.xsd", "44A3122FF255718B22EB5A8DDA4211306345FE2E65FB4EDF54A34D3D7D4617AD")]
    [Arguments("rdkey.xsd", "C2634F7C055852D17F62F1D43E217133EF378FBCDFDDF1225A46969547F27BF5")]
    [Arguments("DocStructure.xsd", "D1BBE65A7D43C44ABC52DDFF4D8E30FE2482A1BCAB59BCE970D6024127FAC0FE")]
    public async Task EmbeddedSchemasMatchPinnedBytes(string name, string expectedHash)
    {
        await using Stream stream = FactoryType.Assembly.GetManifestResourceStream($"RPF.Xps.Schemas.{name}")!;
        byte[] hash = await SHA256.HashDataAsync(stream);
        await Assert.That(Convert.ToHexString(hash)).IsEqualTo(expectedHash);
    }

    /// <summary>Every supported XPS content type selects a schema validating its minimal content.</summary>
    /// <param name="contentType">The part media type.</param>
    /// <param name="markup">The valid part markup.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(PageType, $"<FixedPage xmlns='{FixedNamespace}' Width='1' Height='1' xml:lang='en-US'/>")]
    [Arguments(DocumentType, $"<FixedDocument xmlns='{FixedNamespace}'><PageContent Source='page.fpage'/></FixedDocument>")]
    [Arguments("application/vnd.ms-package.xps-fixeddocumentsequence+xml", $"<FixedDocumentSequence xmlns='{FixedNamespace}'><DocumentReference Source='doc.fdoc'/></FixedDocumentSequence>")]
    [Arguments("application/vnd.ms-package.xps-resourcedictionary+xml", $"<ResourceDictionary xmlns='{FixedNamespace}'/>")]
    [Arguments("application/vnd.ms-package.xps-documentstructure+xml", $"<DocumentStructure xmlns='{StructureNamespace}'/>")]
    [Arguments(
        "application/vnd.ms-package.xps-storyfragments+xml",
        $"<StoryFragments xmlns='{StructureNamespace}'><StoryFragment FragmentType='Content'><ParagraphStructure/></StoryFragment></StoryFragments>")]
    [Arguments("APPLICATION/VND.MS-PACKAGE.XPS-FIXEDPAGE+XML", $"<FixedPage xmlns='{FixedNamespace}' Width='1' Height='1' xml:lang='en-US'/>")]
    public async Task SupportedSchemasValidateMinimalContent(string contentType, string markup)
    {
        XmlReaderSettings settings = Create(contentType);
        await Assert.That(settings.Schemas.IsCompiled).IsTrue();
        await Assert.That(Validate(settings, markup)).IsNull();
    }

    /// <summary>The pinned schemas reject required-attribute omissions, invalid values and unknown elements.</summary>
    /// <param name="markup">The invalid fixed-page markup.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments($"<FixedPage xmlns='{FixedNamespace}' Height='1' xml:lang='en-US'/>")]
    [Arguments($"<FixedPage xmlns='{FixedNamespace}' Width='0' Height='1' xml:lang='en-US'/>")]
    [Arguments($"<FixedPage xmlns='{FixedNamespace}' Width='1' Height='1' xml:lang='en-US' Unknown='value'/>")]
    [Arguments($"<FixedPage xmlns='{FixedNamespace}' Width='1' Height='1' xml:lang='invalid language'/>")]
    [Arguments($"<FixedPage xmlns='{FixedNamespace}' Width='1' Height='1' xml:lang='en-US'><Unknown/></FixedPage>")]
    public async Task InvalidPayloadMarkupFailsSchemaValidation(string markup)
    {
        await Assert.That(Validate(Create(PageType), markup)).IsTypeOf<XmlSchemaValidationException>();
    }

    /// <summary>ID constraints are enabled for duplicate fixed-page names.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task DuplicateNamesFailIdentityValidation()
    {
        const string markup = $"<FixedPage xmlns='{FixedNamespace}' Width='1' Height='1' xml:lang='en-US'><Canvas Name='same'/><Canvas Name='same'/></FixedPage>";
        await Assert.That(Validate(Create(PageType), markup)).IsTypeOf<XmlSchemaValidationException>();
    }

    /// <summary>Content-type dispatch rejects unsupported and parameterized media types.</summary>
    /// <param name="contentType">The unsupported media type.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments("text/xml")]
    [Arguments($"{PageType}; charset=utf-8")]
    public async Task UnsupportedContentTypeFails(string contentType)
    {
        TargetInvocationException? failure = null;
        try
        {
            _ = Create(contentType);
        }
        catch (TargetInvocationException exception)
        {
            failure = exception;
        }

        await Assert.That(failure?.InnerException).IsTypeOf<FileFormatException>();
    }

    /// <summary>Fresh settings cannot corrupt later callers and prohibit DTD processing and schema hints.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task SettingsAreIndependentAndDisableExternalSchemaFeatures()
    {
        XmlReaderSettings first = Create(PageType);
        first.Schemas = new();
        first.ValidationType = ValidationType.None;
        XmlReaderSettings second = Create(PageType);

        await Assert.That(second.ValidationType).IsEqualTo(ValidationType.Schema);
        await Assert.That(second.Schemas.Count).IsEqualTo(FixedSchemaCount);
        await Assert.That(second.ValidationFlags).IsEqualTo(XmlSchemaValidationFlags.ProcessIdentityConstraints | XmlSchemaValidationFlags.ReportValidationWarnings);
        await Assert.That(second.DtdProcessing).IsEqualTo(DtdProcessing.Prohibit);
        await Assert.That(Validate(second, $"<!DOCTYPE FixedPage [<!ENTITY test 'text'>]><FixedPage xmlns='{FixedNamespace}' Width='1' Height='1' xml:lang='en-US'/>"))
            .IsTypeOf<XmlException>();
    }

    /// <summary>Reads an entire document with the supplied validation settings.</summary>
    /// <param name="settings">The independent schema settings.</param>
    /// <param name="markup">The XML to read.</param>
    /// <returns>The validation failure, or null.</returns>
    private static Exception? Validate(XmlReaderSettings settings, string markup)
    {
        try
        {
            using StringReader input = new(markup);
            using XmlReader reader = XmlReader.Create(input, settings);
            while (!reader.EOF)
            {
                _ = reader.Read();
            }

            return null;
        }
        catch (XmlException exception)
        {
            return exception;
        }
        catch (XmlSchemaValidationException exception)
        {
            return exception;
        }
    }

    /// <summary>Creates internal schema settings through the trusted factory.</summary>
    /// <param name="contentType">The XPS part media type.</param>
    /// <returns>The validation settings.</returns>
    private static XmlReaderSettings Create(string contentType) =>
        (XmlReaderSettings)FactoryType.GetMethod(nameof(Create), BindingFlags.NonPublic | BindingFlags.Static)!.Invoke(null, [contentType])!;
}
