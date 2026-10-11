// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Collections;
using System.IO;
using System.Reflection;
using System.Xml;

namespace RPF.Presentation.Tests;

/// <summary>Checks the XPS root and URI reader against the genuine WPF layer.</summary>
[NotInParallel]
public sealed class XpsRootUriReaderTests
{
    /// <summary>The XPS fixed-page media type.</summary>
    private const string FixedPage = "application/vnd.ms-package.xps-fixedpage+xml";

    /// <summary>The source attribute name.</summary>
    private const string Source = "Source";

    /// <summary>The repeated page target in the URI fixtures.</summary>
    private const string PageTarget = "page.fpage";

    /// <summary>The fixed-layout XML namespace.</summary>
    private const string FixedNamespace = "http://schemas.microsoft.com/xps/2005/06";

    /// <summary>Only the first element determines whether the root namespace is accepted.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task RootNamespaceIsCheckedOnFirstElement()
    {
        const int expectedNodeCount = 3;
        using var invalid = new Fixture("<FixedDocument xmlns='urn:wrong'/>");
        await Assert.That(CaptureFileFormatMessage(() => Advance(invalid.Reader))).IsEqualTo("Unexpected XML namespace of root element tag.");
        using var valid = new Fixture($"<FixedDocument xmlns='{FixedNamespace}'><inner xmlns='urn:other'/></FixedDocument>");
        await Assert.That(ReadAll(valid.Reader)).IsEqualTo(expectedNodeCount);
    }

    /// <summary>URIs remain unchecked until a caller obtains the relevant attribute value.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task NamedAttributeLookupValidatesLazily()
    {
        using var fixture = new Fixture($"<FixedDocument xmlns='{FixedNamespace}' Source='https://example.test/file'/>");
        Advance(fixture.Reader);
        await Assert.That(() => fixture.Reader.GetAttribute(Source)).Throws<UriFormatException>();
    }

    /// <summary>Indexed and namespace-qualified lookups use the current node name rather than the requested attribute.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task IndexedAndQualifiedLookupUseCurrentNodeName()
    {
        using var indexed = new Fixture($"<FixedDocument xmlns='{FixedNamespace}' Source='https://example.test/file'/>");
        Advance(indexed.Reader);
        await Assert.That(indexed.Reader.GetAttribute(1)).IsEqualTo("https://example.test/file");
        using var qualified = new Fixture($"<FixedDocument xmlns='{FixedNamespace}' Source='https://example.test/file'/>");
        Advance(qualified.Reader);
        await Assert.That(qualified.Reader.GetAttribute(Source, string.Empty)).IsEqualTo("https://example.test/file");
    }

    /// <summary>Moving to an attribute causes its Value to be validated on access.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task AttributeValueIsValidatedAfterNavigation()
    {
        using var fixture = new Fixture($"<FixedDocument xmlns='{FixedNamespace}' Source='https://example.test/file'/>");
        Advance(fixture.Reader);
        await Assert.That(fixture.Reader.MoveToAttribute(Source)).IsTrue();
        await Assert.That(() => fixture.Reader.Value).Throws<UriFormatException>();
    }

    /// <summary>A valid relative URI is returned after attribute value validation.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ValidAttributeValueRemainsAvailable()
    {
        using var fixture = new Fixture($"<FixedDocument xmlns='{FixedNamespace}' Source='page.fpage'/>");
        Advance(fixture.Reader);
        await Assert.That(fixture.Reader.MoveToAttribute(Source)).IsTrue();
        await Assert.That(fixture.Reader.Value).IsEqualTo(PageTarget);
        await Assert.That(fixture.Reader.Value).IsEqualTo(PageTarget);
    }

    /// <summary>Reader indexers return raw attributes without invoking the URI checker.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task IndexersBypassUriValidation()
    {
        const string externalUri = "https://example.test/file";
        using var fixture = new Fixture($"<FixedDocument xmlns='{FixedNamespace}' Source='{externalUri}'/>");
        Advance(fixture.Reader);
        await Assert.That(fixture.Reader[Source]).IsEqualTo(externalUri);
        await Assert.That(fixture.Reader[Source, string.Empty]).IsEqualTo(externalUri);
        await Assert.That(fixture.Reader[1]).IsEqualTo(externalUri);
        await Assert.That(() => fixture.Reader.GetAttribute(Source)).Throws<UriFormatException>();
    }

