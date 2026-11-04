// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.IO;
using System.Net;
using System.Windows.Documents;
using System.Windows.Markup;

namespace RPF.Presentation.Tests;

/// <summary>Characterizes loose-source MIME rejection in genuine WPF 10.0.13.</summary>
[NotInParallel]
public sealed class LocalFileMimeOracle
{
    /// <summary>The ordinary WPF presentation namespace.</summary>
    private const string Presentation = "http://schemas.microsoft.com/winfx/2006/xaml/presentation";

    /// <summary>The expected document-stream diagnostic.</summary>
    private const string DocumentMessage = "DocumentReference.Source references an unrecognized type of document stream.";

    /// <summary>The expected page-stream diagnostic.</summary>
    private const string PageMessage = "PageContent.Source references an unrecognized type of page stream.";

    /// <summary>The local resource key cleared by failed source assignments.</summary>
    private const string LocalKey = "local";

    /// <summary>The merged resource key retained after failed source assignments.</summary>
    private const string MergedKey = "merged";

    /// <summary>Unsupported streams fail with the document or page diagnostic before parsing their contents.</summary>
    /// <param name="extension">The unsupported file extension.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(".txt")]
    [Arguments(".TXT")]
    [Arguments(".xml")]
    [Arguments(".unknown-rpf-mime")]
    [Arguments("")]
    [Arguments(".fdoc")]
    [Arguments(".fpage")]
    public async Task ExistingUnsupportedFilesUseCallerDiagnostics(string extension)
    {
        var directory = CreateDirectory();
        var path = Path.Combine(directory, $"source{extension}");
        await File.WriteAllTextAsync(path, "not markup");
        var reference = new DocumentReference { Source = new(path) };
        var content = new PageContent { Source = new(path) };

        var documentError = await Assert.That(() => reference.GetDocument(false)).Throws<ApplicationException>();
        var pageError = await Assert.That(() => content.GetPageRoot(false)).Throws<ApplicationException>();

        await Assert.That(documentError!.Message).IsEqualTo(DocumentMessage);
        await Assert.That(documentError.InnerException).IsNull();
        await Assert.That(pageError!.Message).IsEqualTo(PageMessage);
        await Assert.That(pageError.InnerException).IsNull();

        // Genuine WPF retains rejected streams until this isolated process exits.
        // Each case owns a fresh directory and never rewrites a retained stream.
    }

    /// <summary>A missing source fails during the file request before reader selection.</summary>
    /// <param name="extension">The source file extension.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(".txt")]
    [Arguments(".TXT")]
    [Arguments(".xml")]
    [Arguments(".unknown-rpf-mime")]
    [Arguments("")]
    [Arguments(".fdoc")]
    [Arguments(".fpage")]
    [Arguments(".xaml")]
    [Arguments(".XAML")]
    [Arguments(".baml")]
    public async Task MissingFilesFailBeforeReaderSelection(string extension)
    {
        var directory = CreateDirectory();
        try
        {
            var path = Path.Combine(directory, $"missing{extension}");
            var reference = new DocumentReference { Source = new(path) };
            var content = new PageContent { Source = new(path) };

            var documentError = await Assert.That(() => reference.GetDocument(false)).Throws<WebException>();
            var pageError = await Assert.That(() => content.GetPageRoot(false)).Throws<WebException>();

            await AssertMissingFileAsync(documentError!, path);
            await AssertMissingFileAsync(pageError!, path);
        }
        finally
        {
            Directory.Delete(directory, true);
        }
    }

    /// <summary>XAML file suffixes are recognized without regard to case.</summary>
    /// <param name="extension">The supported XAML extension.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(".xaml")]
    [Arguments(".XAML")]
    public async Task XamlFilesLoadRegardlessOfSuffixCase(string extension)
    {
        var directory = CreateDirectory();
        try
        {
            var documentPath = Path.Combine(directory, $"document{extension}");
            var pagePath = Path.Combine(directory, $"page{extension}");
            await File.WriteAllTextAsync(documentPath, $"<FixedDocument xmlns='{Presentation}'/>");
            await File.WriteAllTextAsync(pagePath, $"<FixedPage xmlns='{Presentation}' Width='123' Height='222'/>");
            var reference = new DocumentReference { Source = new($"{new Uri(documentPath).AbsoluteUri}?version=1#part") };
            var content = new PageContent { Source = new($"{new Uri(pagePath).AbsoluteUri}?version=1#part") };

            await Assert.That(reference.GetDocument(false)).IsTypeOf<FixedDocument>();
            await Assert.That(content.GetPageRoot(false)).IsTypeOf<FixedPage>();
        }
        finally
        {
            Directory.Delete(directory, true);
        }
    }

