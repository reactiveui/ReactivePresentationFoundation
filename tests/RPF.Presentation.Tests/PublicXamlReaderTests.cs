// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.IO;
using System.Reflection;
using System.Security;
using System.Windows.Controls;
using System.Windows.Markup;
using System.Windows.Navigation;
using System.Xaml;
using WpfXamlReader = System.Windows.Markup.XamlReader;
using XamlParseException = System.Windows.Markup.XamlParseException;

namespace RPF.Presentation.Tests;

/// <summary>Checks the public WPF XAML reader entry points.</summary>
public sealed class PublicXamlReaderTests
{
    /// <summary>The XAML presentation namespace.</summary>
    private const string PresentationNamespace = "http://schemas.microsoft.com/winfx/2006/xaml/presentation";

    /// <summary>The URI attached to forwarding readers during tests.</summary>
    private const string ReaderUri = "https://example.test/views/reader.xaml";

    /// <summary>The markup used when schema resolution fails before reading nodes.</summary>
    private const string UnqualifiedGridMarkup = "<Grid />";

    /// <summary>The XAML presentation options namespace.</summary>
    private const string PresentationOptionsNamespace = "http://schemas.microsoft.com/winfx/2006/xaml/presentation/options";

    /// <summary>Exposes the public parameterless reader constructor.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ReaderCanBeConstructed()
    {
        await Assert.That(new WpfXamlReader()).IsNotNull();
    }

    /// <summary>Loads a node reader using the public WPF schema context.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task LoadUsesTheWpfSchemaContext()
    {
        using System.Xaml.XamlReader reader = new XamlXmlReader(
            new StringReader($"<Grid xmlns=\"{PresentationNamespace}\"><Button /></Grid>"),
            WpfXamlReader.GetWpfSchemaContext());

        object result = WpfXamlReader.Load(reader);

        await Assert.That(result).IsTypeOf<Grid>();
        await Assert.That(((Grid)result).Children[0]).IsTypeOf<Button>();
    }

    /// <summary>Returns the canonical shared WPF schema context on every call.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task GetWpfSchemaContextReturnsSharedContext()
    {
        XamlSchemaContext first = WpfXamlReader.GetWpfSchemaContext();
        XamlSchemaContext second = WpfXamlReader.GetWpfSchemaContext();

        await Assert.That(ReferenceEquals(first, second)).IsTrue();
        await Assert.That(first.GetType().FullName).IsEqualTo("System.Windows.Baml2006.WpfSharedXamlSchemaContext");
    }

    /// <summary>Rejects a null node reader before starting a load.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task LoadRejectsNullReader()
    {
        await Assert.That(static () => WpfXamlReader.Load((System.Xaml.XamlReader)null!)).Throws<ArgumentNullException>();
    }

    /// <summary>Initializes the markup base URI of an application root from the default parser context.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task LoadInitializesApplicationMarkupBaseUri()
    {
        using var reader = CreateInnerReader($"<Application xmlns=\"{PresentationNamespace}\" />");
        object application = WpfXamlReader.Load(reader);
        PropertyInfo property = application.GetType().GetProperty("ApplicationMarkupBaseUri", BindingFlags.Instance | BindingFlags.NonPublic)
            ?? throw new InvalidOperationException("The application markup base URI property was not found.");

        await Assert.That(property.GetValue(application)).IsEqualTo(BaseUriHelper.GetBaseUri(new Grid()));
    }

    /// <summary>Loads from a caller-owned reader without assigning its URI as the root base URI.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task LoadLeavesReaderOpenAndDoesNotSetRootBaseUriFromReaderUri()
    {
        var forwardingReader = CreateReader($"<Grid xmlns=\"{PresentationNamespace}\"><Button /></Grid>");

        object result = WpfXamlReader.Load(forwardingReader);
        var grid = result as Grid ?? throw new InvalidOperationException("The XAML root was not a Grid.");

        await Assert.That(grid.Children[0]).IsTypeOf<Button>();
        await Assert.That(grid.GetValue(BaseUriHelper.BaseUriProperty)).IsNull();
        await Assert.That(forwardingReader.DisposeCount).IsEqualTo(0);
    }

    /// <summary>Retains WPF's loss of URI and coordinates when rewrapping a generic node failure.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task LoadRewrapsGenericNodeFailureWithoutUriOrLineInfo()
    {
        const string markup = $"<Grid xmlns=\"{PresentationNamespace}\" xmlns:po=\"{PresentationOptionsNamespace}\" po:Freeze=\"not-a-boolean\" />";
        var forwardingReader = CreateReader(markup);

        XamlParseException exception = await Assert.That(() => WpfXamlReader.Load(forwardingReader)).Throws<XamlParseException>() ?? throw new InvalidOperationException("Expected a parse exception.");

        await Assert.That(exception.BaseUri).IsNull();
        await Assert.That(exception.LineNumber).IsEqualTo(0);
        await Assert.That(exception.LinePosition).IsEqualTo(0);
        await Assert.That(exception.InnerException).IsTypeOf<FormatException>();
    }

    /// <summary>Adds the reader URI to an existing parse exception without replacing that exception.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task LoadAddsReaderUriToExistingParseException()
    {
        var expected = new XamlParseException("Schema context parse failure.");
        var forwardingReader = new ForwardingNodeReader(CreateInnerReader(UnqualifiedGridMarkup), new Uri(ReaderUri), expected);

        XamlParseException? actual = await Assert.That(() => WpfXamlReader.Load(forwardingReader)).Throws<XamlParseException>();

        await Assert.That(actual).IsSameReferenceAs(expected);
        await Assert.That(expected.BaseUri).IsEqualTo(new(ReaderUri));
        await Assert.That(expected.LineNumber).IsEqualTo(0);
        await Assert.That(expected.LinePosition).IsEqualTo(0);
    }

