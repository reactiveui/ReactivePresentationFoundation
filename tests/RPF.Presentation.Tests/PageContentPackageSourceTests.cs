// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Diagnostics.CodeAnalysis;
using System.IO;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Windows.Documents;
using System.Windows.Markup;

namespace RPF.Presentation.Tests;

/// <summary>Checks package-backed PageContent source loading against seeded-schema WPF.</summary>
[NotInParallel]
public sealed class PageContentPackageSourceTests
{
    /// <summary>The XPS fixed-page namespace.</summary>
    private const string FixedNamespace = "http://schemas.microsoft.com/xps/2005/06";

    /// <summary>The first page fixture.</summary>
    private const string FirstPage = $"<FixedPage xmlns='{FixedNamespace}' Width='100' Height='200' xml:lang='en-US'/>";

    /// <summary>The second page fixture.</summary>
    private const string SecondPage = $"<FixedPage xmlns='{FixedNamespace}' Width='300' Height='400' xml:lang='en-US'/>";

    /// <summary>The deadline for dispatcher completion.</summary>
    private const int TimeoutSeconds = 10;

    /// <summary>The first relative page URI.</summary>
    private const string PageName = "page.fpage";

    /// <summary>The second relative page URI.</summary>
    private const string NextPageName = "next.fpage";

    /// <summary>Source loads are cached while retained and appear in the logical tree.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task RelativeSourceCachesPageAndPublishesLogicalChild()
    {
        const double expectedWidth = 100;
        using var fixture = new XpsFixedPageMaterializerTests.Fixture(FirstPage);
        var content = CreateContent(fixture.PartPackUri, PageName);
        await Assert.That(LogicalChildren(content).Count).IsEqualTo(0);
        var page = content.GetPageRoot(false);
        await Assert.That(page).IsNotNull();
        await Assert.That(page.Width).IsEqualTo(expectedWidth);
        await Assert.That(content.Child).IsNull();
        await Assert.That(content.GetPageRoot(false)).IsSameReferenceAs(page);
        await Assert.That(LogicalTreeHelper.GetParent(page)).IsSameReferenceAs(content);
        await Assert.That(LogicalChildren(content)[0]).IsSameReferenceAs(page);
        await Assert.That(((IUriContext)page).BaseUri).IsEqualTo(fixture.PartPackUri);
    }

    /// <summary>Source-loaded page ownership participates in fixed-document position lookup.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task SourcePageMapsToItsFixedDocumentPosition()
    {
        using var fixture = new XpsFixedPageMaterializerTests.Fixture(FirstPage);
        var content = CreateContent(fixture.PartPackUri, PageName);
        var document = new FixedDocument();
        document.BeginInit();
        _ = document.Pages.Add(content);
        document.EndInit();
        var page = content.GetPageRoot(false);
        var paginator = (DynamicDocumentPaginator)document.DocumentPaginator;
        var position = paginator.GetObjectPosition(page);
        await Assert.That(position).IsNotSameReferenceAs(ContentPosition.Missing);
        await Assert.That(paginator.GetPageNumber(position)).IsEqualTo(0);
    }

    /// <summary>The internal owner check handles loaded pages and rejects a null argument.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task SourceOwnerCheckRecognizesPageAndRejectsNull()
    {
        using var fixture = new XpsFixedPageMaterializerTests.Fixture(FirstPage);
        var content = CreateContent(fixture.PartPackUri, PageName);
        var page = content.GetPageRoot(false);
        var method = typeof(PageContent).GetMethod("IsOwnerOf", BindingFlags.Instance | BindingFlags.NonPublic)!;
        await Assert.That((bool)method.Invoke(content, [page])!).IsTrue();
        await Assert.That((bool)method.Invoke(content, [new FixedPage()])!).IsFalse();
        Exception? failure = null;
        try
        {
            _ = method.Invoke(content, [null]);
        }
        catch (TargetInvocationException exception)
        {
            failure = exception.InnerException;
        }

        await Assert.That(failure).IsTypeOf<ArgumentNullException>();
    }

    /// <summary>Forced reload constructs another page and updates the weak cache.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ForceReloadReplacesTheCachedPage()
    {
        using var fixture = new XpsFixedPageMaterializerTests.Fixture(FirstPage);
        var content = CreateContent(fixture.PartPackUri, PageName);
        var first = content.GetPageRoot(false);
        var second = content.GetPageRoot(true);
        await Assert.That(second).IsNotSameReferenceAs(first);
        await Assert.That(content.GetPageRoot(false)).IsSameReferenceAs(second);
        await Assert.That(LogicalChildren(content)[0]).IsSameReferenceAs(second);
        await Assert.That(LogicalTreeHelper.GetParent(first)).IsSameReferenceAs(content);
    }

