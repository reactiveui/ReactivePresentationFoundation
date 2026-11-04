// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Collections;
using System.IO;
using System.IO.Packaging;
using System.Reflection;
using System.Runtime.ExceptionServices;
using System.Text;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Markup;
using System.Windows.Media;
using System.Windows.Shapes;
using System.Xml;
using System.Xml.Schema;

namespace RPF.Presentation.Tests;

/// <summary>Checks package-backed fixed-page materialization against WPF.</summary>
[NotInParallel]
public sealed class XpsFixedPageMaterializerTests
{
    /// <summary>The XPS fixed-layout namespace.</summary>
    private const string FixedNamespace = "http://schemas.microsoft.com/xps/2005/06";

    /// <summary>The XAML namespace used by keyed resources.</summary>
    private const string XamlNamespace = "http://schemas.microsoft.com/xps/2005/06/resourcedictionary-key";

    /// <summary>A minimal, valid page document.</summary>
    private const string EmptyPage = $"<FixedPage xmlns='{FixedNamespace}' Width='100' Height='200' xml:lang='en-US'/>";

    /// <summary>The valid root materializes with its declared geometry and package base URI.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task LoadsEmptyFixedPageWithPackageBaseUri()
    {
        const double width = 100;
        const double height = 200;
        using var fixture = new Fixture(EmptyPage);
        var page = fixture.Load();
        await Assert.That(page.Width).IsEqualTo(width);
        await Assert.That(page.Height).IsEqualTo(height);
        await Assert.That(page.Children.Count).IsEqualTo(0);
        await Assert.That(((IUriContext)page).BaseUri).IsEqualTo(fixture.PartPackUri);
    }

    /// <summary>Shapes, containers, and keyed brushes materialize as a coherent object graph.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task LoadsCanvasPathAndResourceBrush()
    {
        const string markup = $$"""
            <FixedPage xmlns="{{FixedNamespace}}" xmlns:x="{{XamlNamespace}}" Width="100" Height="200" xml:lang="en-US">
              <FixedPage.Resources><ResourceDictionary><SolidColorBrush x:Key="brush" Color="#FF112233"/></ResourceDictionary></FixedPage.Resources>
              <Canvas><Path Data="M 0,0 L 10,0 10,10 Z" Fill="{StaticResource brush}"/></Canvas>
            </FixedPage>
            """;
        using var fixture = new Fixture(markup);
        var page = fixture.Load();
        var canvas = await Assert.That(page.Children[0]).IsTypeOf<Canvas>();
        var path = await Assert.That(canvas!.Children[0]).IsTypeOf<System.Windows.Shapes.Path>();
        var brush = await Assert.That(path!.Fill).IsTypeOf<SolidColorBrush>();
        await Assert.That(brush!.Color.ToString(System.Globalization.CultureInfo.InvariantCulture)).IsEqualTo("#FF112233");
        await Assert.That(path.Data).IsNotNull();
    }

    /// <summary>A document whose root has the wrong namespace fails validation.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task RejectsWrongRootNamespace()
    {
        using var fixture = new Fixture("<FixedPage xmlns='urn:wrong' Width='100' Height='200'/>");
        await Assert.That(() => fixture.Load()).Throws<XamlParseException>();
    }

    /// <summary>A parent from another package cannot authorize a page load.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task RejectsParentFromDifferentPackage()
    {
        using var fixture = new Fixture(EmptyPage);
        var otherPackage = new Uri("file:///unrelated-materializer.xps");
        var otherPart = PackUriHelper.Create(otherPackage, PackUriHelper.GetPartUri(fixture.PartPackUri));
        await Assert.That(() => fixture.Load(otherPart)).Throws<FileFormatException>();
    }

    /// <summary>A parent from the same package can authorize the page load.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task AcceptsParentFromSamePackage()
    {
        using var fixture = new Fixture(EmptyPage);
        var parent = PackUriHelper.Create(PackUriHelper.GetPackageUri(fixture.PartPackUri), new("/Documents/document.fdoc", UriKind.Relative));
        var page = fixture.Load(parent);
        await Assert.That(((IUriContext)page).BaseUri).IsEqualTo(fixture.PartPackUri);
    }

    /// <summary>External DTD declarations are prohibited during XPS input processing.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task RejectsDtdInput()
    {
        using var fixture = new Fixture($"<!DOCTYPE FixedPage [<!ENTITY x 'value'>]>{EmptyPage}");
        await Assert.That(() => fixture.Load()).Throws<XamlParseException>();
    }

