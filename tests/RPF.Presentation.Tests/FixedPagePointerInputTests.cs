// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
#if !NATIVE_WPF
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Shapes;
using ShapePath = System.Windows.Shapes.Path;

namespace RPF.Presentation.Tests;

/// <summary>Verifies that a pointer over a fixed page shown in a document viewer reaches the links of the page.</summary>
[NotInParallel]
public sealed class FixedPagePointerInputTests
{
    /// <summary>The font size, which is the advance of one character and the height of a line.</summary>
    private const double Em = 10;

    /// <summary>The width of the hosted viewer.</summary>
    private const double ViewerWidth = 500;

    /// <summary>The height of the hosted viewer.</summary>
    private const double ViewerHeight = 400;

    /// <summary>The width of the fixed page.</summary>
    private const double PageWidth = 300;

    /// <summary>The height of the fixed page.</summary>
    private const double PageHeight = 200;

    /// <summary>The distance of the elements of the page from its edges.</summary>
    private const double Offset = 20;

    /// <summary>The size of the rectangle with a link.</summary>
    private const double ShapeSize = 40;

    /// <summary>The number of characters before the link of the test text.</summary>
    private const int LeadLength = 2;

    /// <summary>One half, to find the middle of a size.</summary>
    private const double Half = 0.5;

    /// <summary>The number of layout passes that settle the hosted viewer.</summary>
    private const int LayoutPasses = 2;

    /// <summary>The address the test links navigate to.</summary>
    private const string LinkAddress = "https://example.com/";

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

    /// <summary>A hit test over the text of a fixed page finds the link of the text, not an element of the viewer template.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task HitTestOverTheLinkOfAFixedPageFindsTheLink()
    {
        var (viewer, text, _, _) = Host();
        var found = viewer.InputHitTest(PointOver(viewer, text, (LeadLength * Em) + 1));
        await Assert.That(ContainingLink(found)).IsNotNull();
        await Assert.That(ContainingLink(found)!.NavigateUri).IsEqualTo(LinkUri);
    }

    /// <summary>Hovering the link of a fixed page sets its mouse over state, and moving away clears it.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task HoverFollowsTheLinkOfAFixedPage()
    {
        var (viewer, text, _, _) = Host();
        viewer.DispatchPointerMoved(PointOver(viewer, text, (LeadLength * Em) + 1));
        var link = ContainingLink(Mouse.DirectlyOver);
        await Assert.That(link).IsNotNull();
        await Assert.That(link!.IsMouseOver).IsTrue();
        viewer.DispatchPointerMoved(new(1, 1));
        await Assert.That(link.IsMouseOver).IsFalse();
    }

    /// <summary>A press and release over the link of a fixed page raises the navigation request.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ClickOnTheLinkOfAFixedPageRequestsNavigation()
    {
        var (viewer, text, _, _) = Host();
        Uri? requested = null;
        viewer.AddHandler(Hyperlink.RequestNavigateEvent, (System.Windows.Navigation.RequestNavigateEventHandler)((_, e) =>
        {
            requested = e.Uri;
            e.Handled = true;
        }));
        var point = PointOver(viewer, text, (LeadLength * Em) + 1);
        viewer.DispatchPointerMoved(point);
        viewer.DispatchPointerPressed(point);
        viewer.DispatchPointerReleased(point);
        await Assert.That(requested).IsEqualTo(LinkUri);
    }

    /// <summary>A path with a navigation address on a fixed page requests navigation when it is clicked.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ClickOnAShapeWithAnAddressRequestsNavigation()
    {
        var (viewer, _, shape, _) = Host();
        await Assert.That(Click(viewer, shape)).IsEqualTo(LinkUri);
    }

    /// <summary>Glyphs with a navigation address on a fixed page request navigation when they are clicked.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ClickOnGlyphsWithAnAddressRequestsNavigation()
    {
        var (viewer, _, _, glyphs) = Host();
        await Assert.That(Click(viewer, glyphs)).IsEqualTo(LinkUri);
    }

