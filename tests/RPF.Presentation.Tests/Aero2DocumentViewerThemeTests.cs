// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
#if !NATIVE_WPF
using System.Windows.Controls.Primitives;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Shapes;

namespace RPF.Presentation.Tests;

/// <summary>
/// Checks the theme style of <see cref="DocumentViewer"/> from the Aero2 theme dictionary: the template tree, the parts that the viewer fills, the values
/// of the style, the scrolling of the pages and the style of the container of a page.
/// </summary>
[NotInParallel]
public sealed class Aero2DocumentViewerThemeTests
{
    /// <summary>The width of the hosted viewer.</summary>
    private const double ViewerWidth = 300;

    /// <summary>The height of the hosted viewer.</summary>
    private const double ViewerHeight = 200;

    /// <summary>The number of pages of the test document.</summary>
    private const int PageTotal = 3;

    /// <summary>The height of the shadow below the tool bar.</summary>
    private const double ShadowHeight = 10;

    /// <summary>The size of the gap and the shadow around a page.</summary>
    private const double PageShadow = 5;

    /// <summary>The number two: a span, a column, a row and a page number of the tests.</summary>
    private const int Pair = 2;

    /// <summary>The opacity of the shadow of a page.</summary>
    private const double ShadowOpacity = 0.35;

    /// <summary>The count of the rows of the grid of the template.</summary>
    private const int RowTotal = 3;

    /// <summary>The distance of one line step.</summary>
    private const double LineStep = 16;

    /// <summary>The position of the scroll viewer in the grid of the template.</summary>
    private const int ContentIndex = 1;

    /// <summary>The position of the find tool bar host in the grid of the template.</summary>
    private const int FindIndex = 3;

    /// <summary>The tab index of the find tool bar host.</summary>
    private const int FindTabIndex = 2;

    /// <summary>The offset the tests scroll to.</summary>
    private const double ScrollTarget = 120;

    /// <summary>The factor of the zoom the tests set.</summary>
    private const double DoubleZoom = 200;

    /// <summary>The count of the children of the template of the page container: the border and two shadows.</summary>
    private const int ContainerChildren = 3;

    /// <summary>The name of the scroll viewer of the template.</summary>
    private const string ContentHostName = "PART_ContentHost";

    /// <summary>The name of the find tool bar host of the template.</summary>
    private const string FindHostName = "PART_FindToolBarHost";

    /// <summary>The length of a star row.</summary>
    private static readonly GridLength StarLength = new(1, GridUnitType.Star);

    /// <summary>The length of the gap around a page.</summary>
    private static readonly GridLength ShadowLength = new(PageShadow);

    /// <summary>The thickness of the border of a page.</summary>
    private static readonly Thickness OneThickness = new(1);

    /// <summary>The end point of the gradient of the shadow of the tool bar.</summary>
    private static readonly Point BottomPoint = new(0, 1);

    /// <summary>The template of the viewer is a border around a grid of the tool bar host, the scroll viewer, the shadow and the find tool bar host.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task TemplateHasTheToolBarContentShadowAndFindHost()
    {
        var viewer = Host(new());
        await Assert.That(DependencyPropertyHelper.GetValueSource(viewer, Control.TemplateProperty).BaseValueSource).IsEqualTo(BaseValueSource.DefaultStyle);
        var border = (Border)VisualTreeHelper.GetChild(viewer, 0);
        await Assert.That(border.Focusable).IsFalse();
        await Assert.That(border.BorderThickness).IsEqualTo(viewer.BorderThickness);
        var grid = (Grid)border.Child;
        await Assert.That(grid.Background).IsSameReferenceAs(viewer.Background);
        await Assert.That(KeyboardNavigation.GetTabNavigation(grid)).IsEqualTo(KeyboardNavigationMode.Local);
        await Assert.That(grid.RowDefinitions.Count).IsEqualTo(RowTotal);
        await Assert.That(grid.ColumnDefinitions.Count).IsEqualTo(1);
        await Assert.That(grid.RowDefinitions[0].Height).IsEqualTo(GridLength.Auto);
        await Assert.That(grid.RowDefinitions[1].Height).IsEqualTo(StarLength);
        await Assert.That(grid.RowDefinitions[2].Height).IsEqualTo(GridLength.Auto);
        await Assert.That(grid.Children[0]).IsTypeOf<ContentControl>();
        await Assert.That(grid.Children[ContentIndex]).IsSameReferenceAs(Part<ScrollViewer>(viewer, ContentHostName));
        await Assert.That(grid.Children[2]).IsTypeOf<DockPanel>();
        await Assert.That(grid.Children[FindIndex]).IsSameReferenceAs(Part<ContentControl>(viewer, FindHostName));
        await Assert.That(grid.Children.Count).IsEqualTo(FindIndex + 1);
    }

