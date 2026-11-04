// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.IO;
using System.Net;
using System.Reflection;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Markup;
using System.Windows.Media;
using System.Xml;

namespace RPF.Presentation.Tests;

/// <summary>Checks loose local XAML sources in a fresh WPF or RPF process.</summary>
[NotInParallel]
public sealed class LocalFileSourceTests
{
    /// <summary>The ordinary WPF presentation namespace.</summary>
    private const string Presentation = "http://schemas.microsoft.com/winfx/2006/xaml/presentation";

    /// <summary>The XPS fixed-layout namespace.</summary>
    private const string Fixed = "http://schemas.microsoft.com/xps/2005/06";

    /// <summary>The page file name.</summary>
    private const string PageName = "page.xaml";

    /// <summary>The document file name.</summary>
    private const string DocumentName = "document.xaml";

    /// <summary>The missing file name.</summary>
    private const string MissingName = "missing.xaml";

    /// <summary>The filtered provider resource key.</summary>
    private const string ProviderKey = "provider";

    /// <summary>The merged resource key.</summary>
    private const string MergedKey = "merged";

    /// <summary>The malformed source file name.</summary>
    private const string MalformedName = "malformed.xaml";

    /// <summary>The initial cyclic dictionary file name.</summary>
    private const string FirstDictionaryName = "first.xaml";

    /// <summary>The width of the ordinary sample page.</summary>
    private const double PageWidth = 123;

    /// <summary>The deadline for dispatcher completion.</summary>
    private const int TimeoutSeconds = 10;

    /// <summary>A loose page is loaded relative to its base and cached.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task RelativePageSourceLoadsAndCachesFile()
    {
        using var fixture = new Fixture();
        var uri = fixture.Write(PageName, $"<FixedPage xmlns='{Presentation}' Width='123' Height='222'><Canvas/></FixedPage>");
        var content = fixture.CreatePage(PageName);
        var page = content.GetPageRoot(false);
        await Assert.That(page.Width).IsEqualTo(PageWidth);
        await Assert.That(page.Children[0]).IsTypeOf<Canvas>();
        await Assert.That(((IUriContext)page).BaseUri).IsEqualTo(uri);
        await Assert.That(content.GetPageRoot(false)).IsSameReferenceAs(page);
        await Assert.That(content.GetPageRoot(true)).IsNotSameReferenceAs(page);
    }

    /// <summary>Loose XPS namespace markup does not use the strict packaged-page schema.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task LooseXpsNamespacePageDoesNotApplyPackagedSchema()
    {
        using var fixture = new Fixture();
        _ = fixture.Write(PageName, $"<FixedPage xmlns='{Fixed}' Width='0' Height='222'><Canvas/></FixedPage>");
        var page = fixture.CreatePage(PageName).GetPageRoot(false);
        await Assert.That(page.Width).IsEqualTo(0);
        await Assert.That(page.Children[0]).IsTypeOf<Canvas>();
    }

    /// <summary>A regular WPF control is permitted in a loose fixed page.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task LoosePageAllowsOrdinaryButton()
    {
        using var fixture = new Fixture();
        _ = fixture.Write(PageName, $"<FixedPage xmlns='{Presentation}' Width='123' Height='222'><Button Content='hello'/></FixedPage>");
        var page = fixture.CreatePage(PageName).GetPageRoot(false);
        await Assert.That(page.Children[0]).IsTypeOf<Button>();
    }

    /// <summary>A user-defined control is filtered without running its constructor.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task LoosePageFiltersCustomControlWithoutConstructingIt()
    {
        using var fixture = new Fixture();
        LocalFileProbeButton.Constructions = 0;
        var assembly = typeof(LocalFileProbeButton).Assembly.GetName().Name;
        var markup = $"""
            <FixedPage xmlns='{Presentation}' xmlns:p='clr-namespace:RPF.Presentation.Tests;assembly={assembly}' Width='123' Height='222'>
              <p:LocalFileProbeButton/>
            </FixedPage>
            """;
        _ = fixture.Write(PageName, markup);
        var page = fixture.CreatePage(PageName).GetPageRoot(false);
        await Assert.That(page.Children.Count).IsEqualTo(0);
        await Assert.That(LocalFileProbeButton.Constructions).IsEqualTo(0);
    }

