// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.IO;
using System.Net;
using System.Reflection;
using System.Windows.Documents;
using System.Windows.Markup;

namespace RPF.Presentation.Tests;

/// <summary>Checks loose-source MIME failures observed in WPF 10.0.13.</summary>
[NotInParallel]
public sealed class LocalFileMimeSourceTests
{
    /// <summary>The ordinary WPF presentation namespace.</summary>
    private const string Presentation = "http://schemas.microsoft.com/winfx/2006/xaml/presentation";

    /// <summary>The expected document-stream diagnostic.</summary>
    private const string DocumentMessage = "DocumentReference.Source references an unrecognized type of document stream.";

    /// <summary>The expected page-stream diagnostic.</summary>
    private const string PageMessage = "PageContent.Source references an unrecognized type of page stream.";

    /// <summary>The source content rejected before markup parsing.</summary>
    private const string UnsupportedContents = "not markup";

    /// <summary>The local resource key cleared by failed source assignments.</summary>
    private const string LocalKey = "local";

    /// <summary>The merged resource key retained after failed source assignments.</summary>
    private const string MergedKey = "merged";

    /// <summary>Existing non-XAML streams preserve the caller's exact unsupported-stream failure.</summary>
    /// <param name="extension">The file extension, including the leading dot.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(".txt")]
    [Arguments(".TXT")]
    [Arguments(".xml")]
    [Arguments(".unknown-rpf-mime")]
    [Arguments("")]
    [Arguments(".fdoc")]
    [Arguments(".fpage")]
    public async Task ExistingUnsupportedStreamsPreserveCallerDiagnostic(string extension)
    {
        using var fixture = new Fixture();
        Uri source = fixture.Write($"source{extension}", UnsupportedContents);
        var document = new DocumentReference { Source = source };
        var page = new PageContent { Source = source };

        var documentError = await Assert.That(() => document.GetDocument(false)).Throws<ApplicationException>();
        var pageError = await Assert.That(() => page.GetPageRoot(false)).Throws<ApplicationException>();

        await Assert.That(documentError!.Message).IsEqualTo(DocumentMessage);
        await Assert.That(documentError.InnerException).IsNull();
        await Assert.That(pageError!.Message).IsEqualTo(PageMessage);
        await Assert.That(pageError.InnerException).IsNull();
        await using var exclusive = fixture.OpenExclusive($"source{extension}");
        await Assert.That(exclusive.Length).IsGreaterThan(0);
    }

    /// <summary>Opening a missing file fails before its extension can select a reader.</summary>
    /// <param name="extension">The file extension, including the leading dot.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(".txt")]
    [Arguments(".TXT")]
    [Arguments(".unknown-rpf-mime")]
    [Arguments("")]
    [Arguments(".xaml")]
    [Arguments(".XAML")]
    [Arguments(".baml")]
    public async Task MissingFileFailurePrecedesReaderSelection(string extension)
    {
        using var fixture = new Fixture();
        Uri source = fixture.Source($"missing{extension}");
        var document = new DocumentReference { Source = source };
        var page = new PageContent { Source = source };

        var documentError = await Assert.That(() => document.GetDocument(false)).Throws<WebException>();
        var pageError = await Assert.That(() => page.GetPageRoot(false)).Throws<WebException>();

        await AssertFileFailure(documentError!);
        await AssertFileFailure(pageError!);
    }

    /// <summary>Reader selection ignores case and genuine query or fragment components.</summary>
    /// <param name="extension">The supported XAML extension.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(".xaml")]
    [Arguments(".XAML")]
    public async Task XamlExtensionLoadsRegardlessOfCase(string extension)
    {
        using var fixture = new Fixture();
        Uri documentSource = fixture.Write($"document{extension}", $"<FixedDocument xmlns='{Presentation}'/>");
        Uri pageSource = fixture.Write($"page{extension}", $"<FixedPage xmlns='{Presentation}' Width='123' Height='222'/>");
        var document = new DocumentReference { Source = new($"{documentSource.AbsoluteUri}?version=1#part") };
        var page = new PageContent { Source = new($"{pageSource.AbsoluteUri}?version=1#part") };

        await Assert.That(document.GetDocument(false)).IsTypeOf<FixedDocument>();
        await Assert.That(page.GetPageRoot(false)).IsTypeOf<FixedPage>();
    }