    /// <summary>The style gives the viewer the colors of the system and no focus visual.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task StyleSetsTheSystemColorsAndNoFocusVisual()
    {
        var viewer = Host(new());
        await Assert.That(viewer.Foreground).IsSameReferenceAs(SystemColors.WindowTextBrush);
        await Assert.That(viewer.Background).IsSameReferenceAs(SystemColors.ControlBrush);
        await Assert.That(viewer.FocusVisualStyle).IsNull();
    }

    /// <summary>The scroll viewer of the template shows the pages as its scrolling content and takes the tab stop of the template.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task ScrollViewerPartHoldsThePagesAndScrollsThem()
    {
        var viewer = Host(new());
        var content = Part<ScrollViewer>(viewer, ContentHostName);
        await Assert.That(content.CanContentScroll).IsTrue();
        await Assert.That(content.HorizontalScrollBarVisibility).IsEqualTo(ScrollBarVisibility.Auto);
        await Assert.That(content.IsTabStop).IsTrue();
        await Assert.That(content.Focusable).IsFalse();
        await Assert.That(KeyboardNavigation.GetTabIndex(content)).IsEqualTo(1);
        await Assert.That(content.Content).IsNotNull();
        await Assert.That(content.Content).IsTypeOf<FrameworkElement>();
        await Assert.That(content.Content).IsAssignableTo<IScrollInfo>();
        await Assert.That(viewer.PageViews.Count).IsEqualTo(0);
        var shown = HostWithDocument();
        await Assert.That(shown.PageViews.Count).IsEqualTo(1);
        await Assert.That(shown.PageViews[0].IsDescendantOf(Part<ScrollViewer>(shown, ContentHostName))).IsTrue();
    }

    /// <summary>The find tool bar host and the tool bar host take the focusable value of the viewer, and the host of the find tool bar has the last tab index.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task HostsTakeTheFocusableValueOfTheViewer()
    {
        var viewer = Host(new());
        var find = Part<ContentControl>(viewer, FindHostName);
        await Assert.That(find.Focusable).IsEqualTo(viewer.Focusable);
        await Assert.That(KeyboardNavigation.GetTabIndex(find)).IsEqualTo(FindTabIndex);
        var tools = (ContentControl)((Grid)((Border)VisualTreeHelper.GetChild(viewer, 0)).Child).Children[0];
        await Assert.That(tools.Focusable).IsEqualTo(viewer.Focusable);
        await Assert.That(KeyboardNavigation.GetTabIndex(tools)).IsEqualTo(0);
        viewer.Focusable = false;
        await Assert.That(find.Focusable).IsFalse();
        await Assert.That(tools.Focusable).IsFalse();
    }

