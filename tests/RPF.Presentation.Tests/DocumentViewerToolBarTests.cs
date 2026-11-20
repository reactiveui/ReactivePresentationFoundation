// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
#if !NATIVE_WPF
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;

namespace RPF.Presentation.Tests;

/// <summary>Checks the PresentationUI resources of the document viewer: the glyphs, the button style, the tool bar and the context menu, and the theme template that uses them.</summary>
[NotInParallel]
public sealed class DocumentViewerToolBarTests
{
    /// <summary>The width of the hosted viewer, which leaves the tool bar room for all its buttons.</summary>
    private const double ViewerWidth = 700;

    /// <summary>The height of the hosted viewer.</summary>
    private const double ViewerHeight = 300;

    /// <summary>The number of buttons of the tool bar.</summary>
    private const int ButtonTotal = 8;

    /// <summary>The name of the button that increases the zoom.</summary>
    private const string ZoomInName = "ZoomInButton";

    /// <summary>The number of tab indexes between the copy button and the zoom in button: the separator takes one.</summary>
    private const int SeparatorTabGap = 2;

    /// <summary>The number of items of the context menu.</summary>
    private const int MenuItemTotal = 4;

    /// <summary>The names of the glyph resources.</summary>
    private static readonly string[] GlyphIds =
    [
        "PUIDocumentViewerCopyButton",
        "PUIDocumentViewerZoomInButton",
        "PUIDocumentViewerZoomOutButton",
        "PUIDocumentViewerPrintButton",
        "PUIDocumentViewerActualSizeButton",
        "PUIDocumentViewerPageWidthButton",
        "PUIDocumentViewerWholePageButton",
        "PUIDocumentViewerTwoPagesButton",
        "PUIDocumentViewerThumbnailButton",
    ];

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

    /// <summary>Every glyph resolves through its key to a frozen drawing brush that draws something.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task GlyphsResolveToFrozenDrawingBrushes()
    {
        foreach (var id in GlyphIds)
        {
            var brush = new FrameworkElement().TryFindResource(Key(id)) as DrawingBrush;
            await Assert.That(brush).IsNotNull();
            await Assert.That(brush!.IsFrozen).IsTrue();
            var drawing = brush.Drawing!;
            await Assert.That(drawing).IsTypeOf<DrawingGroup>();
            await Assert.That(((DrawingGroup)drawing).Children.Count).IsGreaterThan(0);
            await Assert.That(drawing.Bounds.Width).IsGreaterThan(0);
        }
    }

    /// <summary>The button style and the tool bar style resolve with the target types of WPF.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task ButtonStyleAndToolBarStyleResolve()
    {
        var button = new FrameworkElement().TryFindResource(Key("PUIDocumentViewerButtonStyle")) as Style;
        var toolBar = new FrameworkElement().TryFindResource(Key("PUIDocumentViewerToolBarStyleKey")) as Style;
        await Assert.That(button?.TargetType).IsEqualTo(typeof(Button));
        await Assert.That(toolBar?.TargetType).IsEqualTo(typeof(ContentControl));
    }

    /// <summary>The context menu is created for each lookup and runs Copy, Find and the two zoom commands.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task ContextMenuHasTheViewerCommands()
    {
        var first = new FrameworkElement().TryFindResource(Key("PUIDocumentViewerContextMenu")) as ContextMenu;
        var second = new FrameworkElement().TryFindResource(Key("PUIDocumentViewerContextMenu")) as ContextMenu;
        await Assert.That(first).IsNotNull();
        await Assert.That(second).IsNotSameReferenceAs(first);
        await Assert.That(first!.Items.Count).IsEqualTo(MenuItemTotal);
        await Assert.That(((MenuItem)first.Items[0]!).Command).IsSameReferenceAs(ApplicationCommands.Copy);
        await Assert.That(((MenuItem)first.Items[1]!).Command).IsSameReferenceAs(ApplicationCommands.Find);
        await Assert.That(((MenuItem)first.Items[2]!).Command).IsSameReferenceAs(NavigationCommands.IncreaseZoom);
        await Assert.That(((MenuItem)first.Items[MenuItemTotal - 1]!).Command).IsSameReferenceAs(NavigationCommands.DecreaseZoom);
    }