    /// <summary>An unsafe data provider in loose markup is filtered by restrictive loading.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task LoosePageFiltersUnsafeDataProvider()
    {
        using var fixture = new Fixture();
        const string markup = $"<FixedPage xmlns='{Presentation}' xmlns:x='http://schemas.microsoft.com/winfx/2006/xaml' Width='123' Height='222'>" +
            "<FixedPage.Resources><ObjectDataProvider x:Key='provider'/></FixedPage.Resources></FixedPage>";
        _ = fixture.Write(PageName, markup);
        var page = fixture.CreatePage(PageName).GetPageRoot(false);
        await Assert.That(page.Resources.Contains(ProviderKey)).IsFalse();
    }

    /// <summary>An explicit loose-page dictionary retains restrictive provenance and its file base.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ExplicitDictionaryRetainsRestrictiveFileProvenance()
    {
        using var fixture = new Fixture();
        var uri = fixture.Write(PageName, $"<FixedPage xmlns='{Presentation}' Width='123' Height='222'><FixedPage.Resources><ResourceDictionary/></FixedPage.Resources></FixedPage>");
        var dictionary = fixture.CreatePage(PageName).GetPageRoot(false).Resources;
        var property = typeof(ResourceDictionary).GetProperty("IsUnsafe", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic)!;
        await Assert.That((bool)property.GetValue(dictionary)!).IsTrue();
        await Assert.That(((IUriContext)dictionary).BaseUri).IsEqualTo(uri);
    }

    /// <summary>Nested dictionary sources resolve from each file and supply static resources.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task NestedDictionarySourcesResolveRelativeFiles()
    {
        using var fixture = new Fixture();
        _ = fixture.Write("sub/inner.xaml", DictionaryMarkup("<SolidColorBrush x:Key='brush' Color='Red'/><ObjectDataProvider x:Key='provider'/>"));
        _ = fixture.Write("outer.xaml", DictionaryMarkup("<ResourceDictionary.MergedDictionaries><ResourceDictionary Source='sub/inner.xaml'/></ResourceDictionary.MergedDictionaries>"));
        var pageUri = fixture.Write(PageName, $"<FixedPage xmlns='{Presentation}' Width='123' Height='222'>" +
            "<FixedPage.Resources><ResourceDictionary Source='outer.xaml'/></FixedPage.Resources>" +
            "<Canvas Background='{StaticResource brush}'/></FixedPage>");
        var page = fixture.CreatePage(PageName).GetPageRoot(false);
        var canvas = await Assert.That(page.Children[0]).IsTypeOf<Canvas>();
        var brush = await Assert.That(canvas!.Background).IsTypeOf<SolidColorBrush>();
        await Assert.That(brush!.Color).IsEqualTo(Colors.Red);
        await Assert.That(page.Resources.Source).IsEqualTo(new("outer.xaml", UriKind.Relative));
        await Assert.That(((IUriContext)page.Resources).BaseUri).IsEqualTo(pageUri);
        await Assert.That(page.Resources.Contains(ProviderKey)).IsFalse();
    }

    /// <summary>Successful replacement adopts the new local and merged resources.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task DictionarySourceReplacementAdoptsNewContents()
    {
        using var fixture = new Fixture();
        var dictionary = fixture.CreateDictionary();
        dictionary["old"] = "old-value";
        dictionary.MergedDictionaries.Add(new ResourceDictionary { ["old-merged"] = "old-value" });
        _ = fixture.Write("inner.xaml", DictionaryMarkup("<SolidColorBrush x:Key='merged' Color='Red'/>"));
        _ = fixture.Write("next.xaml", DictionaryMarkup(
            "<ResourceDictionary.MergedDictionaries><ResourceDictionary Source='inner.xaml'/></ResourceDictionary.MergedDictionaries>" +
            "<SolidColorBrush x:Key='next' Color='Blue'/><ObjectDataProvider x:Key='provider'/>"));
        dictionary.Source = new("next.xaml", UriKind.Relative);
        await Assert.That(dictionary.Contains("old")).IsFalse();
        await Assert.That(dictionary.Contains("old-merged")).IsFalse();
        await Assert.That(dictionary.Contains("next")).IsTrue();
        await Assert.That(dictionary.Contains(MergedKey)).IsTrue();
        await Assert.That(dictionary.Contains(ProviderKey)).IsFalse();
        await Assert.That(dictionary.MergedDictionaries.Count).IsEqualTo(1);
    }