    /// <summary>The shadow below the tool bar saves the room of the vertical scroll bar and fades from translucent black to transparent.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task ShadowSavesTheScrollBarRoomAndFades()
    {
        var viewer = Host(new());
        var grid = (Grid)((Border)VisualTreeHelper.GetChild(viewer, 0)).Child;
        var shadow = (DockPanel)grid.Children[2];
        await Assert.That(Grid.GetRow(shadow)).IsEqualTo(1);
        var room = (FrameworkElement)shadow.Children[0];
        await Assert.That(DockPanel.GetDock(room)).IsEqualTo(Dock.Right);
        await Assert.That(room.Width).IsEqualTo(SystemParameters.VerticalScrollBarWidth);
        var rectangle = (Rectangle)shadow.Children[1];
        await Assert.That(rectangle.VerticalAlignment).IsEqualTo(VerticalAlignment.Top);
        await Assert.That(rectangle.Height).IsEqualTo(ShadowHeight);
        var fill = (LinearGradientBrush)rectangle.Fill!;
        await Assert.That(fill.EndPoint).IsEqualTo(BottomPoint);
        await Assert.That(fill.GradientStops[0].Color).IsEqualTo(Color.FromArgb(0x66, 0, 0, 0));
        await Assert.That(fill.GradientStops[1].Color).IsEqualTo(Colors.Transparent);
    }

    /// <summary>The brush for the tool bar of the viewer fades down between the inactive caption colors.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task ToolBarBrushFadesBetweenTheInactiveCaptionColors()
    {
        var viewer = Host(new());
        var down = (LinearGradientBrush)viewer.FindResource(new ComponentResourceKey(typeof(FrameworkElement), "DocumentViewerToolBarGradient"));
        await Assert.That(down.EndPoint).IsEqualTo(BottomPoint);
        await Assert.That(down.GradientStops[0].Color).IsEqualTo(SystemColors.InactiveCaptionTextColor);
        await Assert.That(down.GradientStops[0].Offset).IsEqualTo(0.0);
        await Assert.That(down.GradientStops[1].Color).IsEqualTo(SystemColors.InactiveCaptionColor);
        await Assert.That(down.IsFrozen).IsTrue();
    }

    /// <summary>The theme shows a flow document in a flow document reader and fixed documents in a document viewer, each with the document as its data.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task DataTemplatesShowDocumentsInTheirViewers()
    {
        var viewer = Host(new());
        var flow = (DataTemplate)viewer.FindResource(new DataTemplateKey(typeof(FlowDocument)));
        await Assert.That(flow.DataType).IsEqualTo(typeof(FlowDocument));
        await Assert.That(flow.VisualTree!.Type).IsEqualTo(typeof(FlowDocumentReader));
        var fixedDocument = (DataTemplate)viewer.FindResource(new DataTemplateKey(typeof(FixedDocument)));
        await Assert.That(fixedDocument.VisualTree!.Type).IsEqualTo(typeof(DocumentViewer));
        var sequence = (DataTemplate)viewer.FindResource(new DataTemplateKey(typeof(FixedDocumentSequence)));
        await Assert.That(sequence.DataType).IsEqualTo(typeof(FixedDocumentSequence));
        await Assert.That(sequence.VisualTree!.Type).IsEqualTo(typeof(DocumentViewer));
        var presenter = new ContentPresenter { Content = new FixedDocument() };
        var host = new Grid();
        _ = host.Children.Add(presenter);
        host.Measure(new(ViewerWidth, ViewerHeight));
        await Assert.That(VisualTreeHelper.GetChild(presenter, 0)).IsTypeOf<DocumentViewer>();
        await Assert.That(((DocumentViewer)VisualTreeHelper.GetChild(presenter, 0)).Document).IsSameReferenceAs(presenter.Content);
    }

    /// <summary>A template of a viewer that has no scroll viewer named PART_ContentHost cannot show pages, as in WPF.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task TemplateWithoutTheContentHostThrows()
    {
        var factory = new FrameworkElementFactory(typeof(Border));
        var viewer = new DocumentViewer { Template = new(typeof(DocumentViewer)) { VisualTree = factory } };
        var host = new Grid();
        _ = host.Children.Add(viewer);
        await Assert.That(() => viewer.ApplyTemplate()).Throws<NotSupportedException>();
    }