    /// <summary>Unknown fixed-page content is rejected before it can be materialized.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task RejectsUnknownXamlElement()
    {
        using var fixture = new Fixture($"<FixedPage xmlns='{FixedNamespace}' Width='100' Height='200' xml:lang='en-US'><Button/></FixedPage>");
        await Assert.That(() => fixture.Load()).Throws<XamlParseException>();
    }

    /// <summary>Schema-invalid page dimensions are rejected before materialization.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task RejectsSchemaInvalidPageDimensions()
    {
        using var fixture = new Fixture($"<FixedPage xmlns='{FixedNamespace}' Width='0' Height='200' xml:lang='en-US'/>");
        await Assert.That(() => fixture.Load()).Throws<XamlParseException>();
    }

    /// <summary>Restores the preexisting active package after a successful or failed load.</summary>
    /// <param name="markup">The source document.</param>
    /// <param name="fails">Whether the document is expected to fail.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(EmptyPage, false)]
    [Arguments("<FixedPage xmlns='urn:wrong'/>", true)]
    public async Task RestoresAmbientPackageContext(string markup, bool fails)
    {
        var previous = GetActivePackage();
        var sentinel = new Uri("file:///previous-materializer.xps");
        SetActivePackage(sentinel);
        try
        {
            using var fixture = new Fixture(markup);
            if (fails)
            {
                await Assert.That(() => fixture.Load()).Throws<Exception>();
            }
            else
            {
                _ = fixture.Load();
            }

            await Assert.That(GetActivePackage()).IsEqualTo(sentinel);
        }
        finally
        {
            SetActivePackage(previous);
        }
    }

#if !WPF_REFERENCE
    /// <summary>The explicit loader requires the caller's package to be registered under its URI.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task MissingPackageRegistrationIsRejectedWithoutClosingPackage()
    {
        using var fixture = new Fixture(EmptyPage);
        fixture.RemoveRegistration();
        await Assert.That(() => fixture.Load()).Throws<ArgumentException>();
        await Assert.That(fixture.IsPackageOpen()).IsTrue();
    }

    /// <summary>A different package under the same URI cannot authorize the supplied package.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task DifferentRegisteredPackageInstanceIsRejected()
    {
        using var fixture = new Fixture(EmptyPage);
        await using var bytes = new MemoryStream();
        using Package replacement = Package.Open(bytes, FileMode.Create, FileAccess.ReadWrite);
        fixture.ReplaceRegistration(replacement);
        await Assert.That(() => fixture.Load()).Throws<ArgumentException>();
        await Assert.That(fixture.IsPackageOpen()).IsTrue();
    }

    /// <summary>Non-page XPS part types are rejected before XAML construction.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task NonPagePartIsRejected()
    {
        const string documentType = "application/vnd.ms-package.xps-fixeddocument+xml";
        using var fixture = new Fixture(EmptyPage, documentType);
        await Assert.That(() => fixture.Load()).Throws<FileFormatException>();
        await Assert.That(fixture.IsPackageOpen()).IsTrue();
    }

    /// <summary>The loader leaves its caller's package open after both success and failure.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task CallerKeepsPackageOwnershipOnSuccessAndFailure()
    {
        using var valid = new Fixture(EmptyPage);
        _ = valid.Load();
        await Assert.That(valid.IsPackageOpen()).IsTrue();
        using var invalid = new Fixture("<FixedPage xmlns='urn:wrong'/>");
        await Assert.That(() => invalid.Load()).Throws<Exception>();
        await Assert.That(invalid.IsPackageOpen()).IsTrue();
    }

    /// <summary>An XPS dictionary loads from the package without invoking a registered source factory.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task RemoteDictionaryCannotInvokeCompiledSourceFactory()
    {
        var name = $"guard-{Guid.NewGuid():N}.xaml";
        var calls = 0;
        ResourceDictionary.RegisterSource(new(name, UriKind.Relative), () =>
        {
            calls++;
            return new();
        });
        using var fixture = new Fixture($"<FixedPage xmlns='{FixedNamespace}' Width='100' Height='200' xml:lang='en-US'>" +
            $"<FixedPage.Resources><ResourceDictionary Source='{name}'/></FixedPage.Resources></FixedPage>");
        fixture.AddDictionary(name, $"<ResourceDictionary xmlns='{FixedNamespace}'/>", true);
        var page = fixture.Load();
        await Assert.That(page.Resources.Source).IsEqualTo(new(name, UriKind.Relative));
        await Assert.That(calls).IsEqualTo(0);
    }