    /// <summary>Failed replacement clears local resources while retaining old merged dictionaries.</summary>
    /// <param name="name">The failing source file.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments("missing.xaml")]
    [Arguments("wrong.xaml")]
#if !WPF_REFERENCE
    [Arguments(MalformedName)]
#endif
    public async Task FailedDictionarySourceRetainsMergedResources(string name)
    {
        using var fixture = new Fixture();
        _ = fixture.Write("wrong.xaml", $"<Canvas xmlns='{Presentation}'/>");
        _ = fixture.Write(MalformedName, "<ResourceDictionary");
        var dictionary = fixture.CreateDictionary();
        dictionary["local"] = "local-value";
        var merged = new ResourceDictionary { [MergedKey] = "merged-value" };
        dictionary.MergedDictionaries.Add(merged);
        var source = new Uri(name, UriKind.Relative);
        if (name == "missing.xaml")
        {
            await AssertFileNotFoundChain(CaptureWebException(() => dictionary.Source = source));
        }
        else if (name == "wrong.xaml")
        {
            await Assert.That(() => dictionary.Source = source).Throws<InvalidOperationException>();
        }
        else
        {
            var error = CaptureParseException(() => dictionary.Source = source);
            await Assert.That(error).IsNotNull();
            await Assert.That(error!.InnerException).IsTypeOf<XmlException>();
        }

        await Assert.That(dictionary.Source).IsEqualTo(source);
        await Assert.That(dictionary.Count).IsEqualTo(0);
        await Assert.That(dictionary.Contains("local")).IsFalse();
        await Assert.That(dictionary.MergedDictionaries.Count).IsEqualTo(1);
        await Assert.That(dictionary.MergedDictionaries[0]).IsSameReferenceAs(merged);
        await Assert.That(dictionary[MergedKey]).IsEqualTo("merged-value");
    }

#if !WPF_REFERENCE
    /// <summary>Malformed dictionaries release the opened file handle.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task MalformedDictionarySourceReleasesItsHandle()
    {
        using var fixture = new Fixture();
        _ = fixture.Write(MalformedName, "<ResourceDictionary");
        var dictionary = fixture.CreateDictionary();
        await Assert.That(() => dictionary.Source = new(MalformedName, UriKind.Relative)).Throws<XamlParseException>();
        await using var exclusive = fixture.OpenExclusive(MalformedName);
        await Assert.That(exclusive.CanRead).IsTrue();
    }

    /// <summary>Direct and indirect file cycles fail without exhausting the stack.</summary>
    /// <param name="indirect">Whether a second dictionary closes the cycle.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task CyclicDictionarySourceIsRejected(bool indirect)
    {
        using var fixture = new Fixture();
        var next = indirect ? "second.xaml" : FirstDictionaryName;
        _ = fixture.Write(FirstDictionaryName, DictionaryMarkup($"<ResourceDictionary.MergedDictionaries><ResourceDictionary Source='{next}'/></ResourceDictionary.MergedDictionaries>"));
        _ = fixture.Write("second.xaml", DictionaryMarkup("<ResourceDictionary.MergedDictionaries><ResourceDictionary Source='first.xaml'/></ResourceDictionary.MergedDictionaries>"));
        var dictionary = fixture.CreateDictionary();
        await Assert.That(() => dictionary.Source = new(FirstDictionaryName, UriKind.Relative)).Throws<XamlParseException>();
        _ = fixture.Write("valid.xaml", DictionaryMarkup("<SolidColorBrush x:Key='valid' Color='Red'/>"));
        dictionary.Source = new("valid.xaml", UriKind.Relative);
        await Assert.That(dictionary.Contains("valid")).IsTrue();
        await using var exclusive = fixture.OpenExclusive(FirstDictionaryName);
        await Assert.That(exclusive.CanRead).IsTrue();
    }

    /// <summary>Loose document parsing loads a dictionary file without consulting factories.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task LooseMarkupDictionarySourceDoesNotInvokeCompiledFactory()
    {
        using var fixture = new Fixture();
        var name = $"markup-dictionary-{Guid.NewGuid():N}.xaml";
        var calls = 0;
        ResourceDictionary.RegisterSource(new(name, UriKind.Relative), () =>
        {
            calls++;
            return new();
        });
        _ = fixture.Write(name, $"<ResourceDictionary xmlns='{Presentation}' xmlns:x='http://schemas.microsoft.com/winfx/2006/xaml'><SolidColorBrush x:Key='file' Color='Red'/></ResourceDictionary>");
        _ = fixture.Write(PageName, $"<FixedPage xmlns='{Presentation}' Width='123' Height='222'><FixedPage.Resources><ResourceDictionary Source='{name}'/></FixedPage.Resources></FixedPage>");
        await Assert.That(fixture.CreatePage(PageName).GetPageRoot(false).Resources.Contains("file")).IsTrue();
        await Assert.That(calls).IsEqualTo(0);
    }