    /// <summary>The last-attribute cache is updated before URI parsing fails.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task RetryingSameStringAfterValidationFailureBypassesCheck()
    {
        const string externalUri = "https://example.test/file";
        using var fixture = new Fixture($"<FixedDocument xmlns='{FixedNamespace}' Source='{externalUri}'/>", internValues: true);
        Advance(fixture.Reader);
        await Assert.That(() => fixture.Reader.GetAttribute(Source)).Throws<UriFormatException>();
        await Assert.That(fixture.Reader.GetAttribute(Source)).IsEqualTo(externalUri);
    }

    /// <summary>A missing URI attribute depends on whether the last cached value is null.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task MissingSourceIsRecheckedAfterAnotherAttribute()
    {
        using var fixture = new Fixture($"<FixedDocument xmlns='{FixedNamespace}' Name='ordinary'/>");
        Advance(fixture.Reader);
        await Assert.That(fixture.Reader.GetAttribute(Source)).IsNull();
        await Assert.That(fixture.Reader.GetAttribute("Name")).IsEqualTo("ordinary");
        await Assert.That(() => fixture.Reader.GetAttribute(Source)).Throws<NullReferenceException>();
    }

    /// <summary>The last-attribute cache persists across XML nodes when strings have the same identity.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task IdenticalStringObjectAcrossNodesBypassesDuplicateCheck()
    {
        using var fixture = new Fixture($"<FixedDocument xmlns='{FixedNamespace}'><PageContent Source='page.fpage'/><PageContent Source='page.fpage'/></FixedDocument>", internValues: true);
        Advance(fixture.Reader);
        Advance(fixture.Reader);
        await Assert.That(fixture.Reader.GetAttribute(Source)).IsEqualTo(PageTarget);
        Advance(fixture.Reader);
        await Assert.That(fixture.Reader.GetAttribute(Source)).IsEqualTo(PageTarget);
    }

    /// <summary>Document parts cannot reference one target URI from distinct XML nodes.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task DocumentRejectsSameUriAcrossDifferentNodes()
    {
        using var fixture = new Fixture($"<FixedDocument xmlns='{FixedNamespace}'><PageContent Source='page.fpage'/><PageContent Source='page.fpage'/></FixedDocument>");
        Advance(fixture.Reader);
        Advance(fixture.Reader);
        await Assert.That(fixture.Reader.GetAttribute(Source)).IsEqualTo(PageTarget);
        await Assert.That(fixture.Reader.GetAttribute(Source)).IsEqualTo(PageTarget);
        Advance(fixture.Reader);
        await Assert.That(CaptureFileFormatMessage(() => fixture.Reader.GetAttribute(Source)))
            .IsEqualTo("Element that cannot be shared was referenced more than once.");
    }

    /// <summary>Fixed-page parts allow a URI to recur at different nodes.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task FixedPageAllowsSameUriAcrossDifferentNodes()
    {
        using var fixture = new Fixture($"<FixedPage xmlns='{FixedNamespace}'><Image Source='image.png'/><Image Source='image.png'/></FixedPage>", FixedPage);
        Advance(fixture.Reader);
        Advance(fixture.Reader);
        await Assert.That(fixture.Reader.GetAttribute(Source)).IsEqualTo("image.png");
        Advance(fixture.Reader);
        await Assert.That(fixture.Reader.GetAttribute(Source)).IsEqualTo("image.png");
    }

    /// <summary>Captures a file-format failure from an action.</summary>
    /// <param name="action">The action under test.</param>
    /// <returns>The exception message, or null when no file-format exception occurs.</returns>
    private static string? CaptureFileFormatMessage(Action action)
    {
        try
        {
            action();
            return null;
        }
        catch (FileFormatException exception)
        {
            return exception.Message;
        }
    }

    /// <summary>Advances the synchronous reader once.</summary>
    /// <param name="reader">The reader.</param>
    private static void Advance(XmlReader reader) => _ = reader.Read();