    /// <summary>Replacing an explicit XPS dictionary does not invoke a compiled source factory.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task DictionaryReplacementCannotInvokeCompiledSourceFactory()
    {
        var name = $"replacement-guard-{Guid.NewGuid():N}.xaml";
        var calls = 0;
        ResourceDictionary.RegisterSource(new(name, UriKind.Relative), () =>
        {
            calls++;
            return new();
        });
        using var fixture = new Fixture($"<FixedPage xmlns='{FixedNamespace}' Width='100' Height='200' xml:lang='en-US'>" +
            "<FixedPage.Resources><ResourceDictionary/></FixedPage.Resources></FixedPage>");
        fixture.AddDictionary(name, $"<ResourceDictionary xmlns='{FixedNamespace}'/>", false);
        var dictionary = fixture.Load().Resources;
        dictionary.Source = new(name, UriKind.Relative);
        await Assert.That(dictionary.Source).IsEqualTo(new(name, UriKind.Relative));
        await Assert.That(calls).IsEqualTo(0);
    }

    /// <summary>Unimplemented Glyphs cannot silently materialize an unrelated type.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task UnknownGlyphsTypeCannotMaterialize()
    {
        using var fixture = new Fixture($"<FixedPage xmlns='{FixedNamespace}' Width='100' Height='200' xml:lang='en-US'>" +
            "<Glyphs FontUri='font.odttf' FontRenderingEmSize='12' OriginX='0' OriginY='0'/></FixedPage>");
        fixture.AddRequiredFont("font.odttf");
        var failure = CaptureException(() => fixture.Load());
        await Assert.That(failure?.ToString()).Contains("Cannot create unknown type");
        await Assert.That(failure?.ToString()).Contains("Glyphs");
    }

    /// <summary>Schema-valid text cannot construct an arbitrary markup extension.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task SchemaValidTextCannotConstructUnknownMarkupExtension()
    {
        MaterializerProbeExtension.Invocations = 0;
        MaterializerProbeExtension.Constructions = 0;
        var assemblyName = typeof(MaterializerProbeExtension).Assembly.GetName().Name;
        var markup = $$"""
            <FixedPage xmlns="{{FixedNamespace}}" xmlns:p="clr-namespace:RPF.Presentation.Tests;assembly={{assemblyName}}"
                       Width="100" Height="200" xml:lang="en-US">
              <Canvas AutomationProperties.Name="{p:MaterializerProbe}"/>
            </FixedPage>
            """;
        await Assert.That(ValidateSchemaOnly(markup)).IsGreaterThan(0);
        using var fixture = new Fixture(markup);
        var page = fixture.Load();
        await Assert.That(page.Children.Count).IsEqualTo(1);
        await Assert.That(MaterializerProbeExtension.Constructions).IsEqualTo(0);
        await Assert.That(MaterializerProbeExtension.Invocations).IsEqualTo(0);
    }

    /// <summary>Checks XML schema acceptance without constructing XAML objects.</summary>
    /// <param name="markup">The source XML.</param>
    /// <returns>The number of successfully validated nodes.</returns>
    private static int ValidateSchemaOnly(string markup)
    {
        var type = typeof(XamlReader).Assembly.GetType("System.Windows.Documents.XpsPartPolicy", true)!;
        var policy = type.GetMethod("Create", BindingFlags.Static | BindingFlags.NonPublic)!
            .Invoke(null, ["application/vnd.ms-package.xps-fixedpage+xml"])!;
        var settings = (XmlReaderSettings)type.GetMethod("CreateSchemaSettings", BindingFlags.Instance | BindingFlags.NonPublic)!.Invoke(policy, null)!;
        using var reader = XmlReader.Create(new StringReader(markup), settings);
        var count = 0;
        while (reader.Read())
        {
            count++;
        }

        return count;
    }

    /// <summary>Captures a failure from an operation.</summary>
    /// <param name="action">The action.</param>
    /// <returns>The exception, or null.</returns>
    private static Exception? CaptureException(Action action)
    {
        try
        {
            action();
            return null;
        }
        catch (Exception exception)
        {
            return exception;
        }
    }

#endif

