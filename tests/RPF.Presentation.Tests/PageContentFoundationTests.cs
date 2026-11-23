// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Documents;
using System.Windows.Markup;

namespace RPF.Presentation.Tests;

/// <summary>Verifies the inline fixed-page hosting foundation.</summary>
public sealed class PageContentFoundationTests
{
    /// <summary>Verifies empty content and stable destination collection identity.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task EmptyContentHasNoPageAndStableLinkTargets()
    {
        var content = new PageContent();
        await Assert.That(content.Child).IsNull();
        await Assert.That(content.GetPageRoot(false)).IsNull();
        await Assert.That(content.GetPageRoot(true)).IsNull();
        await Assert.That(content.LinkTargets).IsSameReferenceAs(content.LinkTargets);
        await Assert.That(content.LinkTargets.Count).IsEqualTo(0);
        var completed = false;
        content.GetPageRootCompleted += (_, _) => completed = true;
        content.GetPageRootAsync(false);
        content.GetPageRootAsyncCancel();
        await Assert.That(completed).IsFalse();
    }

    /// <summary>Verifies single logical ownership without adding a visual child.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task InlinePageIsLogicalChildAndCannotBeReplaced()
    {
        var content = new PageContent();
        var page = new FixedPage();
        ((IAddChild)content).AddChild(page);
        await Assert.That(content.Child).IsSameReferenceAs(page);
        await Assert.That(page.Parent).IsSameReferenceAs(content);
        await Assert.That(VisualTreeHelper.GetParent(page)).IsNull();
        var children = LogicalTreeHelper.GetChildren(content).GetEnumerator();
        await Assert.That(children.MoveNext()).IsTrue();
        await Assert.That(children.Current).IsSameReferenceAs(page);
        await Assert.That(children.MoveNext()).IsFalse();
        await Assert.That(content.GetPageRoot(false)).IsSameReferenceAs(page);
        await Assert.That(content.GetPageRoot(true)).IsSameReferenceAs(page);
        await Assert.That(() => content.Child = page).Throws<InvalidOperationException>();
        await Assert.That(() => content.Child = null!).Throws<ArgumentNullException>();
        var invalidChild = new object();
        await Assert.That(() => ((IAddChild)content).AddChild(invalidChild)).Throws<ArgumentException>();
        await Assert.That(() => ((IAddChild)content).AddChild(null!)).Throws<ArgumentNullException>();
    }

    /// <summary>Verifies whitespace handling and independent URI-context storage.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task MarkupTextAndBaseUriFollowContentContract()
    {
        var content = new PageContent();
        ((IAddChild)content).AddText(" \r\n\t");
        var error = await Assert.That(() => ((IAddChild)content).AddText("page")).Throws<ArgumentException>();
        await Assert.That(error!.ParamName).IsNull();
        ((IAddChild)content).AddText(null!);
        var uri = new Uri("https://example.test/pages/");
        ((IUriContext)content).BaseUri = uri;
        await Assert.That(((IUriContext)content).BaseUri).IsEqualTo(uri);
        await Assert.That(content.ShouldSerializeChild(null!)).IsFalse();
        var manager = new XamlDesignerSerializationManager(null!);
        await Assert.That(content.ShouldSerializeChild(manager)).IsTrue();
    }

    /// <summary>Verifies queued completion, duplicate coalescing, and immediate cached completion.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task AsyncRequestPublishesPageAndCachesResult()
    {
        const int expectedNotifications = 2;
        var page = new FixedPage();
        var content = new PageContent { Child = page };
        var completion = new TaskCompletionSource<GetPageRootCompletedEventArgs>(TaskCreationOptions.RunContinuationsAsynchronously);
        var notifications = 0;
        content.GetPageRootCompleted += (_, e) =>
        {
            notifications++;
            _ = completion.TrySetResult(e);
        };
        content.GetPageRootAsync(false);
        content.GetPageRootAsync(false);
        await Assert.That(notifications).IsEqualTo(0);
        var result = await completion.Task;
        await Assert.That(result.Result).IsSameReferenceAs(page);
        await Assert.That(result.Cancelled).IsFalse();
        await Assert.That(result.Error).IsNull();
        await Assert.That(result.UserState).IsNull();
        await Assert.That(notifications).IsEqualTo(1);
        content.GetPageRootAsync(false);
        await Assert.That(notifications).IsEqualTo(expectedNotifications);
    }

    /// <summary>Verifies cancellation is delivered asynchronously and leaves the inline page intact.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task CancellationPublishesCancelledResult()
    {
        var page = new FixedPage();
        var content = new PageContent { Child = page };
        var completion = new TaskCompletionSource<GetPageRootCompletedEventArgs>(TaskCreationOptions.RunContinuationsAsynchronously);
        content.GetPageRootCompleted += (_, e) => completion.SetResult(e);
        content.GetPageRootAsync(true);
        content.GetPageRootAsyncCancel();
        var result = await completion.Task;
        await Assert.That(result.Cancelled).IsTrue();
        await Assert.That(() => result.Result).Throws<InvalidOperationException>();
        await Assert.That(content.GetPageRoot(false)).IsSameReferenceAs(page);
    }

    /// <summary>Verifies a synchronous request drains an outstanding page request before returning.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task SynchronousRequestWaitsForPendingCompletion()
    {
        var page = new FixedPage();
        var content = new PageContent { Child = page };
        GetPageRootCompletedEventArgs? completed = null;
        content.GetPageRootCompleted += (_, e) => completed = e;
        content.GetPageRootAsync(false);
        var root = content.GetPageRoot(false);
        await Assert.That(root).IsSameReferenceAs(page);
        await Assert.That(completed).IsNotNull();
        await Assert.That(completed!.Result).IsSameReferenceAs(page);
        await Assert.That(completed!.Cancelled).IsFalse();
    }

    /// <summary>A page that is already the logical child of one content cannot become the child of another.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task PageOfAnotherContentCannotBecomeTheChild()
    {
        var page = new FixedPage();
        var owner = new PageContent { Child = page };
        var other = new PageContent();

        await Assert.That(() => other.Child = page).Throws<InvalidOperationException>();
        await Assert.That(page.Parent).IsSameReferenceAs(owner);
        await Assert.That(owner.GetPageRoot(false)).IsSameReferenceAs(page);
    }

    /// <summary>Verifies completion handlers can start a fresh forced request before returning.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task CompletionHandlerCanRequestAnotherPageRoot()
    {
        const int expectedNotifications = 2;
        var page = new FixedPage();
        var content = new PageContent { Child = page };
        var completion = new TaskCompletionSource<GetPageRootCompletedEventArgs>(TaskCreationOptions.RunContinuationsAsynchronously);
        var notifications = 0;
        content.GetPageRootCompleted += (_, e) =>
        {
            notifications++;
            if (notifications == 1)
            {
                content.GetPageRootAsync(true);
            }
            else
            {
                completion.SetResult(e);
            }
        };
        content.GetPageRootAsync(false);
        var result = await completion.Task;
        await Assert.That(result.Result).IsSameReferenceAs(page);
        await Assert.That(notifications).IsEqualTo(expectedNotifications);
    }
}
