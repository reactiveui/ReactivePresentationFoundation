// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
#if !NATIVE_WPF
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;

namespace RPF.Presentation.Tests;

/// <summary>Verifies that a pointer over a page of a paged viewer reaches the text elements and the linked elements of the page.</summary>
[NotInParallel]
public sealed class PagedContentPointerInputTests
{
    /// <summary>The font size, which is the advance of one character and the height of a line.</summary>
    private const double Em = 10;

    /// <summary>The width of the hosted viewer.</summary>
    private const double ViewerWidth = 500;

    /// <summary>The height of the hosted viewer.</summary>
    private const double ViewerHeight = 400;

    /// <summary>The address the test links navigate to.</summary>
    private const string LinkAddress = "https://example.com/";

    /// <summary>The number of characters before the link of the test paragraph.</summary>
    private const int LeadLength = 2;

    /// <summary>The address the test links navigate to, as a URI.</summary>
    private static readonly Uri LinkUri = new(LinkAddress);

    /// <summary>The measurer that was registered before the test.</summary>
    private ITextMeasurer? _previous;

    /// <summary>Installs deterministic text metrics.</summary>
    [Before(Test)]
    public void BeforeTest()
    {
        _previous = TextServices.Measurer;
        TextServices.Measurer = new ContentPointerTextMeasurer();
    }

    /// <summary>Restores the text metrics of the process.</summary>
    [After(Test)]
    public void AfterTest() => TextServices.Measurer = _previous;

    /// <summary>A link on the page of a flow document page viewer is under the pointer, and the pointer leaving it ends the state.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task LinkOnAFlowDocumentPageViewerPageIsUnderThePointer()
    {
        var link = CreateLink();
        var viewer = Host(new FlowDocumentPageViewer { Document = CreateFlowDocument(link) });
        await AssertHoverFollowsTheLink(viewer, link);
    }

    /// <summary>A link on the page of a flow document reader in page mode is under the pointer.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task LinkOnAFlowDocumentReaderPageIsUnderThePointer()
    {
        var link = CreateLink();
        var reader = Host(new FlowDocumentReader { Document = CreateFlowDocument(link), ViewingMode = FlowDocumentReaderViewingMode.Page });
        await AssertHoverFollowsTheLink(reader, link);
    }

    /// <summary>A link on a page of a flow document reader in two page mode is under the pointer.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task LinkOnAFlowDocumentReaderTwoPageIsUnderThePointer()
    {
        var link = CreateLink();
        var reader = Host(new FlowDocumentReader { Document = CreateFlowDocument(link), ViewingMode = FlowDocumentReaderViewingMode.TwoPage });
        await AssertHoverFollowsTheLink(reader, link);
    }

    /// <summary>A link on the page of a flow document reader in scroll mode is under the pointer.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task LinkOnAFlowDocumentReaderScrollPageIsUnderThePointer()
    {
        var link = CreateLink();
        var reader = Host(new FlowDocumentReader { Document = CreateFlowDocument(link), ViewingMode = FlowDocumentReaderViewingMode.Scroll });
        await AssertHoverFollowsTheLink(reader, link);
    }

    /// <summary>A press and release over a link of a page click it, and the click raises the navigation request.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ClickOnALinkOfAPageRequestsNavigation()
    {
        var link = CreateLink();
        var viewer = Host(new FlowDocumentPageViewer { Document = CreateFlowDocument(link) });
        Uri? requested = null;
        viewer.AddHandler(Hyperlink.RequestNavigateEvent, (System.Windows.Navigation.RequestNavigateEventHandler)((_, e) =>
        {
            requested = e.Uri;
            e.Handled = true;
        }));
        var point = PointOverLinkOfFlowPage(viewer);
        viewer.DispatchPointerMoved(point);
        viewer.DispatchPointerPressed(point);
        viewer.DispatchPointerReleased(point);
        await Assert.That(requested).IsEqualTo(LinkUri);
    }

    /// <summary>The window shows the hand cursor over a link of a page.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task WindowShowsTheHandCursorOverALinkOfAPage()
    {
        var shown = await CursorHostScenario.Run(static host =>
        {
            var viewer = new FlowDocumentPageViewer { Document = CreateFlowDocument(CreateLink()) };
            var window = new Window { Width = ViewerWidth, Height = ViewerHeight, Content = viewer };
            window.Show();
            window.UpdateLayout();
            var point = PointOverLinkOfFlowPage(viewer);
            viewer.DispatchPointerMoved(point);
            var over = host.Last;

            // The page fills the room above the tool bar, so the point that is away from the text is on the tool bar.
            viewer.DispatchPointerMoved(new(1, viewer.ActualHeight - 1));
            var away = host.Last;
            window.Close();
            return (over, away);
        });
        await Assert.That(shown.over).IsEqualTo(CursorType.Hand);
        await Assert.That(shown.away).IsEqualTo(CursorType.Arrow);
    }

