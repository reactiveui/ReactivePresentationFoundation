// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Reflection;
using System.Windows.Documents;
using System.Windows.Markup;

namespace RPF.Presentation.Tests;

/// <summary>Verifies the navigation to numbered pages and named elements of fixed documents.</summary>
public sealed class FixedDocumentNavigationTests
{
    /// <summary>The name of the element in the second page.</summary>
    private const string TargetName = "target";

    /// <summary>The page width and height.</summary>
    private const double PageSize = 100;

    /// <summary>The number of pages of a test document.</summary>
    private const int PageCount = 2;

    /// <summary>Verifies that a number finds the page with that one-based number.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task NumberFindsPage()
    {
        var document = CreateDocument(out _);
        var found = Find(document, "2", out var root);
        await Assert.That(found).IsSameReferenceAs(document.Pages[1].Child);
        await Assert.That(root).IsSameReferenceAs(document.Pages[1].Child);
        await Assert.That(Find(document, "3", out _)).IsNull();
    }

    /// <summary>Verifies that a name finds the element in its page and an unknown name finds nothing.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task NameFindsElementInPage()
    {
        var document = CreateDocument(out var target);
        var found = Find(document, TargetName, out var root);
        await Assert.That(found).IsSameReferenceAs(target);
        await Assert.That(root).IsSameReferenceAs(document.Pages[1].Child);
        await Assert.That(Find(document, "missing", out _)).IsNull();
    }

    /// <summary>Verifies that a sequence finds pages by global number and elements by name in its documents.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task SequenceFindsPagesAndNamesInChildDocuments()
    {
        var first = CreateDocument(out _);
        var second = CreateDocument(out _);
        FixedDocumentSequence sequence = new();
        DocumentReference firstReference = new();
        firstReference.SetDocument(first);
        DocumentReference secondReference = new();
        secondReference.SetDocument(second);
        sequence.References.Add(firstReference);
        sequence.References.Add(secondReference);
        await Assert.That(Find(sequence, "3", out _)).IsSameReferenceAs(second.Pages[0].Child);
        await Assert.That(Find(sequence, "9", out _)).IsNull();
        await Assert.That(Find(sequence, TargetName, out _)).IsNotNull();
    }

    /// <summary>Verifies that a fixed page finds a named element among its children.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task PageFindsNamedChild()
    {
        var document = CreateDocument(out var target);
        var page = document.Pages[1].Child;
        await Assert.That(Find(page, TargetName, out var root)).IsSameReferenceAs(target);
        await Assert.That(root).IsSameReferenceAs(page);
        await Assert.That(Find(page, "missing", out _)).IsNull();
    }

    /// <summary>Verifies that a fragment navigation of a hosting frame brings the named element into view.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task FragmentNavigationBringsNamedElementIntoView()
    {
        var document = CreateDocument(out var target);
        var requested = false;
        target.RequestBringIntoView += (_, _) => requested = true;
        Frame frame = new() { Content = document };
        _ = frame.Navigate(CreateFragment());
        await Assert.That(requested).IsTrue();
    }

    /// <summary>Verifies that a fragment handled by the application is not navigated again.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task HandledFragmentIsNotNavigatedByTheDocument()
    {
        var document = CreateDocument(out var target);
        var requested = false;
        target.RequestBringIntoView += (_, _) => requested = true;
        Frame frame = new() { Content = document };
        frame.FragmentNavigation += static (_, e) => e.Handled = true;
        _ = frame.Navigate(CreateFragment());
        await Assert.That(requested).IsFalse();
    }

    /// <summary>Verifies that link targets identify the names of a page content.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task LinkTargetsAreSearchedByName()
    {
        PageContent content = new();
        _ = content.LinkTargets.Add(new() { Name = TargetName });
        var method = typeof(PageContent).GetMethod("ContainsID", BindingFlags.NonPublic | BindingFlags.Instance)!;
        await Assert.That((bool)method.Invoke(content, [TargetName])!).IsTrue();
        await Assert.That((bool)method.Invoke(content, ["other"])!).IsFalse();
    }

    /// <summary>Creates the URI that navigates to the named element.</summary>
    /// <returns>The fragment URI.</returns>
    private static Uri CreateFragment() => new($"#{TargetName}", UriKind.Relative);

    /// <summary>Finds an element through the navigation interface of a fixed document or page.</summary>
    /// <param name="host">The document, sequence or page.</param>
    /// <param name="elementId">The element name or page number.</param>
    /// <param name="root">Receives the page that holds the element.</param>
    /// <returns>The element.</returns>
    private static UIElement? Find(object host, string elementId, out FixedPage? root)
    {
        var type = typeof(FixedPage).Assembly.GetType("System.Windows.Documents.IFixedNavigate")!;
        object?[] args = [elementId, null];
        var result = (UIElement?)type.GetMethod("FindElementByID")!.Invoke(host, args);
        root = (FixedPage?)args[1];
        return result;
    }

    /// <summary>Creates a document of two pages, the second of which holds a named canvas.</summary>
    /// <param name="target">Receives the named canvas.</param>
    /// <returns>The document.</returns>
    private static FixedDocument CreateDocument(out Canvas target)
    {
        FixedDocument document = new();
        for (var i = 0; i < PageCount; i++)
        {
            FixedPage page = new() { Width = PageSize, Height = PageSize };
            PageContent content = new();
            ((IAddChild)content).AddChild(page);
            _ = document.Pages.Add(content);
        }

        target = new() { Name = TargetName };
        _ = document.Pages[1].Child.Children.Add(target);
        return document;
    }
}