    /// <summary>Loose BAML is rejected before the installed compiled root loader can activate it.</summary>
    /// <param name="extension">The recognized BAML extension.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(".baml")]
    [Arguments(".BAML")]
    public async Task BamlSourcesAreRejectedBeforeRootActivation(string extension)
    {
        using var fixture = new Fixture();
        Uri source = fixture.Write($"source{extension}", "not binary markup");
        var document = new DocumentReference { Source = source };
        var page = new PageContent { Source = source };
        var previous = PresentationRuntime.ComponentLoader;
        var loader = new RootLoaderStub();
        PresentationRuntime.ComponentLoader = loader;
        try
        {
            var documentError = await Assert.That(() => document.GetDocument(false)).Throws<ApplicationException>();
            var pageError = await Assert.That(() => page.GetPageRoot(false)).Throws<ApplicationException>();

            await Assert.That(documentError!.Message).IsEqualTo(DocumentMessage);
            await Assert.That(pageError!.Message).IsEqualTo(PageMessage);
            await Assert.That(loader.CallCount).IsEqualTo(0);
        }
        finally
        {
            PresentationRuntime.ComponentLoader = previous;
        }

        await using var exclusive = fixture.OpenExclusive($"source{extension}");
        await Assert.That(exclusive.Length).IsGreaterThan(0);
    }

    /// <summary>Document identities survive failed forced MIME loads.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task FailedForcedDocumentLoadPreservesPreviousIdentity()
    {
        using var fixture = new Fixture();
        Uri source = fixture.Write("document.xaml", $"<FixedDocument xmlns='{Presentation}'/>");
        var reference = new DocumentReference { Source = source };
        var document = reference.GetDocument(false);
        reference.Source = fixture.Write("unsupported.txt", UnsupportedContents);

        await Assert.That(reference.GetDocument(false)).IsSameReferenceAs(document);
        await Assert.That(() => reference.GetDocument(true)).Throws<ApplicationException>();
        await Assert.That(reference.GetDocument(false)).IsSameReferenceAs(document);
    }

    /// <summary>Dictionary failures retain the source assignment, clear locals and preserve merged resources.</summary>
    /// <param name="extension">The rejected source extension.</param>
    /// <param name="isBaml">Whether the caller rejects external BAML navigation.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(".txt", false)]
    [Arguments(".xml", false)]
    [Arguments(".baml", true)]
    [Arguments(".BAML", true)]
    public async Task DictionarySourcesPreserveCallerDiagnosticsAndFailureState(string extension, bool isBaml)
    {
        using var fixture = new Fixture();
        Uri source = fixture.Write("page.xaml", $"<FixedPage xmlns='{Presentation}'><FixedPage.Resources><ResourceDictionary/></FixedPage.Resources></FixedPage>");
        var page = new PageContent { Source = source }.GetPageRoot(false);
        var dictionary = page.Resources;
        var merged = new ResourceDictionary { [MergedKey] = new() };
        dictionary[LocalKey] = new();
        dictionary.MergedDictionaries.Add(merged);
        Uri? baseUri = ((IUriContext)dictionary).BaseUri;
        Uri unsupported = fixture.Write($"dictionary{extension}", UnsupportedContents);

        var error = await Assert.That(() => dictionary.Source = unsupported).Throws<InvalidOperationException>();

        await Assert.That(error!.Message).IsEqualTo(isBaml
            ? "Navigation to BAML outside of the application is not supported."
            : $"ResourceDictionary LoadFrom operation failed with URI '{unsupported}'.");
        await Assert.That(error.InnerException).IsNull();
        await Assert.That(dictionary.Source).IsEqualTo(unsupported);
        await Assert.That(((IUriContext)dictionary).BaseUri).IsEqualTo(baseUri);
        await Assert.That(dictionary.Count).IsEqualTo(0);
        await Assert.That(dictionary.Contains(LocalKey)).IsFalse();
        await Assert.That(dictionary.MergedDictionaries.Count).IsEqualTo(1);
        await Assert.That(dictionary.MergedDictionaries[0]).IsSameReferenceAs(merged);
        await Assert.That(dictionary.Contains(MergedKey)).IsTrue();
        await using var exclusive = fixture.OpenExclusive($"dictionary{extension}");
        await Assert.That(exclusive.Length).IsGreaterThan(0);
    }