    /// <summary>The window shows the hand cursor over the link of a fixed page and over a path with an address, and the arrow away from them.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task WindowShowsTheHandCursorOverTheLinksOfAFixedPage()
    {
        var shown = await CursorHostScenario.Run(static host =>
        {
            var (viewer, text, shape, _) = Build();
            var window = new Window { Width = ViewerWidth, Height = ViewerHeight, Content = viewer };
            window.Show();
            window.UpdateLayout();
            viewer.DispatchPointerMoved(PointOver(viewer, text, (LeadLength * Em) + 1));
            var overText = host.Last;
            viewer.DispatchPointerMoved(shape.TranslatePoint(new(ShapeSize * Half, ShapeSize * Half), viewer));
            var overShape = host.Last;
            viewer.DispatchPointerMoved(new(1, 1));
            var away = host.Last;
            window.Close();
            return (overText, overShape, away);
        });
        await Assert.That(shown.overText).IsEqualTo(CursorType.Hand);
        await Assert.That(shown.overShape).IsEqualTo(CursorType.Hand);
        await Assert.That(shown.away).IsEqualTo(CursorType.Arrow);
    }

    /// <summary>Presses and releases the primary button over the middle of an element and returns the address of the navigation request.</summary>
    /// <param name="viewer">The hosted viewer.</param>
    /// <param name="element">The element to click.</param>
    /// <returns>The requested address, or null when no navigation was requested.</returns>
    private static Uri? Click(DocumentViewer viewer, FrameworkElement element)
    {
        Uri? requested = null;
        viewer.AddHandler(Hyperlink.RequestNavigateEvent, (System.Windows.Navigation.RequestNavigateEventHandler)((_, e) =>
        {
            requested = e.Uri;
            e.Handled = true;
        }));
        var point = element.TranslatePoint(new(element.ActualWidth * Half, element.ActualHeight * Half), viewer);
        viewer.DispatchPointerMoved(point);
        viewer.DispatchPointerPressed(point);
        viewer.DispatchPointerReleased(point);
        return requested;
    }

    /// <summary>Finds a point over the text of a page.</summary>
    /// <param name="viewer">The hosted viewer.</param>
    /// <param name="text">The text block of the page.</param>
    /// <param name="x">The distance from the left edge of the text block.</param>
    /// <returns>The point relative to the viewer.</returns>
    private static Point PointOver(FrameworkElement viewer, TextBlock text, double x) => text.TranslatePoint(new(x, Em * Half), viewer);

    /// <summary>Hosts a document viewer in a grid and lays it out.</summary>
    /// <returns>The viewer, the text block with the link, the path and the glyphs.</returns>
    private static (DocumentViewer Viewer, TextBlock Text, ShapePath Shape, Glyphs Glyphs) Host()
    {
        var parts = Build();
        var host = new Grid { Width = ViewerWidth, Height = ViewerHeight };
        _ = host.Children.Add(parts.Viewer);
        for (var pass = 0; pass < LayoutPasses; pass++)
        {
            host.InvalidateMeasure();
            host.Measure(new(ViewerWidth, ViewerHeight));
            host.Arrange(new(0, 0, ViewerWidth, ViewerHeight));
            host.UpdateLayout();
        }

        return parts;
    }

    /// <summary>Creates a document viewer that shows a fixed page with a link in text and a path and glyphs with an address.</summary>
    /// <returns>The viewer, the text block with the link, the path and the glyphs.</returns>
    private static (DocumentViewer Viewer, TextBlock Text, ShapePath Shape, Glyphs Glyphs) Build()
    {
        var link = new Hyperlink(new Run("link")) { NavigateUri = LinkUri };
        var text = new TextBlock { FontSize = Em };
        text.Inlines.Add(new Run("ab"));
        text.Inlines.Add(link);
        FixedPage.SetLeft(text, Offset);
        FixedPage.SetTop(text, Offset);
        var shape = new ShapePath { Data = new RectangleGeometry(new(0, 0, ShapeSize, ShapeSize)), Fill = Brushes.Red };
        FixedPage.SetLeft(shape, Offset);
        FixedPage.SetTop(shape, Offset * ShapeSize / Em);
        FixedPage.SetNavigateUri(shape, LinkUri);
        var glyphs = new Glyphs { UnicodeString = "ab", FontRenderingEmSize = Em, Width = ShapeSize, Height = ShapeSize };
        FixedPage.SetLeft(glyphs, PageWidth - ShapeSize - Offset);
        FixedPage.SetTop(glyphs, Offset);
        FixedPage.SetNavigateUri(glyphs, LinkUri);
        var page = new FixedPage { Width = PageWidth, Height = PageHeight };
        _ = page.Children.Add(text);
        _ = page.Children.Add(shape);
        _ = page.Children.Add(glyphs);
        var document = new FixedDocument();
        _ = document.Pages.Add(new PageContent { Child = page });
        var viewer = new DocumentViewer { Document = document };
        return (viewer, text, shape, glyphs);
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