    /// <summary>Hovers the link of the first page of a viewer and moves away again.</summary>
    /// <param name="viewer">The hosted viewer.</param>
    /// <param name="link">The link of the document.</param>
    /// <returns>The asynchronous assertions.</returns>
    private static async Task AssertHoverFollowsTheLink(FrameworkElement viewer, Hyperlink link)
    {
        var point = PointOverLinkOfFlowPage(viewer);
        viewer.DispatchPointerMoved(point);
        var found = ContainingLink(Mouse.DirectlyOver);
        await Assert.That(found).IsNotNull();
        await Assert.That(found!.NavigateUri).IsEqualTo(link.NavigateUri);
        await Assert.That(found.IsMouseOver).IsTrue();
        await Assert.That(viewer.IsMouseOver).IsTrue();
        viewer.DispatchPointerMoved(new(1, 1));
        await Assert.That(found.IsMouseOver).IsFalse();
    }

    /// <summary>Finds a point over the link of the first flow page that a viewer shows.</summary>
    /// <param name="viewer">The hosted viewer.</param>
    /// <returns>The point relative to the viewer.</returns>
    private static Point PointOverLinkOfFlowPage(FrameworkElement viewer)
    {
        var box = FindBox(viewer) ?? throw new InvalidOperationException("The viewer shows no page text.");
        var rectangle = box.GetCharacterRect(LeadLength);
        return box.TranslatePoint(new(rectangle.X + 1, rectangle.Y + 1), viewer);
    }

    /// <summary>Makes the link of a test document.</summary>
    /// <returns>The link.</returns>
    private static Hyperlink CreateLink() => new(new Run("link")) { NavigateUri = new(LinkAddress) };

    /// <summary>Makes a flow document with a lead and a link.</summary>
    /// <param name="link">The link.</param>
    /// <returns>The document.</returns>
    private static FlowDocument CreateFlowDocument(Hyperlink link)
    {
        var paragraph = new Paragraph();
        paragraph.Inlines.Add(new Run("ab"));
        paragraph.Inlines.Add(link);
        return new(paragraph) { FontSize = Em, PagePadding = new(0) };
    }

    /// <summary>Hosts a viewer in a sized grid and lays it out.</summary>
    /// <typeparam name="T">The type of the viewer.</typeparam>
    /// <param name="viewer">The viewer.</param>
    /// <returns>The viewer in its host.</returns>
    private static T Host<T>(T viewer)
        where T : FrameworkElement
    {
        var host = new Grid { Width = ViewerWidth, Height = ViewerHeight };
        _ = host.Children.Add(viewer);
        if (viewer is Control control)
        {
            _ = control.ApplyTemplate();
        }

        host.Measure(new(ViewerWidth, ViewerHeight));
        host.Arrange(new(0, 0, ViewerWidth, ViewerHeight));
        host.UpdateLayout();
        host.InvalidateMeasure();
        host.UpdateLayout();
        return viewer;
    }

    /// <summary>Finds the rich text box that shows the text of a page inside a visual tree.</summary>
    /// <param name="parent">The root of the search.</param>
    /// <returns>The rich text box, or null when the tree has none.</returns>
    private static RichTextBox? FindBox(DependencyObject parent)
    {
        for (var index = 0; index < VisualTreeHelper.GetChildrenCount(parent); index++)
        {
            var child = VisualTreeHelper.GetChild(parent, index);
            if (child is RichTextBox box)
            {
                return box;
            }

            if (FindBox(child) is { } found)
            {
                return found;
            }
        }

        return null;
    }

    /// <summary>Finds the hyperlink that contains a content element.</summary>
    /// <param name="element">The element, or null.</param>
    /// <returns>The hyperlink, or null when the element is in none.</returns>
    private static Hyperlink? ContainingLink(object? element)
    {
        for (var current = element as DependencyObject; current is not null; current = LogicalTreeHelper.GetParent(current))
        {
            if (current is Hyperlink link)
            {
                return link;
            }
        }

        return null;
    }
}
#endif
