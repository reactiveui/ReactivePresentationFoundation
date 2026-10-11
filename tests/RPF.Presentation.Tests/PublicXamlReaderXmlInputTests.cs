// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.IO;
using System.Text;
using System.Windows.Controls;
using System.Windows.Markup;
using System.Windows.Navigation;
using System.Xml;
using WpfXamlReader = System.Windows.Markup.XamlReader;

namespace RPF.Presentation.Tests;

/// <summary>Checks synchronous XML input overloads on the public WPF XAML reader.</summary>
public sealed class PublicXamlReaderXmlInputTests
{
    /// <summary>The XAML presentation namespace.</summary>
    private const string PresentationNamespace = "http://schemas.microsoft.com/winfx/2006/xaml/presentation";

    /// <summary>The URI used to verify parser-context base URI propagation.</summary>
    private const string BaseUriText = "https://example.test/views/reader.xaml";

    /// <summary>The URI used to verify an XML reader base URI fallback.</summary>
    private const string XmlReaderBaseUriText = "https://example.test/xml-reader.xaml";

    /// <summary>The default WPF application markup base URI.</summary>
    private const string PackAppBaseUriText = "pack://application:,,,/";

    /// <summary>The XML namespace used to exercise a context mapper override.</summary>
    private const string MappedNamespace = "urn:sync-reader-mapped";

    /// <summary>The base API parameter name for null string inputs.</summary>
    private const string StringParameterName = "s";

    /// <summary>Parses text using the shared WPF schema context.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ParseCreatesWpfObjects()
    {
        object result = WpfXamlReader.Parse(CreateGridMarkup());

        await Assert.That(result).IsTypeOf<Grid>();
        await Assert.That(((Grid)result).Children[0]).IsTypeOf<Button>();
    }

    /// <summary>Applies the default application base URI to a parsed dependency-object root.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ParseUsesDefaultApplicationBaseUri()
    {
        Grid result = (Grid)WpfXamlReader.Parse(CreateGridMarkup());

        await Assert.That(result.GetValue(BaseUriHelper.BaseUriProperty))
            .IsEqualTo(new Uri(PackAppBaseUriText, UriKind.Absolute));
    }

    /// <summary>Uses a parser context namespace and applies its explicit base URI to the root.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task LoadStreamUsesParserContextAndClosesInputOnSuccess()
    {
        ParserContext context = CreateParserContext(new(BaseUriText, UriKind.Absolute));
        TrackingStream stream = new(CreateGridMarkup());

        Grid result = (Grid)WpfXamlReader.Load(stream, context);

        await Assert.That(result.GetValue(BaseUriHelper.BaseUriProperty)).IsEqualTo(new Uri(BaseUriText));
        await Assert.That(stream.IsClosed).IsTrue();
    }

    /// <summary>Leaves a stream open when XML parsing fails.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task LoadStreamLeavesInputOpenAfterParseFailure()
    {
        TrackingStream stream = new("<Grid>");

        await Assert.That(() => WpfXamlReader.Load(stream)).Throws<XamlParseException>();
        await Assert.That(stream.IsClosed).IsFalse();
    }

    /// <summary>Uses the base URI supplied by a caller-owned XML reader.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task LoadXmlReaderUsesReaderBaseUri()
    {
        using StringReader textReader = new(CreateGridMarkup());
        using XmlReader xmlReader = XmlReader.Create(textReader, null, XmlReaderBaseUriText);
        Grid result = (Grid)WpfXamlReader.Load(xmlReader);

        await Assert.That(result.GetValue(BaseUriHelper.BaseUriProperty)).IsEqualTo(new Uri(XmlReaderBaseUriText));
        await Assert.That(xmlReader.ReadState).IsEqualTo(ReadState.Closed);
    }

    /// <summary>Uses the application base URI when both parser and XML reader URIs are absent.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task LoadXmlReaderUsesDefaultApplicationBaseUri()
    {
        using StringReader textReader = new(CreateGridMarkup());
        using XmlReader xmlReader = XmlReader.Create(textReader);

        Grid result = (Grid)WpfXamlReader.Load(xmlReader);

        await Assert.That(result.GetValue(BaseUriHelper.BaseUriProperty))
            .IsEqualTo(new Uri(PackAppBaseUriText, UriKind.Absolute));
        await Assert.That(xmlReader.ReadState).IsEqualTo(ReadState.Closed);
    }

    /// <summary>Leaves a caller-owned XML reader open when XML parsing fails.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task LoadXmlReaderLeavesInputOpenAfterParseFailure()
    {
        using StringReader textReader = new("<Grid>");
        XmlReader xmlReader = XmlReader.Create(textReader);

        await Assert.That(() => WpfXamlReader.Load(xmlReader)).Throws<XamlParseException>();
        await Assert.That(xmlReader.ReadState).IsNotEqualTo(ReadState.Closed);
        xmlReader.Close();
    }