    /// <summary>The source cache does not keep a page alive after callers release it.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    [SuppressMessage("Performance", "PSH1021", Justification = "Deterministic collection is necessary to verify WPF's weak page-cache lifetime while PageContent remains alive.")]
    public async Task SourceCacheDoesNotStronglyRetainPage()
    {
        const int attempts = 3;
        using var fixture = new XpsFixedPageMaterializerTests.Fixture(FirstPage);
        var content = CreateContent(fixture.PartPackUri, PageName);
        var weak = LoadWeakPage(content);
        for (var index = 0; index < attempts && IsAlive(weak); index++)
        {
            GC.Collect(GC.MaxGeneration, GCCollectionMode.Forced, true, true);
            GC.WaitForPendingFinalizers();
            GC.Collect(GC.MaxGeneration, GCCollectionMode.Forced, true, true);
        }

        await Assert.That(IsAlive(weak)).IsFalse();
        await Assert.That(LogicalChildren(content).Count).IsEqualTo(0);
        await Assert.That(content.GetPageRoot(false)).IsNotNull();
    }

    /// <summary>Changing Source resolves the new URI relative to the same containing part.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task SourceChangeInvalidatesCacheAndResolvesNewPart()
    {
        const double expectedWidth = 300;
        using var fixture = new XpsFixedPageMaterializerTests.Fixture(FirstPage);
        fixture.AddPage(NextPageName, SecondPage);
        var content = CreateContent(fixture.PartPackUri, PageName);
        var first = content.GetPageRoot(false);
        content.Source = new(NextPageName, UriKind.Relative);
        await Assert.That(LogicalChildren(content).Count).IsEqualTo(0);
        await Assert.That(LogicalTreeHelper.GetParent(first)).IsSameReferenceAs(content);
        var second = content.GetPageRoot(false);
        await Assert.That(second).IsNotSameReferenceAs(first);
        await Assert.That(second.Width).IsEqualTo(expectedWidth);
        await Assert.That(((IUriContext)second).BaseUri).IsEqualTo(new(fixture.PartPackUri, NextPageName));
        await Assert.That(LogicalChildren(content)[0]).IsSameReferenceAs(second);
    }

    /// <summary>Setting the same source reference retains the cache while a distinct equal URI invalidates it.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task SourceReferenceChangesInvalidateThePageCache()
    {
        using var fixture = new XpsFixedPageMaterializerTests.Fixture(FirstPage);
        var content = CreateContent(fixture.PartPackUri, PageName);
        var source = content.Source;
        var first = content.GetPageRoot(false);
        content.Source = source;
        await Assert.That(content.GetPageRoot(false)).IsSameReferenceAs(first);
        content.Source = new(PageName, UriKind.Relative);
        var second = content.GetPageRoot(false);
        await Assert.That(second).IsNotSameReferenceAs(first);
        content.Source = null!;
        await Assert.That(LogicalChildren(content).Count).IsEqualTo(0);
        await Assert.That(content.GetPageRoot(false)).IsNull();
    }

    /// <summary>An asynchronous request retains its original source even if Source changes before dispatch.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task PendingRequestUsesSourceCapturedBeforeChange()
    {
        const double firstWidth = 100;
        using var fixture = new XpsFixedPageMaterializerTests.Fixture(FirstPage);
        fixture.AddPage(NextPageName, SecondPage);
        var content = CreateContent(fixture.PartPackUri, PageName);
        var completion = NewCompletion(content);
        content.GetPageRootAsync(false);
        content.Source = new(NextPageName, UriKind.Relative);
        var result = await completion.Task.WaitAsync(TimeSpan.FromSeconds(TimeoutSeconds));
        await Assert.That(result.Cancelled).IsFalse();
        await Assert.That(result.Error).IsNull();
        await Assert.That(result.Result.Width).IsEqualTo(firstWidth);
        await Assert.That(content.GetPageRoot(false)).IsSameReferenceAs(result.Result);
    }

    /// <summary>A retained cached source page completes a non-forced async request synchronously.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task CachedSourceCompletesAsyncRequestSynchronously()
    {
        using var fixture = new XpsFixedPageMaterializerTests.Fixture(FirstPage);
        var content = CreateContent(fixture.PartPackUri, PageName);
        var page = content.GetPageRoot(false);
        var completion = NewCompletion(content);
        content.GetPageRootAsync(false);
        await Assert.That(completion.Task.IsCompleted).IsTrue();
        var result = await completion.Task.WaitAsync(TimeSpan.FromSeconds(TimeoutSeconds));
        await Assert.That(result.Result).IsSameReferenceAs(page);
    }

