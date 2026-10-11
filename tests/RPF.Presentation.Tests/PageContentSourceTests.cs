// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Documents;

namespace RPF.Presentation.Tests;

/// <summary>Verifies source metadata and the independent inline-page cache contract.</summary>
public sealed class PageContentSourceTests
{
    /// <summary>The deadline for dispatcher page-root completion.</summary>
    private const int CompletionTimeoutSeconds = 10;

    /// <summary>Verifies the canonical URI dependency property and nullable default.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task SourceMetadataUsesNullableUriAndPageContentOwner()
    {
        var content = new PageContent();
        await Assert.That(PageContent.SourceProperty.Name).IsEqualTo(nameof(PageContent.Source));
        await Assert.That(PageContent.SourceProperty.PropertyType).IsEqualTo(typeof(Uri));
        await Assert.That(PageContent.SourceProperty.OwnerType).IsEqualTo(typeof(PageContent));
        await Assert.That(PageContent.SourceProperty.GetMetadata(typeof(PageContent)).DefaultValue).IsNull();
        await Assert.That(PageContent.SourceProperty.GetMetadata(typeof(PageContent)).PropertyChangedCallback).IsNotNull();
        await Assert.That(content.Source).IsNull();
        var source = new Uri("pages/first.fpage", UriKind.Relative);
        content.Source = source;
        await Assert.That(content.Source).IsSameReferenceAs(source);
        await Assert.That(content.Child).IsNull();
    }

    /// <summary>Verifies an inline page takes precedence over a source URI even during forced requests.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task InlineChildWinsSourceBeforeAndAfterLoading()
    {
        var source = new Uri("https://example.test/never-loaded.fpage");
        var page = new FixedPage();
        var content = new PageContent { Source = source, Child = page };
        await Assert.That(content.GetPageRoot(false)).IsSameReferenceAs(page);
        await Assert.That(content.GetPageRoot(true)).IsSameReferenceAs(page);
        content.Source = new("replacement.fpage", UriKind.Relative);
        await Assert.That(content.Child).IsSameReferenceAs(page);
        await Assert.That(LogicalTreeHelper.GetParent(page)).IsSameReferenceAs(content);
        await Assert.That(content.GetPageRoot(true)).IsSameReferenceAs(page);
    }

    /// <summary>Verifies only effective reference changes invalidate the inline page cache.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task SourceInvalidationDistinguishesSameAndEqualUriInstances()
    {
        var content = new PageContent { Child = new() };
        _ = content.GetPageRoot(false);
        var source = new Uri("https://example.test/page.fpage");
        content.Source = source;
        await AssertRequestTiming(content, true);
        content.Source = source;
        await AssertRequestTiming(content, false);
        content.Source = new(source.AbsoluteUri);
        await AssertRequestTiming(content, true);
        content.Source = null!;
        await AssertRequestTiming(content, true);
        await Assert.That(content.Child).IsNotNull();
    }

    /// <summary>Verifies changing the source neither cancels nor replaces a pending inline request.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task SourceChangePreservesPendingInlineRequestAndItsCompletionCache()
    {
        var page = new FixedPage();
        var content = new PageContent { Child = page };
        var completion = new TaskCompletionSource<GetPageRootCompletedEventArgs>(TaskCreationOptions.RunContinuationsAsynchronously);
        void OnCompleted(object _, GetPageRootCompletedEventArgs e) => completion.TrySetResult(e);
        content.GetPageRootCompleted += OnCompleted;
        content.GetPageRootAsync(false);
        content.Source = new("https://example.test/new-source.fpage");
        var result = await completion.Task.WaitAsync(TimeSpan.FromSeconds(CompletionTimeoutSeconds));
        content.GetPageRootCompleted -= OnCompleted;
        await Assert.That(result.Cancelled).IsFalse();
        await Assert.That(result.Error).IsNull();
        await Assert.That(result.Result).IsSameReferenceAs(page);
        await Assert.That(content.Child).IsSameReferenceAs(page);
        await AssertRequestTiming(content, false);
    }

    /// <summary>Checks whether a non-forced request completes synchronously from cache or on the dispatcher.</summary>
    /// <param name="content">The inline content.</param>
    /// <param name="deferred">Whether the result should be deferred.</param>
    /// <returns>The assertion task.</returns>
    private static async Task AssertRequestTiming(PageContent content, bool deferred)
    {
        var completion = new TaskCompletionSource<GetPageRootCompletedEventArgs>(TaskCreationOptions.RunContinuationsAsynchronously);
        void OnCompleted(object _, GetPageRootCompletedEventArgs e) => completion.TrySetResult(e);
        content.GetPageRootCompleted += OnCompleted;
        try
        {
            content.GetPageRootAsync(false);
            await Assert.That(completion.Task.IsCompleted).IsEqualTo(!deferred);
            var result = await completion.Task.WaitAsync(TimeSpan.FromSeconds(CompletionTimeoutSeconds));
            await Assert.That(result.Cancelled).IsFalse();
            await Assert.That(result.Error).IsNull();
            await Assert.That(result.Result).IsSameReferenceAs(content.Child);
        }
        finally
        {
            content.GetPageRootCompleted -= OnCompleted;
        }
    }
}