    /// <summary>Counts the remaining exposed nodes.</summary>
    /// <param name="reader">The reader.</param>
    /// <returns>The number of nodes read.</returns>
    private static int ReadAll(XmlReader reader)
    {
        var count = 0;
        while (reader.Read())
        {
            count++;
        }

        return count;
    }

    /// <summary>Owns one reader and its validation context.</summary>
    private sealed class Fixture : IDisposable
    {
        /// <summary>The XPS fixed-document media type.</summary>
        private const string FixedDocument = "application/vnd.ms-package.xps-fixeddocument+xml";

#if WPF_REFERENCE
        /// <summary>The WPF loader's resource scope stack.</summary>
        private readonly Stack<Hashtable> _scopes;
#endif

        /// <summary>Initializes a new instance of the <see cref="Fixture"/> class.</summary>
        /// <param name="markup">The XML input.</param>
        /// <param name="contentType">The part's media type.</param>
        /// <param name="internValues">Whether identical attribute values share one string object.</param>
        public Fixture(string markup, string contentType = FixedDocument, bool internValues = false)
        {
            var assembly = typeof(System.Windows.Markup.XamlReader).Assembly;
            XmlReader underlying = internValues ? new InterningReader(markup) : XmlReader.Create(new StringReader(markup));
            var package = new Uri("http://example.test/document.xps");
            var part = new Uri("/Documents/1/document.fdoc", UriKind.Relative);
#if WPF_REFERENCE
            var loaderType = assembly.GetType("System.Windows.Documents.XpsValidatingLoader", true)!;
            var loader = Activator.CreateInstance(loaderType, true)!;
            if (contentType == FixedDocument)
            {
                loaderType.GetField("_uniqueUriRef", BindingFlags.Instance | BindingFlags.NonPublic)!.SetValue(loader, new Hashtable());
            }

            _scopes = (Stack<Hashtable>)loaderType.GetField("_validResources", BindingFlags.Static | BindingFlags.NonPublic)!.GetValue(null)!;
            _scopes.Push(null!);
            var schema = loaderType.GetField("xpsS0FixedPageSchema", BindingFlags.Static | BindingFlags.NonPublic)!.GetValue(null)!;
            var readerType = assembly.GetType("System.Windows.Documents.XpsSchemaValidator+RootXMLNSAndUriValidatingXmlReader", true)!;
            Reader = (XmlReader)Activator.CreateInstance(readerType, [loader, schema, underlying, package, part])!;
#else
            const string factoryMethod = "Create";
            var policyType = assembly.GetType("System.Windows.Documents.XpsPartPolicy", true)!;
            var policy = policyType.GetMethod(factoryMethod, BindingFlags.Static | BindingFlags.NonPublic)!.Invoke(null, [contentType])!;
            var validatorType = assembly.GetType("System.Windows.Documents.XpsUriReferenceValidator", true)!;
            var validator = validatorType.GetMethod(factoryMethod, BindingFlags.Static | BindingFlags.NonPublic)!.Invoke(null, [policy, null])!;
            var readerType = assembly.GetType("System.Windows.Documents.XpsRootUriReader", true)!;
            Reader = (XmlReader)readerType.GetMethod(factoryMethod, BindingFlags.Static | BindingFlags.NonPublic)!.Invoke(null, [underlying, policy, package, part, validator])!;
#endif
        }

        /// <summary>Gets the reader under test.</summary>
        public XmlReader Reader { get; }

        /// <inheritdoc/>
        public void Dispose()
        {
            Reader.Dispose();
#if WPF_REFERENCE
            _ = _scopes.Pop();
#endif
        }
    }

    /// <summary>Shares string identities for equal attributes to exercise the reader's cache.</summary>
    private sealed class InterningReader : XmlTextReader
    {
        /// <summary>Initializes a new instance of the <see cref="InterningReader"/> class.</summary>
        /// <param name="markup">The XML input.</param>
        public InterningReader(string markup)
            : base(new StringReader(markup))
        {
        }

        /// <inheritdoc/>
        public override string? GetAttribute(string name)
        {
            var value = base.GetAttribute(name);
            return value is null ? null : string.Intern(value);
        }
    }
}