    /// <summary>The viewer draws only what its template draws: its background in the grid, and no border without a border thickness.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task ViewerRendersNothingItself()
    {
        var viewer = Host(new());
        using var own = new DrawingRecorder();
        viewer.RenderDrawing(own);
        await Assert.That(own.Commands.Count).IsEqualTo(0);
        var grid = (Grid)((Border)VisualTreeHelper.GetChild(viewer, 0)).Child;
        using var drawn = new DrawingRecorder();
        grid.RenderDrawing(drawn);
        var background = (RectangleDrawCommand)drawn.Commands[0];
        await Assert.That(Aero2ButtonThemeTests.ColorOf(background.Brush)).IsEqualTo(Aero2ButtonThemeTests.ColorOf(SystemColors.ControlBrush));
    }

    /// <summary>The page container takes the style with the border and the shadow, and a viewer without page borders takes the style of a content control.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task PageContainerTakesTheBorderedStyleOnlyWithPageBorders()
    {
        var viewer = HostWithDocument();
        var container = FindContainer(viewer);
        var key = new ComponentResourceKey(typeof(FrameworkElement), "DocumentGridPageContainerWithBorder");
        await Assert.That(container.Style).IsSameReferenceAs(viewer.TryFindResource(key));
        var grid = (Grid)VisualTreeHelper.GetChild(container, 0);
        await Assert.That(grid.Children.Count).IsEqualTo(ContainerChildren);
        await Assert.That(grid.RowDefinitions[0].Height).IsEqualTo(ShadowLength);
        var border = (Border)grid.Children[0];
        await Assert.That(border.Background).IsSameReferenceAs(Brushes.White);
        await Assert.That(border.BorderBrush).IsSameReferenceAs(Brushes.Black);
        await Assert.That(border.BorderThickness).IsEqualTo(OneThickness);
        await Assert.That(Grid.GetRowSpan(border)).IsEqualTo(Pair);
        await Assert.That(Grid.GetColumnSpan(border)).IsEqualTo(Pair);
        var right = (Rectangle)grid.Children[1];
        await Assert.That(right.Opacity).IsEqualTo(ShadowOpacity);
        await Assert.That(Grid.GetColumn(right)).IsEqualTo(Pair);
        await Assert.That(Grid.GetRow(right)).IsEqualTo(1);
        var below = (Rectangle)grid.Children[2];
        await Assert.That(Grid.GetColumn(below)).IsEqualTo(1);
        await Assert.That(Grid.GetColumnSpan(below)).IsEqualTo(Pair);
        await Assert.That(Grid.GetRow(below)).IsEqualTo(Pair);
        viewer.ShowPageBorders = false;
        Layout(viewer);
        await Assert.That(container.Style).IsSameReferenceAs(viewer.TryFindResource(typeof(ContentControl)));
        await Assert.That(container.Style).IsNotSameReferenceAs(viewer.TryFindResource(key));
    }

    /// <summary>The border of the page draws white with a black pen, and nothing is drawn around a page without page borders.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task PageBorderDrawsWhiteWithABlackPen()
    {
        var viewer = HostWithDocument();
        var container = FindContainer(viewer);
        var border = (Border)((Grid)VisualTreeHelper.GetChild(container, 0)).Children[0];
        var bordered = Aero2ButtonThemeTests.Record(border);
        await Assert.That(bordered.Background).IsEqualTo(Aero2ButtonThemeTests.ColorOf(Brushes.White));
        await Assert.That(bordered.Pen).IsEqualTo(Aero2ButtonThemeTests.ColorOf(Brushes.Black));
        await Assert.That(bordered.Thickness).IsEqualTo(1.0);

        // The grid gives a page the size of the page, so the border and the shadow are drawn inside it and do not make the container larger.
        var withBorder = container.DesiredSize;
        viewer.ShowPageBorders = false;
        Layout(viewer);
        await Assert.That(VisualTreeHelper.GetChild(container, 0)).IsTypeOf<ContentPresenter>();
        await Assert.That(container.DesiredSize.Width).IsEqualTo(withBorder.Width);
        await Assert.That(withBorder.Height).IsLessThanOrEqualTo(container.DesiredSize.Height);
    }