    /// <summary>Wraps a failure before loader line tracking without adding URI or source coordinates.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task LoadWrapsSchemaContextFailureWithoutReaderLineInfo()
    {
        var expected = new InvalidOperationException("Schema context unavailable.");
        var forwardingReader = new ForwardingNodeReader(CreateInnerReader(UnqualifiedGridMarkup), new Uri(ReaderUri), expected);

        XamlParseException exception = await Assert.That(() => WpfXamlReader.Load(forwardingReader)).Throws<XamlParseException>() ?? throw new InvalidOperationException("Expected a parse exception.");

        await Assert.That(exception.BaseUri).IsNull();
        await Assert.That(exception.LineNumber).IsEqualTo(0);
        await Assert.That(exception.LinePosition).IsEqualTo(0);
        await Assert.That(exception.InnerException).IsSameReferenceAs(expected);
    }

    /// <summary>Allows critical schema-context failures to propagate unchanged.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task LoadPropagatesCriticalSchemaContextFailure()
    {
        var expected = new SecurityException("Schema context access denied.");
        var forwardingReader = new ForwardingNodeReader(CreateInnerReader(UnqualifiedGridMarkup), new Uri(ReaderUri), expected);

        SecurityException? actual = await Assert.That(() => WpfXamlReader.Load(forwardingReader)).Throws<SecurityException>();

        await Assert.That(actual).IsSameReferenceAs(expected);
    }

    /// <summary>Creates a forwarding reader with the common test URI.</summary>
    /// <param name="markup">The XAML text to read.</param>
    /// <returns>The forwarding node reader.</returns>
    private static ForwardingNodeReader CreateReader(string markup) => new(CreateInnerReader(markup), new Uri(ReaderUri));

    /// <summary>Creates an inner XML reader using the public WPF schema context.</summary>
    /// <param name="markup">The XAML text to read.</param>
    /// <returns>The XML node reader.</returns>
    private static XamlXmlReader CreateInnerReader(string markup) => new(new StringReader(markup), WpfXamlReader.GetWpfSchemaContext());

    /// <summary>Forwards node data and carries independent URI and line information for public-load tests.</summary>
    private sealed class ForwardingNodeReader : System.Xaml.XamlReader, IUriContext, IXamlLineInfo
    {
        /// <summary>The line reported by the forwarding reader.</summary>
        private const int ReaderLine = 17;

        /// <summary>The position reported by the forwarding reader.</summary>
        private const int ReaderPosition = 9;

        /// <summary>The wrapped reader.</summary>
        private readonly System.Xaml.XamlReader _inner;

        /// <summary>The optional failure to throw from the schema context accessor.</summary>
        private readonly Exception? _schemaContextFailure;

        /// <summary>Initializes a new instance of the <see cref="ForwardingNodeReader"/> class.</summary>
        /// <param name="inner">The reader whose nodes are forwarded.</param>
        /// <param name="baseUri">The URI exposed independently through <see cref="IUriContext"/>.</param>
        /// <param name="schemaContextFailure">An optional exception thrown by <see cref="SchemaContext"/>.</param>
        internal ForwardingNodeReader(System.Xaml.XamlReader inner, Uri baseUri, Exception? schemaContextFailure = null)
        {
            _inner = inner;
            BaseUri = baseUri;
            _schemaContextFailure = schemaContextFailure;
        }

        /// <summary>Gets the current inner node kind.</summary>
        public override XamlNodeType NodeType => _inner.NodeType;

        /// <summary>Gets whether the inner reader reached end of input.</summary>
        public override bool IsEof => _inner.IsEof;

        /// <summary>Gets the current namespace declaration.</summary>
        public override NamespaceDeclaration Namespace => _inner.Namespace;

        /// <summary>Gets the current object type.</summary>
        public override XamlType Type => _inner.Type;

        /// <summary>Gets the current node value.</summary>
        public override object Value => _inner.Value;

        /// <summary>Gets the current member.</summary>
        public override XamlMember Member => _inner.Member;

        /// <summary>Gets the inner reader's schema context or throws its configured failure.</summary>
        public override XamlSchemaContext SchemaContext
        {
            get
            {
                if (_schemaContextFailure is not null)
                {
                    throw _schemaContextFailure;
                }

                return _inner.SchemaContext;
            }
        }

        /// <summary>Gets or sets the URI supplied by this wrapper.</summary>
        public Uri BaseUri { get; set; }

        /// <summary>Gets whether source line information is available.</summary>
        public bool HasLineInfo => true;

        /// <summary>Gets the current source line.</summary>
        public int LineNumber => ReaderLine;

        /// <summary>Gets the current source position.</summary>
        public int LinePosition => ReaderPosition;

        /// <summary>Gets how often disposal was requested from this reader.</summary>
        internal int DisposeCount { get; private set; }

        /// <summary>Advances the wrapped reader.</summary>
        /// <returns>True when the inner reader exposes another node.</returns>
        public override bool Read() => _inner.Read();

        /// <summary>Records disposal without disposing the caller-owned inner reader.</summary>
        /// <param name="disposing">True when managed resources can be released.</param>
        protected override void Dispose(bool disposing)
        {
            DisposeCount++;
            base.Dispose(disposing);
        }
    }
}