    /// <summary>Gets the active XPS package for the current execution context.</summary>
    /// <returns>The active package, if any.</returns>
    private static Uri? GetActivePackage() => (Uri?)ActivePackageProperty().GetValue(null);

    /// <summary>Sets the active XPS package for the current execution context.</summary>
    /// <param name="value">The package URI, or null.</param>
    private static void SetActivePackage(Uri? value) => ActivePackageProperty().SetValue(null, value);

    /// <summary>Finds the internal package context property.</summary>
    /// <returns>The property descriptor.</returns>
    private static PropertyInfo ActivePackageProperty() => typeof(Visual).Assembly.GetType("MS.Internal.XpsLoadingContext", true)!
        .GetProperty("ActivePackageUri", BindingFlags.Static | BindingFlags.NonPublic)!;

    /// <summary>Owns an in-memory package containing one page.</summary>
    public sealed class Fixture : IDisposable
    {
        /// <summary>The fixed-page content type.</summary>
        private const string PageType = "application/vnd.ms-package.xps-fixedpage+xml";

#if WPF_REFERENCE
        /// <summary>The WPF package loader's internal type name.</summary>
        private const string WpfLoaderTypeName = "System.Windows.Documents.XpsValidatingLoader";
#endif

        /// <summary>The page's path in its package.</summary>
        private static readonly Uri PartUri = new("/Pages/page.fpage", UriKind.Relative);

        /// <summary>The owned package bytes.</summary>
        private readonly MemoryStream _bytes = new();

        /// <summary>The registered in-memory package.</summary>
        private readonly Package _package;

        /// <summary>The absolute package URI.</summary>
        private readonly Uri _packageUri = new($"file:///materializer-{Guid.NewGuid():N}.xps");

#if WPF_REFERENCE
        /// <summary>The WPF loader's process-wide resource scope stack.</summary>
        private readonly Stack<Hashtable> _wpfResourceScopes;

        /// <summary>The scope depth before this fixture starts loading.</summary>
        private readonly int _wpfResourceScopeCount;
#endif

        /// <summary>Initializes a new instance of the <see cref="Fixture"/> class.</summary>
        /// <param name="markup">The fixed-page XML.</param>
        public Fixture(string markup)
            : this(markup, PageType)
        {
        }

        /// <summary>Initializes a new instance of the <see cref="Fixture"/> class.</summary>
        /// <param name="markup">The fixed-page XML.</param>
        /// <param name="contentType">The part's media type.</param>
        public Fixture(string markup, string contentType)
        {
            _package = Package.Open(_bytes, FileMode.Create, FileAccess.ReadWrite);
            WritePage(PartUri, markup, contentType);

            PartPackUri = PackUriHelper.Create(_packageUri, PartUri);
            PackageStore.AddPackage(_packageUri, _package);
#if WPF_REFERENCE
            InitializeWpfSchema();
            var loaderType = typeof(XamlReader).Assembly.GetType(WpfLoaderTypeName, true)!;
            _wpfResourceScopes = (Stack<Hashtable>)loaderType.GetField("_validResources", BindingFlags.Static | BindingFlags.NonPublic)!.GetValue(null)!;
            _wpfResourceScopeCount = _wpfResourceScopes.Count;
            var preloaded = typeof(Visual).Assembly.GetType("MS.Internal.IO.Packaging.PreloadedPackages", true)!;
            _ = preloaded.GetMethod("AddPackage", BindingFlags.Static | BindingFlags.NonPublic, null, [typeof(Uri), typeof(Package)], null)!
                .Invoke(null, [_packageUri, _package]);
#endif
        }

        /// <summary>Gets the page's absolute pack URI.</summary>
        public Uri PartPackUri { get; }

        /// <summary>Adds another fixed-page part next to the original page.</summary>
        /// <param name="name">The page's relative file name.</param>
        /// <param name="markup">The fixed-page XML.</param>
        public void AddPage(string name, string markup) => WritePage(new($"/Pages/{name}", UriKind.Relative), markup, PageType);

        /// <summary>Adds a fixed-document part next to the original page.</summary>
        /// <param name="name">The document's relative file name.</param>
        /// <param name="markup">The fixed-document XML.</param>
        public void AddDocument(string name, string markup) =>
            WritePage(new($"/Pages/{name}", UriKind.Relative), markup, "application/vnd.ms-package.xps-fixeddocument+xml");