    /// <summary>A queued source request reports cancellation through its completion event.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task CancellingQueuedSourceRequestCompletesAsCancelled()
    {
        using var fixture = new XpsFixedPageMaterializerTests.Fixture(FirstPage);
        var content = CreateContent(fixture.PartPackUri, PageName);
        var completion = NewCompletion(content);
        content.GetPageRootAsync(false);
        content.GetPageRootAsyncCancel();
        await Assert.That(completion.Task.IsCompleted).IsFalse();
        var result = await completion.Task.WaitAsync(TimeSpan.FromSeconds(TimeoutSeconds));
        await Assert.That(result.Cancelled).IsTrue();
        await Assert.That(result.Error).IsNull();
        await Assert.That(() => result.Result).Throws<InvalidOperationException>();
    }

    /// <summary>Package-boundary failures are returned by an asynchronous source request.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task AsyncPackageEscapeReportsFileFormatError()
    {
        using var fixture = new XpsFixedPageMaterializerTests.Fixture(FirstPage);
        var content = CreateContent(fixture.PartPackUri, "https://outside.test/page.fpage");
        var completion = NewCompletion(content);
        content.GetPageRootAsync(false);
        var result = await completion.Task.WaitAsync(TimeSpan.FromSeconds(TimeoutSeconds));
        await Assert.That(result.Cancelled).IsFalse();
        await Assert.That(result.Error).IsTypeOf<FileFormatException>();
    }

    /// <summary>An absent part in a registered package reports the package lookup failure.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task MissingPackagePartFailsSynchronously()
    {
        using var fixture = new XpsFixedPageMaterializerTests.Fixture(FirstPage);
        var content = CreateContent(fixture.PartPackUri, "missing.fpage");
        await Assert.That(() => content.GetPageRoot(false)).Throws<InvalidOperationException>();
    }

    /// <summary>An empty relative source resolves to the base part itself.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task EmptySourceResolvesToBasePart()
    {
        const double expectedWidth = 100;
        using var fixture = new XpsFixedPageMaterializerTests.Fixture(FirstPage);
        var content = CreateContent(fixture.PartPackUri, string.Empty);
        var page = content.GetPageRoot(false);
        await Assert.That(page.Width).IsEqualTo(expectedWidth);
        await Assert.That(((IUriContext)page).BaseUri).IsEqualTo(fixture.PartPackUri);
    }

    /// <summary>A fragment-only source cannot escape into a non-package application base.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task FragmentOnlySourceIsRejectedByPackageBoundary()
    {
        using var fixture = new XpsFixedPageMaterializerTests.Fixture(FirstPage);
        var content = CreateContent(fixture.PartPackUri, "#target");
        await Assert.That(() => content.GetPageRoot(false)).Throws<FileFormatException>();
    }

    /// <summary>Creates a source-backed page content with an explicit package base.</summary>
    /// <param name="baseUri">The base part URI.</param>
    /// <param name="source">The relative or absolute source.</param>
    /// <returns>The configured content object.</returns>
    private static PageContent CreateContent(Uri baseUri, string source)
    {
        var content = new PageContent { Source = new(source, UriKind.RelativeOrAbsolute) };
        ((IUriContext)content).BaseUri = baseUri;
        return content;
    }

    /// <summary>Loads a page without retaining a strong reference in the calling frame.</summary>
    /// <param name="content">The source-backed page content.</param>
    /// <returns>A weak observer for the loaded page.</returns>
    [MethodImpl(MethodImplOptions.NoInlining)]
    private static WeakReference<FixedPage> LoadWeakPage(PageContent content) => new(content.GetPageRoot(false));

    /// <summary>Checks a weak observer without retaining its target in the calling frame.</summary>
    /// <param name="page">The weak observer.</param>
    /// <returns>Whether the target remains alive.</returns>
    [MethodImpl(MethodImplOptions.NoInlining)]
    private static bool IsAlive(WeakReference<FixedPage> page) => page.TryGetTarget(out _);

    /// <summary>Captures one page completion.</summary>
    /// <param name="content">The source-backed content.</param>
    /// <returns>The completion source.</returns>
    private static TaskCompletionSource<GetPageRootCompletedEventArgs> NewCompletion(PageContent content)
    {
        var completion = new TaskCompletionSource<GetPageRootCompletedEventArgs>(TaskCreationOptions.RunContinuationsAsynchronously);
        content.GetPageRootCompleted += (_, result) => completion.TrySetResult(result);
        return completion;
    }

    /// <summary>Snapshots the current logical children.</summary>
    /// <param name="content">The page content.</param>
    /// <returns>The logical child objects.</returns>
    private static List<object> LogicalChildren(PageContent content)
    {
        var result = new List<object>();
        foreach (var child in LogicalTreeHelper.GetChildren(content))
        {
            result.Add(child);
        }

        return result;
    }
}