    /// <summary>The pages are the scrolling content: the extent and viewport reach the viewer, and the offsets of the viewer move the scroll viewer.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task OffsetsOfTheViewerMoveTheScrollViewer()
    {
        var viewer = HostWithDocument();
        var content = Part<ScrollViewer>(viewer, ContentHostName);
        await Assert.That(viewer.ExtentHeight).IsGreaterThan(viewer.ViewportHeight);
        await Assert.That(content.ExtentHeight).IsEqualTo(viewer.ExtentHeight);
        await Assert.That(content.ViewportHeight).IsEqualTo(viewer.ViewportHeight);
        await Assert.That(viewer.CanMoveDown).IsTrue();
        await Assert.That(viewer.CanMoveUp).IsFalse();
        viewer.VerticalOffset = ScrollTarget;
        Layout(viewer);
        await Assert.That(content.VerticalOffset).IsEqualTo(ScrollTarget);
        await Assert.That(viewer.CanMoveUp).IsTrue();
        viewer.MoveDown();
        await Assert.That(viewer.VerticalOffset).IsEqualTo(ScrollTarget + LineStep);
        viewer.MoveUp();
        viewer.MoveUp();
        await Assert.That(viewer.VerticalOffset).IsEqualTo(ScrollTarget - LineStep);
    }

    /// <summary>Scrolling the scroll viewer of the template, as its scroll bars do, changes the offsets of the viewer and moves the page.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task ScrollingTheScrollViewerChangesTheOffsetsOfTheViewer()
    {
        var viewer = HostWithDocument();
        var content = Part<ScrollViewer>(viewer, ContentHostName);
        var before = viewer.PageViews[0].TranslatePoint(default, viewer).Y;
        content.ScrollToVerticalOffset(ScrollTarget);
        Layout(viewer);
        await Assert.That(viewer.VerticalOffset).IsEqualTo(ScrollTarget);
        await Assert.That(viewer.PageViews[0].TranslatePoint(default, viewer).Y).IsEqualTo(before - ScrollTarget);
        content.ScrollToHorizontalOffset(LineStep);
        Layout(viewer);
        await Assert.That(viewer.HorizontalOffset).IsEqualTo(LineStep);
    }

    /// <summary>A zoom scales the pages and so the extent of the scrolling content.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task ZoomScalesTheExtentOfThePages()
    {
        var viewer = HostWithDocument();
        var before = viewer.ExtentHeight;
        viewer.Zoom = DoubleZoom;
        Layout(viewer);
        await Assert.That(viewer.ExtentHeight).IsGreaterThan(before);
        await Assert.That(Part<ScrollViewer>(viewer, ContentHostName).ExtentHeight).IsEqualTo(viewer.ExtentHeight);
    }

    /// <summary>A new document starts at the top again, and the page view shows its first page.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task DocumentShowsItsFirstPage()
    {
        var viewer = HostWithDocument();
        await Assert.That(viewer.PageCount).IsEqualTo(PageTotal);
        await Assert.That(viewer.MasterPageNumber).IsEqualTo(1);
        await Assert.That(viewer.PageViews[0].DocumentPage).IsNotEqualTo(DocumentPage.Missing);
        viewer.NextPage();
        Layout(viewer);
        await Assert.That(viewer.MasterPageNumber).IsEqualTo(Pair);
        await Assert.That(viewer.VerticalOffset).IsGreaterThan(0.0);
    }