    /// <summary>A programmatic loose dictionary source loads its file without invoking a compiled factory.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task LooseDictionarySourceDoesNotInvokeCompiledFactory()
    {
        using var fixture = new Fixture();
        _ = fixture.Write(PageName, $"<FixedPage xmlns='{Presentation}' Width='123' Height='222'><FixedPage.Resources><ResourceDictionary/></FixedPage.Resources></FixedPage>");
        var name = $"dictionary-{Guid.NewGuid():N}.xaml";
        var calls = 0;
        ResourceDictionary.RegisterSource(new(name, UriKind.Relative), () =>
        {
            calls++;
            return new();
        });
        _ = fixture.Write(name, $"<ResourceDictionary xmlns='{Presentation}' xmlns:x='http://schemas.microsoft.com/winfx/2006/xaml'><SolidColorBrush x:Key='file' Color='Red'/></ResourceDictionary>");
        var dictionary = fixture.CreatePage(PageName).GetPageRoot(false).Resources;
        dictionary.Source = new(name, UriKind.Relative);
        await Assert.That(dictionary.Contains("file")).IsTrue();
        await Assert.That(calls).IsEqualTo(0);
    }

    /// <summary>Unsupported file extensions are rejected after the local file is opened.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task UnsupportedExtensionIsCheckedAfterFileOpen()
    {
        using var fixture = new Fixture();
        _ = fixture.Write("exists.txt", $"<FixedPage xmlns='{Presentation}' Width='1' Height='1'/>");
        await Assert.That(() => fixture.CreatePage("exists.txt").GetPageRoot(false)).Throws<NotSupportedException>();
        await Assert.That(() => fixture.CreatePage("missing.txt").GetPageRoot(false)).Throws<WebException>();
    }

    /// <summary>Malformed loose markup releases the source file before reporting its parse error.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task MalformedLooseFileReleasesItsHandle()
    {
        using var fixture = new Fixture();
        const string name = MalformedName;
        _ = fixture.Write(name, "<FixedPage");
        await Assert.That(() => fixture.CreatePage(name).GetPageRoot(false)).Throws<XamlParseException>();
        await using var exclusive = fixture.OpenExclusive(name);
        await Assert.That(exclusive.CanRead).IsTrue();
    }
#endif

    /// <summary>A loose fixed document resolves its nested page relative to the document.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task RelativeDocumentSourceResolvesItsPage()
    {
        using var fixture = new Fixture();
        _ = fixture.Write(PageName, $"<FixedPage xmlns='{Presentation}' Width='123' Height='222'/>");
        var uri = fixture.Write(DocumentName, $"<FixedDocument xmlns='{Presentation}'><PageContent Source='page.xaml'/></FixedDocument>");
        var reference = fixture.CreateDocument(DocumentName);
        var document = reference.GetDocument(false)!;
        await Assert.That(document.Pages.Count).IsEqualTo(1);
        await Assert.That(((IUriContext)document).BaseUri).IsEqualTo(uri);
        await Assert.That(document.Pages[0].GetPageRoot(false).Width).IsEqualTo(PageWidth);
        await Assert.That(reference.GetDocument(false)).IsSameReferenceAs(document);
    }

    /// <summary>Invalid root objects fail through each public source API.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task WrongRootTypesFail()
    {
        using var fixture = new Fixture();
        _ = fixture.Write("canvas.xaml", $"<Canvas xmlns='{Presentation}'/>");
        _ = fixture.Write(PageName, $"<FixedPage xmlns='{Presentation}' Width='1' Height='1'/>");
        await Assert.That(() => fixture.CreatePage("canvas.xaml").GetPageRoot(false)).Throws<ApplicationException>();
        await Assert.That(() => fixture.CreateDocument(PageName).GetDocument(false)).Throws<NullReferenceException>();
    }

    /// <summary>An absent loose page reports a web request error.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task MissingFileReportsWebException()
    {
        using var fixture = new Fixture();
        var pageError = CaptureWebException(() => fixture.CreatePage(MissingName).GetPageRoot(false));
        var documentError = CaptureWebException(() => fixture.CreateDocument(MissingName).GetDocument(false));
        await AssertFileNotFoundChain(pageError);
        await AssertFileNotFoundChain(documentError);
    }