    /// <summary>Missing dictionary files fail before MIME classification while preserving failure mutation ordering.</summary>
    /// <param name="extension">The source file extension.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(".txt")]
    [Arguments(".baml")]
    public async Task MissingDictionaryFilesFailBeforeReaderSelection(string extension)
    {
        using var fixture = new Fixture();
        Uri source = fixture.Write("page.xaml", $"<FixedPage xmlns='{Presentation}'><FixedPage.Resources><ResourceDictionary/></FixedPage.Resources></FixedPage>");
        var dictionary = new PageContent { Source = source }.GetPageRoot(false).Resources;
        dictionary[LocalKey] = new();
        Uri missing = fixture.Source($"missing{extension}");

        var error = await Assert.That(() => dictionary.Source = missing).Throws<WebException>();

        await AssertFileFailure(error!);
        await Assert.That(dictionary.Source).IsEqualTo(missing);
        await Assert.That(dictionary.Count).IsEqualTo(0);
    }

    /// <summary>Checks the runtime file web-response wrapper order.</summary>
    /// <param name="error">The captured outer error.</param>
    /// <returns>The assertion task.</returns>
    private static async Task AssertFileFailure(WebException error)
    {
        await Assert.That(error.Status).IsEqualTo(WebExceptionStatus.UnknownError);
        var inner = await Assert.That(error.InnerException).IsTypeOf<WebException>();
        await Assert.That(inner!.Status).IsEqualTo(WebExceptionStatus.ConnectFailure);
        await Assert.That(inner.InnerException).IsTypeOf<FileNotFoundException>();
    }

    /// <summary>A root loader that records whether loose compiled markup reached it.</summary>
    private sealed class RootLoaderStub : ICompiledComponentLoader, ICompiledRootLoader
    {
        /// <summary>Gets the number of root activations.</summary>
        public int CallCount { get; private set; }

        /// <inheritdoc/>
        public void LoadComponent(object component, Uri resourceLocator) => throw new NotSupportedException();

        /// <inheritdoc/>
        public object LoadRoot(Stream stream, Uri baseUri, Assembly? resourceAssembly)
        {
            CallCount++;
            return new FixedPage();
        }
    }

    /// <summary>Owns the temporary files for a single source-loading test.</summary>
    private sealed class Fixture : IDisposable
    {
        /// <summary>The test-owned directory.</summary>
        private readonly string _directory = Path.Combine(Path.GetTempPath(), $"rpf-loose-mime-{Guid.NewGuid():N}");

        /// <summary>Initializes a new instance of the <see cref="Fixture"/> class.</summary>
        public Fixture() => _ = Directory.CreateDirectory(_directory);

        /// <summary>Deletes the test-owned files.</summary>
        public void Dispose() => Directory.Delete(_directory, true);

        /// <summary>Resolves a filename within the fixture.</summary>
        /// <param name="name">The relative filename.</param>
        /// <returns>The absolute file URI.</returns>
        public Uri Source(string name) => new(Path.Combine(_directory, name));

        /// <summary>Writes a test source stream.</summary>
        /// <param name="name">The relative filename.</param>
        /// <param name="contents">The file contents.</param>
        /// <returns>The absolute file URI.</returns>
        public Uri Write(string name, string contents)
        {
            Uri source = Source(name);
            File.WriteAllText(source.LocalPath, contents);
            return source;
        }

        /// <summary>Verifies rejected source streams have relinquished their file handles.</summary>
        /// <param name="name">The relative filename.</param>
        /// <returns>The owned exclusive stream.</returns>
        public FileStream OpenExclusive(string name) => new(Path.Combine(_directory, name), FileMode.Open, FileAccess.ReadWrite, FileShare.None);
    }
}