    /// <summary>Hosts a viewer in a sized grid and lays it out.</summary>
    /// <param name="viewer">The viewer.</param>
    /// <returns>The viewer in its host.</returns>
    private static DocumentViewer Host(DocumentViewer viewer)
    {
        var host = new Grid { Width = ViewerWidth, Height = ViewerHeight };
        _ = host.Children.Add(viewer);
        Layout(viewer);
        return viewer;
    }

    /// <summary>Hosts a viewer that shows the test document.</summary>
    /// <returns>The viewer that shows the document.</returns>
    private static DocumentViewer HostWithDocument() => Host(new() { Document = new TestSource() });

    /// <summary>Lays out the grid that hosts a viewer.</summary>
    /// <param name="viewer">The viewer.</param>
    private static void Layout(DocumentViewer viewer)
    {
        var host = (Grid)viewer.Parent;
        host.InvalidateMeasure();
        host.Measure(new(ViewerWidth, ViewerHeight));
        host.Arrange(new(0, 0, ViewerWidth, ViewerHeight));
        host.UpdateLayout();
    }

    /// <summary>Finds a named part of the template of the viewer.</summary>
    /// <typeparam name="T">The type of the part.</typeparam>
    /// <param name="viewer">The viewer.</param>
    /// <param name="name">The name.</param>
    /// <returns>The part.</returns>
    private static T Part<T>(DocumentViewer viewer, string name)
        where T : class => Aero2ButtonThemeTests.Part<T>(viewer, name);

    /// <summary>Finds the container that holds the page view of a viewer.</summary>
    /// <param name="viewer">The viewer.</param>
    /// <returns>The container.</returns>
    private static ContentControl FindContainer(DocumentViewer viewer)
    {
        var parent = VisualTreeHelper.GetParent(viewer.PageViews[0]);
        while (parent is not null and (not ContentControl or ContentPresenter))
        {
            parent = VisualTreeHelper.GetParent(parent);
        }

        return (ContentControl)parent!;
    }

    /// <summary>A document of three pages.</summary>
    private sealed class TestSource : IDocumentPaginatorSource
    {
        /// <summary>Stores the paginator.</summary>
        private TestPaginator? _paginator;

        /// <inheritdoc/>
        public DocumentPaginator DocumentPaginator => _paginator ??= new(this);
    }

    /// <summary>A paginator of equal pages.</summary>
    /// <param name="source">The document.</param>
    private sealed class TestPaginator(IDocumentPaginatorSource source) : DynamicDocumentPaginator
    {
        /// <summary>The width of a page.</summary>
        private const double PageWidth = 500;

        /// <summary>The height of a page.</summary>
        private const double PageHeight = 800;

        /// <inheritdoc/>
        public override bool IsPageCountValid => true;

        /// <inheritdoc/>
        public override int PageCount => PageTotal;

        /// <inheritdoc/>
        public override Size PageSize { get; set; } = new(PageWidth, PageHeight);

        /// <inheritdoc/>
        public override IDocumentPaginatorSource Source => source;

        /// <inheritdoc/>
        public override ContentPosition GetObjectPosition(object value) => ContentPosition.Missing;

        /// <inheritdoc/>
        public override int GetPageNumber(ContentPosition contentPosition) => 0;

        /// <inheritdoc/>
        public override ContentPosition GetPagePosition(DocumentPage page) => ContentPosition.Missing;

        /// <inheritdoc/>
        public override DocumentPage GetPage(int pageNumber)
        {
            var visual = new DrawingVisual();
            using (var context = visual.RenderOpen())
            {
                context.DrawRectangle(Brushes.White, null, new(0, 0, PageWidth, PageHeight));
            }

            return new(visual, new(PageWidth, PageHeight), new(0, 0, PageWidth, PageHeight), new(0, 0, PageWidth, PageHeight));
        }
    }
}
#endif
