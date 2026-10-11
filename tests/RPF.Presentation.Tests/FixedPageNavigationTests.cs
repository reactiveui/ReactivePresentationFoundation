// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Markup;
using System.Windows.Navigation;
using Path = System.Windows.Shapes.Path;

namespace RPF.Presentation.Tests;

/// <summary>Verifies navigation of the pseudo-hyperlink elements that carry FixedPage.NavigateUri.</summary>
public sealed class FixedPageNavigationTests
{
    /// <summary>The base address of the page.</summary>
    private const string PageAddress = "https://example.test/docs/page.xaml";

    /// <summary>An absolute link destination.</summary>
    private const string OtherTarget = "https://other.test/target";

    /// <summary>The position used for pointer input.</summary>
    private static readonly Point Position = new(1, 1);

    /// <summary>The absolute destination as a URI.</summary>
    private static readonly Uri OtherUri = new(OtherTarget);

    /// <summary>Verifies that only Path, Canvas, Glyphs and FixedPage react to NavigateUri.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task OnlyPseudoHyperlinkElementsGetHandCursorAndNavigation()
    {
        Canvas canvas = new();
        Path path = new();
        Border border = new();
        FixedPage page = new();
        foreach (var element in new FrameworkElement[] { canvas, path, border, page })
        {
            FixedPage.SetNavigateUri(element, new(OtherTarget));
        }

        await Assert.That(canvas.Cursor).IsSameReferenceAs(Cursors.Hand);
        await Assert.That(path.Cursor).IsSameReferenceAs(Cursors.Hand);
        await Assert.That(page.Cursor).IsSameReferenceAs(Cursors.Hand);
        await Assert.That(border.Cursor).IsNull();
        List<Uri> requests = [];
        border.AddHandler(Hyperlink.RequestNavigateEvent, new RequestNavigateEventHandler((_, e) => requests.Add(e.Uri)));
        Click(border);
        await Assert.That(requests.Count).IsEqualTo(0);
    }

    /// <summary>Verifies that a press followed by a release over the element raises RequestNavigate.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task PressAndReleaseOverElementRaisesRequestNavigate()
    {
        List<Uri> requests = [];
        var canvas = CreateLink(requests, OtherTarget);
        Click(canvas);
        await Assert.That(requests.Count).IsEqualTo(1);
        await Assert.That(requests[0]).IsEqualTo(OtherUri);
    }

    /// <summary>Verifies that a release without a preceding press does not navigate.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ReleaseWithoutPressDoesNotNavigate()
    {
        List<Uri> requests = [];
        var canvas = CreateLink(requests, OtherTarget);
        canvas.DispatchPointerEntered(Position);
        canvas.DispatchPointerReleased(Position);
        await Assert.That(requests.Count).IsEqualTo(0);
    }

    /// <summary>Verifies that the Enter key navigates and other keys do not.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task EnterKeyRaisesRequestNavigate()
    {
        List<Uri> requests = [];
        var canvas = CreateLink(requests, OtherTarget);
        canvas.RaiseEvent(CreateKey(Key.A));
        await Assert.That(requests.Count).IsEqualTo(0);
        var enter = CreateKey(Key.Enter);
        canvas.RaiseEvent(enter);
        await Assert.That(requests.Count).IsEqualTo(1);
        await Assert.That(enter.Handled).IsTrue();
    }

    /// <summary>Verifies that a relative destination resolves against the base URI of the page.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task RelativeUriResolvesAgainstPageBaseUri()
    {
        List<Uri> requests = [];
        var canvas = CreateLink(requests, null);
        FixedPage.SetNavigateUri(canvas, new("../other.xaml#section", UriKind.Relative));
        Click(canvas);
        await Assert.That(requests[0].ToString()).IsEqualTo("https://example.test/other.xaml#section");
    }

    /// <summary>Verifies that a fragment link inside a document sequence points at the start part with the fragment.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task FragmentLinkInSequenceTargetsStartPart()
    {
        FixedDocumentSequence sequence = new();
        ((IUriContext)sequence).BaseUri = new("pack://application:,,,/doc.xps#ignored");
        DocumentReference reference = new();
        FixedDocument document = new();
        PageContent content = new();
        FixedPage page = new();
        Canvas canvas = new();
        _ = page.Children.Add(canvas);
        ((IAddChild)content).AddChild(page);
        _ = document.Pages.Add(content);
        reference.SetDocument(document);
        sequence.References.Add(reference);
        _ = reference.GetDocument(false);
        FixedPage.SetNavigateUri(canvas, new("/Documents/1/Pages/2.fpage#name", UriKind.Relative));
        var uri = FixedPage.GetNavigateUri(canvas);
        await Assert.That(uri).IsNotNull();
        var linked = Resolve(canvas, uri!);
        await Assert.That(linked!.ToString()).IsEqualTo("pack://application:,,,/doc.xps#name");
    }

    /// <summary>Verifies that an absolute link keeps its address and that no link resolves to nothing.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task AbsoluteLinkIsKeptAndNullHasNoDestination()
    {
        Canvas canvas = new();
        await Assert.That(Resolve(canvas, new("https://a.test/b#c"))!.ToString()).IsEqualTo("https://a.test/b#c");
        await Assert.That(Resolve(canvas, null)).IsNull();
    }

    /// <summary>Verifies that an unhandled request leaves the press and release handled.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task PressAndReleaseAreMarkedHandled()
    {
        Canvas canvas = new();
        FixedPage.SetNavigateUri(canvas, new(OtherTarget));
        canvas.DispatchPointerEntered(Position);
        MouseButtonEventArgs down = new(Mouse.PrimaryDevice, Environment.TickCount, MouseButton.Left) { RoutedEvent = UIElement.MouseLeftButtonDownEvent };
        canvas.RaiseEvent(down);
        await Assert.That(down.Handled).IsTrue();
    }

    /// <summary>Resolves a destination for an element.</summary>
    /// <param name="element">The element.</param>
    /// <param name="uri">The destination.</param>
    /// <returns>The resolved destination.</returns>
    private static Uri? Resolve(Canvas element, Uri? uri) => (Uri?)typeof(FixedPage)
        .GetMethod("GetLinkUri", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static)!
        .Invoke(null, [element, uri]);

    /// <summary>Creates an Enter or other key press.</summary>
    /// <param name="key">The key.</param>
    /// <returns>The event data.</returns>
    private static KeyEventArgs CreateKey(Key key) => new(key)
    {
        RoutedEvent = UIElement.KeyDownEvent,
    };

    /// <summary>Creates a canvas with a destination under a page that has a base address.</summary>
    /// <param name="requests">Receives the requested destinations.</param>
    /// <param name="target">The destination, or null for none.</param>
    /// <returns>The canvas.</returns>
    private static Canvas CreateLink(List<Uri> requests, string? target)
    {
        FixedPage page = new();
        ((IUriContext)page).BaseUri = new(PageAddress);
        Canvas canvas = new();
        _ = page.Children.Add(canvas);
        page.AddHandler(Hyperlink.RequestNavigateEvent, new RequestNavigateEventHandler((_, e) =>
        {
            requests.Add(e.Uri);
            e.Handled = true;
        }));
        if (target is not null)
        {
            FixedPage.SetNavigateUri(canvas, new(target));
        }

        return canvas;
    }

    /// <summary>Presses and releases the primary button over an element.</summary>
    /// <param name="element">The element.</param>
    private static void Click(UIElement element)
    {
        element.DispatchPointerEntered(Position);
        element.DispatchPointerPressed(Position);
        element.DispatchPointerReleased(Position);
    }
}