    /// <summary>Absolute URI query and fragment components do not change the opened file.</summary>
    /// <param name="suffix">The URI suffix.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments("#part")]
    [Arguments("?value=1")]
    public async Task AbsoluteUriSuffixLoadsTheFile(string suffix)
    {
        using var fixture = new Fixture();
        var uri = fixture.Write(PageName, $"<FixedPage xmlns='{Presentation}' Width='123' Height='222'/>");
        var source = new Uri(uri.AbsoluteUri + suffix);
        var page = fixture.CreatePage(source.AbsoluteUri).GetPageRoot(false);
        await Assert.That(page.Width).IsEqualTo(PageWidth);
        await Assert.That(((IUriContext)page).BaseUri).IsEqualTo(source);

        var documentUri = fixture.Write(DocumentName, $"<FixedDocument xmlns='{Presentation}'/>");
        var documentSource = new Uri(documentUri.AbsoluteUri + suffix);
        var document = fixture.CreateDocument(documentSource.AbsoluteUri).GetDocument(false)!;
        await Assert.That(((IUriContext)document).BaseUri).IsEqualTo(documentSource);
    }

    /// <summary>A suffix on a relative source is treated as part of the file name.</summary>
    /// <param name="suffix">The relative source suffix.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments("#part")]
    [Arguments("?value=1")]
    public async Task RelativeUriSuffixDoesNotOpenTheUnsuffixedFile(string suffix)
    {
        using var fixture = new Fixture();
        _ = fixture.Write(PageName, $"<FixedPage xmlns='{Presentation}' Width='123' Height='222'/>");
        _ = fixture.Write(DocumentName, $"<FixedDocument xmlns='{Presentation}'/>");
        await Assert.That(() => fixture.CreatePage(PageName + suffix).GetPageRoot(false)).Throws<WebException>();
        await Assert.That(() => fixture.CreateDocument(DocumentName + suffix).GetDocument(false)).Throws<WebException>();
    }

    /// <summary>A queued loose-file request completes asynchronously with the loaded page.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task PageSourceCompletesAsynchronously()
    {
        using var fixture = new Fixture();
        _ = fixture.Write(PageName, $"<FixedPage xmlns='{Presentation}' Width='123' Height='222'/>");
        var content = fixture.CreatePage(PageName);
        var completion = new TaskCompletionSource<GetPageRootCompletedEventArgs>(TaskCreationOptions.RunContinuationsAsynchronously);
        content.GetPageRootCompleted += (_, result) => completion.TrySetResult(result);
        content.GetPageRootAsync(false);
        await Assert.That(completion.Task.IsCompleted).IsFalse();
        var result = await completion.Task.WaitAsync(TimeSpan.FromSeconds(TimeoutSeconds));
        await Assert.That(result.Cancelled).IsFalse();
        await Assert.That(result.Error).IsNull();
        await Assert.That(result.Result.Width).IsEqualTo(PageWidth);
    }

    /// <summary>A queued loose-file request can be cancelled before dispatcher execution.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task PageSourceCancellationCompletesAsCancelled()
    {
        using var fixture = new Fixture();
        _ = fixture.Write(PageName, $"<FixedPage xmlns='{Presentation}' Width='123' Height='222'/>");
        var content = fixture.CreatePage(PageName);
        var completion = new TaskCompletionSource<GetPageRootCompletedEventArgs>(TaskCreationOptions.RunContinuationsAsynchronously);
        content.GetPageRootCompleted += (_, result) => completion.TrySetResult(result);
        content.GetPageRootAsync(false);
        content.GetPageRootAsyncCancel();
        var result = await completion.Task.WaitAsync(TimeSpan.FromSeconds(TimeoutSeconds));
        await Assert.That(result.Cancelled).IsTrue();
        await Assert.That(result.Error).IsNull();
    }

    /// <summary>Waiting on a missing asynchronous page propagates the web error without completion.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task MissingAsyncPageEscapesWithoutCompletion()
    {
        using var fixture = new Fixture();
        var content = fixture.CreatePage(MissingName);
        var completed = false;
        content.GetPageRootCompleted += (_, _) => completed = true;
        content.GetPageRootAsync(false);
        await Assert.That(() => content.GetPageRoot(false)).Throws<WebException>();
        await Assert.That(completed).IsFalse();
        content.GetPageRootAsyncCancel();
    }