    /// <summary>Uses parser-context namespace declarations for a stream without inline namespaces.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task LoadStreamUsesParserContextNamespaces()
    {
        ParserContext context = CreateParserContext(null);
        TrackingStream stream = new("<Grid><Button /></Grid>");

        Grid result = (Grid)WpfXamlReader.Load(stream, context);

        await Assert.That(result.Children[0]).IsTypeOf<Button>();
        await Assert.That(stream.IsClosed).IsTrue();
        await Assert.That(context.BaseUri).IsEqualTo(new(PackAppBaseUriText, UriKind.Absolute));
    }

    /// <summary>Uses the schema context supplied by a parser-context type mapper.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ParseUsesParserContextMapperOverride()
    {
        ParserContext context = CreateParserContext(null);
        NamespaceMapEntry map = new(MappedNamespace, GetAssemblyName(typeof(Button)), GetNamespace(typeof(Button)));
        context.XamlTypeMapper = new([], [map]);
        const string markup = $"<p:Button xmlns:p=\"{MappedNamespace}\" Content=\"mapped\" />";

        Button result = (Button)WpfXamlReader.Parse(markup, context);

        await Assert.That(result.Content).IsEqualTo("mapped");
    }

    /// <summary>Encodes parser-context text as UTF-8 before XML parsing.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ParseWithContextReadsUtf8Text()
    {
        ParserContext context = CreateParserContext(null);
        const string markup = $"<Button xmlns=\"{PresentationNamespace}\" Content=\"café\" />";

        Button result = (Button)WpfXamlReader.Parse(markup, context);

        await Assert.That(result.Content).IsEqualTo("café");
    }

    /// <summary>Rejects null input values with the base API parameter names.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task InputOverloadsRejectNullWithExpectedParameterNames()
    {
        ArgumentNullException parseException = await GetNullInputException(static () => WpfXamlReader.Parse(null!));
        ArgumentNullException contextParseException = await GetNullInputException(static () => WpfXamlReader.Parse(null!, null!));
        ArgumentNullException streamException = await GetNullInputException(static () => WpfXamlReader.Load((Stream)null!));
        ArgumentNullException readerException = await GetNullInputException(static () => WpfXamlReader.Load((XmlReader)null!));

        await Assert.That(parseException.ParamName).IsEqualTo(StringParameterName);
        await Assert.That(contextParseException.ParamName).IsEqualTo(StringParameterName);
        await Assert.That(streamException.ParamName).IsEqualTo("stream");
        await Assert.That(readerException.ParamName).IsEqualTo("reader");
    }

    /// <summary>Creates a context with the presentation namespace and optional base URI.</summary>
    /// <param name="baseUri">The base URI assigned to the context, or null to request URI fallback.</param>
    /// <returns>The initialized parser context.</returns>
    private static ParserContext CreateParserContext(Uri? baseUri)
    {
        ParserContext context = new() { BaseUri = baseUri };
        context.XmlnsDictionary.Add(string.Empty, PresentationNamespace);
        return context;
    }

    /// <summary>Creates markup for a grid containing one button.</summary>
    /// <returns>The markup string.</returns>
    private static string CreateGridMarkup() => $"<Grid xmlns=\"{PresentationNamespace}\"><Button /></Grid>";

    /// <summary>Gets the full assembly identity for a mapped CLR type.</summary>
    /// <param name="type">The mapped CLR type.</param>
    /// <returns>The full assembly identity.</returns>
    private static string GetAssemblyName(Type type) => type.Assembly.FullName ?? throw new InvalidOperationException();

    /// <summary>Gets the CLR namespace containing a mapped type.</summary>
    /// <param name="type">The mapped CLR type.</param>
    /// <returns>The CLR namespace.</returns>
    private static string GetNamespace(Type type) => type.Namespace ?? throw new InvalidOperationException();

    /// <summary>Captures the null-input exception from a public overload.</summary>
    /// <param name="action">The overload call to execute.</param>
    /// <returns>The exception produced by the call.</returns>
    private static async Task<ArgumentNullException> GetNullInputException(Action action) =>
        await Assert.That(action).Throws<ArgumentNullException>() ?? throw new InvalidOperationException("Expected a null-input exception.");

    /// <summary>Tracks whether the XAML reader closed its stream input.</summary>
    private sealed class TrackingStream : MemoryStream
    {
        /// <summary>Initializes a new instance of the <see cref="TrackingStream"/> class.</summary>
        /// <param name="content">The XML content to expose as stream bytes.</param>
        internal TrackingStream(string content)
            : base(Encoding.UTF8.GetBytes(content))
        {
        }

        /// <summary>Gets whether the stream was disposed.</summary>
        internal bool IsClosed { get; private set; }

        /// <summary>Records disposal of the stream.</summary>
        /// <param name="disposing">True when managed resources are being disposed.</param>
        protected override void Dispose(bool disposing)
        {
            IsClosed = true;
            base.Dispose(disposing);
        }
    }
}