    /// <summary>Restrictive dictionaries expose caller-specific errors while preserving failure mutation ordering.</summary>
    /// <param name="extension">The rejected source extension.</param>
    /// <param name="isBaml">Whether the source uses the BAML navigation path.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(".txt", false)]
    [Arguments(".xml", false)]
    [Arguments(".baml", true)]
    [Arguments(".BAML", true)]
    public async Task DictionarySourcesPreserveCallerDiagnosticsAndFailureState(string extension, bool isBaml)
    {
        var directory = CreateDirectory();
        var dictionary = await CreateRestrictiveDictionaryAsync(directory);
        var merged = new ResourceDictionary { [MergedKey] = new() };
        dictionary[LocalKey] = new();
        dictionary.MergedDictionaries.Add(merged);
        Uri? baseUri = ((IUriContext)dictionary).BaseUri;
        var path = Path.Combine(directory, $"dictionary{extension}");
        await File.WriteAllTextAsync(path, "not markup");
        var source = new Uri(path);

        var error = await Assert.That(() => dictionary.Source = source).Throws<InvalidOperationException>();

        await Assert.That(error!.Message).IsEqualTo(isBaml
            ? "Navigation to BAML outside of the application is not supported."
            : $"ResourceDictionary LoadFrom operation failed with URI '{source}'.");
        await Assert.That(error.InnerException).IsNull();
        await Assert.That(dictionary.Source).IsEqualTo(source);
        await Assert.That(((IUriContext)dictionary).BaseUri).IsEqualTo(baseUri);
        await Assert.That(dictionary.Count).IsEqualTo(0);
        await Assert.That(dictionary.Contains(LocalKey)).IsFalse();
        await Assert.That(dictionary.MergedDictionaries.Count).IsEqualTo(1);
        await Assert.That(dictionary.MergedDictionaries[0]).IsSameReferenceAs(merged);
        await Assert.That(dictionary.Contains(MergedKey)).IsTrue();

        // Rejected WPF source streams live until this isolated process exits.
    }

    /// <summary>Missing dictionary sources fail while opening files before MIME or BAML navigation checks.</summary>
    /// <param name="extension">The missing source file extension.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(".txt")]
    [Arguments(".baml")]
    public async Task MissingDictionaryFilesFailBeforeReaderSelection(string extension)
    {
        var directory = CreateDirectory();
        try
        {
            var dictionary = await CreateRestrictiveDictionaryAsync(directory);
            dictionary[LocalKey] = new();
            var path = Path.Combine(directory, $"missing{extension}");
            var source = new Uri(path);

            var error = await Assert.That(() => dictionary.Source = source).Throws<WebException>();

            await AssertMissingFileAsync(error!, path);
            await Assert.That(dictionary.Source).IsEqualTo(source);
            await Assert.That(dictionary.Count).IsEqualTo(0);
        }
        finally
        {
            Directory.Delete(directory, true);
        }
    }

    /// <summary>Creates an explicit dictionary carrying the loose page loader's restrictive policy.</summary>
    /// <param name="directory">The test-owned fixture directory.</param>
    /// <returns>The loaded page's explicit dictionary.</returns>
    private static async Task<ResourceDictionary> CreateRestrictiveDictionaryAsync(string directory)
    {
        var path = Path.Combine(directory, "page.xaml");
        await File.WriteAllTextAsync(path, $"<FixedPage xmlns='{Presentation}'><FixedPage.Resources><ResourceDictionary/></FixedPage.Resources></FixedPage>");
        return new PageContent { Source = new(path) }.GetPageRoot(false).Resources;
    }

    /// <summary>Creates a fresh process-owned fixture directory.</summary>
    /// <returns>The absolute directory path.</returns>
    private static string CreateDirectory()
    {
        var directory = Path.Combine(Path.GetTempPath(), $"rpf-mime-oracle-{Guid.NewGuid():N}");
        _ = Directory.CreateDirectory(directory);
        return directory;
    }

    /// <summary>Checks the file request's exact exception chain and status ordering.</summary>
    /// <param name="error">The captured outer web error.</param>
    /// <param name="path">The expected missing filename.</param>
    /// <returns>The assertion task.</returns>
    private static async Task AssertMissingFileAsync(WebException error, string path)
    {
        await Assert.That(error.Status).IsEqualTo(WebExceptionStatus.UnknownError);
        var inner = await Assert.That(error.InnerException).IsTypeOf<WebException>();
        await Assert.That(inner!.Status).IsEqualTo(WebExceptionStatus.ConnectFailure);
        var missing = await Assert.That(inner.InnerException).IsTypeOf<FileNotFoundException>();
        await Assert.That(missing!.FileName).IsEqualTo(path);
        await Assert.That(missing.InnerException).IsNull();
    }
}