    /// <summary>Captures a web request error for inspection.</summary>
    /// <param name="action">The operation to execute.</param>
    /// <returns>The error, or null when no web error occurs.</returns>
    private static WebException? CaptureWebException(Action action)
    {
        try
        {
            action();
            return null;
        }
        catch (WebException exception)
        {
            return exception;
        }
    }

    /// <summary>Captures a markup error for its inner XML error assertion.</summary>
    /// <param name="action">The operation to execute.</param>
    /// <returns>The parse error or null.</returns>
    private static XamlParseException? CaptureParseException(Action action)
    {
        try
        {
            action();
            return null;
        }
        catch (XamlParseException exception)
        {
            return exception;
        }
    }

    /// <summary>Wraps resource entries in a loose presentation dictionary.</summary>
    /// <param name="contents">The dictionary contents.</param>
    /// <returns>The dictionary markup.</returns>
    private static string DictionaryMarkup(string contents) => $"<ResourceDictionary xmlns='{Presentation}' xmlns:x='http://schemas.microsoft.com/winfx/2006/xaml'>{contents}</ResourceDictionary>";

    /// <summary>Checks the two web-error wrappers and underlying file error.</summary>
    /// <param name="error">The outer web error.</param>
    /// <returns>The assertion task.</returns>
    private static async Task AssertFileNotFoundChain(WebException? error)
    {
        await Assert.That(error).IsNotNull();
        await Assert.That(error!.Status).IsEqualTo(WebExceptionStatus.UnknownError);
        var inner = await Assert.That(error.InnerException).IsTypeOf<WebException>();
        await Assert.That(inner!.Status).IsEqualTo(WebExceptionStatus.ConnectFailure);
        await Assert.That(inner.InnerException).IsTypeOf<FileNotFoundException>();
    }

    /// <summary>Creates isolated loose files and source objects.</summary>
    private sealed class Fixture : IDisposable
    {
        /// <summary>The test-owned directory.</summary>
        private readonly string _directory = Path.Combine(Path.GetTempPath(), $"rpf-loose-{Guid.NewGuid():N}");

        /// <summary>Initializes a new instance of the <see cref="Fixture"/> class.</summary>
        public Fixture() => _ = Directory.CreateDirectory(_directory);

        /// <summary>Deletes this fixture's files.</summary>
        public void Dispose() => Directory.Delete(_directory, true);

        /// <summary>Writes one XAML file.</summary>
        /// <param name="name">The relative file name.</param>
        /// <param name="markup">The contents.</param>
        /// <returns>The absolute file URI.</returns>
        public Uri Write(string name, string markup)
        {
            var path = Path.Combine(_directory, name);
            _ = Directory.CreateDirectory(Path.GetDirectoryName(path)!);
            File.WriteAllText(path, markup);
            return new(path);
        }

#if !WPF_REFERENCE
        /// <summary>Opens an existing fixture file without sharing.</summary>
        /// <param name="name">The relative file name.</param>
        /// <returns>The exclusive file stream.</returns>
        public FileStream OpenExclusive(string name) => new(Path.Combine(_directory, name), FileMode.Open, FileAccess.ReadWrite, FileShare.None);
#endif

        /// <summary>Creates source-backed page content.</summary>
        /// <param name="source">The source URI text.</param>
        /// <returns>The configured page content.</returns>
        public PageContent CreatePage(string source)
        {
            var content = new PageContent { Source = new(source, UriKind.RelativeOrAbsolute) };
            ((IUriContext)content).BaseUri = new(Path.Combine(_directory, "container.xaml"));
            return content;
        }

        /// <summary>Creates a dictionary carrying restrictive loose-file provenance.</summary>
        /// <returns>The page resource dictionary.</returns>
        public ResourceDictionary CreateDictionary()
        {
            _ = Write(PageName, $"<FixedPage xmlns='{Presentation}' Width='123' Height='222'><FixedPage.Resources><ResourceDictionary/></FixedPage.Resources></FixedPage>");
            return CreatePage(PageName).GetPageRoot(false).Resources;
        }

        /// <summary>Creates a source-backed document reference.</summary>
        /// <param name="source">The source URI text.</param>
        /// <returns>The configured document reference.</returns>
        public DocumentReference CreateDocument(string source)
        {
            var reference = new DocumentReference { Source = new(source, UriKind.RelativeOrAbsolute) };
            ((IUriContext)reference).BaseUri = new(Path.Combine(_directory, "container.xaml"));
            return reference;
        }
    }
}