        /// <summary>Adds a resource dictionary part and optionally declares it as a page resource.</summary>
        /// <param name="name">The dictionary's relative file name.</param>
        /// <param name="markup">The dictionary XML.</param>
        /// <param name="required">Whether to add a required-resource relationship.</param>
        public void AddDictionary(string name, string markup, bool required) =>
            AddDictionary(name, markup, required, "application/vnd.ms-package.xps-resourcedictionary+xml");

        /// <summary>Adds a dictionary with a specified media type and optional relationship.</summary>
        /// <param name="name">The dictionary's relative file name.</param>
        /// <param name="markup">The dictionary XML.</param>
        /// <param name="required">Whether to add a required-resource relationship.</param>
        /// <param name="contentType">The dictionary media type.</param>
        public void AddDictionary(string name, string markup, bool required, string contentType)
        {
            WritePage(new($"/Pages/{name}", UriKind.Relative), markup, contentType);
            if (!required)
            {
                return;
            }

            _ = _package.GetPart(PartUri).CreateRelationship(
                new(name, UriKind.Relative),
                TargetMode.Internal,
                "http://schemas.microsoft.com/xps/2005/06/required-resource");
        }

        /// <summary>Adds a fixed-document-sequence part next to the original page.</summary>
        /// <param name="name">The sequence's relative file name.</param>
        /// <param name="markup">The sequence XML.</param>
        public void AddSequence(string name, string markup) =>
            WritePage(new($"/Pages/{name}", UriKind.Relative), markup, "application/vnd.ms-package.xps-fixeddocumentsequence+xml");

        /// <summary>Adds two package thumbnail relationships.</summary>
        public void AddDuplicatePackageThumbnails()
        {
            const string thumbnailRelationship = "http://schemas.openxmlformats.org/package/2006/relationships/metadata/thumbnail";
            var first = new Uri("/first-thumbnail.png", UriKind.Relative);
            var second = new Uri("/second-thumbnail.png", UriKind.Relative);
            _ = _package.CreatePart(first, "image/png");
            _ = _package.CreatePart(second, "image/png");
            _ = _package.CreateRelationship(first, TargetMode.Internal, thumbnailRelationship);
            _ = _package.CreateRelationship(second, TargetMode.Internal, thumbnailRelationship);
        }

        /// <summary>Adds two print-ticket relationships to a sequence part.</summary>
        /// <param name="name">The sequence part's relative name.</param>
        public void AddDuplicateSequencePrintTickets(string name)
        {
            const string ticketType = "application/vnd.ms-printing.printticket+xml";
            const string relationship = "http://schemas.microsoft.com/xps/2005/06/printticket";
            var first = new Uri("/Pages/first-ticket.xml", UriKind.Relative);
            var second = new Uri("/Pages/second-ticket.xml", UriKind.Relative);
            _ = _package.CreatePart(first, ticketType);
            _ = _package.CreatePart(second, ticketType);
            var sequencePart = _package.GetPart(new($"/Pages/{name}", UriKind.Relative));
            _ = sequencePart.CreateRelationship(first, TargetMode.Internal, relationship);
            _ = sequencePart.CreateRelationship(second, TargetMode.Internal, relationship);
        }

        /// <summary>Loads a fixed-document-sequence part from the package.</summary>
        /// <param name="name">The sequence part's relative file name.</param>
        /// <returns>The materialized sequence.</returns>
        public FixedDocumentSequence LoadSequence(string name) => (FixedDocumentSequence)LoadSequenceObject(name);

        /// <summary>Loads a sequence-designated part without imposing a root-object type.</summary>
        /// <param name="name">The sequence part's relative file name.</param>
        /// <returns>The object produced by the internal loader.</returns>
        public object LoadSequenceObject(string name) => LoadSequenceObject(name, null);