    /// <summary>The theme template of the document viewer shows the tool bar of PresentationUI with its buttons, which run the commands on the viewer.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task ViewerShowsTheToolBarButtons()
    {
        var viewer = Host(new() { Document = new PagedTestDocument() });
        var buttons = new List<Button>();
        Collect(viewer, buttons);
        await Assert.That(buttons.Count).IsEqualTo(ButtonTotal);
        await Assert.That(Named(buttons, "PrintButton").Command).IsSameReferenceAs(ApplicationCommands.Print);
        await Assert.That(Named(buttons, "CopyButton").Command).IsSameReferenceAs(ApplicationCommands.Copy);
        await Assert.That(Named(buttons, ZoomInName).Command).IsSameReferenceAs(NavigationCommands.IncreaseZoom);
        await Assert.That(Named(buttons, "ActualSizeButton").CommandParameter).IsEqualTo("100.0");
        await Assert.That(Named(buttons, "PageWidthButton").Command).IsSameReferenceAs(DocumentViewer.FitToWidthCommand);
        await Assert.That(Named(buttons, "TwoPagesButton").CommandParameter).IsEqualTo("2");
        await Assert.That(Named(buttons, "WholePageButton").CommandParameter).IsEqualTo("1");
        var copy = Named(buttons, "CopyButton");
        await Assert.That(copy.Background).IsTypeOf<DrawingBrush>();
        await Assert.That(copy.Cursor).IsEqualTo(Cursors.Hand);
        await Assert.That(KeyboardNavigation.GetTabIndex(Named(buttons, ZoomInName))).IsEqualTo(KeyboardNavigation.GetTabIndex(copy) + SeparatorTabGap);
    }

    /// <summary>The zoom buttons of the tool bar zoom the viewer.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task ZoomButtonsZoomTheViewer()
    {
        var viewer = Host(new() { Document = new PagedTestDocument() });
        var buttons = new List<Button>();
        Collect(viewer, buttons);
        var before = viewer.Zoom;
        var zoomIn = Named(buttons, ZoomInName);
        await Assert.That(zoomIn.IsEnabled).IsTrue();
        NavigationCommands.IncreaseZoom.Execute(null, zoomIn);
        await Assert.That(viewer.Zoom).IsGreaterThan(before);
    }

    /// <summary>The viewer takes the context menu of PresentationUI from its theme style.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task ViewerHasTheContextMenu()
    {
        var viewer = Host(new() { Document = new PagedTestDocument() });
        await Assert.That(viewer.ContextMenu).IsNotNull();
        await Assert.That(viewer.ContextMenu!.Items.Count).IsEqualTo(MenuItemTotal);
    }

    /// <summary>Creates the key of a resource of the PresentationUI assembly.</summary>
    /// <param name="id">The resource identifier.</param>
    /// <returns>The key.</returns>
    private static ComponentResourceKey Key(string id) => new(typeof(PresentationUIStyleResources), id);

    /// <summary>Puts a viewer in a grid and runs the layout pass.</summary>
    /// <param name="viewer">The viewer.</param>
    /// <returns>The viewer, hosted.</returns>
    private static DocumentViewer Host(DocumentViewer viewer)
    {
        var host = new Grid { Width = ViewerWidth, Height = ViewerHeight };
        _ = host.Children.Add(viewer);
        host.Measure(new(ViewerWidth, ViewerHeight));
        host.Arrange(new(0, 0, ViewerWidth, ViewerHeight));
        host.UpdateLayout();
        return viewer;
    }

    /// <summary>Collects the buttons of a visual tree.</summary>
    /// <param name="root">The root.</param>
    /// <param name="buttons">The list that receives the buttons.</param>
    private static void Collect(DependencyObject root, List<Button> buttons)
    {
        var count = VisualTreeHelper.GetChildrenCount(root);
        for (var index = 0; index < count; index++)
        {
            var child = VisualTreeHelper.GetChild(root, index);
            if (child is Button { Name.Length: > 0 } button)
            {
                buttons.Add(button);
            }

            Collect(child, buttons);
        }
    }

    /// <summary>Finds a button by its name.</summary>
    /// <param name="buttons">The buttons.</param>
    /// <param name="name">The name.</param>
    /// <returns>The button.</returns>
    private static Button Named(List<Button> buttons, string name)
    {
        foreach (var button in buttons)
        {
            if (button.Name == name)
            {
                return button;
            }
        }

        throw new InvalidOperationException("No such button.");
    }
}
#endif