        /// <summary>Loads a sequence-designated part with a specified parent URI.</summary>
        /// <param name="name">The sequence part's relative file name.</param>
        /// <param name="parentUri">The referring part, or null.</param>
        /// <returns>The object produced by the internal loader.</returns>
        public object LoadSequenceObject(string name, Uri? parentUri)
        {
            var part = new Uri($"/Pages/{name}", UriKind.Relative);
#if WPF_REFERENCE
            const string sequenceType = "application/vnd.ms-package.xps-fixeddocumentsequence+xml";
            var loaderType = typeof(XamlReader).Assembly.GetType(WpfLoaderTypeName, true)!;
            var loader = Activator.CreateInstance(loaderType, true)!;
            _ = loaderType.GetMethod("AssertDocumentMode", BindingFlags.Static | BindingFlags.NonPublic)!.Invoke(null, null);
            var contentType = typeof(DependencyObject).Assembly.GetType("MS.Internal.ContentType", true)!;
            var mime = Activator.CreateInstance(contentType, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic, null, [sequenceType], null)!;
            var context = new ParserContext { BaseUri = PackUriHelper.Create(_packageUri, part) };
            var method = loaderType.GetMethod(nameof(Load), BindingFlags.Instance | BindingFlags.NonPublic, null, [typeof(Stream), typeof(Uri), typeof(ParserContext), contentType], null)!;
            using var stream = _package.GetPart(part).GetStream(FileMode.Open, FileAccess.Read);
            try
            {
                return method.Invoke(loader, [stream, parentUri, context, mime])!;
            }
            catch (TargetInvocationException exception) when (exception.InnerException is not null)
            {
                ExceptionDispatchInfo.Capture(exception.InnerException).Throw();
                throw;
            }
#else
            var type = typeof(XamlReader).Assembly.GetType("System.Windows.Documents.XpsFixedPageMaterializer", true)!;
            var method = type.GetMethod(nameof(LoadSequence), BindingFlags.Static | BindingFlags.NonPublic)!;
            try
            {
                return method.Invoke(null, [_package, _packageUri, part, parentUri])!;
            }
            catch (TargetInvocationException exception) when (exception.InnerException is not null)
            {
                ExceptionDispatchInfo.Capture(exception.InnerException).Throw();
                throw;
            }
#endif
        }

#if !WPF_REFERENCE
        /// <summary>Removes this fixture's package registration.</summary>
        public void RemoveRegistration() => PackageStore.RemovePackage(_packageUri);

        /// <summary>Replaces the URI registration with a different package.</summary>
        /// <param name="package">The replacement package.</param>
        public void ReplaceRegistration(Package package)
        {
            PackageStore.RemovePackage(_packageUri);
            PackageStore.AddPackage(_packageUri, package);
        }

        /// <summary>Checks whether the package remains usable.</summary>
        /// <returns>Whether its page part remains present.</returns>
        public bool IsPackageOpen() => _package.PartExists(PartUri);

        /// <summary>Adds a required obfuscated font resource relationship.</summary>
        /// <param name="name">The relative font part name.</param>
        public void AddRequiredFont(string name)
        {
            _ = _package.CreatePart(new($"/Pages/{name}", UriKind.Relative), "application/vnd.ms-package.obfuscated-opentype");
            _ = _package.GetPart(PartUri).CreateRelationship(
                new(name, UriKind.Relative),
                TargetMode.Internal,
                "http://schemas.microsoft.com/xps/2005/06/required-resource");
        }
#endif

        /// <summary>Loads the fixed-page object from the registered package.</summary>
        /// <returns>The materialized page.</returns>
        public FixedPage Load() => Load(null);

        /// <summary>Loads the fixed-page object from the registered package.</summary>
        /// <param name="parentUri">The calling part, or null.</param>
        /// <returns>The materialized page.</returns>
        public FixedPage Load(Uri? parentUri)
        {
#if WPF_REFERENCE
            var loaderType = typeof(XamlReader).Assembly.GetType(WpfLoaderTypeName, true)!;
            var loader = Activator.CreateInstance(loaderType, true)!;
            _ = loaderType.GetMethod("AssertDocumentMode", BindingFlags.Static | BindingFlags.NonPublic)!.Invoke(null, null);
            var contentType = typeof(DependencyObject).Assembly.GetType("MS.Internal.ContentType", true)!;
            var mime = Activator.CreateInstance(contentType, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic, null, [PageType], null)!;
            var context = new ParserContext { BaseUri = PartPackUri };
            var method = loaderType.GetMethod(nameof(Load), BindingFlags.Instance | BindingFlags.NonPublic, null, [typeof(Stream), typeof(Uri), typeof(ParserContext), contentType], null)!;
            using var stream = _package.GetPart(PartUri).GetStream(FileMode.Open, FileAccess.Read);
            try
            {
                return (FixedPage)method.Invoke(loader, [stream, parentUri, context, mime])!;
            }
            catch (TargetInvocationException exception) when (exception.InnerException is not null)
            {
                ExceptionDispatchInfo.Capture(exception.InnerException).Throw();
                throw;
            }
#else
            var type = typeof(XamlReader).Assembly.GetType("System.Windows.Documents.XpsFixedPageMaterializer", true)!;
            var method = type.GetMethod(nameof(Load), BindingFlags.Static | BindingFlags.NonPublic)!;
            try
            {
                return (FixedPage)method.Invoke(null, [_package, _packageUri, PartUri, parentUri])!;
            }
            catch (TargetInvocationException exception) when (exception.InnerException is not null)
            {
                ExceptionDispatchInfo.Capture(exception.InnerException).Throw();
                throw;
            }
#endif
        }

        /// <inheritdoc/>
        public void Dispose()
        {
#if WPF_REFERENCE
            var preloaded = typeof(Visual).Assembly.GetType("MS.Internal.IO.Packaging.PreloadedPackages", true)!;
            _ = preloaded.GetMethod("RemovePackage", BindingFlags.Static | BindingFlags.NonPublic)!.Invoke(null, [_packageUri]);
            while (_wpfResourceScopes.Count > _wpfResourceScopeCount)
            {
                _ = _wpfResourceScopes.Pop();
            }
#endif
            PackageStore.RemovePackage(_packageUri);
            ((IDisposable)_package).Dispose();
            _bytes.Dispose();
        }

#if WPF_REFERENCE
        /// <summary>Supplies pinned schema bytes missing from the installed WPF resource manifest.</summary>
        private static void InitializeWpfSchema()
        {
            var settings = new XmlReaderSettings
            {
                ValidationType = ValidationType.Schema,
                ValidationFlags = XmlSchemaValidationFlags.ProcessIdentityConstraints | XmlSchemaValidationFlags.ReportValidationWarnings,
            };
            settings.Schemas.XmlResolver = new XmlUrlResolver();
            using var fixedStream = typeof(Fixture).Assembly.GetManifestResourceStream("Oracle.s0schema.xsd")!;
            using var keyStream = typeof(Fixture).Assembly.GetManifestResourceStream("Oracle.rdkey.xsd")!;
            VerifySchemaHash(fixedStream, "44A3122FF255718B22EB5A8DDA4211306345FE2E65FB4EDF54A34D3D7D4617AD");
            VerifySchemaHash(keyStream, "C2634F7C055852D17F62F1D43E217133EF378FBCDFDDF1225A46969547F27BF5");
            using var fixedReader = XmlReader.Create(fixedStream);
            using var keyReader = XmlReader.Create(keyStream);
            _ = settings.Schemas.Add(FixedNamespace, fixedReader);
            _ = settings.Schemas.Add(null, keyReader);
            var schemaType = typeof(XamlReader).Assembly.GetType("System.Windows.Documents.XpsS0Schema", true)!;
            schemaType.GetField("_xmlReaderSettings", BindingFlags.Static | BindingFlags.NonPublic)!.SetValue(null, settings);
        }

        /// <summary>Checks the schema resource against its pinned WPF hash.</summary>
        /// <param name="stream">The schema bytes.</param>
        /// <param name="expected">The expected SHA-256 digest.</param>
        private static void VerifySchemaHash(Stream stream, string expected)
        {
            var hash = System.Security.Cryptography.SHA256.HashData(stream);
            if (!System.Security.Cryptography.CryptographicOperations.FixedTimeEquals(hash, Convert.FromHexString(expected)))
            {
                throw new InvalidOperationException("The seeded WPF schema bytes do not match the pinned WPF resource.");
            }

            stream.Position = 0;
        }
#endif

        /// <summary>Creates and writes a page part.</summary>
        /// <param name="uri">The page part URI.</param>
        /// <param name="markup">The fixed-page XML.</param>
        /// <param name="contentType">The part media type.</param>
        private void WritePage(Uri uri, string markup, string contentType)
        {
            var part = _package.CreatePart(uri, contentType);
            using var output = part.GetStream(FileMode.Create, FileAccess.Write);
            output.Write(Encoding.UTF8.GetBytes(markup));
        }
    }
}
